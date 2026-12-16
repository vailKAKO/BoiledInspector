using System;
using System.Collections.Generic;
using System.Reflection;

namespace BoiledInspector.Editor.Expressions
{

    internal static class TypeResolver
    {
        static readonly Dictionary<string, Type> Aliases = new Dictionary<string, Type>
        {
            { "bool", typeof(bool) }, { "byte", typeof(byte) }, { "sbyte", typeof(sbyte) }, { "char", typeof(char) },
            { "short", typeof(short) }, { "ushort", typeof(ushort) }, { "int", typeof(int) }, { "uint", typeof(uint) },
            { "long", typeof(long) }, { "ulong", typeof(ulong) }, { "float", typeof(float) }, { "double", typeof(double) },
            { "decimal", typeof(decimal) }, { "string", typeof(string) }, { "object", typeof(object) },
        };

        static readonly string[] CommonNamespaces =
        {
            "UnityEngine", "UnityEditor", "System", "System.Collections.Generic", "System.Linq",
        };

        static readonly Dictionary<string, Type> FullNameCache = new Dictionary<string, Type>();
        static Assembly[] assemblies;
        static Dictionary<string, Type> simpleNameIndex;

        public static bool TryGetAlias(string name, out Type type) => Aliases.TryGetValue(name, out type);

        public static Type FindSimple(string name, Type context)
        {
            if (Aliases.TryGetValue(name, out var alias)) return alias;

            for (var outer = context; outer != null; outer = outer.DeclaringType)
            {
                for (var type = outer; type != null; type = type.BaseType)
                {
                    var nested = type.GetNestedType(name, BindingFlags.Public | BindingFlags.NonPublic);
                    if (nested != null) return nested;
                }
            }

            var ns = context?.Namespace;
            while (!string.IsNullOrEmpty(ns))
            {
                var found = FindFullName(ns + "." + name);
                if (found != null) return found;
                var dot = ns.LastIndexOf('.');
                ns = dot < 0 ? null : ns.Substring(0, dot);
            }

            var global = FindFullName(name);
            if (global != null) return global;

            foreach (var common in CommonNamespaces)
            {
                var found = FindFullName(common + "." + name);
                if (found != null) return found;
            }

            return null;
        }

        public static Type FindAnywhere(string name)
        {
            if (simpleNameIndex == null) BuildSimpleNameIndex();
            return simpleNameIndex.TryGetValue(name, out var type) ? type : null;
        }

        public static Type FindFullName(string fullName)
        {
            if (FullNameCache.TryGetValue(fullName, out var cached)) return cached;

            assemblies ??= AppDomain.CurrentDomain.GetAssemblies();
            Type result = null;
            foreach (var assembly in assemblies)
            {
                result = assembly.GetType(fullName, false);
                if (result != null) break;
            }

            FullNameCache[fullName] = result;
            return result;
        }

        static void BuildSimpleNameIndex()
        {
            simpleNameIndex = new Dictionary<string, Type>(StringComparer.Ordinal);
            assemblies ??= AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
            {
                if (assembly.IsDynamic) continue;
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException e)
                {
                    types = e.Types;
                }

                foreach (var type in types)
                {
                    if (type == null || type.IsNested || !type.IsVisible && !IsUserAssembly(assembly)) continue;

                    if (simpleNameIndex.TryGetValue(type.Name, out var existing) && !(IsUserAssembly(assembly) && !IsUserAssembly(existing.Assembly))) continue;
                    simpleNameIndex[type.Name] = type;
                }
            }
        }

        static bool IsUserAssembly(Assembly assembly)
        {
            var name = assembly.GetName().Name;
            return name.StartsWith("Assembly-CSharp", StringComparison.Ordinal);
        }
    }
}
