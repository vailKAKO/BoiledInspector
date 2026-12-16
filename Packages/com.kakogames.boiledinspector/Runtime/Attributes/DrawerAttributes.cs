using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class PropertyRangeAttribute : BoiledInspectorAttribute
    {
        public double Min { get; }
        public double Max { get; }
        public string MinGetter { get; }
        public string MaxGetter { get; }

        public PropertyRangeAttribute(double min, double max)
        {
            Min = min;
            Max = max;
        }

        public PropertyRangeAttribute(string minGetter, double max)
        {
            MinGetter = minGetter;
            Max = max;
        }

        public PropertyRangeAttribute(double min, string maxGetter)
        {
            Min = min;
            MaxGetter = maxGetter;
        }

        public PropertyRangeAttribute(string minGetter, string maxGetter)
        {
            MinGetter = minGetter;
            MaxGetter = maxGetter;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class MinMaxSliderAttribute : BoiledInspectorAttribute
    {
        public float MinValue { get; }
        public float MaxValue { get; }
        public string MinValueGetter { get; }
        public string MaxValueGetter { get; }

        public bool ShowFields { get; set; }

        public MinMaxSliderAttribute(float minValue, float maxValue, bool showFields = false)
        {
            MinValue = minValue;
            MaxValue = maxValue;
            ShowFields = showFields;
        }

        public MinMaxSliderAttribute(string minValueGetter, string maxValueGetter, bool showFields = false)
        {
            MinValueGetter = minValueGetter;
            MaxValueGetter = maxValueGetter;
            ShowFields = showFields;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ProgressBarAttribute : BoiledInspectorAttribute
    {
        bool drawValueLabel = true;

        public double Min { get; }
        public double Max { get; }
        public string MinGetter { get; }
        public string MaxGetter { get; }
        public float R { get; }
        public float G { get; }
        public float B { get; }

        public bool HasExplicitColor { get; }

        public int Height { get; set; }

        public string ColorGetter { get; set; }

        public bool DrawValueLabel
        {
            get => drawValueLabel;
            set => drawValueLabel = value;
        }

        public ProgressBarAttribute(double min, double max) : this(min, max, 0.15f, 0.47f, 0.74f)
        {
            HasExplicitColor = false;
        }

        public ProgressBarAttribute(double min, double max, float r = 0.15f, float g = 0.47f, float b = 0.74f)
        {
            Min = min;
            Max = max;
            R = r;
            G = g;
            B = b;
            HasExplicitColor = true;
        }

        public ProgressBarAttribute(string minGetter, string maxGetter) : this(minGetter, maxGetter, 0.15f, 0.47f, 0.74f)
        {
            HasExplicitColor = false;
        }

        public ProgressBarAttribute(string minGetter, string maxGetter, float r = 0.15f, float g = 0.47f, float b = 0.74f)
        {
            MinGetter = minGetter;
            MaxGetter = maxGetter;
            R = r;
            G = g;
            B = b;
            HasExplicitColor = true;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class EnumToggleButtonsAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ToggleLeftAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class MultiLinePropertyAttribute : BoiledInspectorAttribute
    {
        public int Lines { get; }

        public MultiLinePropertyAttribute(int lines = 3) => Lines = Math.Max(1, lines);
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class FilePathAttribute : BoiledInspectorAttribute
    {
        public bool AbsolutePath { get; set; }

        public string Extensions { get; set; }

        public string ParentFolder { get; set; }

        public bool RequireExistingPath { get; set; }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class FolderPathAttribute : BoiledInspectorAttribute
    {
        public bool AbsolutePath { get; set; }

        public string ParentFolder { get; set; }

        public bool RequireExistingPath { get; set; }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class InlineButtonAttribute : BoiledInspectorAttribute
    {

        public string Action { get; }

        public string Label { get; }

        public string ShowIf { get; set; }

        public InlineButtonAttribute(string action, string label = null)
        {
            Action = action;
            Label = label;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class AssetsOnlyAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class SceneObjectsOnlyAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideMonoScriptAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DetailedInfoBoxAttribute : BoiledInspectorAttribute
    {
        public string Message { get; }
        public string Details { get; }
        public InfoMessageType InfoMessageType { get; }

        public string VisibleIf { get; set; }

        public DetailedInfoBoxAttribute(string message, string details, InfoMessageType infoMessageType = InfoMessageType.Info, string visibleIf = null)
        {
            Message = message;
            Details = details;
            InfoMessageType = infoMessageType;
            VisibleIf = visibleIf;
        }
    }

    public enum ObjectFieldAlignment
    {
        Left,
        Center,
        Right,
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class PreviewFieldAttribute : BoiledInspectorAttribute
    {

        public float Height { get; set; }

        public ObjectFieldAlignment Alignment { get; set; } = ObjectFieldAlignment.Right;

        public bool Below { get; set; }

        public PreviewFieldAttribute()
        {
        }

        public PreviewFieldAttribute(float height) => Height = height;

        public PreviewFieldAttribute(float height, ObjectFieldAlignment alignment)
        {
            Height = height;
            Alignment = alignment;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class InlineEditorAttribute : BoiledInspectorAttribute
    {

        public bool Expanded { get; set; }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class OnCollectionChangedAttribute : BoiledInspectorAttribute
    {

        public string Before { get; set; }

        public string After { get; set; }

        public OnCollectionChangedAttribute()
        {
        }

        public OnCollectionChangedAttribute(string after) => After = after;

        public OnCollectionChangedAttribute(string before, string after)
        {
            Before = before;
            After = after;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class TypeFilterAttribute : BoiledInspectorAttribute
    {

        public string FilterGetter { get; }

        public string DropdownTitle { get; set; }

        public TypeFilterAttribute(string filterGetter) => FilterGetter = filterGetter;
    }

    public enum Units
    {
        Undefined = 0,
        Nanometer,
        Micrometer,
        Millimeter,
        Centimeter,
        Decimeter,
        Meter,
        Kilometer,
        Inch,
        Foot,
        Yard,
        Mile,
        Microsecond,
        Millisecond,
        Second,
        Minute,
        Hour,
        Day,
        Degree,
        Radian,
        Turn,
        Milligram,
        Gram,
        Kilogram,
        MetricTon,
        Ounce,
        Pound,
        MetersPerSecond,
        KilometersPerHour,
        MilesPerHour,
        Knots,
        Bit,
        Byte,
        Kilobyte,
        Megabyte,
        Gigabyte,
        Terabyte,
        Hertz,
        Kilohertz,
        Megahertz,
        Gigahertz,
        Celsius,
        Fahrenheit,
        Kelvin,
        Ratio,
        Percent,
        Pixel,
        Point,
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class UnitAttribute : BoiledInspectorAttribute
    {
        public Units BaseUnit { get; }
        public Units DisplayUnit { get; }
        public string CustomUnit { get; }

        public bool DisplayAsString { get; set; }

        public bool ForceDisplayUnit { get; set; }

        public UnitAttribute(Units unit)
        {
            BaseUnit = unit;
            DisplayUnit = unit;
        }

        public UnitAttribute(Units baseUnit, Units displayUnit)
        {
            BaseUnit = baseUnit;
            DisplayUnit = displayUnit;
        }

        public UnitAttribute(string customUnit)
        {
            CustomUnit = customUnit;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideReferenceObjectPickerAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class TagAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class LayerAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class SceneAttribute : BoiledInspectorAttribute
    {

        public bool IncludeAllProjectScenes { get; set; }
    }
}
