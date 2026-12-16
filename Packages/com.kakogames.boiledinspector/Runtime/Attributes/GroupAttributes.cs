using System;
using System.Diagnostics;

namespace BoiledInspector
{

    public abstract class PropertyGroupAttribute : BoiledInspectorAttribute
    {
        public string GroupID { get; }

        public float Order { get; set; }

        public bool HasOrder { get; }

        public string GroupName
        {
            get
            {
                var index = GroupID.LastIndexOf('/');
                return index < 0 ? GroupID : GroupID.Substring(index + 1);
            }
        }

        protected PropertyGroupAttribute(string groupId)
        {
            GroupID = groupId;
        }

        protected PropertyGroupAttribute(string groupId, float order)
        {
            GroupID = groupId;
            Order = order;
            HasOrder = true;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HorizontalGroupAttribute : PropertyGroupAttribute
    {
        public const string DefaultGroup = "_DefaultHorizontalGroup";

        public float Width { get; set; }

        public float MinWidth { get; set; }
        public float MaxWidth { get; set; }
        public float MarginLeft { get; set; }
        public float MarginRight { get; set; }
        public float PaddingLeft { get; set; }
        public float PaddingRight { get; set; }

        public float Gap { get; set; } = 3f;

        public float LabelWidth { get; set; }

        public string Title { get; set; }

        public HorizontalGroupAttribute(string group, float width = 0f, int marginLeft = 0, int marginRight = 0)
            : base(group)
        {
            Width = width;
            MarginLeft = marginLeft;
            MarginRight = marginRight;
        }

        public HorizontalGroupAttribute(float width = 0f, int marginLeft = 0, int marginRight = 0)
            : this(DefaultGroup, width, marginLeft, marginRight)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class VerticalGroupAttribute : PropertyGroupAttribute
    {
        public const string DefaultGroup = "_DefaultVerticalGroup";

        public float PaddingTop { get; set; }
        public float PaddingBottom { get; set; }

        public VerticalGroupAttribute(string groupId) : base(groupId)
        {
        }

        public VerticalGroupAttribute() : base(DefaultGroup)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class BoxGroupAttribute : PropertyGroupAttribute
    {
        public const string DefaultGroup = "_DefaultBoxGroup";

        public bool ShowLabel { get; set; }
        public bool CenterLabel { get; set; }

        public string LabelText { get; set; }

        public BoxGroupAttribute(string group, bool showLabel = true, bool centerLabel = false) : base(group)
        {
            ShowLabel = showLabel;
            CenterLabel = centerLabel;
        }

        public BoxGroupAttribute() : this(DefaultGroup, false)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class FoldoutGroupAttribute : PropertyGroupAttribute
    {

        public bool Expanded { get; set; }

        public bool HasExpanded { get; }

        public FoldoutGroupAttribute(string groupName) : base(groupName)
        {
        }

        public FoldoutGroupAttribute(string groupName, bool expanded) : base(groupName)
        {
            Expanded = expanded;
            HasExpanded = true;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class TitleGroupAttribute : PropertyGroupAttribute
    {
        public string Subtitle { get; set; }
        public TitleAlignments Alignment { get; set; }
        public bool HorizontalLine { get; set; }
        public bool BoldTitle { get; set; }
        public bool Indent { get; set; }

        public TitleGroupAttribute(string title, string subtitle = null,
            TitleAlignments alignment = TitleAlignments.Left, bool horizontalLine = true, bool boldTitle = true,
            bool indent = false) : base(title)
        {
            Subtitle = subtitle;
            Alignment = alignment;
            HorizontalLine = horizontalLine;
            BoldTitle = boldTitle;
            Indent = indent;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class TabGroupAttribute : PropertyGroupAttribute
    {
        public const string DefaultGroup = "_DefaultTabGroup";

        public string TabName { get; }

        public TabGroupAttribute(string tab) : base(DefaultGroup)
        {
            TabName = tab;
        }

        public TabGroupAttribute(string group, string tab) : base(group)
        {
            TabName = tab;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ToggleGroupAttribute : PropertyGroupAttribute
    {

        public string ToggleMemberName => GroupName;

        public string GroupTitle { get; set; }

        public ToggleGroupAttribute(string toggleMemberName, string groupTitle = null) : base(toggleMemberName)
        {
            GroupTitle = groupTitle;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ButtonGroupAttribute : PropertyGroupAttribute
    {
        public const string DefaultGroup = "_DefaultButtonGroup";

        public int ButtonHeight { get; set; }

        public ButtonGroupAttribute(string group = DefaultGroup) : base(group)
        {
        }

        public ButtonGroupAttribute(string group, float order) : base(group, order)
        {
        }

        public ButtonGroupAttribute(float order) : this(DefaultGroup, order)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ResponsiveButtonGroupAttribute : PropertyGroupAttribute
    {
        public const string DefaultGroup = "_DefaultResponsiveButtonGroup";

        public float MinButtonWidth { get; set; } = 90f;

        public ResponsiveButtonGroupAttribute(string group = DefaultGroup) : base(group)
        {
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ShowIfGroupAttribute : PropertyGroupAttribute
    {

        public string Condition { get; set; }

        public object Value { get; }
        public bool HasValue { get; }

        public ShowIfGroupAttribute(string path) : base(path)
        {
        }

        public ShowIfGroupAttribute(string path, object value) : base(path)
        {
            Value = value;
            HasValue = true;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideIfGroupAttribute : PropertyGroupAttribute
    {

        public string Condition { get; set; }

        public object Value { get; }
        public bool HasValue { get; }

        public HideIfGroupAttribute(string path) : base(path)
        {
        }

        public HideIfGroupAttribute(string path, object value) : base(path)
        {
            Value = value;
            HasValue = true;
        }
    }
}
