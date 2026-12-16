using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [Flags]
    public enum PrefabKind
    {
        None = 0,
        InstanceInScene = 1,
        InstanceInPrefab = 2,
        Regular = 4,
        Variant = 8,
        NonPrefabInstance = 16,
        PrefabInstance = InstanceInScene | InstanceInPrefab,
        PrefabAsset = Regular | Variant,
        PrefabInstanceAndNonPrefabInstance = PrefabInstance | NonPrefabInstance,
        All = PrefabAsset | PrefabInstanceAndNonPrefabInstance,
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ShowInAttribute : BoiledInspectorAttribute
    {
        public PrefabKind PrefabKind;

        public ShowInAttribute(PrefabKind prefabKind) => PrefabKind = prefabKind;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideInAttribute : BoiledInspectorAttribute
    {
        public PrefabKind PrefabKind;

        public HideInAttribute(PrefabKind prefabKind) => PrefabKind = prefabKind;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class EnableInAttribute : BoiledInspectorAttribute
    {
        public PrefabKind PrefabKind;

        public EnableInAttribute(PrefabKind prefabKind) => PrefabKind = prefabKind;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableInAttribute : BoiledInspectorAttribute
    {
        public PrefabKind PrefabKind;

        public DisableInAttribute(PrefabKind prefabKind) => PrefabKind = prefabKind;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisallowModificationsInAttribute : BoiledInspectorAttribute
    {
        public PrefabKind PrefabKind;

        public DisallowModificationsInAttribute(PrefabKind kind) => PrefabKind = kind;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideInPrefabAssetsAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideInPrefabInstancesAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideInPrefabsAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideInNonPrefabsAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableInPrefabAssetsAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableInPrefabInstancesAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableInPrefabsAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableInNonPrefabsAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class EnableGUIAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ChildGameObjectsOnlyAttribute : BoiledInspectorAttribute
    {
        bool includeSelf = true;

        public bool IncludeSelf
        {
            get => includeSelf;
            set => includeSelf = value;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class RequiredListLengthAttribute : BoiledInspectorAttribute
    {
        public int MinLength { get; }
        public int MaxLength { get; }

        public string MinLengthGetter { get; set; }

        public string MaxLengthGetter { get; set; }

        public RequiredListLengthAttribute(int fixedLength)
        {
            MinLength = fixedLength;
            MaxLength = fixedLength;
        }

        public RequiredListLengthAttribute(int minLength, int maxLength)
        {
            MinLength = minLength;
            MaxLength = maxLength;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DelayedPropertyAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class WrapAttribute : BoiledInspectorAttribute
    {
        public double Min { get; }
        public double Max { get; }

        public WrapAttribute(double min, double max)
        {
            Min = Math.Min(min, max);
            Max = Math.Max(min, max);
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class OnInspectorInitAttribute : BoiledInspectorAttribute
    {
        public string Action { get; }

        public OnInspectorInitAttribute()
        {
        }

        public OnInspectorInitAttribute(string action) => Action = action;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class OnInspectorDisposeAttribute : BoiledInspectorAttribute
    {
        public string Action { get; }

        public OnInspectorDisposeAttribute()
        {
        }

        public OnInspectorDisposeAttribute(string action) => Action = action;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class OnStateUpdateAttribute : BoiledInspectorAttribute
    {
        public string Action { get; }

        public OnStateUpdateAttribute(string action) => Action = action;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class CustomContextMenuAttribute : BoiledInspectorAttribute
    {

        public string MenuItem { get; }

        public string Action { get; }

        public CustomContextMenuAttribute(string menuItem, string action)
        {
            MenuItem = menuItem;
            Action = action;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class SearchableAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class EnumPagingAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ColorPaletteAttribute : BoiledInspectorAttribute
    {

        public string PaletteName { get; }

        public ColorPaletteAttribute()
        {
        }

        public ColorPaletteAttribute(string paletteName) => PaletteName = paletteName;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class AssetListAttribute : BoiledInspectorAttribute
    {

        public string Path { get; set; }

        public string AssetNamePrefix { get; set; }

        public string Tags { get; set; }

        public string CustomFilterMethod { get; set; }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class AssetSelectorAttribute : BoiledInspectorAttribute
    {

        public string Paths { get; set; }

        public string Filter { get; set; }

        public string DropdownTitle { get; set; }

        public bool FlattenTreeView { get; set; }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class CustomValueDrawerAttribute : BoiledInspectorAttribute
    {
        public string Action { get; }

        public CustomValueDrawerAttribute(string action) => Action = action;
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ShowDrawerChainAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableContextMenuAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideInInlineEditorsAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ShowInInlineEditorsAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DisableInInlineEditorsAttribute : BoiledInspectorAttribute
    {
    }
}
