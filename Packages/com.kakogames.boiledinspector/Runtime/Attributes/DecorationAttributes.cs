using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class TitleAttribute : BoiledInspectorAttribute
    {
        public string Title { get; }
        public string Subtitle { get; }
        public TitleAlignments TitleAlignment { get; set; }
        public bool HorizontalLine { get; set; }
        public bool Bold { get; set; }

        public TitleAttribute(string title, string subtitle = null,
            TitleAlignments titleAlignment = TitleAlignments.Left, bool horizontalLine = true, bool bold = true)
        {
            Title = title ?? string.Empty;
            Subtitle = subtitle;
            TitleAlignment = titleAlignment;
            HorizontalLine = horizontalLine;
            Bold = bold;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class InfoBoxAttribute : BoiledInspectorAttribute
    {

        public string Message { get; }
        public InfoMessageType InfoMessageType { get; }

        public string VisibleIf { get; set; }

        public InfoBoxAttribute(string message, InfoMessageType infoMessageType = InfoMessageType.Info, string visibleIfMemberName = null)
        {
            Message = message;
            InfoMessageType = infoMessageType;
            VisibleIf = visibleIfMemberName;
        }

        public InfoBoxAttribute(string message, string visibleIfMemberName)
        {
            Message = message;
            InfoMessageType = InfoMessageType.Info;
            VisibleIf = visibleIfMemberName;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class GUIColorAttribute : BoiledInspectorAttribute
    {
        public float R { get; }
        public float G { get; }
        public float B { get; }
        public float A { get; }

        public string GetColor { get; }

        public GUIColorAttribute(float r, float g, float b, float a = 1f)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public GUIColorAttribute(string getColor) => GetColor = getColor;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class PropertySpaceAttribute : BoiledInspectorAttribute
    {
        public float SpaceBefore { get; set; }
        public float SpaceAfter { get; set; }

        public PropertySpaceAttribute() => SpaceBefore = 8f;

        public PropertySpaceAttribute(float spaceBefore) => SpaceBefore = spaceBefore;

        public PropertySpaceAttribute(float spaceBefore, float spaceAfter)
        {
            SpaceBefore = spaceBefore;
            SpaceAfter = spaceAfter;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class IndentAttribute : BoiledInspectorAttribute
    {
        public int IndentLevel { get; }

        public IndentAttribute(int indentLevel = 1) => IndentLevel = indentLevel;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class PropertyOrderAttribute : BoiledInspectorAttribute
    {
        public float Order { get; }

        public PropertyOrderAttribute(float order = 0f) => Order = order;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HorizontalLineAttribute : BoiledInspectorAttribute
    {
        public float Height { get; }
        public bool HasColor { get; }
        public float R { get; }
        public float G { get; }
        public float B { get; }
        public float A { get; }
        public float SpaceBefore { get; set; } = 4f;
        public float SpaceAfter { get; set; } = 4f;

        public HorizontalLineAttribute(float height = 1f)
        {
            Height = Math.Max(1f, height);
        }

        public HorizontalLineAttribute(float r, float g, float b, float a = 1f, float height = 1f)
        {
            Height = Math.Max(1f, height);
            HasColor = true;
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class BlockquoteAttribute : BoiledInspectorAttribute
    {

        public string Text { get; }

        public string VisibleIf { get; set; }

        public bool HasAccentColor { get; }
        public float R { get; }
        public float G { get; }
        public float B { get; }

        public BlockquoteAttribute(string text, string visibleIf = null)
        {
            Text = text ?? string.Empty;
            VisibleIf = visibleIf;
        }

        public BlockquoteAttribute(string text, float r, float g, float b, string visibleIf = null)
        {
            Text = text ?? string.Empty;
            VisibleIf = visibleIf;
            HasAccentColor = true;
            R = r;
            G = g;
            B = b;
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class TypeInfoBoxAttribute : BoiledInspectorAttribute
    {
        public string Message { get; }
        public InfoMessageType MessageType { get; }

        public TypeInfoBoxAttribute(string message, InfoMessageType messageType = InfoMessageType.Info)
        {
            Message = message ?? string.Empty;
            MessageType = messageType;
        }
    }
}
