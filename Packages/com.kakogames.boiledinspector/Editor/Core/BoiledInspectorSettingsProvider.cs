using UnityEditor;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class BoiledInspectorSettingsProvider
    {
        [SettingsProvider]
        static SettingsProvider Create()
        {
            return new SettingsProvider("Project/BoiledInspector", SettingsScope.Project)
            {
                label = "BoiledInspector",
                activateHandler = (_, root) => Build(root),
                keywords = new[] { "inspector", "attribute", "list", "text", "hierarchy", "header", "separator", "compile", "analyzer", "KI0005" },
            };
        }

        static void Build(VisualElement root)
        {
            BoiledInspectorEditor.ApplyStyle(root);
            var settings = BoiledInspectorSettings.instance;
            root.style.paddingLeft = 10f;
            root.style.paddingTop = 6f;
            root.style.paddingRight = 6f;

            var title = new Label("BoiledInspector");
            title.style.fontSize = 19f;
            title.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
            title.style.marginBottom = 8f;
            root.Add(title);

            var drawMode = new EnumField("Draw Mode", settings.DrawMode)
            {
                tooltip = "Attributed Types Only: draw the types that use a BoiledInspector attribute and leave the rest to Unity.\nAll Types: draw every MonoBehaviour and ScriptableObject that has no custom editor.",
            };
            drawMode.RegisterValueChangedCallback(evt => settings.DrawMode = (InspectorDrawMode)evt.newValue);
            root.Add(drawMode);

            var itemsPerPage = new IntegerField("List Items Per Page") { value = settings.ListItemsPerPage, isDelayed = true };
            itemsPerPage.RegisterValueChangedCallback(evt => settings.ListItemsPerPage = evt.newValue);
            root.Add(itemsPerPage);

            var scriptField = new Toggle("Show Script Field") { value = settings.ShowScriptField };
            scriptField.RegisterValueChangedCallback(evt => settings.ShowScriptField = evt.newValue);
            root.Add(scriptField);

            var standardText = new Toggle("Use Standard Text Generator")
            {
                value = settings.UseStandardTextGenerator,
                tooltip = "Keep on for CJK text. The editor's default text generator stops drawing new characters once its font atlas is full.",
            };
            standardText.RegisterValueChangedCallback(evt => settings.UseStandardTextGenerator = evt.newValue);
            root.Add(standardText);

            var lightFields = new Toggle("Use Light Fields")
            {
                value = settings.UseLightFields,
                tooltip = "Show plain fields as light stand-ins that become real fields when the pointer reaches them. Much faster to appear.",
            };
            lightFields.RegisterValueChangedCallback(evt => settings.UseLightFields = evt.newValue);
            root.Add(lightFields);

            var serializedSettings = new SerializedObject(settings);
            var palettes = new UnityEditor.UIElements.PropertyField(serializedSettings.FindProperty("palettes"), "Color Palettes");
            palettes.style.marginTop = 8f;
            root.Add(palettes);
            UnityEditor.UIElements.BindingExtensions.Bind(palettes, serializedSettings);
            UnityEditor.UIElements.BindingExtensions.TrackSerializedObjectValue(palettes, serializedSettings, _ => settings.SaveNow());

            root.Add(new InspectorMessageBox("Changes apply to inspectors opened from now on. Reselect an object to see them.", HelpBoxMessageType.Info));

            var compilingTitle = new Label("Compiling");
            compilingTitle.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
            compilingTitle.style.marginTop = 12f;
            root.Add(compilingTitle);
            var compileChecks = new Toggle("Compile-Time Checks")
            {
                value = CompileChecks.IsOn,
                text = "for " + CompileChecks.TargetName,
                tooltip = "Adds " + CompileChecks.Symbol + " to the scripting define symbols of the active build target, shared through ProjectSettings. " +
                          "Turn it on again after switching to another build target. Scripts compile again.",
            };
            compileChecks.RegisterValueChangedCallback(evt => CompileChecks.Set(evt.newValue));
            root.Add(compileChecks);
            root.Add(new InspectorMessageBox("Stops the compile (KI0005) where a field Unity serializes holds a [Serializable] class whose [KSerializeField] fields nothing saves. " +
                                 "Assembly-CSharp is checked; an assembly definition is checked when it lists BoiledInspector.CompileChecks among its references. " +
                                 "Off by default: any analyzer adds Roslyn's analyzer pass to compiling the assemblies it checks (measured: up to about 6%).", HelpBoxMessageType.None));

            var hierarchyTitle = new Label("Hierarchy");
            hierarchyTitle.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
            hierarchyTitle.style.marginTop = 12f;
            root.Add(hierarchyTitle);
            var activeToggles = new Toggle("Show Active Toggles") { value = settings.ShowHierarchyActiveToggles };
            activeToggles.RegisterValueChangedCallback(evt => settings.ShowHierarchyActiveToggles = evt.newValue);
            root.Add(activeToggles);
            var componentIcons = new Toggle("Show Component Icons") { value = settings.ShowHierarchyComponentIcons };
            componentIcons.RegisterValueChangedCallback(evt => settings.ShowHierarchyComponentIcons = evt.newValue);
            root.Add(componentIcons);
            var decorations = new Toggle("Show Headers and Separators") { value = settings.ShowHierarchyDecorations };
            decorations.RegisterValueChangedCallback(evt => settings.ShowHierarchyDecorations = evt.newValue);
            root.Add(decorations);
            var treeLines = new Toggle("Show Tree Lines") { value = settings.ShowHierarchyTreeLines };
            treeLines.RegisterValueChangedCallback(evt => settings.ShowHierarchyTreeLines = evt.newValue);
            root.Add(treeLines);
            var rowSeparators = new Toggle("Show Row Separators") { value = settings.ShowHierarchyRowSeparators };
            rowSeparators.RegisterValueChangedCallback(evt => settings.ShowHierarchyRowSeparators = evt.newValue);
            root.Add(rowSeparators);
            var rowShading = new Toggle("Shade Alternate Rows") { value = settings.ShowHierarchyRowShading };
            rowShading.RegisterValueChangedCallback(evt => settings.ShowHierarchyRowShading = evt.newValue);
            root.Add(rowShading);
            var handling = new EnumField("Decorations in Play / Build", settings.HierarchyDecorationHandling)
            {
                tooltip = "Remove: remove headers and separators in play mode and builds. Keep: preserve them in both. Remove In Build: preserve them in play mode, remove them only from builds. Removal reparents children to the decoration's parent.",
            };
            handling.RegisterValueChangedCallback(evt => settings.HierarchyDecorationHandling = (HierarchyDecorationHandling)evt.newValue);
            root.Add(handling);
        }
    }
}
