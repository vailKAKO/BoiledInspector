using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using UnityEngine;

namespace BoiledInspector
{

    internal abstract class Converter
    {
        public abstract void Write(JsonWriter writer, object value, SerializationContext context);

        public abstract bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value);

        protected static bool Fail(JsonReader reader, out object value)
        {
            reader.Skip();
            value = null;
            return false;
        }
    }

    internal interface IKeyConverter
    {
        bool TryParse(string text, out object value);
    }

    internal readonly struct PendingPrefabReference
    {
        internal readonly int Index;
        internal readonly Type ExpectedType;

        internal PendingPrefabReference(int index, Type expectedType)
        {
            Index = index;
            ExpectedType = expectedType;
        }
    }

    internal sealed class SerializationContext
    {

        public const int MaxDepth = 32;

        public readonly List<UnityEngine.Object> WrittenReferences = new List<UnityEngine.Object>();
        readonly Dictionary<UnityEngine.Object, int> indices = new Dictionary<UnityEngine.Object, int>(ReferenceComparer.Instance);

        public IReadOnlyList<UnityEngine.Object> ReadReferences = Array.Empty<UnityEngine.Object>();
        public bool ValidateObjectReferenceIndices;

        public bool IsReadingPrefab => ValidateObjectReferenceIndices;
        public List<PendingPrefabReference> PendingPrefabReferences;
        public bool DepthExceeded;
        public bool CycleDetected;
        readonly object[] path = new object[MaxDepth];
        int depth;

        public void Reset()
        {
            WrittenReferences.Clear();
            indices.Clear();
            ReadReferences = Array.Empty<UnityEngine.Object>();
            ValidateObjectReferenceIndices = false;
            PendingPrefabReferences?.Clear();
            DepthExceeded = false;
            CycleDetected = false;
            if (depth != 0) Array.Clear(path, 0, depth);
            depth = 0;
        }

        public int IndexOf(UnityEngine.Object reference)
        {
            if (indices.TryGetValue(reference, out var index)) return index;
            index = WrittenReferences.Count;
            WrittenReferences.Add(reference);
            indices.Add(reference, index);
            return index;
        }

        public bool AcceptRead(bool success, string error)
        {
            if (!success && IsReadingPrefab) throw new FormatException(error);
            return success;
        }

        public bool Enter(object writing = null)
        {

            if (writing != null)
            {
                for (var i = 0; i < depth; i++)
                {
                    if (!ReferenceEquals(path[i], writing)) continue;
                    CycleDetected = true;
                    return false;
                }
            }

            if (depth >= MaxDepth)
            {
                DepthExceeded = true;
                return false;
            }

            path[depth++] = writing;
            return true;
        }

        public void Exit() => path[--depth] = null;

        sealed class ReferenceComparer : IEqualityComparer<UnityEngine.Object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();
            public bool Equals(UnityEngine.Object a, UnityEngine.Object b) => ReferenceEquals(a, b);
            public int GetHashCode(UnityEngine.Object value) => RuntimeHelpers.GetHashCode(value);
        }
    }

    internal static class Converters
    {
        static readonly Dictionary<Type, Converter> Cache = new Dictionary<Type, Converter>();
        static readonly Type[] TupleDefinitions =
        {
            typeof(ValueTuple<>), typeof(ValueTuple<,>), typeof(ValueTuple<,,>), typeof(ValueTuple<,,,>),
            typeof(ValueTuple<,,,,>), typeof(ValueTuple<,,,,,>), typeof(ValueTuple<,,,,,,>), typeof(ValueTuple<,,,,,,,>),
        };

        public static Converter Get(Type type)
        {

            lock (Cache)
            {
                if (Cache.TryGetValue(type, out var converter)) return converter;
                converter = Create(type);
                Cache[type] = converter;
                return converter;
            }
        }

        public static bool IsValueTuple(Type type)
        {
            return type.IsValueType && type.IsGenericType && Array.IndexOf(TupleDefinitions, type.GetGenericTypeDefinition()) >= 0;
        }

        static Converter Create(Type type)
        {
            if (type == typeof(IntPtr) || type == typeof(UIntPtr) || type.IsPointer || type.IsByRef || type.ContainsGenericParameters) return null;
            if (type.IsPrimitive || type == typeof(string) || type == typeof(decimal)) return new PrimitiveConverter(type);
            if (type.IsEnum) return new EnumConverter(type);
            if (typeof(UnityEngine.Object).IsAssignableFrom(type)) return new ObjectReferenceConverter(type);
            var unity = UnityValueConverters.Find(type);
            if (unity != null) return unity;

            if (type.IsArray) return type.GetArrayRank() == 1 ? ArrayConverter.Create(type) : null;
            if (type.IsGenericType)
            {
                var definition = type.GetGenericTypeDefinition();
                if (definition == typeof(List<>)) return ListConverter.Create(type);
                if (definition == typeof(HashSet<>)) return SetConverter.Create(type);
                if (definition == typeof(Dictionary<,>)) return DictionaryConverter.Create(type);
                if (definition == typeof(Nullable<>)) return NullableConverter.Create(type);
                if (IsValueTuple(type)) return TupleConverter.Create(type);
            }

            if (type == typeof(object) || type.IsInterface || type.IsAbstract || typeof(Delegate).IsAssignableFrom(type)) return null;
            if (!type.IsDefined(typeof(SerializableAttribute), false) || IsPlatformType(type)) return null;
            return new ObjectConverter(type);
        }

        static bool IsPlatformType(Type type)
        {
            var name = type.Namespace;
            if (name == null) return false;
            return name == "System" || name.StartsWith("System.", StringComparison.Ordinal) || name == "UnityEngine" ||
                   name.StartsWith("UnityEngine.", StringComparison.Ordinal) || name == "UnityEditor" || name.StartsWith("UnityEditor.", StringComparison.Ordinal);
        }

        static readonly Dictionary<Type, ConstructorInfo> Constructors = new Dictionary<Type, ConstructorInfo>();

        public static object CreateInstance(Type type)
        {
            if (type.IsValueType) return Activator.CreateInstance(type);
            ConstructorInfo constructor;
            lock (Constructors)
            {
                if (!Constructors.TryGetValue(type, out constructor))
                {
                    constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                    Constructors[type] = constructor;
                }
            }

            return constructor != null ? constructor.Invoke(null) : FormatterServices.GetUninitializedObject(type);
        }
    }

    internal readonly struct SavedMember
    {
        public readonly string Name;
        public readonly FieldInfo Field;
        public readonly Converter Converter;

        public readonly bool HoldsReference;

        public SavedMember(string name, FieldInfo field, Converter converter)
        {
            Name = name;
            Field = field;
            Converter = converter;
            HoldsReference = !field.FieldType.IsValueType;
        }
    }

    internal sealed class SavedMembers
    {
        const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public readonly SavedMember[] Members;
        readonly Dictionary<string, int> byName;

        public SavedMembers(Type type, Func<FieldInfo, bool> select, Action<FieldInfo> unsupported)
        {
            var chain = new List<Type>();
            for (var current = type; current != null && current != typeof(object); current = current.BaseType) chain.Add(current);

            var members = new List<SavedMember>();
            byName = new Dictionary<string, int>();

            for (var i = chain.Count - 1; i >= 0; i--)
            {
                var fields = chain[i].GetFields(Declared);
                Array.Sort(fields, static (a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
                foreach (var field in fields)
                {
                    if (field.IsLiteral || field.IsInitOnly || !select(field)) continue;
                    var converter = Converters.Get(field.FieldType);
                    if (converter == null)
                    {
                        unsupported?.Invoke(field);
                        continue;
                    }

                    var name = byName.ContainsKey(field.Name) ? field.DeclaringType.Name + "." + field.Name : field.Name;
                    byName[name] = members.Count;
                    members.Add(new SavedMember(name, field, converter));
                }
            }

            Members = members.ToArray();
        }

        public bool TryFind(string name, out int index) => byName.TryGetValue(name, out index);
    }

    internal sealed class PrimitiveConverter : Converter, IKeyConverter
    {
        readonly TypeCode code;

        public PrimitiveConverter(Type type) => code = Type.GetTypeCode(type);

        public override void Write(JsonWriter writer, object value, SerializationContext context)
        {
            switch (code)
            {
                case TypeCode.Boolean:
                    writer.Bool((bool)value);
                    break;
                case TypeCode.Char:
                    writer.String(((char)value).ToString());
                    break;
                case TypeCode.SByte:
                    writer.Integer((sbyte)value);
                    break;
                case TypeCode.Byte:
                    writer.Integer((byte)value);
                    break;
                case TypeCode.Int16:
                    writer.Integer((short)value);
                    break;
                case TypeCode.UInt16:
                    writer.Integer((ushort)value);
                    break;
                case TypeCode.Int32:
                    writer.Integer((int)value);
                    break;
                case TypeCode.UInt32:
                    writer.Integer((uint)value);
                    break;
                case TypeCode.Int64:
                    writer.Integer((long)value);
                    break;
                case TypeCode.UInt64:
                    writer.Unsigned((ulong)value);
                    break;
                case TypeCode.Single:
                    writer.Float((float)value);
                    break;
                case TypeCode.Double:
                    writer.Double((double)value);
                    break;
                case TypeCode.Decimal:
                    writer.Decimal((decimal)value);
                    break;
                default:
                    writer.String((string)value);
                    break;
            }
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
        {
            switch (reader.Peek())
            {
                case JsonToken.Null:
                    reader.ReadNull();
                    value = null;
                    return code == TypeCode.String;
                case JsonToken.True:
                case JsonToken.False:
                    var flag = reader.ReadBool();
                    value = flag;
                    if (code == TypeCode.Boolean) return true;
                    if (code == TypeCode.String)
                    {
                        value = flag ? "true" : "false";
                        return true;
                    }

                    value = null;
                    return false;
                case JsonToken.Number:
                    return TryParse(reader.ReadNumber(), out value);
                case JsonToken.String:
                    return TryParse(reader.ReadString(), out value);
                default:
                    return Fail(reader, out value);
            }
        }

        public bool TryParse(string text, out object value)
        {
            var invariant = CultureInfo.InvariantCulture;
            value = null;
            switch (code)
            {
                case TypeCode.String:
                    value = text;
                    return true;
                case TypeCode.Char:
                    if (text.Length != 1) return false;
                    value = text[0];
                    return true;
                case TypeCode.Boolean:
                    if (!bool.TryParse(text, out var flag)) return false;
                    value = flag;
                    return true;
                case TypeCode.Single:
                    if (!float.TryParse(text, NumberStyles.Float, invariant, out var single)) return false;
                    value = single;
                    return true;
                case TypeCode.Double:
                    if (!double.TryParse(text, NumberStyles.Float, invariant, out var number)) return false;
                    value = number;
                    return true;
                case TypeCode.Decimal:
                    if (!decimal.TryParse(text, NumberStyles.Float, invariant, out var exact)) return false;
                    value = exact;
                    return true;
                case TypeCode.UInt64:
                    if (HasTooManySignificantDigits(text)) return false;
                    if (!ulong.TryParse(text, NumberStyles.Float, invariant, out var large))
                    {

                        if (!long.TryParse(text, NumberStyles.Float, invariant, out var zero) || zero != 0) return false;
                        large = 0;
                    }

                    value = large;
                    return true;
                default:

                    if (HasTooManySignificantDigits(text) || !long.TryParse(text, NumberStyles.Float, invariant, out var integer)) return false;
                    return TryNarrow(integer, out value);
            }
        }

        static bool HasTooManySignificantDigits(string text)
        {

            if (text.Length <= 20) return false;
            var digits = 0;
            foreach (var c in text)
            {
                if (c == 'e' || c == 'E') break;
                if (c < '0' || c > '9' || c == '0' && digits == 0) continue;
                digits++;
                if (digits > 20 && c != '0') return true;
            }

            return false;
        }

        bool TryNarrow(long integer, out object value)
        {
            value = null;
            switch (code)
            {
                case TypeCode.SByte:
                    if (integer < sbyte.MinValue || integer > sbyte.MaxValue) return false;
                    value = (sbyte)integer;
                    return true;
                case TypeCode.Byte:
                    if (integer < byte.MinValue || integer > byte.MaxValue) return false;
                    value = (byte)integer;
                    return true;
                case TypeCode.Int16:
                    if (integer < short.MinValue || integer > short.MaxValue) return false;
                    value = (short)integer;
                    return true;
                case TypeCode.UInt16:
                    if (integer < ushort.MinValue || integer > ushort.MaxValue) return false;
                    value = (ushort)integer;
                    return true;
                case TypeCode.Int32:
                    if (integer < int.MinValue || integer > int.MaxValue) return false;
                    value = (int)integer;
                    return true;
                case TypeCode.UInt32:
                    if (integer < uint.MinValue || integer > uint.MaxValue) return false;
                    value = (uint)integer;
                    return true;
                case TypeCode.Int64:
                    value = integer;
                    return true;
                default:
                    return false;
            }
        }
    }

    internal sealed class EnumConverter : Converter, IKeyConverter
    {
        readonly Type type;
        readonly bool unsigned;

        public EnumConverter(Type type)
        {
            this.type = type;
            var underlying = Type.GetTypeCode(Enum.GetUnderlyingType(type));
            unsigned = underlying == TypeCode.UInt64;
        }

        public override void Write(JsonWriter writer, object value, SerializationContext context)
        {
            if (unsigned) writer.Unsigned(Convert.ToUInt64(value, CultureInfo.InvariantCulture));
            else writer.Integer(Convert.ToInt64(value, CultureInfo.InvariantCulture));
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
        {
            switch (reader.Peek())
            {
                case JsonToken.Number:
                    return TryParse(reader.ReadNumber(), out value);
                case JsonToken.String:
                    return TryParse(reader.ReadString(), out value);
                default:
                    return Fail(reader, out value);
            }
        }

        public bool TryParse(string text, out object value)
        {
            var invariant = CultureInfo.InvariantCulture;
            if (unsigned)
            {
                if (ulong.TryParse(text, NumberStyles.Integer, invariant, out var large))
                {
                    value = Enum.ToObject(type, large);
                    return true;
                }
            }
            else if (long.TryParse(text, NumberStyles.Integer, invariant, out var integer))
            {

                var candidate = Enum.ToObject(type, integer);
                if (Convert.ToInt64(candidate, invariant) != integer)
                {
                    value = null;
                    return false;
                }

                value = candidate;
                return true;
            }

            try
            {
                value = Enum.Parse(type, text, true);
                return true;
            }
            catch (Exception exception) when (exception is ArgumentException || exception is OverflowException)
            {
                value = null;
                return false;
            }
        }
    }

    internal sealed class ObjectReferenceConverter : Converter
    {
        readonly Type type;

        public ObjectReferenceConverter(Type type) => this.type = type;

        public override void Write(JsonWriter writer, object value, SerializationContext context)
        {

            if (value is null) writer.Null();
            else writer.Integer(context.IndexOf((UnityEngine.Object)value));
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
        {
            switch (reader.Peek())
            {
                case JsonToken.Null:
                    reader.ReadNull();
                    value = null;
                    return true;
                case JsonToken.Number:
                    var references = context.ReadReferences;
                    var valid = int.TryParse(reader.ReadNumber(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var index) &&
                                index >= 0 && index < references.Count;
                    var reference = valid ? references[index] : null;
                    var compatible = type.IsInstanceOfType(reference);
                    if (context.ValidateObjectReferenceIndices)
                    {
                        if (!valid) throw new FormatException("The field contains an invalid Unity object reference index.");

                        if (PrefabSerializedMember.IsMissingReference(reference))
                        {
                            value = null;
                            return true;
                        }
                        if (!compatible)
                        {
#if UNITY_EDITOR

                            if (!EditorChangeTracking.IsMainThread && reference.GetType() == typeof(UnityEngine.Object))
                            {
                                (context.PendingPrefabReferences ??= new List<PendingPrefabReference>())
                                    .Add(new PendingPrefabReference(index, type));
                                value = null;
                                return true;
                            }
#endif
                            throw new FormatException("The field contains a Unity object reference of an incompatible type.");
                        }
                    }
                    value = compatible ? reference : null;
                    return true;
                default:
                    if (context.ValidateObjectReferenceIndices)
                        throw new FormatException("The field contains a Unity object reference that is neither null nor a reference index.");
                    return Fail(reader, out value);
            }
        }
    }

    internal sealed class ObjectConverter : Converter
    {
        readonly Type type;
        readonly bool receivesCallbacks;
        readonly object gate = new object();
        volatile SavedMembers members;

        public ObjectConverter(Type type)
        {
            this.type = type;
            receivesCallbacks = typeof(ISerializationCallbackReceiver).IsAssignableFrom(type);
        }

        SavedMembers Members
        {
            get
            {
                if (members != null) return members;
                lock (gate)
                {
                    members ??= new SavedMembers(type, IsSaved, null);
                    return members;
                }
            }
        }

        internal SavedMember[] SavedFields => Members.Members;

        static bool IsSaved(FieldInfo field)
        {
            if (field.IsStatic) return false;

            if (field.FieldType == typeof(KSerializedData)) return false;
            if (field.IsDefined(typeof(KSerializeFieldAttribute), false)) return true;
            if (field.IsNotSerialized) return false;
            return field.IsPublic || field.IsDefined(typeof(SerializeField), false) || field.IsDefined(typeof(SerializeReference), false);
        }

        public override void Write(JsonWriter writer, object value, SerializationContext context)
        {
            if (value == null || !context.Enter(value))
            {
                writer.Null();
                return;
            }

            if (receivesCallbacks) KSerialization.RunCallback((ISerializationCallbackReceiver)value, true);
            writer.BeginObject();
            foreach (var member in Members.Members)
            {
                writer.Name(member.Name);
                member.Converter.Write(writer, member.Field.GetValue(value), context);
            }

            writer.EndObject();
            context.Exit();
        }

        public override bool TryRead(JsonReader reader, object existing, SerializationContext context, out object value)
        {
            var token = reader.Peek();
            if (token == JsonToken.Null && !type.IsValueType)
            {
                reader.ReadNull();
                value = null;
                return true;
            }

            if (token != JsonToken.BeginObject || !context.Enter()) return Fail(reader, out value);

            var members = Members.Members;

            var fresh = Converters.CreateInstance(type);
            var read = new bool[members.Length];
            reader.BeginObject();
            while (reader.NextProperty(out var name))
            {
                if (!Members.TryFind(name, out var index))
                {
                    reader.Skip();
                    continue;
                }

                var member = members[index];
                if (context.IsReadingPrefab && read[index])
                    throw new FormatException($"The nested value repeats the '{member.Name}' field.");

                var previous = context.IsReadingPrefab ? null : member.Field.GetValue(fresh);
                if (!context.AcceptRead(member.Converter.TryRead(reader, previous, context, out var fieldValue),
                    $"The nested '{member.Name}' field does not match its type.")) continue;
                member.Field.SetValue(fresh, fieldValue);
                read[index] = true;
            }

            context.Exit();
            value = Merge(existing, fresh, members, read);
            if (receivesCallbacks) KSerialization.RunCallback((ISerializationCallbackReceiver)value, false);
            return true;
        }

        object Merge(object existing, object fresh, SavedMember[] members, bool[] read)
        {
            if (existing == null || existing.GetType() != type) return fresh;
            var keepIdentity = !type.IsValueType;
            for (var i = 0; i < members.Length; i++)
            {
                if (read[i] != keepIdentity) continue;
                var field = members[i].Field;
                if (keepIdentity) field.SetValue(existing, field.GetValue(fresh));
                else field.SetValue(fresh, field.GetValue(existing));
            }

            return keepIdentity ? existing : fresh;
        }
    }
}
