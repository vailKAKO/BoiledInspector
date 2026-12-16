using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class BoiledInspectorPreviewWindow : EditorWindow
    {
        sealed class ForcedEditor : BoiledInspectorEditor
        {
            public override VisualElement CreateInspectorGUI() => CreateAttributeInspector();
        }

        [SerializeField] Object target;
        UnityEditor.Editor editor;

        [MenuItem("Tools/BoiledInspector/Preview Selected Object")]
        static void OpenSelected()
        {
            if (Selection.activeObject != null) Open(Selection.activeObject);
        }

        public static BoiledInspectorPreviewWindow Open(Object target)
        {
            var window = CreateInstance<BoiledInspectorPreviewWindow>();
            window.target = target;
            window.titleContent = new GUIContent("BoiledInspector Preview");
            window.Show();
            window.Rebuild();
            return window;
        }

        void OnEnable()
        {
            if (target != null) Rebuild();
        }

        void OnDisable()
        {
            if (editor != null) DestroyImmediate(editor);
        }

        void Rebuild()
        {
            rootVisualElement.Clear();
            BoiledInspectorEditor.ApplyStyle(rootVisualElement);
            if (editor != null) DestroyImmediate(editor);
            if (target == null) return;

            editor = UnityEditor.Editor.CreateEditor(target, typeof(ForcedEditor));
            var scroll = new ScrollView();
            scroll.style.flexGrow = 1f;

            scroll.Add(new InspectorElement(editor));
            rootVisualElement.Add(scroll);
        }
    }
}
