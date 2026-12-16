using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class DictionaryElement
    {
        const string EntriesField = "entries";

        public static bool IsDictionary(Type type)
        {
            return type != null && type.IsGenericType && type.GetGenericTypeDefinition() == typeof(SerializableDictionary<,>);
        }

        public static VisualElement Create(MemberContext context)
        {
            var dictionaryType = context.Layout.ValueType;
            var entries = context.Property.FindPropertyRelative(EntriesField);
            MemberLayout entriesLayout = null;
            foreach (var member in TypeLayout.Get(dictionaryType).Members)
                if (member.Name == EntriesField) entriesLayout = member;
            if (entries == null || entriesLayout == null) return new InspectorMessageBox("BoiledInspector: could not read the entries of " + dictionaryType.Name, HelpBoxMessageType.Error);

            var settings = context.Layout.Get<DictionaryDrawerSettingsAttribute>();
            var attributes = new List<Attribute>(entriesLayout.Attributes);
            if (settings != null && settings.IsReadOnly) attributes.Add(new ListDrawerSettingsAttribute { IsReadOnly = true });
            if (context.Layout.Has<SearchableAttribute>()) attributes.Add(new SearchableAttribute());
            var layout = new MemberLayout(entriesLayout.Member, entriesLayout.Kind, entriesLayout.ValueType, attributes.ToArray());

            var child = new MemberContext(layout, InspectorBuilder.ChildScope(context), entries, new MemberValueNode(context.Value, entriesLayout.Member))
            {
                Label = context.Label ?? context.DisplayName,
                Tooltip = context.Tooltip,
            };

            var entryType = TypeLayout.GetElementType(entriesLayout.ValueType);
            var table = new TableElement(child, entryType);
            if (settings != null) table.SetColumnTitles(settings.KeyLabel, settings.ValueLabel);

            var container = new VisualElement();
            var warning = new InspectorMessageBox(string.Empty, HelpBoxMessageType.Warning);
            container.Add(warning);
            container.Add(table);

            var property = entries.Copy();
            var seen = new HashSet<string>();
            context.Tree.AddUpdater(container, () =>
            {

                seen.Clear();
                string duplicate = null;
                for (var i = 0; i < property.arraySize && duplicate == null; i++)
                {
                    var key = property.GetArrayElementAtIndex(i).FindPropertyRelative("Key");
                    var text = Describe(key);
                    if (!seen.Add(text)) duplicate = text;
                }

                Decorators.SetVisible(warning, duplicate != null);
                if (duplicate == null) return;
                var message = $"The key '{duplicate}' appears more than once. Only the first entry with it is used.";
                if (warning.text != message) warning.text = message;
            });
            return container;
        }

        static string Describe(SerializedProperty key)
        {
            switch (key.propertyType)
            {
                case SerializedPropertyType.String: return key.stringValue;
                case SerializedPropertyType.Integer: return key.longValue.ToString();
                case SerializedPropertyType.Enum: return key.intValue.ToString();
                case SerializedPropertyType.Float: return key.doubleValue.ToString("R");
                case SerializedPropertyType.Boolean: return key.boolValue.ToString();
                case SerializedPropertyType.ObjectReference: return SerializedReferenceIdentity.Get(key).ToString();
                default: return key.boxedValue?.ToString() ?? string.Empty;
            }
        }
    }
}
