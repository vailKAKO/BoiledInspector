using System;
using System.Diagnostics;

namespace BoiledInspector
{

    public abstract class ConditionAttribute : BoiledInspectorAttribute
    {
        object expectedValue;

        public string Condition { get; set; }

        public object Value
        {
            get => expectedValue;
            set
            {
                expectedValue = value;
                HasValue = true;
            }
        }

        public bool HasValue { get; private set; }

        protected ConditionAttribute(string condition)
        {
            Condition = condition;
        }

        protected ConditionAttribute(string condition, object value) : this(condition)
        {
            Value = value;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class VisibleWhenAttribute : ConditionAttribute
    {
        public VisibleWhenAttribute(string condition) : base(condition) { }
        public VisibleWhenAttribute(string condition, object expectedValue) : base(condition, expectedValue) { }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class EditableWhenAttribute : ConditionAttribute
    {
        public EditableWhenAttribute(string condition) : base(condition) { }
        public EditableWhenAttribute(string condition, object expectedValue) : base(condition, expectedValue) { }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ShowIfAttribute : ConditionAttribute
    {

        public bool Animate { get; set; }

        public ShowIfAttribute(string condition) : this(condition, true) { }
        public ShowIfAttribute(string condition, object optionalValue) : this(condition, optionalValue, true) { }

        public ShowIfAttribute(string condition, bool animate = true) : base(condition) => Animate = animate;

        public ShowIfAttribute(string condition, object optionalValue, bool animate = true) : base(condition, optionalValue) => Animate = animate;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideIfAttribute : ConditionAttribute
    {

        public bool Animate { get; set; }

        public HideIfAttribute(string condition) : this(condition, true) { }
        public HideIfAttribute(string condition, object optionalValue) : this(condition, optionalValue, true) { }

        public HideIfAttribute(string condition, bool animate = true) : base(condition) => Animate = animate;

        public HideIfAttribute(string condition, object optionalValue, bool animate = true) : base(condition, optionalValue) => Animate = animate;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class EnableIfAttribute : ConditionAttribute
    {
        public EnableIfAttribute(string condition) : base(condition) { }
        public EnableIfAttribute(string condition, object optionalValue) : base(condition, optionalValue) { }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableIfAttribute : ConditionAttribute
    {
        public DisableIfAttribute(string condition) : base(condition) { }
        public DisableIfAttribute(string condition, object optionalValue) : base(condition, optionalValue) { }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ReadOnlyAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableInPlayModeAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableInEditorModeAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideInPlayModeAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideInEditorModeAttribute : BoiledInspectorAttribute
    {
    }
}
