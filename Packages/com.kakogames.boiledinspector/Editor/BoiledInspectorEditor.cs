using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    public class BoiledInspectorEditor : UnityEditor.Editor
    {
        const string StyleSheetPath = "Packages/com.kakogames.boiledinspector/Editor/Styles/BoiledInspector.uss";
        const string StandardTextStyleSheetPath = "Packages/com.kakogames.boiledinspector/Editor/Styles/BoiledInspectorStandardText.uss";

        static StyleSheet styleSheet;
        static StyleSheet standardTextStyleSheet;

        public override VisualElement CreateInspectorGUI()
        {
            var type = target.GetType();
            if (!ShouldDraw(type))
            {

                if (UsesImguiDefaultInspector()) return null;
                var fallback = new VisualElement();
                ApplyStandardText(fallback);
                InspectorElement.FillDefaultInspector(fallback, serializedObject, this);
                return fallback;
            }

            return CreateAttributeInspector();
        }

        protected VisualElement CreateAttributeInspector()
        {
            var root = Build(serializedObject, out var tree, true, true, BoiledInspectorSettings.instance.UseLightFields);
            Tree = tree;
            return root;
        }

        protected virtual void OnDisable() => InvokeEditorCallbacks(false);

        protected virtual void OnDestroy() => InvokeEditorCallbacks(true);

        void InvokeEditorCallbacks(bool destroying)
        {
            foreach (var inspected in targets)
            {
                if (inspected == null) continue;
                var layout = TypeLayout.Get(inspected.GetType());
                if (layout.DrawWithUnity) continue;
                var callbacks = destroying ? layout.DestroyMethods : layout.DisableMethods;
                if (callbacks.Length == 0) continue;
                using var lifecycle = new InspectorLifecycle(inspected, destroying ? InspectorLifecycle.Phase.Destroy : InspectorLifecycle.Phase.Disable);
                if (!lifecycle.Entered) continue;
                foreach (var method in callbacks)
                {
                    if (inspected == null) break;
                    try
                    {
                        method.Invoke(method.IsStatic ? null : inspected, null);
                    }
                    catch (System.Exception exception)
                    {
                        Debug.LogException(exception is System.Reflection.TargetInvocationException invocation ? invocation.InnerException : exception);
                    }
                }
            }
        }

        internal static int InlineEditorDepth;

        internal InspectorTree Tree { get; private set; }

        internal static VisualElement Build(SerializedObject serializedObject, out InspectorTree tree, bool progressive = false, bool showScript = true, bool light = false)
        {
            var root = new VisualElement();
            ApplyStyle(root);

            tree = new InspectorTree(serializedObject, root) { IsProgressive = progressive, UseLightFields = light, IsInInlineEditor = InlineEditorDepth > 0 };
            tree.BeginInitialBuild();
            var script = serializedObject.FindProperty("m_Script");
            if (script != null && showScript && BoiledInspectorSettings.instance.ShowScriptField && !tree.TargetType.IsDefined(typeof(HideMonoScriptAttribute), true))
            {
                var scriptField = new PropertyField(script);
                scriptField.SetEnabled(false);
                root.Add(scriptField);
            }

            var typeLayout = TypeLayout.Get(tree.TargetType);
            AddTypeInfoBoxes(root, typeLayout);

            var membersHost = root;
            var showSerializedData = typeLayout.GetTypeAttribute<ShowSerializedDataAttribute>() != null;
            if (typeLayout.GetTypeAttribute<SearchableAttribute>() != null)
            {
                membersHost = new VisualElement();
                membersHost.AddToClassList("ki-search-body");
                root.Add(new InspectorSearchBar(tree, membersHost));
                root.Add(membersHost);
            }
            else if (showSerializedData)
            {

                membersHost = new VisualElement();
                root.Add(membersHost);
            }

            var scope = new BuildScope { Tree = tree, Owner = tree.RootNode, OwnerType = tree.TargetType, ListIndex = -1 };
            InspectorBuilder.BuildMembers(membersHost, scope.OwnerType, scope);
            if (showSerializedData) root.Add(SerializedDataView.Create(tree, typeLayout));
            tree.BindsLateContent = true;
            tree.EndInitialBuild();
            return root;
        }

        static void AddTypeInfoBoxes(VisualElement root, TypeLayout typeLayout)
        {
            foreach (var attribute in typeLayout.TypeAttributes)
            {
                if (!(attribute is TypeInfoBoxAttribute info)) continue;
                var box = new InspectorMessageBox(info.Message, Decorators.ToHelpBoxType(info.MessageType));
                box.AddToClassList("ki-type-infobox");
                root.Add(box);
            }
        }

        internal static VisualElement BuildObject(object target, out InspectorTree tree, bool progressive = false)
        {
            var root = new VisualElement();
            ApplyStyle(root);

            tree = new InspectorTree(target, root) { IsProgressive = progressive, UseLightFields = false };
            tree.BeginInitialBuild();
            var scope = new BuildScope { Tree = tree, Owner = tree.RootNode, OwnerType = tree.TargetType, ListIndex = -1, IsReflected = true };
            InspectorBuilder.BuildMembers(root, scope.OwnerType, scope);
            tree.EndInitialBuild();
            return root;
        }

        static bool? usesImguiDefaultInspector;

        static bool UsesImguiDefaultInspector()
        {
            if (usesImguiDefaultInspector.HasValue) return usesImguiDefaultInspector.Value;
            usesImguiDefaultInspector = false;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/EditorSettings.asset");
            if (assets.Length == 0) return false;
            using var settings = new SerializedObject(assets[0]);
            var property = settings.FindProperty("m_InspectorUseIMGUIDefaultInspector");
            if (property != null) usesImguiDefaultInspector = property.boolValue;
            return usesImguiDefaultInspector.Value;
        }

        static bool ShouldDraw(System.Type type)
        {
            var layout = TypeLayout.Get(type);
            return !layout.DrawWithUnity && (BoiledInspectorSettings.instance.DrawMode == InspectorDrawMode.AllTypes || layout.UsesBoiledInspector);
        }

        internal static void ApplyStandardText(VisualElement root)
        {
            if (!BoiledInspectorSettings.instance.UseStandardTextGenerator) return;
            if (standardTextStyleSheet == null) standardTextStyleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StandardTextStyleSheetPath);
            if (standardTextStyleSheet != null) root.styleSheets.Add(standardTextStyleSheet);
            root.AddToClassList("ki-standard-text");
        }

        internal static void ApplyStyle(VisualElement root)
        {
            if (styleSheet == null) styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);
            if (styleSheet != null) root.styleSheets.Add(styleSheet);
            ApplyStandardText(root);
            root.AddToClassList("ki-root");
            root.EnableInClassList("ki-theme-dark", EditorGUIUtility.isProSkin);
            root.EnableInClassList("ki-theme-light", !EditorGUIUtility.isProSkin);
        }
    }

    [CustomEditor(typeof(MonoBehaviour), true, isFallback = true)]
    [CanEditMultipleObjects]
    internal sealed class BoiledInspectorMonoBehaviourEditor : BoiledInspectorEditor
    {
    }

    [CustomEditor(typeof(ScriptableObject), true, isFallback = true)]
    [CanEditMultipleObjects]
    internal sealed class BoiledInspectorScriptableObjectEditor : BoiledInspectorEditor
    {
    }
}
