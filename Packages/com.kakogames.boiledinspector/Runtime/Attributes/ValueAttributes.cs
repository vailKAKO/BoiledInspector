using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class MinValueAttribute : BoiledInspectorAttribute
    {
        public double MinValue { get; }

        public string Expression { get; }

        public MinValueAttribute(double minValue) => MinValue = minValue;

        public MinValueAttribute(string expression) => Expression = expression;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class MaxValueAttribute : BoiledInspectorAttribute
    {
        public double MaxValue { get; }

        public string Expression { get; }

        public MaxValueAttribute(double maxValue) => MaxValue = maxValue;

        public MaxValueAttribute(string expression) => Expression = expression;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class RequiredAttribute : BoiledInspectorAttribute
    {

        public string ErrorMessage { get; }
        public InfoMessageType MessageType { get; }

        public RequiredAttribute() => MessageType = InfoMessageType.Error;

        public RequiredAttribute(string errorMessage, InfoMessageType messageType = InfoMessageType.Error)
        {
            ErrorMessage = errorMessage;
            MessageType = messageType;
        }

        public RequiredAttribute(InfoMessageType messageType) => MessageType = messageType;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ValidateInputAttribute : BoiledInspectorAttribute
    {
        public string Condition { get; }
        public string DefaultMessage { get; }
        public InfoMessageType MessageType { get; }

        public ValidateInputAttribute(string condition, string defaultMessage = null,
            InfoMessageType messageType = InfoMessageType.Error)
        {
            Condition = condition;
            DefaultMessage = defaultMessage;
            MessageType = messageType;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class OnValueChangedAttribute : BoiledInspectorAttribute
    {

        public string Action { get; }

        public bool IncludeChildren { get; set; }

        public OnValueChangedAttribute(string action, bool includeChildren = false)
        {
            Action = action;
            IncludeChildren = includeChildren;
        }
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ShowInInspectorAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ToggleAttribute : BoiledInspectorAttribute
    {

        public string ToggleMemberName;

        public bool CollapseOthersOnExpand;

        public ToggleAttribute(string toggleMemberName) => ToggleMemberName = toggleMemberName;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class InlinePropertyAttribute : BoiledInspectorAttribute
    {

        public int LabelWidth { get; set; }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisplayAsStringAttribute : BoiledInspectorAttribute
    {

        public bool Overflow { get; set; }

        public DisplayAsStringAttribute() => Overflow = true;

        public DisplayAsStringAttribute(bool overflow) => Overflow = overflow;
    }
}
