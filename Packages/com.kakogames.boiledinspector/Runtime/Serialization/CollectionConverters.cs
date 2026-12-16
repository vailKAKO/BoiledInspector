using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace BoiledInspector
{

    internal sealed class ArrayConverter : Converter
    {
        readonly Type elementType;
        readonly Converter element;

        ArrayConverter(Type elementType, Converter element)
        {
            this.elementType = elementType;
            this.element = element;
        }

        public static Converter Create(Type type)
        {
            var elementType = type.GetElementType();
            var element = Converters.Get(elementType);
            return element == null ? null : new ArrayConverter(elementType, element);
        }

        public override void Write(JsonWriter writer, object value, SerializationContext context)
        {
            if (value == null || !context.Enter(value))
            {
                writer.Null();
                return;
            }

            var array = (Array)value;
            writer.BeginArray();
            for (var i = 0; i < array.Length; i++) element.Write(writer, array.GetValue(i), context);
            writer.EndArray();
            context.Exit();
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
        {
            var token = reader.Peek();
            if (token == JsonToken.Null)
            {
                reader.ReadNull();
                value = null;
                return true;
            }

            if (token != JsonToken.BeginArray || !context.Enter()) return Fail(reader, out value);

            var items = new ArrayList();
            reader.BeginArray();
            while (reader.NextElement())
                if (context.AcceptRead(element.TryRead(reader, null, context, out var item),
                    "An array item does not match its type.")) items.Add(item);
            context.Exit();

            var array = Array.CreateInstance(elementType, items.Count);
            for (var i = 0; i < items.Count; i++) array.SetValue(items[i], i);
            value = array;
            return true;
        }
    }

    internal sealed class ListConverter : Converter
    {
        readonly Type type;
        readonly Converter element;

        ListConverter(Type type, Converter element)
        {
            this.type = type;
            this.element = element;
        }

        public static Converter Create(Type type)
        {
            var element = Converters.Get(type.GetGenericArguments()[0]);
            return element == null ? null : new ListConverter(type, element);
        }

        public override void Write(JsonWriter writer, object value, SerializationContext context)
        {
            if (value == null || !context.Enter(value))
            {
                writer.Null();
                return;
            }

            var list = (IList)value;
            writer.BeginArray();
            for (var i = 0; i < list.Count; i++) element.Write(writer, list[i], context);
            writer.EndArray();
            context.Exit();
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
        {
            var token = reader.Peek();
            if (token == JsonToken.Null)
            {
                reader.ReadNull();
                value = null;
                return true;
            }

            if (token != JsonToken.BeginArray || !context.Enter()) return Fail(reader, out value);

            var items = new ArrayList();
            reader.BeginArray();
            while (reader.NextElement())
                if (context.AcceptRead(element.TryRead(reader, null, context, out var item),
                    "A list item does not match its type.")) items.Add(item);
            context.Exit();

            var list = existing != null && existing.GetType() == type ? (IList)existing : (IList)Activator.CreateInstance(type);
            list.Clear();
            foreach (var item in items) list.Add(item);
            value = list;
            return true;
        }
    }

    internal sealed class SetConverter : Converter
    {
        readonly Type type;
        readonly Converter element;
        readonly MethodInfo add;
        readonly MethodInfo clear;

        SetConverter(Type type, Converter element)
        {
            this.type = type;
            this.element = element;

            add = type.GetMethod("Add", new[] { type.GetGenericArguments()[0] });
            clear = type.GetMethod("Clear", Type.EmptyTypes);
        }

        public static Converter Create(Type type)
        {
            var element = Converters.Get(type.GetGenericArguments()[0]);
            return element == null ? null : new SetConverter(type, element);
        }

        public override void Write(JsonWriter writer, object value, SerializationContext context)
        {
            if (value == null || !context.Enter(value))
            {
                writer.Null();
                return;
            }

            writer.BeginArray();
            foreach (var item in (IEnumerable)value) element.Write(writer, item, context);
            writer.EndArray();
            context.Exit();
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
        {
            var token = reader.Peek();
            if (token == JsonToken.Null)
            {
                reader.ReadNull();
                value = null;
                return true;
            }

            if (token != JsonToken.BeginArray || !context.Enter()) return Fail(reader, out value);

            var items = new ArrayList();
            reader.BeginArray();
            while (reader.NextElement())
                if (context.AcceptRead(element.TryRead(reader, null, context, out var item),
                    "A set item does not match its type.")) items.Add(item);
            context.Exit();

            var set = existing != null && existing.GetType() == type ? existing : Activator.CreateInstance(type);
            clear.Invoke(set, null);
            var arguments = new object[1];
            foreach (var item in items)
            {
                arguments[0] = item;
                add.Invoke(set, arguments);
            }

            value = set;
            return true;
        }
    }

    internal sealed class DictionaryConverter : Converter
    {
        readonly Type type;
        readonly Converter key;
        readonly Converter value;
        readonly bool stringKeys;

        DictionaryConverter(Type type, Converter key, Converter value)
        {
            this.type = type;
            this.key = key;
            this.value = value;
            stringKeys = type.GetGenericArguments()[0] == typeof(string);
        }

        public static Converter Create(Type type)
        {
            var arguments = type.GetGenericArguments();
            var key = Converters.Get(arguments[0]);
            var value = Converters.Get(arguments[1]);
            return key == null || value == null ? null : new DictionaryConverter(type, key, value);
        }

        public override void Write(JsonWriter writer, object dictionary, SerializationContext context)
        {
            if (dictionary == null || !context.Enter(dictionary))
            {
                writer.Null();
                return;
            }

            var entries = (IDictionary)dictionary;
            if (stringKeys)
            {
                writer.BeginObject();
                foreach (DictionaryEntry entry in entries)
                {
                    writer.Name((string)entry.Key);
                    value.Write(writer, entry.Value, context);
                }

                writer.EndObject();
            }
            else
            {
                writer.BeginArray();
                foreach (DictionaryEntry entry in entries)
                {
                    writer.BeginArray();
                    key.Write(writer, entry.Key, context);
                    value.Write(writer, entry.Value, context);
                    writer.EndArray();
                }

                writer.EndArray();
            }

            context.Exit();
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object result)
        {
            var token = reader.Peek();
            if (token == JsonToken.Null)
            {
                reader.ReadNull();
                result = null;
                return true;
            }

            var keyParser = key as IKeyConverter;
            var fits = token == JsonToken.BeginArray || token == JsonToken.BeginObject && keyParser != null;
            if (!fits || !context.Enter()) return Fail(reader, out result);

            var read = new List<DictionaryEntry>();
            if (token == JsonToken.BeginObject) ReadObject(reader, read, keyParser, context);
            else ReadPairs(reader, read, context);
            context.Exit();

            var entries = !context.IsReadingPrefab && existing != null && existing.GetType() == type
                ? (IDictionary)existing : (IDictionary)Activator.CreateInstance(type);
            entries.Clear();
            foreach (var entry in read)
            {
                if (context.IsReadingPrefab && entries.Contains(entry.Key))
                    throw new FormatException("The dictionary contains a duplicate key.");
                entries[entry.Key] = entry.Value;
            }
            result = entries;
            return true;
        }

        void ReadObject(JsonReader reader, List<DictionaryEntry> entries, IKeyConverter keyParser, SerializationContext context)
        {
            reader.BeginObject();
            while (reader.NextProperty(out var name))
            {
                if (!context.AcceptRead(keyParser.TryParse(name, out var entryKey) && entryKey != null,
                    "A dictionary key does not match its type."))
                {
                    reader.Skip();
                    continue;
                }

                if (context.AcceptRead(value.TryRead(reader, null, context, out var entryValue),
                    "A dictionary value does not match its type.")) entries.Add(new DictionaryEntry(entryKey, entryValue));
            }
        }

        void ReadPairs(JsonReader reader, List<DictionaryEntry> entries, SerializationContext context)
        {
            reader.BeginArray();
            while (reader.NextElement())
            {
                if (reader.Peek() != JsonToken.BeginArray)
                {
                    if (context.IsReadingPrefab) throw new FormatException("A dictionary entry is not a key and value pair.");
                    reader.Skip();
                    continue;
                }

                reader.BeginArray();
                if (!context.AcceptRead(reader.NextElement(), "A dictionary entry has no key.")) continue;
                var keyToken = reader.Peek();
                var keyRead = context.AcceptRead(key.TryRead(reader, null, context, out var entryKey),
                    "A dictionary key does not match its type.");
                if (!context.AcceptRead(reader.NextElement(), "A dictionary entry has no value.")) continue;
                var valueRead = context.AcceptRead(value.TryRead(reader, null, context, out var entryValue),
                    "A dictionary value does not match its type.");
                if (context.IsReadingPrefab)
                {
                    if (reader.NextElement()) throw new FormatException("A dictionary entry has more than two items.");

                    if (entryKey == null && !(keyToken == JsonToken.Number && key is ObjectReferenceConverter))
                        throw new FormatException("A dictionary entry has a null key.");
                }
                else reader.SkipRestOfArray();
                if (keyRead && valueRead && entryKey != null) entries.Add(new DictionaryEntry(entryKey, entryValue));
            }
        }
    }

    internal sealed class NullableConverter : Converter
    {
        readonly Converter inner;

        NullableConverter(Converter inner) => this.inner = inner;

        public static Converter Create(Type type)
        {
            var inner = Converters.Get(Nullable.GetUnderlyingType(type));
            return inner == null ? null : new NullableConverter(inner);
        }

        public override void Write(JsonWriter writer, object value, SerializationContext context)
        {

            if (value == null) writer.Null();
            else inner.Write(writer, value, context);
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
        {
            if (reader.Peek() != JsonToken.Null) return inner.TryRead(reader, existing, context, out value);
            reader.ReadNull();
            value = null;
            return true;
        }
    }

    internal sealed class TupleConverter : Converter
    {
        readonly Type type;
        readonly FieldInfo[] fields;
        readonly Converter[] items;

        TupleConverter(Type type, FieldInfo[] fields, Converter[] items)
        {
            this.type = type;
            this.fields = fields;
            this.items = items;
        }

        public static Converter Create(Type type)
        {
            var count = type.GetGenericArguments().Length;
            var fields = new FieldInfo[count];
            var items = new Converter[count];
            for (var i = 0; i < count; i++)
            {
                fields[i] = type.GetField(i < 7 ? "Item" + (i + 1) : "Rest");
                items[i] = Converters.Get(fields[i].FieldType);
                if (items[i] == null) return null;
            }

            return new TupleConverter(type, fields, items);
        }

        public override void Write(JsonWriter writer, object value, SerializationContext context)
        {
            if (value == null || !context.Enter())
            {
                writer.Null();
                return;
            }

            writer.BeginArray();
            for (var i = 0; i < fields.Length; i++) items[i].Write(writer, fields[i].GetValue(value), context);
            writer.EndArray();
            context.Exit();
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
        {
            if (reader.Peek() != JsonToken.BeginArray || !context.Enter()) return Fail(reader, out value);

            var tuple = Activator.CreateInstance(type);
            var read = new bool[fields.Length];
            reader.BeginArray();
            var ended = false;
            for (var i = 0; i < fields.Length; i++)
            {
                if (!context.AcceptRead(reader.NextElement(), "The tuple has fewer items than its type requires."))
                {
                    ended = true;
                    break;
                }

                if (!context.AcceptRead(items[i].TryRead(reader, null, context, out var item),
                    "A tuple item does not match its type.")) continue;
                fields[i].SetValue(tuple, item);
                read[i] = true;
            }

            if (context.IsReadingPrefab)
            {
                if (reader.NextElement()) throw new FormatException("The tuple has more items than its type requires.");
            }
            else if (!ended) reader.SkipRestOfArray();
            context.Exit();

            if (existing != null && existing.GetType() == type)
            {
                for (var i = 0; i < fields.Length; i++)
                    if (!read[i]) fields[i].SetValue(tuple, fields[i].GetValue(existing));
            }

            value = tuple;
            return true;
        }
    }
}
