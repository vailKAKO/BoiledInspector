using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class HashSetElement
    {
        const string ItemsField = "items";

        public static bool IsHashSet(Type type)
        {
            return type != null && type.IsGenericType && type.GetGenericTypeDefinition() == typeof(SerializableHashSet<>);
        }

        public static VisualElement Create(MemberContext context)
        {
            var setType = context.Layout.ValueType;
            var items = context.Property.FindPropertyRelative(ItemsField);
            MemberLayout itemsLayout = null;
            foreach (var member in TypeLayout.Get(setType).Members)
                if (member.Name == ItemsField) itemsLayout = member;
            if (items == null || itemsLayout == null) return new InspectorMessageBox("BoiledInspector: could not read the items of " + setType.Name, HelpBoxMessageType.Error);

            var attributes = new List<Attribute>(itemsLayout.Attributes);
            var listSettings = context.Layout.Get<ListDrawerSettingsAttribute>();
            if (listSettings != null) attributes.Add(listSettings);
            if (context.Layout.Has<SearchableAttribute>()) attributes.Add(new SearchableAttribute());
            var layout = new MemberLayout(itemsLayout.Member, itemsLayout.Kind, itemsLayout.ValueType, attributes.ToArray());

            var child = new MemberContext(layout, InspectorBuilder.ChildScope(context), items, new MemberValueNode(context.Value, itemsLayout.Member))
            {
                Label = context.Label ?? context.DisplayName,
                Tooltip = context.Tooltip,
            };

            var elementType = TypeLayout.GetElementType(itemsLayout.ValueType);
            var list = new ListElement(child, elementType);

            var container = new VisualElement();
            container.AddToClassList("ki-hashset");
            var warning = new InspectorMessageBox(string.Empty, HelpBoxMessageType.Warning);
            container.Add(warning);
            container.Add(list);

            var property = items.Copy();
            var seen = new HashSet<string>();
            context.Tree.AddUpdater(container, () =>
            {
                seen.Clear();
                string duplicate = null;
                for (var i = 0; i < property.arraySize && duplicate == null; i++)
                {
                    var text = Describe(property.GetArrayElementAtIndex(i));
                    if (!seen.Add(text)) duplicate = text;
                }

                Decorators.SetVisible(warning, duplicate != null);
                if (duplicate == null) return;
                var message = $"The value '{duplicate}' appears more than once in this set. Duplicates are ignored at runtime.";
                if (warning.text != message) warning.text = message;
            });

            return container;
        }

        static string Describe(SerializedProperty entry)
        {
            switch (entry.propertyType)
            {
                case SerializedPropertyType.String: return entry.stringValue;
                case SerializedPropertyType.Integer: return entry.longValue.ToString();
                case SerializedPropertyType.Enum: return entry.intValue.ToString();
                case SerializedPropertyType.Float: return entry.doubleValue.ToString("R");
                case SerializedPropertyType.Boolean: return entry.boolValue.ToString();
                case SerializedPropertyType.ObjectReference: return SerializedReferenceIdentity.Get(entry).ToString();
                default: return entry.boxedValue?.ToString() ?? string.Empty;
            }
        }
    }
}
