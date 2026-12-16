using BoiledInspector.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Samples.Editor
{

    public sealed class StarsDrawer : AttributeDrawer<StarsAttribute>
    {
        const string Filled = "★";
        const string Empty = "☆";

        public override bool CanDraw(InspectorMember member) => member.ValueType == typeof(int);

        public override VisualElement CreateElement(InspectorMember member)
        {
            var row = member.CreateRow(out var body);
            body.style.flexDirection = FlexDirection.Row;

            var stars = new Label[Attribute.Max];
            for (var i = 0; i < stars.Length; i++)
            {
                var value = i + 1;
                var star = new Label(Empty);
                star.style.fontSize = 15f;
                star.style.width = 18f;
                star.style.unityTextAlign = TextAnchor.MiddleCenter;
                star.RegisterCallback<ClickEvent>(_ => member.SetValue(value));
                stars[i] = star;
                body.Add(star);
            }

            void Show()
            {
                var current = (int)member.GetValue();
                for (var i = 0; i < stars.Length; i++) stars[i].text = i < current ? Filled : Empty;
            }

            Show();
            member.AddUpdater(row, Show);
            return row;
        }
    }

    public sealed class FirstNoteDecorator : AttributeDecorator<FirstNoteAttribute>
    {
        public override int Order => -10;

        public override void Decorate(InspectorMember member, VisualElement content)
        {
            member.AddAbove(new Label("First: Order -10"));
        }
    }

    public sealed class BadgeDecorator : AttributeDecorator<BadgeAttribute>
    {
        public override void Decorate(InspectorMember member, VisualElement content)
        {
            var badge = new Label(Attribute.Text.ToUpperInvariant());
            badge.style.alignSelf = Align.FlexStart;
            badge.style.fontSize = 9f;
            badge.style.unityFontStyleAndWeight = FontStyle.Bold;
            badge.style.marginLeft = 3f;
            badge.style.marginTop = 4f;
            badge.style.paddingLeft = 5f;
            badge.style.paddingRight = 5f;
            badge.style.paddingTop = 1f;
            badge.style.paddingBottom = 1f;
            badge.style.borderTopLeftRadius = 3f;
            badge.style.borderTopRightRadius = 3f;
            badge.style.borderBottomLeftRadius = 3f;
            badge.style.borderBottomRightRadius = 3f;
            badge.style.color = Color.white;
            badge.style.backgroundColor = new Color(0.85f, 0.45f, 0.1f);
            member.AddAbove(badge);
        }
    }

    public sealed class CardGroupDrawer : AttributeGroupDrawer<CardGroupAttribute>
    {
        public override VisualElement CreateElement(InspectorGroup group, out VisualElement content)
        {
            ColorUtility.TryParseHtmlString(Attribute.Accent, out var accent);

            var card = new VisualElement();
            card.style.marginTop = 3f;
            card.style.marginBottom = 3f;
            card.style.paddingLeft = 4f;
            card.style.paddingRight = 4f;
            card.style.paddingBottom = 4f;
            card.style.borderLeftWidth = 3f;
            card.style.borderLeftColor = accent;
            card.style.borderTopRightRadius = 3f;
            card.style.borderBottomRightRadius = 3f;
            card.style.backgroundColor = new Color(accent.r, accent.g, accent.b, 0.08f);

            var heading = new Label(group.Name);
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.color = accent;
            heading.style.marginLeft = 3f;
            heading.style.marginTop = 3f;
            heading.style.marginBottom = 2f;
            card.Add(heading);

            content = new VisualElement();
            card.Add(content);
            return card;
        }
    }
}
