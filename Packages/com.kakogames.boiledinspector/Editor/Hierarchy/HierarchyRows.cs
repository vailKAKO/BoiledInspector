using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_6000_5_OR_NEWER
using HierarchyObjectId = UnityEngine.EntityId;
#else
using HierarchyObjectId = System.Int32;
#endif

namespace BoiledInspector.Editor
{

    [InitializeOnLoad]
    internal static class HierarchyRows
    {
        sealed class Row
        {
            internal GameObject Object;
            internal Row Parent;
            internal int Depth;
            internal int Generation;
            internal bool HasNextSibling;
            internal HierarchyDecoration Decoration;
            internal GUIContent Label;
            internal float LabelWidth;
            internal readonly List<Texture> Icons = new List<Texture>();
        }

        readonly struct WorkItem
        {
            internal readonly GameObject Object;
            internal readonly Row Parent;
            internal readonly bool HasNextSibling;
            internal WorkItem(GameObject gameObject, Row parent, bool hasNextSibling)
            { Object = gameObject; Parent = parent; HasNextSibling = hasNextSibling; }
        }

        internal readonly struct ControlLayout
        {
            internal readonly Rect Toggle;
            internal readonly Rect Cover;
            internal readonly float IconsX;
            internal readonly int IconCount;
            internal ControlLayout(Rect toggle, Rect cover, float iconsX, int iconCount)
            { Toggle = toggle; Cover = cover; IconsX = iconsX; IconCount = iconCount; }
        }

        static readonly Dictionary<HierarchyObjectId, Row> Rows = new Dictionary<HierarchyObjectId, Row>();
        static readonly List<GameObject> Roots = new List<GameObject>();
        static readonly List<WorkItem> Work = new List<WorkItem>();
        static readonly List<Component> Components = new List<Component>();
        static readonly List<HierarchyObjectId> StaleIds = new List<HierarchyObjectId>();
        static readonly Dictionary<Type, Texture> ComponentIcons = new Dictionary<Type, Texture>();
        static readonly Dictionary<string, float> NameWidths = new Dictionary<string, float>(StringComparer.Ordinal);
#if UNITY_6000_5_OR_NEWER
        static readonly HashSet<SceneHandle> Scenes = new HashSet<SceneHandle>();
#else
        static readonly HashSet<int> Scenes = new HashSet<int>();
#endif
        static GUIStyle headerStyle;
        static GUIStyle selectionStyle;
        static GUIStyle hoverStyle;
        internal const int NameWidthLimit = 4096;
        internal static int CachedNameCount => NameWidths.Count;
        static bool caching;
        static bool dirty;
        static int generation;
        static int editorTick;
        static int builtTick = -1;
        internal static bool IsRegistered { get; private set; }
        internal static int CacheBuildCount { get; private set; }
        internal static int VisitedObjectCount { get; private set; }
        internal static int CachedObjectCount => Rows.Count;

        static HierarchyRows() => EditorApplication.delayCall += RefreshSettings;

        internal static void RefreshSettings()
        {
            var settings = BoiledInspectorSettings.instance;
            var enabled = settings.ShowHierarchyActiveToggles || settings.ShowHierarchyComponentIcons || settings.ShowHierarchyDecorations
                || settings.ShowHierarchyTreeLines || settings.ShowHierarchyRowSeparators || settings.ShowHierarchyRowShading;
            if (enabled != IsRegistered)
            {
                IsRegistered = enabled;
#if UNITY_6000_5_OR_NEWER
                if (enabled) EditorApplication.hierarchyWindowItemByEntityIdOnGUI += DrawRow;
                else EditorApplication.hierarchyWindowItemByEntityIdOnGUI -= DrawRow;
#else
                if (enabled) EditorApplication.hierarchyWindowItemOnGUI += DrawRow;
                else EditorApplication.hierarchyWindowItemOnGUI -= DrawRow;
#endif
            }
            var needsCache = settings.ShowHierarchyComponentIcons || settings.ShowHierarchyDecorations || settings.ShowHierarchyTreeLines;
            if (needsCache != caching)
            {
                caching = needsCache;
                if (caching)
                {
                    EditorApplication.hierarchyChanged += InvalidateCache;
                    Undo.undoRedoPerformed += InvalidateCache;
                    EditorApplication.projectChanged += OnProjectChanged;
                    ObjectChangeEvents.changesPublished += OnObjectsChanged;
                    EditorApplication.update += AdvanceTick;
                }
                else
                {
                    EditorApplication.hierarchyChanged -= InvalidateCache;
                    Undo.undoRedoPerformed -= InvalidateCache;
                    EditorApplication.projectChanged -= OnProjectChanged;
                    ObjectChangeEvents.changesPublished -= OnObjectsChanged;
                    EditorApplication.update -= AdvanceTick;
                    Rows.Clear();
                    NameWidths.Clear();
                    ComponentIcons.Clear();
                    dirty = false;
                }
            }
            builtTick = -1;
            if (caching) InvalidateCache();
            EditorApplication.RepaintHierarchyWindow();
        }

        static void AdvanceTick()
        {
            editorTick++;
            if (dirty) EditorApplication.RepaintHierarchyWindow();
        }

        internal static void InvalidateCache()
        {
            if (!caching || dirty) return;
            dirty = true;
            EditorApplication.RepaintHierarchyWindow();
        }

        static void OnProjectChanged() { ComponentIcons.Clear(); InvalidateCache(); }

        static void OnObjectsChanged(ref ObjectChangeEventStream stream)
        {
            for (var i = 0; i < stream.length; i++)
            {
                switch (stream.GetEventType(i))
                {
                    case ObjectChangeKind.CreateGameObjectHierarchy:
                    case ObjectChangeKind.DestroyGameObjectHierarchy:
                    case ObjectChangeKind.ChangeGameObjectStructure:
                    case ObjectChangeKind.ChangeGameObjectStructureHierarchy:
                    case ObjectChangeKind.ChangeGameObjectParent:
                    case ObjectChangeKind.UpdatePrefabInstances:
                        InvalidateCache();
                        return;
                    case ObjectChangeKind.ChangeGameObjectOrComponentProperties:
                        stream.GetChangeGameObjectOrComponentPropertiesEvent(i, out var change);
#if UNITY_6000_5_OR_NEWER
                        if (Rows.ContainsKey(change.entityId) || EditorUtility.EntityIdToObject(change.entityId) is Light)
                        { InvalidateCache(); return; }
#else
                        if (Rows.ContainsKey(change.instanceId)) { InvalidateCache(); return; }
#if UNITY_6000_3_OR_NEWER
                        if (EditorUtility.EntityIdToObject(change.instanceId) is Light) { InvalidateCache(); return; }
#else
                        if (EditorUtility.InstanceIDToObject(change.instanceId) is Light) { InvalidateCache(); return; }
#endif
#endif
                        break;
                }
            }
        }

        internal static void EnsureCache()
        {
            if (!dirty || builtTick == editorTick) return;
            RebuildCache();
        }

        static void BeginCache()
        {
            headerStyle ??= new GUIStyle(EditorStyles.boldLabel);
            generation++;
            VisitedObjectCount = 0;
            Scenes.Clear();
        }

        static void EndCache()
        {
            StaleIds.Clear();
            foreach (var pair in Rows)
                if (pair.Value.Generation != generation) StaleIds.Add(pair.Key);
            for (var i = 0; i < StaleIds.Count; i++) Rows.Remove(StaleIds[i]);
            dirty = false;
            builtTick = editorTick;
            CacheBuildCount++;
        }

        internal static void RebuildCache()
        {
            BeginCache();
            for (var i = 0; i < SceneManager.sceneCount; i++) CacheScene(SceneManager.GetSceneAt(i));
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null) CacheScene(stage.scene);
            EndCache();
        }

        internal static void RebuildCache(Scene scene)
        {
            BeginCache();
            CacheScene(scene);
            EndCache();
        }

        internal static void CacheScene(Scene scene)
        {
            if (!scene.isLoaded || !Scenes.Add(scene.handle)) return;
            headerStyle ??= new GUIStyle(EditorStyles.boldLabel);
            Roots.Clear();
            if (Roots.Capacity < scene.rootCount) Roots.Capacity = scene.rootCount;
            scene.GetRootGameObjects(Roots);
            Work.Clear();
            var nextVisible = false;
            for (var i = Roots.Count - 1; i >= 0; i--)
            {
                var root = Roots[i];
                if ((root.hideFlags & HideFlags.HideInHierarchy) != 0) continue;
                Work.Add(new WorkItem(root, null, nextVisible));
                nextVisible = true;
            }
            while (Work.Count > 0)
            {
                var index = Work.Count - 1;
                var item = Work[index];
                Work.RemoveAt(index);
                var row = CacheObject(item);
                var transform = item.Object.transform;
                nextVisible = false;
                for (var i = transform.childCount - 1; i >= 0; i--)
                {
                    var child = transform.GetChild(i).gameObject;
                    if ((child.hideFlags & HideFlags.HideInHierarchy) != 0) continue;
                    Work.Add(new WorkItem(child, row, nextVisible));
                    nextVisible = true;
                }
            }
            Roots.Clear();
        }

        static Row CacheObject(WorkItem item)
        {
            VisitedObjectCount++;
            var gameObject = item.Object;
            var id = GetObjectId(gameObject);
            if (!Rows.TryGetValue(id, out var row))
            {
                row = new Row { Object = gameObject };
                Rows.Add(id, row);
            }
            row.Generation = generation;
            row.Parent = item.Parent;
            row.Depth = item.Parent == null ? 0 : item.Parent.Depth + 1;
            row.HasNextSibling = item.HasNextSibling;
            var settings = BoiledInspectorSettings.instance;
            if (settings.ShowHierarchyDecorations) gameObject.TryGetComponent(out row.Decoration);
            else row.Decoration = null;
            row.Icons.Clear();
            if (settings.ShowHierarchyComponentIcons)
            {
                gameObject.GetComponents(Components);
                for (var i = 0; i < Components.Count; i++)
                {
                    var component = Components[i];
                    if (component == null || component is Transform) continue;
                    var icon = ComponentIcon(component);
                    if (icon != null) row.Icons.Add(icon);
                }
                Components.Clear();
            }
            if (row.Icons.Count > 0 || row.Decoration != null)
            {
                var name = gameObject.name;
                row.Label ??= new GUIContent();
                row.Label.text = name;
                if (!NameWidths.TryGetValue(name, out row.LabelWidth))
                {
                    row.LabelWidth = EditorStyles.label.CalcSize(row.Label).x;
                    if (NameWidths.Count >= NameWidthLimit) NameWidths.Clear();
                    NameWidths.Add(name, row.LabelWidth);
                }
            }
            return row;
        }

        internal static Texture ComponentIcon(Component component)
        {
            var type = component.GetType();

            if (component is Light) return EditorGUIUtility.ObjectContent(component, type).image;
            if (!ComponentIcons.TryGetValue(type, out var icon))
            {
                icon = EditorGUIUtility.ObjectContent(component, type).image;
                ComponentIcons.Add(type, icon);
            }
            return icon;
        }

        internal static HierarchyObjectId GetObjectId(GameObject gameObject) =>
#if UNITY_6000_5_OR_NEWER
            gameObject.GetEntityId();
#else
            gameObject.GetInstanceID();
#endif

        internal static bool HasNextVisibleSibling(Transform transform) => Rows[GetObjectId(transform.gameObject)].HasNextSibling;

        internal static ControlLayout GetControlLayout(Rect rect, float nameWidth, int icons, bool toggle)
        {
            var right = rect.xMax - 2f;
            var toggleRect = toggle && rect.width >= 38f ? new Rect(right - 16f, rect.y, 16f, rect.height) : Rect.zero;
            if (toggleRect.width > 0f) right -= 20f;
            var labelStart = rect.x + 18f;
            var space = Mathf.Max(0f, right - labelStart);
            var labelSpace = Mathf.Min(nameWidth + 8f, Mathf.Max(48f, space * 0.5f));
            var count = Mathf.Min(icons, Mathf.Max(0, (int)((space - labelSpace) / 16f)));
            var iconsX = right - count * 16f;
            var coverStart = count > 0 ? iconsX - 2f : toggleRect.width > 0f ? toggleRect.x - 2f : rect.xMax;
            return new ControlLayout(toggleRect, new Rect(coverStart, rect.y, Mathf.Max(0f, rect.xMax - coverStart), rect.height), iconsX, count);
        }

        internal static void DrawRow(HierarchyObjectId id, Rect rect)
        {
            EnsureCache();
            Rows.TryGetValue(id, out var row);
#if UNITY_6000_3_OR_NEWER
            var gameObject = row != null ? row.Object : EditorUtility.EntityIdToObject(id) as GameObject;
#else
            var gameObject = row != null ? row.Object : EditorUtility.InstanceIDToObject(id) as GameObject;
#endif
            if (gameObject == null) return;
            var settings = BoiledInspectorSettings.instance;
            var repaint = Event.current.type == EventType.Repaint;
            var selected = Selection.Contains(gameObject);
            if (repaint) DrawGuides(row, rect, settings, selected);
            var layout = GetControlLayout(rect, row?.LabelWidth ?? 0f, settings.ShowHierarchyComponentIcons && row != null ? row.Icons.Count : 0, settings.ShowHierarchyActiveToggles);

            if (repaint && layout.Cover.width > 0f)
            {
                var cover = layout.Cover;
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(gameObject)) cover.xMax = Mathf.Max(cover.xMax, EditorGUIUtility.currentViewWidth);
                DrawRowBackground(cover, rect, selected, settings.ShowHierarchyRowShading);
            }
            if (layout.Toggle.width > 0f)
            {
                var active = GUI.Toggle(layout.Toggle, gameObject.activeSelf, GUIContent.none);
                if (active != gameObject.activeSelf) SetActive(gameObject, active);
            }
            if (!repaint) return;
            if (settings.ShowHierarchyDecorations && row?.Decoration != null)
            {
                DrawDecoration(row, rect, layout.Toggle.width > 0f ? layout.Toggle.x - 4f : rect.xMax - 2f);
                return;
            }
            if (row == null || !settings.ShowHierarchyComponentIcons) return;
            var previousColor = GUI.color;
            if (!gameObject.activeInHierarchy) GUI.color = new Color(previousColor.r, previousColor.g, previousColor.b, previousColor.a * 0.4f);
            for (var i = 0; i < layout.IconCount; i++)
                GUI.DrawTexture(new Rect(layout.IconsX + i * 16f, rect.y + (rect.height - 16f) * 0.5f, 16f, 16f), row.Icons[i], ScaleMode.ScaleToFit);
            GUI.color = previousColor;
        }

        internal static bool IsShadedRow(Rect rect) => ((int)Mathf.Floor(rect.y / rect.height) & 1) != 0;
        internal static Color RowShade(Rect rect, bool selected, bool dark)
            => selected || !IsShadedRow(rect) ? Color.clear : dark ? new Color(1f, 1f, 1f, 0.035f) : new Color(0f, 0f, 0f, 0.035f);

        internal static bool HasTreeIndent(Rect rect, int depth) => rect.x >= 60f + depth * 14f - 0.5f;

        static void DrawRowBackground(Rect area, Rect row, bool selected, bool shading)
        {
            selectionStyle ??= EditorGUIUtility.GetBuiltinSkin(EditorSkin.Inspector).GetStyle("TV Selection");
            hoverStyle ??= EditorGUIUtility.GetBuiltinSkin(EditorSkin.Inspector).GetStyle("HoverHighlight");
            var focused = EditorWindow.focusedWindow;
            var hasFocus = GUIUtility.keyboardControl != 0 && !EditorGUIUtility.editingTextField
                && focused != null && focused.position.Contains(GUIUtility.GUIToScreenPoint(row.center));
            var hovered = new Rect(0f, row.y, EditorGUIUtility.currentViewWidth, row.height).Contains(Event.current.mousePosition);
            var level = EditorGUIUtility.isProSkin ? 56f / 255f : 194f / 255f;
            EditorGUI.DrawRect(area, new Color(level, level, level));
            if (selected) selectionStyle.Draw(area, GUIContent.none, false, false, true, hasFocus);
            else if (hovered) hoverStyle.Draw(area, GUIContent.none, true, false, false, false);
            if (shading)
            {
                var shade = RowShade(row, selected, EditorGUIUtility.isProSkin);
                if (shade.a > 0f) EditorGUI.DrawRect(area, shade);
            }
        }

        static void DrawGuides(Row row, Rect rect, BoiledInspectorSettings settings, bool selected)
        {
            var fullRow = new Rect(32f, rect.y, Mathf.Max(0f, rect.xMax - 32f), rect.height);
            if (settings.ShowHierarchyRowShading)
            {
                var shade = RowShade(rect, selected, EditorGUIUtility.isProSkin);
                if (shade.a > 0f) EditorGUI.DrawRect(fullRow, shade);
            }
            if (settings.ShowHierarchyRowSeparators)
                EditorGUI.DrawRect(new Rect(fullRow.x, fullRow.yMax - 1f, fullRow.width, 1f), new Color(0f, 0f, 0f, 0.15f));

            if (!settings.ShowHierarchyTreeLines || row == null || !HasTreeIndent(rect, row.Depth)) return;
            var color = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.2f) : new Color(0f, 0f, 0f, 0.2f);
            var stem = rect.x - 22f;
            EditorGUI.DrawRect(new Rect(stem, rect.y, 1f, row.HasNextSibling ? rect.height : rect.height * 0.5f), color);
            EditorGUI.DrawRect(new Rect(stem, rect.center.y, 14f, 1f), color);
            for (var ancestor = row.Parent; ancestor != null; ancestor = ancestor.Parent)
            {
                stem -= 14f;
                if (ancestor.HasNextSibling) EditorGUI.DrawRect(new Rect(stem, rect.y, 1f, rect.height), color);
            }
        }

        static void DrawDecoration(Row row, Rect rect, float right)
        {
            var decoration = row.Decoration;
            var band = new Rect(rect.x, rect.y, Mathf.Max(0f, right - rect.x), rect.height);
            if (decoration.Kind == HierarchyDecorationKind.Separator)
            {
                DrawRowBackground(band, rect, Selection.Contains(row.Object), BoiledInspectorSettings.instance.ShowHierarchyRowShading);
                EditorGUI.DrawRect(new Rect(band.x + 4f, band.center.y, Mathf.Max(0f, band.width - 8f), 1f), decoration.Color);
                return;
            }
            EditorGUI.DrawRect(band, decoration.Color);
            headerStyle.alignment = decoration.Alignment == HierarchyHeaderAlignment.Center ? TextAnchor.MiddleCenter
                : decoration.Alignment == HierarchyHeaderAlignment.Right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            headerStyle.normal.textColor = decoration.TextColor;
            band.xMin += 5f;
            band.xMax -= 5f;
            headerStyle.Draw(band, row.Label, false, false, false, false);
            if (Selection.Contains(row.Object)) EditorGUI.DrawRect(new Rect(rect.x, rect.y, 3f, rect.height), new Color(0.3f, 0.65f, 1f));
        }

        internal static void SetActive(GameObject clicked, bool active)
        {
            var selected = Selection.gameObjects;
            var useSelection = Selection.Contains(clicked);
            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Toggle Hierarchy Active State");
            if (useSelection)
            {
                for (var i = 0; i < selected.Length; i++) ApplyActive(selected[i], active);
            }
            else ApplyActive(clicked, active);
            Undo.CollapseUndoOperations(group);
        }

        static void ApplyActive(GameObject gameObject, bool active)
        {
            if (gameObject.activeSelf == active || EditorUtility.IsPersistent(gameObject)) return;
            Undo.RecordObject(gameObject, "Toggle Hierarchy Active State");
            gameObject.SetActive(active);
            PrefabUtility.RecordPrefabInstancePropertyModifications(gameObject);
        }
    }
}
