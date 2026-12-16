using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace BoiledInspector.Editor
{

    internal static class DrawerRegistry
    {
        static HashSet<Type> exact;
        static List<Type> withChildren;

        public static bool HasDrawer(MemberLayout member)
        {
            if (exact == null) Build();

            foreach (var attribute in member.Attributes)
            {
                if (attribute is PropertyAttribute && !(attribute is BoiledInspectorAttribute) && Matches(attribute.GetType())) return true;
            }

            return member.ValueType != null && Matches(member.ValueType);
        }

        public static bool HasDrawer(Type valueType)
        {
            if (exact == null) Build();
            return Matches(valueType);
        }

        static bool Matches(Type type)
        {
            if (exact.Contains(type)) return true;
            if (type.IsGenericType && exact.Contains(type.GetGenericTypeDefinition())) return true;
            foreach (var parent in withChildren)
            {
                if (parent.IsAssignableFrom(type)) return true;
                if (!parent.IsGenericTypeDefinition) continue;
                for (var current = type; current != null; current = current.BaseType)
                    if (current.IsGenericType && current.GetGenericTypeDefinition() == parent) return true;
            }

            return false;
        }

        static void Build()
        {
            exact = new HashSet<Type>();
            withChildren = new List<Type>();

            var typeField = typeof(CustomPropertyDrawer).GetField("m_Type", BindingFlags.Instance | BindingFlags.NonPublic);
            var childrenField = typeof(CustomPropertyDrawer).GetField("m_UseForChildren", BindingFlags.Instance | BindingFlags.NonPublic);
            if (typeField == null || childrenField == null)
            {
                Debug.LogWarning("BoiledInspector: could not read CustomPropertyDrawer targets in this Unity version. Custom property drawers on nested classes will be ignored.");
                return;
            }

            foreach (var drawerType in TypeCache.GetTypesWithAttribute<CustomPropertyDrawer>())
            {

                if (!typeof(PropertyDrawer).IsAssignableFrom(drawerType)) continue;
                foreach (CustomPropertyDrawer attribute in drawerType.GetCustomAttributes(typeof(CustomPropertyDrawer), true))
                {
                    if (!(typeField.GetValue(attribute) is Type target)) continue;
                    exact.Add(target);
                    if ((bool)childrenField.GetValue(attribute)) withChildren.Add(target);
                }
            }
        }
    }
}
