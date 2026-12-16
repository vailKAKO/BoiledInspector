using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace BoiledInspector
{

    internal static class PrefabSchema
    {
        const int MaxDepth = 64;
        const int MaxTypes = 256;
        const int MaxCharacters = 65536;
        static readonly Func<Type, string> BuildStamp = Build;
        static readonly ConcurrentDictionary<Type, string> Stamps = new ConcurrentDictionary<Type, string>();

        public static string For(Type type) => Stamps.GetOrAdd(type, BuildStamp);

        static string Build(Type type)
        {
            try
            {
                var shape = new StringBuilder();
                if (!Describe(type, shape, new Dictionary<Type, int>(), 0)) return string.Empty;
                using var sha = SHA256.Create();
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(shape.ToString())));
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }

        static bool Describe(Type type, StringBuilder shape, Dictionary<Type, int> seen, int depth)
        {
            if (shape.Length >= MaxCharacters || depth >= MaxDepth) return false;
            if (seen.TryGetValue(type, out var index))
            {
                Append(shape, "back-reference");
                Append(shape, index.ToString(CultureInfo.InvariantCulture));
                return true;
            }

            if (seen.Count >= MaxTypes) return false;
            seen.Add(type, seen.Count);
            var converter = Converters.Get(type);
            if (converter == null) return false;

            Append(shape, converter.GetType().Name);
            if (!AppendTypeName(shape, type, depth)) return false;
            if (converter is ObjectConverter reflected)
            {
                var members = reflected.SavedFields;
                Append(shape, members.Length.ToString(CultureInfo.InvariantCulture));
                foreach (var member in members)
                {
                    Append(shape, member.Name);
                    if (!AppendTypeName(shape, member.Field.DeclaringType, depth + 1) ||
                        !Describe(member.Field.FieldType, shape, seen, depth + 1)) return false;
                }
            }
            else if (type.IsArray)
            {
                if (!Describe(type.GetElementType(), shape, seen, depth + 1)) return false;
            }
            else if (converter is ListConverter || converter is SetConverter || converter is DictionaryConverter ||
                     converter is NullableConverter || converter is TupleConverter)
            {
                foreach (var argument in type.GetGenericArguments())
                    if (!Describe(argument, shape, seen, depth + 1)) return false;
            }
            else if (type.IsEnum)
            {
                var names = Enum.GetNames(type);
                Array.Sort(names, StringComparer.Ordinal);
                foreach (var name in names)
                {
                    if (shape.Length >= MaxCharacters) return false;
                    Append(shape, name);
                    var value = Convert.ChangeType(Enum.Parse(type, name), Enum.GetUnderlyingType(type), CultureInfo.InvariantCulture);
                    Append(shape, Convert.ToString(value, CultureInfo.InvariantCulture));
                }
                Append(shape, "end-enum");
            }

            return true;
        }

        static bool AppendTypeName(StringBuilder shape, Type type, int depth)
        {
            if (shape.Length >= MaxCharacters || depth >= MaxDepth) return false;
            if (type.IsArray)
            {
                Append(shape, "array");
                Append(shape, type.GetArrayRank().ToString(CultureInfo.InvariantCulture));
                return AppendTypeName(shape, type.GetElementType(), depth + 1);
            }
            var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
            Append(shape, definition.Assembly.GetName().Name);
            Append(shape, definition.FullName);
            if (type.IsGenericType)
                foreach (var argument in type.GetGenericArguments())
                    if (!AppendTypeName(shape, argument, depth + 1)) return false;
            return true;
        }

        static void Append(StringBuilder shape, string part) =>
            shape.Append((part?.Length ?? 0).ToString(CultureInfo.InvariantCulture)).Append(':').Append(part);
    }
}
