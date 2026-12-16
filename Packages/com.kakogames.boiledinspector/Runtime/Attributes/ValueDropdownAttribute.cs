using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ValueDropdownAttribute : BoiledInspectorAttribute
    {

        public string ValuesGetter { get; set; }

        public string DropdownTitle { get; set; }

        public bool OnlyChangeValueOnConfirm { get; set; }

        public int DropdownWidth { get; set; }

        public int DropdownHeight { get; set; }

        public bool SortDropdownItems { get; set; }

        public bool DrawDropdownForListElements { get; set; } = true;

        public bool DisableListAddButtonBehaviour { get; set; }

        public bool ExcludeExistingValuesInList { get; set; }

        public bool IsUniqueList { get; set; }

        public bool FlattenTreeView { get; set; }

        public bool AppendNextDrawer { get; set; }

        public bool DisableGUIInAppendedDrawer { get; set; }

        public ValueDropdownAttribute(string valuesGetter) => ValuesGetter = valuesGetter;
    }

    public interface IValueDropdownItem
    {
        string GetText();
        object GetValue();
    }

    public struct ValueDropdownItem : IValueDropdownItem
    {
        public string Text;
        public object Value;

        public ValueDropdownItem(string text, object value)
        {
            Text = text;
            Value = value;
        }

        public string GetText() => Text;
        public object GetValue() => Value;
        public override string ToString() => Text ?? Value?.ToString() ?? string.Empty;
    }

    public struct ValueDropdownItem<T> : IValueDropdownItem
    {
        public string Text;
        public T Value;

        public ValueDropdownItem(string text, T value)
        {
            Text = text;
            Value = value;
        }

        public string GetText() => Text;
        public object GetValue() => Value;
        public override string ToString() => Text ?? Value?.ToString() ?? string.Empty;
    }

    public class ValueDropdownList<T> : List<ValueDropdownItem<T>>
    {
        public void Add(string text, T value) => Add(new ValueDropdownItem<T>(text, value));

        public void Add(T value) => Add(new ValueDropdownItem<T>(value?.ToString() ?? string.Empty, value));
    }
}
