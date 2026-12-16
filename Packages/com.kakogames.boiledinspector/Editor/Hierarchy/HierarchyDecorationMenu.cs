using UnityEditor;
using UnityEngine;

namespace BoiledInspector.Editor
{
    internal static class HierarchyDecorationMenu
    {
        [MenuItem("GameObject/BoiledInspector/Header", false, 10)]
        static void Header(MenuCommand command) => Create(command, HierarchyDecorationKind.Header);

        [MenuItem("GameObject/BoiledInspector/Separator", false, 11)]
        static void Separator(MenuCommand command) => Create(command, HierarchyDecorationKind.Separator);

        static void Create(MenuCommand command, HierarchyDecorationKind kind)
        {
            var gameObject = new GameObject(kind == HierarchyDecorationKind.Header ? "Header" : "Separator");
            UnityEditor.SceneManagement.StageUtility.PlaceGameObjectInCurrentStage(gameObject);
            GameObjectUtility.SetParentAndAlign(gameObject, command.context as GameObject);
            var decoration = gameObject.AddComponent<HierarchyDecoration>();
            decoration.Kind = kind;
            Undo.RegisterCreatedObjectUndo(gameObject, "Create Hierarchy Decoration");
            Selection.activeGameObject = gameObject;
        }
    }

    [CustomEditor(typeof(HierarchyDecoration)), CanEditMultipleObjects]
    internal sealed class HierarchyDecorationEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("kind"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("color"));
            var kind = serializedObject.FindProperty("kind");
            if (kind.hasMultipleDifferentValues || kind.enumValueIndex == (int)HierarchyDecorationKind.Header)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("textColor"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("alignment"));
            }
            if (serializedObject.ApplyModifiedProperties()) EditorApplication.RepaintHierarchyWindow();
            EditorGUILayout.HelpBox("Project Settings > BoiledInspector > Hierarchy controls row display and removal before play / build. Deleting a scene decoration preserves its children. Prefab instances use Unity's normal deletion, including children. A Prefab Mode root cannot be deleted.", MessageType.Info);
        }
    }
}
