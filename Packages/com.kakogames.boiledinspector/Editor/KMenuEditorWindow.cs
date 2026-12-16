using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    public sealed class KMenuItem
    {
        readonly Func<object> valueGetter;
        object resolvedValue;
        bool hasResolved;

        public string Name { get; }
        public string Path { get; }
        public KMenuItem Parent { get; internal set; }
        public List<KMenuItem> Children { get; } = new List<KMenuItem>();
        public Texture Icon { get; set; }
        public bool IsExpanded { get; set; } = true;

        public object Value
        {
            get
            {
                if (hasResolved || valueGetter == null) return resolvedValue;
                hasResolved = true;
                resolvedValue = valueGetter();
                return resolvedValue;
            }
        }

        public bool HasValue => valueGetter != null || resolvedValue != null;

        internal KMenuItem(string name, string path, object value, Func<object> getter, Texture icon)
        {
            Name = name;
            Path = path;
            resolvedValue = value;
            valueGetter = getter;
            hasResolved = getter == null;
            Icon = icon;
        }

        internal void SetValue(object value, Func<object> getter)
        {
            resolvedValue = value;
            hasResolved = getter == null;
        }
    }

    public sealed class KMenuTree
    {
        readonly Dictionary<string, KMenuItem> byPath = new Dictionary<string, KMenuItem>(StringComparer.Ordinal);

        public List<KMenuItem> RootItems { get; } = new List<KMenuItem>();

        public KMenuItem Add(string path, object value = null, Texture icon = null)
        {
            return AddCore(path, value, null, icon);
        }

        public KMenuItem Add(string path, Func<object> lazyValue, Texture icon = null)
        {
            return AddCore(path, null, lazyValue, icon);
        }

        public KMenuItem AddAssetAtPath(string menuPath, string assetPath, Type type = null, Texture icon = null)
        {
            var resolvedType = type ?? typeof(UnityEngine.Object);
            var item = AddCore(menuPath, null, () => AssetDatabase.LoadAssetAtPath(assetPath, resolvedType), icon);
            if (item.Icon == null) item.Icon = AssetDatabase.GetCachedIcon(assetPath);
            return item;
        }

        public List<KMenuItem> AddAllAssetsAtPath(string menuPath, string assetFolderPath, Type type, bool includeSubDirectories = false, bool flattenSubDirectories = false)
        {
            var added = new List<KMenuItem>();
            var resolvedType = type ?? typeof(UnityEngine.Object);
            var folder = (assetFolderPath ?? string.Empty).Replace('\\', '/').TrimEnd('/');
            var guids = string.IsNullOrEmpty(folder)
                ? AssetDatabase.FindAssets("t:" + resolvedType.Name)
                : AssetDatabase.FindAssets("t:" + resolvedType.Name, new[] { folder });

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;
                var dir = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? string.Empty;
                if (!includeSubDirectories && !string.Equals(dir, folder, StringComparison.OrdinalIgnoreCase)) continue;

                var fileName = Path.GetFileNameWithoutExtension(path);
                string relative;
                if (flattenSubDirectories || string.IsNullOrEmpty(folder) || dir.Length <= folder.Length) relative = fileName;
                else relative = dir.Substring(folder.Length + 1) + "/" + fileName;

                var fullMenuPath = string.IsNullOrEmpty(menuPath) ? relative : menuPath.TrimEnd('/') + "/" + relative;
                added.Add(AddAssetAtPath(fullMenuPath, path, resolvedType));
            }

            return added;
        }

        public void SortMenuItemsByName() => SortList(RootItems);

        public KMenuItem FindByPath(string path)
        {
            return !string.IsNullOrEmpty(path) && byPath.TryGetValue(path.Trim('/'), out var item) ? item : null;
        }

        public IEnumerable<KMenuItem> EnumerateAll()
        {
            for (var i = 0; i < RootItems.Count; i++)
            {
                foreach (var item in Enumerate(RootItems[i])) yield return item;
            }
        }

        static IEnumerable<KMenuItem> Enumerate(KMenuItem node)
        {
            yield return node;
            for (var i = 0; i < node.Children.Count; i++)
            {
                foreach (var child in Enumerate(node.Children[i])) yield return child;
            }
        }

        static void SortList(List<KMenuItem> items)
        {
            items.Sort(static (a, b) =>
            {
                var aFolder = a.Children.Count > 0;
                var bFolder = b.Children.Count > 0;
                if (aFolder != bFolder) return aFolder ? -1 : 1;
                return StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
            });
            for (var i = 0; i < items.Count; i++) SortList(items[i].Children);
        }

        KMenuItem AddCore(string path, object value, Func<object> getter, Texture icon)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Menu path cannot be empty.", nameof(path));
            var normalized = path.Replace('\\', '/').Trim('/');
            var parts = normalized.Split('/');
            KMenuItem parent = null;
            var currentPath = string.Empty;

            for (var i = 0; i < parts.Length; i++)
            {
                var segment = parts[i].Trim();
                if (segment.Length == 0) continue;
                currentPath = currentPath.Length == 0 ? segment : currentPath + "/" + segment;
                var isLeaf = i == parts.Length - 1;

                if (byPath.TryGetValue(currentPath, out var existing))
                {
                    if (isLeaf)
                    {
                        if (value != null || getter != null) existing.SetValue(value, getter);
                        if (icon != null) existing.Icon = icon;
                    }

                    parent = existing;
                    continue;
                }

                var node = new KMenuItem(segment, currentPath, isLeaf ? value : null, isLeaf ? getter : null, isLeaf ? icon : null) { Parent = parent };
                byPath[currentPath] = node;
                if (parent == null) RootItems.Add(node);
                else parent.Children.Add(node);
                parent = node;
            }

            return parent;
        }
    }

    public abstract class KMenuEditorWindow : KEditorWindow
    {
        const float IndentPerLevel = 14f;

        VisualElement listHost;
        ScrollView sidebarScroll;
        VisualElement detailHeader;
        VisualElement detailBody;
        SerializedObject activeSerializedObject;
        bool selecting;
        bool selectionQueued;
        KMenuItem nextSelection;
        bool destroying;
        string searchQuery = string.Empty;
        [SerializeField, HideInInspector] string selectedPath;

        readonly List<(KMenuItem Item, VisualElement Row)> visibleRows = new List<(KMenuItem, VisualElement)>();

        protected virtual float MenuWidth => 220f;

        protected virtual bool ShowSearchBar => true;

        protected virtual bool DrawTargetHeader => true;

        public KMenuTree MenuTree { get; private set; }
        public KMenuItem SelectedItem { get; private set; }

        internal ScrollView DetailScroll { get; private set; }

        internal InspectorTree DetailTree { get; private set; }

        protected abstract KMenuTree BuildMenuTree();

        protected virtual void OnMenuItemSelected(KMenuItem item)
        {
        }

        protected override void CreateGUI()
        {
            InitializeWindowData();
            rootVisualElement.Clear();
            BoiledInspectorEditor.ApplyStyle(rootVisualElement);
            rootVisualElement.AddToClassList("ki-menu-window");

            var split = new TwoPaneSplitView(0, MenuWidth, TwoPaneSplitViewOrientation.Horizontal);
            split.style.flexGrow = 1f;
            rootVisualElement.Add(split);

            var sidebar = new VisualElement();
            sidebar.AddToClassList("ki-menu-window__sidebar");
            if (ShowSearchBar)
            {
                var search = new ToolbarSearchField();
                search.AddToClassList("ki-menu-window__search");
                search.RegisterValueChangedCallback(evt => SetSearchQuery(evt.newValue));
                search.RegisterCallback<KeyDownEvent>(evt =>
                {
                    if (evt.keyCode != KeyCode.Escape || string.IsNullOrEmpty(search.value)) return;
                    search.value = string.Empty;
                    evt.StopPropagation();
                }, TrickleDown.TrickleDown);
                sidebar.Add(search);
            }

            sidebarScroll = new ScrollView();
            sidebarScroll.style.flexGrow = 1f;
            sidebarScroll.focusable = true;
            sidebarScroll.RegisterCallback<KeyDownEvent>(OnTreeKeyDown);
            listHost = new VisualElement();
            listHost.AddToClassList("ki-menu-window__tree");
            sidebarScroll.Add(listHost);
            sidebar.Add(sidebarScroll);
            split.Add(sidebar);

            var detailPane = new VisualElement();
            detailPane.AddToClassList("ki-menu-window__detail");
            detailHeader = new VisualElement();
            detailHeader.AddToClassList("ki-menu-window__detail-header");
            detailPane.Add(detailHeader);

            DetailScroll = new ScrollView();
            DetailScroll.style.flexGrow = 1f;
            detailBody = new VisualElement();
            detailBody.AddToClassList("ki-menu-window__detail-body");

            detailBody.AddToClassList(InspectorElement.ussClassName);
            DetailScroll.Add(detailBody);
            detailPane.Add(DetailScroll);
            split.Add(detailPane);

            RebuildMenuTree();
        }

        public void RebuildMenuTree()
        {
            MenuTree = BuildMenuTree() ?? new KMenuTree();
            var stateKey = GetType().FullName + ":menu:selected";
            if (string.IsNullOrEmpty(selectedPath)) selectedPath = SessionState.GetString(stateKey, string.Empty);

            var target = MenuTree.FindByPath(selectedPath);
            if (target == null)
            {
                foreach (var candidate in MenuTree.EnumerateAll())
                {
                    if (candidate.HasValue)
                    {
                        target = candidate;
                        break;
                    }
                }

                if (target == null && MenuTree.RootItems.Count > 0) target = MenuTree.RootItems[0];
            }

            RenderTree();
            Select(target);
        }

        public bool TrySelectMenuPath(string path)
        {
            var item = MenuTree?.FindByPath(path);
            if (item == null) return false;
            ExpandAncestors(item);
            RenderTree();
            Select(item);
            return true;
        }

        public bool TrySelectMenuItemWithObject(object value)
        {
            if (MenuTree == null) return false;
            foreach (var item in MenuTree.EnumerateAll())
            {
                if (!Equals(item.Value, value)) continue;
                ExpandAncestors(item);
                RenderTree();
                Select(item);
                return true;
            }

            return false;
        }

        internal void SetSearchQuery(string query)
        {
            var formatted = query?.Trim() ?? string.Empty;
            if (searchQuery == formatted) return;
            searchQuery = formatted;
            RenderTree();
        }

        void RenderTree()
        {
            if (listHost == null || MenuTree == null) return;
            listHost.Clear();
            visibleRows.Clear();

            var filtering = searchQuery.Length > 0;
            for (var i = 0; i < MenuTree.RootItems.Count; i++)
                RenderItem(MenuTree.RootItems[i], 0, filtering);

            if (filtering && visibleRows.Count == 0)
            {
                var empty = new Label("No matching items.");
                empty.AddToClassList("ki-matrix__empty");
                listHost.Add(empty);
            }
        }

        bool MatchesFilter(KMenuItem item)
        {
            if (searchQuery.Length == 0) return true;
            if (item.Name.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (item.Path.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            for (var i = 0; i < item.Children.Count; i++)
                if (MatchesFilter(item.Children[i])) return true;
            return false;
        }

        void RenderItem(KMenuItem item, int depth, bool filtering)
        {
            if (filtering && !MatchesFilter(item)) return;

            var row = new VisualElement();
            row.AddToClassList("ki-menu-window__row");
            if (item == SelectedItem) row.AddToClassList("ki-menu-window__row--selected");
            row.style.paddingLeft = 6f + depth * IndentPerLevel;

            var hasChildren = item.Children.Count > 0;
            if (hasChildren)
            {
                var expanded = filtering || item.IsExpanded;
                var arrow = new Label(expanded ? "▾" : "▸");
                arrow.AddToClassList("ki-menu-window__arrow");
                arrow.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button != 0) return;
                    sidebarScroll.Focus();
                    if (!filtering)
                    {
                        item.IsExpanded = !item.IsExpanded;
                        RenderTree();
                    }
                    evt.StopPropagation();
                });
                row.Add(arrow);
            }
            else
            {
                var spacer = new VisualElement();
                spacer.AddToClassList("ki-menu-window__arrow-spacer");
                row.Add(spacer);
            }

            if (item.Icon != null)
            {
                var icon = new Image { image = item.Icon, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                icon.AddToClassList("ki-menu-window__icon");
                row.Add(icon);
            }

            var label = new Label(item.Name) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("ki-menu-window__label");
            row.Add(label);

            if (hasChildren)
            {
                var badge = new Label(item.Children.Count.ToString()) { pickingMode = PickingMode.Ignore };
                badge.AddToClassList("ki-menu-window__badge");
                row.Add(badge);
            }

            row.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                sidebarScroll.Focus();
                if (!filtering && hasChildren && !item.HasValue)
                {
                    item.IsExpanded = !item.IsExpanded;
                    RenderTree();
                }

                Select(item);
                evt.StopPropagation();
            });

            listHost.Add(row);
            visibleRows.Add((item, row));

            if (hasChildren && (filtering || item.IsExpanded))
            {
                for (var i = 0; i < item.Children.Count; i++)
                    RenderItem(item.Children[i], depth + 1, filtering);
            }
        }

        void Select(KMenuItem item)
        {
            if (destroying) return;
            if (selecting)
            {

                selectionQueued = true;
                nextSelection = item;
                return;
            }

            selecting = true;
            try
            {
                for (var pass = 0; pass < 4; pass++)
                {
                    selectionQueued = false;
                    SelectNow(item);
                    if (destroying || !selectionQueued || nextSelection == item) return;
                    item = nextSelection;
                }

                Debug.LogWarning("BoiledInspector stopped recursive menu selection in " + GetType().Name + ".");
            }
            finally
            {
                selecting = selectionQueued = false;
                nextSelection = null;
            }
        }

        void SelectNow(KMenuItem item)
        {
            SelectedItem = item;
            selectedPath = item?.Path ?? string.Empty;
            SessionState.SetString(GetType().FullName + ":menu:selected", selectedPath);

            for (var i = 0; i < visibleRows.Count; i++)
                visibleRows[i].Row.EnableInClassList("ki-menu-window__row--selected", visibleRows[i].Item == item);

            RebuildDetail(item);
            OnMenuItemSelected(item);
        }

        void RebuildDetail(KMenuItem item)
        {
            ReleaseDetail();
            detailHeader.Clear();
            if (destroying) return;

            if (item == null)
            {
                detailHeader.style.display = DisplayStyle.None;
                return;
            }

            var target = item.Value;
            detailHeader.style.display = DrawTargetHeader ? DisplayStyle.Flex : DisplayStyle.None;
            if (DrawTargetHeader)
            {
                if (item.Icon != null)
                {
                    var icon = new Image { image = item.Icon, scaleMode = ScaleMode.ScaleToFit };
                    icon.AddToClassList("ki-menu-window__detail-icon");
                    detailHeader.Add(icon);
                }

                var title = new Label(item.Name);
                title.AddToClassList("ki-menu-window__detail-title");
                detailHeader.Add(title);

                var pathLabel = new Label(item.Path);
                pathLabel.AddToClassList("ki-menu-window__detail-path");
                detailHeader.Add(pathLabel);

                var flex = new VisualElement();
                flex.style.flexGrow = 1f;
                detailHeader.Add(flex);

                if (target is UnityEngine.Object unityAsset)
                {
                    var ping = new Button(() => EditorGUIUtility.PingObject(unityAsset)) { text = "Ping", tooltip = "Highlight this object in the Project or Hierarchy" };
                    ping.AddToClassList("ki-menu-window__ping");
                    detailHeader.Add(ping);
                }
            }

            if (target == null)
            {
                var empty = new Label(item.Children.Count > 0 ? "Select an item inside this category." : "No object assigned.");
                empty.AddToClassList("ki-matrix__empty");
                detailBody.Add(empty);
                return;
            }

            if (target is UnityEngine.Object unityObj)
            {
                if (unityObj == null)
                {
                    var missing = new InspectorMessageBox("The referenced Unity object has been destroyed.", HelpBoxMessageType.Warning);
                    detailBody.Add(missing);
                    return;
                }

                activeSerializedObject = new SerializedObject(unityObj);
                var content = BoiledInspectorEditor.Build(activeSerializedObject, out var tree, true, false, BoiledInspectorSettings.instance.UseLightFields);
                DetailTree = tree;
                detailBody.Add(content);
                content.Bind(activeSerializedObject);
                return;
            }

            var reflected = BoiledInspectorEditor.BuildObject(target, out var reflectedTree, true);
            DetailTree = reflectedTree;
            detailBody.Add(reflected);
        }

        int VisibleIndex(KMenuItem item)
        {
            for (var i = 0; i < visibleRows.Count; i++)
                if (visibleRows[i].Item == item) return i;
            return -1;
        }

        void SelectVisibleRow(int index)
        {
            if (index < 0 || index >= visibleRows.Count) return;
            var item = visibleRows[index].Item;

            if (item != SelectedItem) Select(item);
            var selectedIndex = VisibleIndex(SelectedItem);
            if (selectedIndex >= 0) sidebarScroll.ScrollTo(visibleRows[selectedIndex].Row);
        }

        void OnTreeKeyDown(KeyDownEvent evt)
        {
            if (visibleRows.Count == 0) return;
            var currentIndex = VisibleIndex(SelectedItem);
            var filtering = searchQuery.Length != 0;

            switch (evt.keyCode)
            {
                case KeyCode.DownArrow:
                    SelectVisibleRow(Mathf.Min(visibleRows.Count - 1, currentIndex + 1));
                    break;
                case KeyCode.UpArrow:
                    SelectVisibleRow(Mathf.Max(0, currentIndex - 1));
                    break;
                case KeyCode.RightArrow:
                    if (currentIndex < 0) return;
                    if (!filtering && SelectedItem.Children.Count > 0 && !SelectedItem.IsExpanded)
                    {
                        SelectedItem.IsExpanded = true;
                        RenderTree();
                    }
                    else if (currentIndex + 1 < visibleRows.Count && visibleRows[currentIndex + 1].Item.Parent == SelectedItem)
                        SelectVisibleRow(currentIndex + 1);
                    else return;
                    break;
                case KeyCode.LeftArrow:
                    if (currentIndex < 0) return;
                    if (!filtering && SelectedItem.Children.Count > 0 && SelectedItem.IsExpanded)
                    {
                        SelectedItem.IsExpanded = false;
                        RenderTree();
                    }
                    else if (SelectedItem.Parent != null)
                        SelectVisibleRow(VisibleIndex(SelectedItem.Parent));
                    else return;
                    break;
                default:
                    return;
            }

            evt.StopPropagation();
        }

        static void ExpandAncestors(KMenuItem item)
        {
            for (var parent = item.Parent; parent != null; parent = parent.Parent) parent.IsExpanded = true;
        }

        void ReleaseDetail()
        {
            var previous = activeSerializedObject;
            activeSerializedObject = null;
            DetailTree = null;

            try
            {
                detailBody?.Unbind();
                detailBody?.Clear();
            }
            finally
            {
                previous?.Dispose();
            }
        }

        protected override void OnDestroy()
        {
            destroying = true;
            try
            {
                base.OnDestroy();
            }
            finally
            {
                ReleaseDetail();
            }
        }
    }
}
