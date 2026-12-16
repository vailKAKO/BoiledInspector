using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class LabelTextAttribute : BoiledInspectorAttribute
    {

        public string Text { get; set; }

        public bool NicifyText { get; set; }

        public LabelTextAttribute(string text) : this(text, false) { }

        public LabelTextAttribute(string text, bool nicifyText)
        {
            Text = text;
            NicifyText = nicifyText;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class LabelWidthAttribute : BoiledInspectorAttribute
    {
        public float Width { get; }

        public LabelWidthAttribute(float width) => Width = width;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideLabelAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class SuffixLabelAttribute : BoiledInspectorAttribute
    {
        public string Label { get; }

        public bool Overlay { get; set; }

        public SuffixLabelAttribute(string label, bool overlay = false)
        {
            Label = label;
            Overlay = overlay;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class PropertyTooltipAttribute : BoiledInspectorAttribute
    {
        public string Tooltip { get; }

        public PropertyTooltipAttribute(string tooltip) => Tooltip = tooltip;
    }
}
