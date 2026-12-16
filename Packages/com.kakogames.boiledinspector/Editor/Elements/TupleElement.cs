using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class TupleElement
    {
        static readonly string[] ItemNames = { "Item1", "Item2", "Item3" };
        static readonly string[] ItemLabels = { "Item 1", "Item 2", "Item 3" };

        public static VisualElement Create(MemberContext context)
        {
            var singleRow = context.Layout.TupleSingleRow;
            VisualElement element;
            VisualElement body;
            if (singleRow)
            {
                var row = new InlineRow(context.Label) { tooltip = context.Tooltip };
                FieldLabels.Apply(row, context.Scope, context.Label == null, context.ExplicitLabelWidth);
                element = row;
                body = row.Body;
            }
            else
            {
                element = new VisualElement { tooltip = context.Tooltip };
                if (context.Label != null) element.Add(new Label(context.Label));
                body = new VisualElement();
                element.Add(body);
            }
            element.AddToClassList("ki-tuple");
            PropertyChrome.Attach(context, element, true);
            body.style.flexDirection = singleRow ? FlexDirection.Row : FlexDirection.Column;
            body.style.alignItems = singleRow ? Align.FlexStart : Align.Stretch;

            for (var i = 0; i < context.Layout.TupleArity; i++)
            {
                var property = context.Property.FindPropertyRelative(ItemNames[i]);
                var field = new PropertyField(property.Copy(), singleRow ? string.Empty : ItemLabels[i]);
                field.AddToClassList("ki-tuple__item");
                if (singleRow)
                {
                    field.style.flexGrow = 1f;
                    field.style.flexShrink = 1f;
                    field.style.flexBasis = 0f;
                    field.style.minWidth = 0f;
                    FieldLabels.WhenBuilt(field, built =>
                    {
                        var input = built.Q(className: "unity-base-field");
                        var label = input?.Q<Label>(className: "unity-base-field__label");
                        if (label != null && label.parent == input) label.style.display = DisplayStyle.None;
                    });
                }
                body.Add(field);
            }

            return element;
        }
    }
}
