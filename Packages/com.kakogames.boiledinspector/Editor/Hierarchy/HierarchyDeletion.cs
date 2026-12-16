using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

#if UNITY_6000_5_OR_NEWER
using HierarchyObjectId = UnityEngine.EntityId;
#else
using HierarchyObjectId = System.Int32;
#endif

namespace BoiledInspector.Editor
{

    [InitializeOnLoad]
    internal static class HierarchyDeletion
    {
        static readonly FieldInfo MenuItems;
        static readonly FieldInfo MenuAction;
        static readonly MethodInfo NativeContextDelete;
        static bool warnedAboutContextMenu;
        static bool deleting;
        static bool nativeDeletionPending;
        internal static bool IsRegistered { get; private set; }
        internal static bool ContextMenuApiAvailable => MenuItems != null && MenuAction != null && NativeContextDelete != null;

        static HierarchyDeletion()
        {
            MenuItems = typeof(GenericMenu).GetField("m_MenuItems", BindingFlags.Instance | BindingFlags.NonPublic);
            MenuAction = typeof(GenericMenu).GetNestedType("MenuItem", BindingFlags.NonPublic)?.GetField("func");
            NativeContextDelete = typeof(EditorWindow).Assembly.GetType("UnityEditor.SceneHierarchy")?.GetMethod("DeleteGO", BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (!ContextMenuApiAvailable) WarnAboutContextMenu();
            Selection.selectionChanged += UpdateSelection;
            SceneHierarchyHooks.addItemsToGameObjectContextMenu += PrepareContextMenu;
            AssemblyReloadEvents.beforeAssemblyReload += Detach;
            EditorApplication.delayCall += UpdateSelection;
        }

        internal static bool CanIntercept(GameObject gameObject)
        {
            if (EditorUtility.IsPersistent(gameObject) || (gameObject.hideFlags & HideFlags.NotEditable) != 0) return false;
            var stage = PrefabStageUtility.GetPrefabStage(gameObject);
            if (stage != null && stage.prefabContentsRoot == gameObject) return false;
            return !PrefabUtility.IsPartOfPrefabInstance(gameObject);
        }

        static bool CanDeleteSelection(GameObject[] selected = null)
        {
            selected ??= Selection.gameObjects;
            var hasDecoration = false;
            for (var i = 0; i < selected.Length; i++)
            {
                hasDecoration |= CanIntercept(selected[i]) && selected[i].TryGetComponent<HierarchyDecoration>(out _);
            }
            return hasDecoration;
        }

        internal static void UpdateSelection()
        {
            Detach();
            if (!CanDeleteSelection()) return;
#if UNITY_6000_5_OR_NEWER
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += OnHierarchyGUI;
#else
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyGUI;
#endif
            SceneView.duringSceneGui += OnSceneGUI;
            IsRegistered = true;
        }

        static void Detach()
        {
            if (!IsRegistered) return;
#if UNITY_6000_5_OR_NEWER
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI -= OnHierarchyGUI;
#else
            EditorApplication.hierarchyWindowItemOnGUI -= OnHierarchyGUI;
#endif
            SceneView.duringSceneGui -= OnSceneGUI;
            IsRegistered = false;
        }

        static void OnHierarchyGUI(HierarchyObjectId id, Rect rect) => HandleCommand();
        static void OnSceneGUI(SceneView view) => HandleCommand();

        static void HandleCommand()
        {
            var evt = Event.current;
            if (evt.type != EventType.ExecuteCommand || (evt.commandName != "Delete" && evt.commandName != "SoftDelete")
                || EditorGUIUtility.editingTextField || !CanDeleteSelection()) return;
            if (RequiresNativeDeletion())
            {
                PrepareNativeDeletion();
                return;
            }
            evt.Use();
            DeleteSelection();
        }

        static void WarnAboutContextMenu()
        {
            if (warnedAboutContextMenu) return;
            warnedAboutContextMenu = true;
            Debug.LogWarning("BoiledInspector could not adapt the Hierarchy context-menu Delete action in this Unity version. That menu uses Unity's normal deletion, including children; Undo restores them.");
        }

        sealed class ContextSelection
        {
            readonly Dictionary<HierarchyObjectId, (GameObject Object, bool Intercept, HierarchyDecoration Marker)> targets;

            public ContextSelection(GameObject[] selected)
            {
                targets = new Dictionary<HierarchyObjectId, (GameObject, bool, HierarchyDecoration)>(selected.Length);
                foreach (var item in selected)
                {
                    item.TryGetComponent<HierarchyDecoration>(out var marker);
                    targets[HierarchyRows.GetObjectId(item)] = (item, CanIntercept(item), marker);
                }
            }

            public bool Matches(GameObject context, GameObject[] selected)
            {
                if (context == null || selected.Length != targets.Count ||
                    !targets.TryGetValue(HierarchyRows.GetObjectId(context), out var clicked) || !ReferenceEquals(context, clicked.Object))
                    return false;
                var seen = new HashSet<HierarchyObjectId>();
                foreach (var item in selected)
                {
                    if (item == null) return false;
                    var id = HierarchyRows.GetObjectId(item);
                    if (!seen.Add(id) || !targets.TryGetValue(id, out var target) ||
                        !ReferenceEquals(target.Object, item) || target.Intercept != CanIntercept(item)) return false;
                    item.TryGetComponent<HierarchyDecoration>(out var marker);
                    if (!ReferenceEquals(target.Marker, marker)) return false;
                }
                return true;
            }
        }

        internal static void PrepareContextMenu(GenericMenu menu, GameObject context)
        {
            if (context == null) return;
            var selected = Selection.gameObjects;
            if (!CanDeleteSelection(selected)) return;
            if (!ContextMenuApiAvailable) { WarnAboutContextMenu(); return; }

            try
            {
                if (!(MenuItems.GetValue(menu) is IList items)) { WarnAboutContextMenu(); return; }
                ContextSelection original = null;
                for (var i = 0; i < items.Count; i++)
                {
                    if (!(MenuAction.GetValue(items[i]) is GenericMenu.MenuFunction action) || action.Method != NativeContextDelete) continue;
                    original ??= new ContextSelection(selected);
                    MenuAction.SetValue(items[i], new GenericMenu.MenuFunction(() =>
                    {

                        if (!original.Matches(context, Selection.gameObjects)) return;
                        DeleteSelection(action);
                    }));
                }
            }
            catch (Exception exception) when (exception is ArgumentException || exception is MemberAccessException || exception is TargetException)
            {
                WarnAboutContextMenu();
            }
        }

        static int Depth(Transform transform)
        {
            var depth = 0;
            for (var parent = transform.parent; parent != null; parent = parent.parent) depth++;
            return depth;
        }

        static bool RequiresNativeDeletion()
        {
            var selected = Selection.gameObjects;
            for (var i = 0; i < selected.Length; i++)
                if (!CanIntercept(selected[i])) return true;
            return false;
        }

        static void PreserveChildren(GameObject[] selected)
        {
            var decorations = new List<Transform>();
            for (var i = 0; i < selected.Length; i++)
            {
                var gameObject = selected[i];
                if (!CanIntercept(gameObject) || !gameObject.TryGetComponent<HierarchyDecoration>(out _)) continue;
                var ordinaryAncestorSelected = false;
                for (var ancestor = gameObject.transform.parent; ancestor != null; ancestor = ancestor.parent)
                    if (Selection.Contains(ancestor.gameObject) && !ancestor.TryGetComponent<HierarchyDecoration>(out _)) { ordinaryAncestorSelected = true; break; }
                if (!ordinaryAncestorSelected) decorations.Add(gameObject.transform);
            }
            decorations.Sort(static (left, right) => Depth(right).CompareTo(Depth(left)));
            for (var i = 0; i < decorations.Count; i++) HierarchyDecorationProcessor.ReparentChildren(decorations[i], true);
        }

        internal static void PrepareNativeDeletion()
        {
            if (nativeDeletionPending || !CanDeleteSelection()) return;
            nativeDeletionPending = true;
            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            PreserveChildren(Selection.gameObjects);

            EditorApplication.delayCall += () =>
            {
                Undo.CollapseUndoOperations(group);
                nativeDeletionPending = false;
            };
        }

        internal static void DeleteSelection(GenericMenu.MenuFunction nativeDelete = null)
        {
            if (deleting || !CanDeleteSelection()) return;
            deleting = true;
            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Delete Hierarchy Decoration");
            try
            {
                var selected = Selection.gameObjects;
                PreserveChildren(selected);
                if (RequiresNativeDeletion())
                {
                    nativeDelete();
                    return;
                }
                for (var i = 0; i < selected.Length; i++)
                    if (selected[i] != null) Undo.DestroyObjectImmediate(selected[i]);
            }
            finally
            {
                Undo.CollapseUndoOperations(group);
                deleting = false;
            }
        }
    }
}
