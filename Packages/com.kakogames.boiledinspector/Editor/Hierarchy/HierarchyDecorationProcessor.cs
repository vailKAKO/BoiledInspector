using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoiledInspector.Editor
{

    internal sealed class HierarchyDecorationProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => -1000;

        public void OnProcessScene(Scene scene, BuildReport report)
            => ProcessScene(scene, BoiledInspectorSettings.instance.HierarchyDecorationHandling, report != null || BuildPipeline.isBuildingPlayer);

        internal static void ProcessScene(Scene scene, HierarchyDecorationHandling handling, bool isBuildingPlayer = false)
        {
            if (handling == HierarchyDecorationHandling.Keep ||
                (handling == HierarchyDecorationHandling.RemoveInBuild && !isBuildingPlayer)) return;
            var decorations = new List<HierarchyDecoration>();
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++) Collect(roots[i].transform, decorations);
            for (var i = decorations.Count - 1; i >= 0; i--)
            {
                var decoration = decorations[i];
                ReparentChildren(decoration.transform);
                Object.DestroyImmediate(decoration.gameObject);
            }
        }

        static void Collect(Transform transform, List<HierarchyDecoration> decorations)
        {
            if (transform.TryGetComponent<HierarchyDecoration>(out var decoration)) decorations.Add(decoration);
            for (var i = 0; i < transform.childCount; i++) Collect(transform.GetChild(i), decorations);
        }

        internal static void ReparentChildren(Transform transform, bool recordUndo = false)
        {
            var parent = transform.parent;
            var sibling = transform.GetSiblingIndex();
            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (recordUndo) Undo.SetTransformParent(child, parent, "Preserve Decoration Children");
                else child.SetParent(parent, true);
                if (recordUndo) Undo.SetSiblingIndex(child, sibling, "Preserve Decoration Order");
                else child.SetSiblingIndex(sibling);
            }
        }
    }

}
