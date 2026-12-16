using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ButtonAttribute : BoiledInspectorAttribute
    {
        int? buttonHeight;
        bool? drawResult;

        public string Name { get; set; }

        public int ButtonHeight
        {
            get => buttonHeight ?? 0;
            set => buttonHeight = value;
        }

        public bool HasDefinedButtonHeight => buttonHeight.HasValue;

        public bool DrawResult
        {
            get => drawResult ?? true;
            set => drawResult = value;
        }

        public bool DrawResultIsSet => drawResult.HasValue;

        public bool DirtyOnClick { get; set; } = true;

        public ButtonAttribute()
        {
        }

        public ButtonAttribute(string name) => Name = name;

        public ButtonAttribute(ButtonSizes size) => ButtonHeight = (int)size;

        public ButtonAttribute(int buttonHeight) => ButtonHeight = buttonHeight;

        public ButtonAttribute(string name, ButtonSizes size)
        {
            Name = name;
            ButtonHeight = (int)size;
        }

        public ButtonAttribute(string name, int buttonHeight)
        {
            Name = name;
            ButtonHeight = buttonHeight;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class OnInspectorGUIAttribute : BoiledInspectorAttribute
    {
        public string Prepend { get; }
        public string Append { get; }

        public OnInspectorGUIAttribute()
        {
        }

        public OnInspectorGUIAttribute(string action, bool append = true)
        {
            if (append) Append = action;
            else Prepend = action;
        }

        public OnInspectorGUIAttribute(string prepend, string append)
        {
            Prepend = prepend;
            Append = append;
        }
    }
}
