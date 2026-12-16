using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class TextFit
    {

        const float DigitWidth = 8f;
        const float NarrowLowerWidth = 5.5f;
        const float LowerWidth = 8.5f;
        const float UpperWidth = 10.5f;
        const float WidestLatinWidth = 13f;
        const float OtherLatinWidth = 14f;
        const float FullWidth = 17f;

        public const float PopupArrowWidth = 16f;

        public static float WidthBound(string text)
        {
            var width = 0f;
            foreach (var c in text)
            {
                if (c >= '0' && c <= '9' || c == '.' || c == '-' || c == ',' || c == ' ') width += DigitWidth;
                else if (c >= 'a' && c <= 'z') width += c == 'm' || c == 'w' ? WidestLatinWidth : c == 'f' || c == 'i' || c == 'j' || c == 'l' || c == 'r' || c == 't' ? NarrowLowerWidth : LowerWidth;
                else if (c >= 'A' && c <= 'Z') width += c == 'M' || c == 'W' ? WidestLatinWidth : UpperWidth;
                else if (c < 0x2E80) width += OtherLatinWidth;
                else width += FullWidth;
            }

            return width;
        }
    }

    internal struct LightLabel
    {
        string fullName;
        readonly string tooltip;
        float widthBound;
        float measuredWidth;
        Label overlay;

        public LightLabel(string name, string tooltip)
        {
            fullName = name ?? string.Empty;
            this.tooltip = tooltip;
            widthBound = TextFit.WidthBound(fullName);
            measuredWidth = -1f;
            overlay = null;
        }

        public void SetName(TextElement host, string name, float labelWidth)
        {
            name ??= string.Empty;
            if (fullName == name) return;
            fullName = name;
            widthBound = TextFit.WidthBound(fullName);
            measuredWidth = -1f;
            Fit(host, labelWidth);
        }

        public void Fit(TextElement host, float labelWidth)
        {

            var rowWidth = host.contentRect.width;
            if (host.panel == null || labelWidth < 0f || float.IsNaN(rowWidth) || rowWidth <= 0f)
            {
                Reset(host);
                return;
            }

            var room = Mathf.Max(0f, Mathf.Min(labelWidth - 1f, rowWidth));
            if (widthBound <= room)
            {
                Reset(host);
                return;
            }

            if (measuredWidth < 0f)
                measuredWidth = host.MeasureTextSize(fullName, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
            if (measuredWidth <= room)
            {
                Reset(host);
                return;
            }

            if (overlay == null)
            {
                overlay = new Label { pickingMode = PickingMode.Ignore, displayTooltipWhenElided = false };
                overlay.AddToClassList("ki-light-label");
            }
            if (overlay.parent == null || overlay.text != fullName)
            {
                overlay.text = fullName;
                host.text = string.Empty;
                host.tooltip = string.IsNullOrEmpty(tooltip) ? fullName : fullName + "\n" + tooltip;
                if (overlay.parent == null) host.Add(overlay);
            }

            overlay.style.left = host.resolvedStyle.paddingLeft;
            overlay.style.top = host.resolvedStyle.paddingTop;
            overlay.style.width = room;
        }

        public void Clear(TextElement host)
        {
            if (overlay?.parent != null) overlay.RemoveFromHierarchy();
            host.text = string.Empty;
            host.tooltip = tooltip;
        }

        void Reset(TextElement host)
        {
            if (overlay?.parent != null)
            {
                overlay.RemoveFromHierarchy();
                host.tooltip = tooltip;
            }

            if (host.text != fullName) host.text = fullName;
        }
    }
}
