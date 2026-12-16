using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{
    internal abstract partial class CollectionElement
    {
        ListDrawerSettingsAttribute listOptions;
        IntegerField sizeField;
        HashSet<int> selection;
        int selectionAnchor = -1;
        int selectionSize = -1;
        MethodInfo selectionChanged;
        MethodInfo selectionConfirmed;
        bool watchingSelectionWindow;
#if !UNITY_6000_0_OR_NEWER
        static Action selectionWindowChanged;
        static EditorWindow previousSelectionWindow;
#endif

        protected void ConfigureListOptions(ListDrawerSettingsAttribute settings)
        {
            listOptions = settings;
            if (settings == null) return;
            EnableInClassList("ki-list--borderless", !settings.ShowBorder);
            if (settings.SelectionMode == ListSelectionMode.None) return;
            selection = new HashSet<int>();
            RegisterCallback<AttachToPanelEvent>(_ => StartWatchingSelectionWindow());
            RegisterCallback<DetachFromPanelEvent>(_ => StopWatchingSelectionWindow());
            RegisterCallback<FocusInEvent>(evt => SetSelectionFocus(evt.target as VisualElement));
            RegisterCallback<FocusOutEvent>(evt => SetSelectionFocus(evt.relatedTarget as VisualElement));
            var layout = TypeLayout.Get(Context.Scope.OwnerType);
            selectionChanged = ResolveSelectionCallback(layout, settings.OnSelectionChanged);
            selectionConfirmed = ResolveSelectionCallback(layout, settings.OnSelectionConfirmed);
        }

        MethodInfo ResolveSelectionCallback(TypeLayout layout, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var method = layout.CollectionCallback(name, typeof(ListSelectionInfo));
            if (method == null) Context.ReportError(name + " must be a void method taking ListSelectionInfo.");
            return method;
        }

        void AddSizeField()
        {
            if (listOptions == null || !listOptions.ShowItemCountField) return;
            sizeField = new IntegerField { name = "collection-size", isDelayed = true, tooltip = "Number of items" };
            sizeField.AddToClassList("ki-collection__size");
            sizeField.SetValueWithoutNotify(Property.arraySize);
            sizeField.SetEnabled(CanResize(true) || CanResize(false));
            sizeField.RegisterValueChangedCallback(evt => ResizeCollection(evt.newValue));
            header.Add(sizeField);
        }

        protected void ApplyListRowOptions(VisualElement row, VisualElement content, int index, int first)
        {
            var backgrounds = listOptions?.AlternatingRowBackgrounds ?? ListRowBackgrounds.All;
            if ((index - first) % 2 == 1 && backgrounds != ListRowBackgrounds.None)
                (backgrounds == ListRowBackgrounds.ContentColumn ? content : row).AddToClassList("ki-collection__row--alternate");
            if (selection == null) return;
            row.userData = index;
            row.focusable = true;
            row.EnableInClassList("ki-list__row--column-alternate", backgrounds == ListRowBackgrounds.ContentColumn && (index - first) % 2 == 1);
            UpdateRowSelection(row, index);
            row.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0 || IsRowControl(evt.target as VisualElement, row)) return;

                if (NearestListRow(evt.target as VisualElement) != row) return;
                SelectRow(index, evt.ctrlKey || evt.commandKey, evt.shiftKey, evt.clickCount == 2);
                if (evt.target == row) row.Focus();
            });
            row.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.target != row) return;
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                {
                    if (!selection.Contains(index)) SelectRow(index, false, false, false);
                    SendSelection(selectionConfirmed);
                    evt.StopPropagation();
                }
                else if (evt.keyCode == KeyCode.Space)
                {
                    SelectRow(index, evt.ctrlKey || evt.commandKey, evt.shiftKey, false);
                    evt.StopPropagation();
                }
            });
        }

        static VisualElement NearestListRow(VisualElement target)
        {
            for (var current = target; current != null; current = current.parent)
                if (current.ClassListContains("ki-list__row")) return current;
            return null;
        }

        static bool IsRowControl(VisualElement target, VisualElement row)
        {
            for (var current = target; current != null && current != row; current = current.parent)
                if (current is RowChrome.Grip || current is RowChrome.RemoveMark || current is Button) return true;
            return false;
        }

        void StartWatchingSelectionWindow()
        {
            if (watchingSelectionWindow) return;
            watchingSelectionWindow = true;
#if UNITY_6000_0_OR_NEWER
            EditorWindow.windowFocusChanged += RefreshSelectionFocus;
#else
            if (selectionWindowChanged == null)
            {
                previousSelectionWindow = EditorWindow.focusedWindow;
                EditorApplication.update += WatchSelectionWindow;
            }
            selectionWindowChanged += RefreshSelectionFocus;
#endif
            RefreshSelectionFocus();
        }

        void StopWatchingSelectionWindow()
        {
            if (!watchingSelectionWindow) return;
            watchingSelectionWindow = false;
#if UNITY_6000_0_OR_NEWER
            EditorWindow.windowFocusChanged -= RefreshSelectionFocus;
#else
            selectionWindowChanged -= RefreshSelectionFocus;
            if (selectionWindowChanged == null)
            {
                EditorApplication.update -= WatchSelectionWindow;
                previousSelectionWindow = null;
            }
#endif
        }

#if !UNITY_6000_0_OR_NEWER
        static void WatchSelectionWindow()
        {
            var focusedWindow = EditorWindow.focusedWindow;
            if (ReferenceEquals(previousSelectionWindow, focusedWindow)) return;
            previousSelectionWindow = focusedWindow;
            selectionWindowChanged?.Invoke();
        }
#endif

        void RefreshSelectionFocus()
        {
            SetSelectionFocus(focusController?.focusedElement as VisualElement);
        }

        void SetSelectionFocus(VisualElement focused)
        {
            var window = EditorWindow.focusedWindow;
            ApplySelectionFocus(focused, window != null && window.rootVisualElement.panel == panel);
        }

        internal void ApplySelectionFocus(VisualElement focused, bool panelHasFocus)
        {
            var ownsFocus = panelHasFocus && focused != null &&
                (focused == this || focused.GetFirstAncestorOfType<ListElement>() == this);
            EnableInClassList("ki-list--focused", ownsFocus);
        }

        int[] SelectedIndices()
        {
            var indices = new int[selection.Count];
            selection.CopyTo(indices);
            Array.Sort(indices);
            return indices;
        }

        void UpdateRowSelection(VisualElement row, int index)
        {
            var selected = selection.Contains(index);
            row.EnableInClassList("ki-list__row--selected", selected);
            if (row.ClassListContains("ki-list__row--column-alternate"))
                row.Q(className: "ki-list__content").EnableInClassList("ki-collection__row--alternate", !selected);
        }

        void SelectRow(int index, bool additive, bool range, bool confirm)
        {
            var previous = SelectedIndices();
            if (confirm && selection.Contains(index)) { SendSelection(selectionConfirmed); return; }
            if (listOptions.SelectionMode == ListSelectionMode.Single)
            {
                selection.Clear();
                selection.Add(index);
            }
            else if (range && selectionAnchor >= 0)
            {
                if (!additive) selection.Clear();
                var start = IsFiltering ? filtered.IndexOf(selectionAnchor) : selectionAnchor;
                var end = IsFiltering ? filtered.IndexOf(index) : index;
                if (start < 0) start = end;
                for (var position = Mathf.Min(start, end); position <= Mathf.Max(start, end); position++)
                {
                    var selected = IsFiltering ? filtered[position] : position;
                    selection.Add(selected);
                }
            }
            else
            {
                if (additive && selection.Contains(index)) selection.Remove(index);
                else
                {
                    if (!additive) selection.Clear();
                    selection.Add(index);
                }
            }
            if (!range) selectionAnchor = index;
            UpdateSelection(previous);
            if (confirm) SendSelection(selectionConfirmed);
        }

        void UpdateSelection(int[] previous)
        {
            var current = SelectedIndices();
            var changed = previous.Length != current.Length;
            for (var i = 0; !changed && i < previous.Length; i++) changed = previous[i] != current[i];
            if (!changed) return;
            foreach (var row in Rows())
                if (row.userData is int index) UpdateRowSelection(row, index);
            SendSelection(selectionChanged);
        }

        void SendSelection(MethodInfo method)
        {
            if (method == null) return;
            var tree = Context.Tree;
            var targets = tree.Targets;
            var indices = SelectedIndices();
            var owners = new object[targets.Length];
            var changes = new ListSelectionInfo[targets.Length];

            for (var target = 0; target < targets.Length; target++)
            {
                if (targets[target] == null) return;
                var owner = Context.Scope.Owner.Get(target);
                if (!method.DeclaringType.IsInstanceOfType(owner)) return;

                var source = Context.Value.Get(target) as IList;
                var values = new object[indices.Length];
                for (var i = 0; i < indices.Length; i++)
                {
                    var index = indices[i];
                    if (source == null || index < 0 || index >= source.Count) return;
                    values[i] = source[index];
                }

                owners[target] = owner;
                changes[target] = new ListSelectionInfo(indices, values);
            }

            for (var target = 0; target < targets.Length; target++)
                if (targets[target] != null) InvokeCallback(method, owners[target], changes[target]);
            tree.Refresh();
        }

        void RemapSelection(CollectionChangeInfo change)
        {
            if (selection == null) return;
            var previous = SelectedIndices();
            selection.Clear();
            foreach (var selected in previous)
            {
                var index = RemapIndex(selected, change);
                if (index >= 0) selection.Add(index);
            }
            selectionAnchor = RemapIndex(selectionAnchor, change);
            UpdateSelection(previous);
        }

        static int RemapIndex(int index, CollectionChangeInfo change)
        {
            if (index < 0) return index;
            switch (change.ChangeType)
            {
                case CollectionChangeType.Remove:
                    if (index >= change.Index && index < change.Index + change.Count) return -1;
                    return index >= change.Index ? index - change.Count : index;
                case CollectionChangeType.Add: return index >= change.Index ? index + change.Count : index;
                case CollectionChangeType.Move:
                    if (index == change.PreviousIndex) return change.Index;
                    if (change.PreviousIndex < index && index <= change.Index) return index - 1;
                    if (change.Index <= index && index < change.PreviousIndex) return index + 1;
                    return index;
                default: return index;
            }
        }

        void PruneSelection(int size)
        {
            if (selection == null || selectionSize == size) return;
            selectionSize = size;
            if (selection.Count == 0) return;
            var previous = SelectedIndices();
            selection.RemoveWhere(index => index >= size);
            if (selectionAnchor >= size) selectionAnchor = -1;
            UpdateSelection(previous);
        }
    }
}
