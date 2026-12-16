using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class NullableElement
    {
        public static bool IsNullable(Type type)
        {
            return type != null && type.IsGenericType && type.GetGenericTypeDefinition() == typeof(SerializableNullable<>);
        }

        public static VisualElement Create(MemberContext context)
        {
            var hasValueProp = context.Property.FindPropertyRelative("hasValue");
            var valueProp = context.Property.FindPropertyRelative("value");
            if (hasValueProp == null || valueProp == null) return InspectorBuilder.BuildPropertyField(context);

            var row = new InlineRow(context.Label) { tooltip = context.Tooltip };
            FieldLabels.Apply(row, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            PropertyChrome.Attach(context, row, true);
            row.AddToClassList("ki-nullable");
            row.Body.style.flexDirection = FlexDirection.Row;
            row.Body.style.alignItems = Align.Center;

            var toggle = new Toggle { bindingPath = hasValueProp.propertyPath, tooltip = "Has value" };
            toggle.AddToClassList("ki-nullable__toggle");
            row.Body.Add(toggle);

            var valueField = new PropertyField(valueProp.Copy(), string.Empty);
            valueField.style.flexGrow = 1f;
            valueField.style.flexShrink = 1f;
            FieldLabels.WhenBuilt(valueField, built =>
            {
                var label = built.Q<Label>(className: "unity-base-field__label");
                if (label != null) label.style.display = DisplayStyle.None;
            });
            row.Body.Add(valueField);

            var tracked = hasValueProp.Copy();
            context.Tree.AddUpdater(row, () =>
            {
                var enabled = tracked.boolValue;
                if (valueField.enabledSelf != enabled) valueField.SetEnabled(enabled);
            });

            return row;
        }
    }
}
