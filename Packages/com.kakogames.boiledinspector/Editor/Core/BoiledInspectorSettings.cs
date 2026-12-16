using UnityEditor;
using UnityEngine;

namespace BoiledInspector.Editor
{
    public enum InspectorDrawMode
    {

        AttributedTypesOnly,

        AllTypes,
    }

    public enum HierarchyDecorationHandling
    {

        Remove = 0,

        Keep = 1,

        RemoveInBuild = 2,
    }

    [UnityEditor.FilePath("ProjectSettings/BoiledInspectorSettings.asset", UnityEditor.FilePathAttribute.Location.ProjectFolder)]
    public sealed class BoiledInspectorSettings : ScriptableSingleton<BoiledInspectorSettings>
    {
        [SerializeField] InspectorDrawMode drawMode = InspectorDrawMode.AttributedTypesOnly;
        [SerializeField] int listItemsPerPage = 15;
        [SerializeField] bool showScriptField = true;
        [SerializeField] bool useStandardTextGenerator = true;
        [SerializeField] bool useLightFields = true;
        [SerializeField] System.Collections.Generic.List<ColorPalette> palettes = new System.Collections.Generic.List<ColorPalette>();

        [SerializeField] bool showHierarchyActiveToggles;
        [SerializeField] bool showHierarchyComponentIcons;
        [SerializeField] bool showHierarchyDecorations;
        [SerializeField] bool showHierarchyTreeLines;
        [SerializeField] bool showHierarchyRowSeparators;
        [SerializeField] bool showHierarchyRowShading;
        [SerializeField] HierarchyDecorationHandling hierarchyDecorationHandling;

        public bool ShowHierarchyActiveToggles
        {
            get => showHierarchyActiveToggles;
            set { showHierarchyActiveToggles = value; SaveHierarchySettings(); }
        }

        public bool ShowHierarchyComponentIcons
        {
            get => showHierarchyComponentIcons;
            set { showHierarchyComponentIcons = value; SaveHierarchySettings(); }
        }

        public bool ShowHierarchyDecorations
        {
            get => showHierarchyDecorations;
            set { showHierarchyDecorations = value; SaveHierarchySettings(); }
        }

        public HierarchyDecorationHandling HierarchyDecorationHandling
        {
            get => hierarchyDecorationHandling;
            set { hierarchyDecorationHandling = value; SaveHierarchySettings(); }
        }

        public bool ShowHierarchyTreeLines
        {
            get => showHierarchyTreeLines;
            set { showHierarchyTreeLines = value; SaveHierarchySettings(); }
        }

        public bool ShowHierarchyRowSeparators
        {
            get => showHierarchyRowSeparators;
            set { showHierarchyRowSeparators = value; SaveHierarchySettings(); }
        }

        public bool ShowHierarchyRowShading
        {
            get => showHierarchyRowShading;
            set { showHierarchyRowShading = value; SaveHierarchySettings(); }
        }

        void SaveHierarchySettings()
        {
            Save(true);
            HierarchyRows.RefreshSettings();
        }

        [System.Serializable]
        public sealed class ColorPalette
        {
            public string name = "Palette";
            public System.Collections.Generic.List<Color> colors = new System.Collections.Generic.List<Color>();
        }

        static readonly Color[] DefaultPalette =
        {
            new Color(0.90f, 0.30f, 0.30f), new Color(0.95f, 0.61f, 0.20f), new Color(0.95f, 0.85f, 0.25f), new Color(0.40f, 0.78f, 0.35f),
            new Color(0.25f, 0.72f, 0.75f), new Color(0.26f, 0.52f, 0.96f), new Color(0.62f, 0.40f, 0.90f), new Color(0.85f, 0.85f, 0.85f),
        };

        public System.Collections.Generic.IReadOnlyList<Color> GetPalette(string paletteName)
        {
            foreach (var palette in palettes)
            {
                if (paletteName == null || palette.name == paletteName) return palette.colors;
            }

            return DefaultPalette;
        }

        internal void SaveNow() => Save(true);

        public InspectorDrawMode DrawMode
        {
            get => drawMode;
            set
            {
                drawMode = value;
                Save(true);
            }
        }

        public int ListItemsPerPage
        {
            get => Mathf.Max(1, listItemsPerPage);
            set
            {
                listItemsPerPage = Mathf.Max(1, value);
                Save(true);
            }
        }

        public bool UseStandardTextGenerator
        {
            get => useStandardTextGenerator;
            set
            {
                useStandardTextGenerator = value;
                Save(true);
            }
        }

        public bool UseLightFields
        {
            get => useLightFields;
            set
            {
                useLightFields = value;
                Save(true);
            }
        }

        public bool ShowScriptField
        {
            get => showScriptField;
            set
            {
                showScriptField = value;
                Save(true);
            }
        }
    }
}
