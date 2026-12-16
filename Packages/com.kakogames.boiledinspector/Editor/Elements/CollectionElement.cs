using System;
using System.Collections.Generic;
using BoiledInspector.Editor.Expressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal abstract partial class CollectionElement : VisualElement, ILabeled
    {
        protected readonly MemberContext Context;
        protected readonly Type ElementType;
        protected readonly SerializedProperty Property;
        protected readonly VisualElement Body;

        protected bool IsReadOnly;
        protected bool HideAddButton;
        protected bool HideRemoveButton;
        protected bool ShowPaging = true;
        protected bool ShowFoldout = true;
        protected bool ShowItemCount = true;
        protected bool StartExpanded;
        protected bool HideHeader;
        protected bool AddCopiesLastElement;
        protected int ItemsPerPage;
        protected string CustomAddFunction;
        protected string CustomRemoveIndexFunction;
        protected string CustomRemoveElementFunction;
        protected string OnTitleBarGUI;

        readonly VisualElement header;
        Toggle foldout;
        Label title;
        Label countLabel;
        Button ordinaryAdd;
        bool mixedSizes;
        bool mixedDeletion;
        VisualElement pager;
        Label pageLabel;
        int page;
        int builtSize = -1;
        int builtPage = -1;
        bool expanded;

        protected bool CanAdd => !IsReadOnly && !HideAddButton;
        protected bool CanRemove => !IsReadOnly && !HideRemoveButton;

        protected CollectionElement(MemberContext context, Type elementType)
        {
            Context = context;
            ElementType = elementType;
            Property = context.Property.Copy();

            AddToClassList("ki-collection");

            name = Property.propertyPath;
            header = new VisualElement();
            header.AddToClassList("ki-collection__header");
            Add(header);
            Body = new VisualElement();
            Body.AddToClassList("ki-collection__body");
            Add(Body);
        }

        protected void Initialize()
        {
            if (ItemsPerPage <= 0) ItemsPerPage = BoiledInspectorSettings.instance.ListItemsPerPage;

            expanded = !ShowFoldout || StartExpanded || HideHeader || Property.isExpanded;
            InitializeChangeCallbacks();
            BuildHeader();
            PropertyChrome.Attach(Context, header);
            if (HideHeader) header.style.display = DisplayStyle.None;
            Body.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
            Context.Tree.AddStructureUpdater(this, Sync);
        }

        public void SetLabel(string text)
        {
            if (foldout != null) foldout.text = text;
            else if (title != null) title.text = text;
        }

        void BuildHeader()
        {

            var text = Context.Label ?? TypeDisplayName(Context.Layout.ValueType);
            if (ShowFoldout)
            {
                foldout = new Toggle { text = text, value = expanded, tooltip = Context.Tooltip };
                foldout.AddToClassList(Foldout.toggleUssClassName);
                foldout.AddToClassList("ki-collection__foldout");
                foldout.RegisterValueChangedCallback(evt =>
                {
                    if (evt.target != foldout) return;
                    expanded = evt.newValue;
                    Property.isExpanded = expanded;
                    Body.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
                    Sync();
                });
                header.Add(foldout);
            }
            else
            {
                title = new Label(text) { tooltip = Context.Tooltip };
                title.AddToClassList("ki-collection__title");
                header.Add(title);
            }

            AddSizeField();
            if (ShowItemCount && sizeField == null)
            {
                countLabel = new Label();
                countLabel.AddToClassList("ki-collection__count");
                header.Add(countLabel);
            }

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1f;
            header.Add(spacer);

            if (Context.Layout.Has<SearchableAttribute>())
            {
                var search = new UnityEditor.UIElements.ToolbarSearchField();
                search.AddToClassList("ki-collection__search");
                search.RegisterValueChangedCallback(evt =>
                {
                    query = evt.newValue?.Trim() ?? string.Empty;
                    page = 0;
                    Sync();
                });
                header.Add(search);
            }

            pager = new VisualElement();
            pager.AddToClassList("ki-collection__pager");
            var previous = new Button(() => SetPage(page - 1)) { text = "‹" };
            previous.AddToClassList("ki-icon-button");
            pageLabel = new Label();
            pageLabel.AddToClassList("ki-collection__page");
            var next = new Button(() => SetPage(page + 1)) { text = "›" };
            next.AddToClassList("ki-icon-button");
            pager.Add(previous);
            pager.Add(pageLabel);
            pager.Add(next);
            header.Add(pager);

            if (!string.IsNullOrEmpty(OnTitleBarGUI))
            {
                var resolver = Context.Resolve(OnTitleBarGUI);
                if (resolver.IsValid)
                {
                    var gui = ImguiHost.Create(Context.Tree, () => Context.Evaluate(resolver));
                    gui.AddToClassList("ki-collection__titlebar-gui");
                    header.Add(gui);
                }
                else Context.ReportError(resolver.Error);
            }

            if (CanAdd)
            {
                var add = new Button { text = "+", tooltip = "Add" };
                add.clicked += () => OnAddClicked(add);
                add.AddToClassList("ki-icon-button");
                add.AddToClassList("ki-collection__add");
                if (AddDropdown == null) ordinaryAdd = add;
                else if (DropdownSelection.RequiresSingleTarget(Context, Property, adding: true))
                {
                    add.SetEnabled(false);
                    add.tooltip = DropdownSelection.SingleTargetNotice;
                }
                header.Add(add);
            }
        }

        static string TypeDisplayName(Type type)
        {
            var element = TypeLayout.GetElementType(type);
            if (element == null) return type.Name;
            return type.IsArray ? element.Name + "[]" : "List<" + element.Name + ">";
        }

        int PageCount(int size) => !ShowPaging || size == 0 ? 1 : (size + ItemsPerPage - 1) / ItemsPerPage;

        void SetPage(int value)
        {
            page = value;
            Sync();
        }

        string query = string.Empty;
        string filteredQuery;
        int filteredSize = -1;
        int filteredVersion;
        List<int> filtered;

        protected bool IsFiltering => filtered != null;

        void UpdateFilter(int size)
        {
            if (query.Length == 0)
            {
                if (filtered == null) return;
                filtered = null;
                filteredQuery = null;
                builtSize = -1;
                return;
            }

            var version = Context.Tree.ContentVersion;
            if (filtered != null && filteredQuery == query && filteredSize == size && filteredVersion == version) return;

            var changed = filtered == null;
            filtered ??= new List<int>();
            var count = 0;
            for (var i = 0; i < size; i++)
            {
                using var element = Property.GetArrayElementAtIndex(i);
                if (!Matches(element, query)) continue;
                if (count == filtered.Count)
                {
                    filtered.Add(i);
                    changed = true;
                }
                else if (filtered[count] != i)
                {
                    filtered[count] = i;
                    changed = true;
                }
                count++;
            }
            if (count < filtered.Count)
            {
                filtered.RemoveRange(count, filtered.Count - count);
                changed = true;
            }
            filteredQuery = query;
            filteredSize = size;
            filteredVersion = version;
            if (changed) builtSize = -1;
        }

        static bool Matches(SerializedProperty element, string text)
        {
            using var current = element.Copy();
            using var end = element.GetEndProperty();
            do
            {
                string shown;
                switch (current.propertyType)
                {
                    case SerializedPropertyType.String:
                        shown = current.stringValue;
                        break;
                    case SerializedPropertyType.Integer:
                        shown = current.longValue.ToString();
                        break;
                    case SerializedPropertyType.Float:
                        shown = current.doubleValue.ToString("R");
                        break;
                    case SerializedPropertyType.Enum:
                        var index = current.enumValueIndex;
                        var names = current.enumDisplayNames;
                        shown = index >= 0 && index < names.Length ? names[index] : null;
                        break;
                    case SerializedPropertyType.ObjectReference:
                        shown = current.objectReferenceValue != null ? current.objectReferenceValue.name : null;
                        break;
                    default:
                        shown = null;
                        break;
                }

                if (shown != null && shown.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            } while (current.Next(current.propertyType == SerializedPropertyType.Generic) && !SerializedProperty.EqualContents(current, end));

            return false;
        }

        void Sync()
        {
            SyncChangeHistory();
            var size = Property.arraySize;
            sizeField?.SetValueWithoutNotify(size);
            if (Context.Tree.Targets.Length > 1)
            {
                mixedSizes = !HasCommonSize(size);
                mixedDeletion = !HasCustomRemove && Property.hasMultipleDifferentValues;
                if (sizeField != null)
                {
                    sizeField.showMixedValue = mixedSizes;
                    sizeField.SetEnabled(!mixedSizes && (CanResize(true) || CanResize(false)));
                }
                if (ordinaryAdd != null)
                {
                    var fits = FitsMultiEditLimit(size + 1);
                    ordinaryAdd.SetEnabled(!mixedSizes && fits && string.IsNullOrEmpty(CustomAddFunction));
                    ordinaryAdd.tooltip = mixedSizes ? "Select lists of the same length to add an item." :
                        !fits ? "The size exceeds Unity's multi-object editing limit." :
                        string.IsNullOrEmpty(CustomAddFunction) ? "Add" : "Select one object to use its custom add function.";
                }
            }
            PruneSelection(size);
            UpdateFilter(size);
            var count = filtered?.Count ?? size;
            var pages = PageCount(count);
            page = Mathf.Clamp(page, 0, pages - 1);

            if (countLabel != null)
            {
                var text = mixedSizes ? "—" : size.ToString();
                if (filtered != null) text = count + " / " + text;
                if (countLabel.text != text) countLabel.text = text;
            }

            if (foldout != null) foldout.EnableInClassList("ki-collection__foldout--empty", size == 0);

            var showPager = pages > 1;
            if (pager.style.display != (showPager ? DisplayStyle.Flex : DisplayStyle.None)) pager.style.display = showPager ? DisplayStyle.Flex : DisplayStyle.None;
            if (showPager)
            {
                var text = (page + 1) + " / " + pages;
                if (pageLabel.text != text) pageLabel.text = text;
            }

            if (!expanded)
            {
                if (rows != null && size != builtSize)
                {
                    ClearRows();
                    rows = null;
                    builtSize = -1;
                }
                return;
            }
            if (size == builtSize && page == builtPage) return;
            builtSize = size;
            builtPage = page;
            Rebuild(count);
        }

        RowSequence rows;

        internal bool HasHiddenRows(VisualElement root)
        {
            if (rows == null || builtSize <= 0) return false;

            for (var node = Body; node != null && node != root; node = node.parent)
                if (node.resolvedStyle.display == DisplayStyle.None) return true;
            return false;
        }

        protected virtual void ClearRows()
        {

            if (rows != null)
            {
                Context.Tree.RowsRemoved();
                rows.Cancel();
            }
            Body.Clear();
        }

        void Rebuild(int count)
        {
            ClearRows();
            var from = ShowPaging ? page * ItemsPerPage : 0;
            var to = ShowPaging ? Mathf.Min(count, from + ItemsPerPage) : count;
            BuildHead();
            rows = new RowSequence(this, from, to);
            Context.Tree.Run(rows);
        }

        internal static bool CanResumeInside(VisualElement container)
        {
            var owner = container.GetFirstAncestorOfType<CollectionElement>();
            if (owner == null) return true;

            if (!CanResumeInside(owner)) return false;
            if (owner.Property.arraySize == owner.builtSize) return true;

            owner.builtSize = -1;
            return false;
        }

        sealed class RowSequence : BuildSequence
        {
            readonly CollectionElement owner;
            readonly int from;

            public RowSequence(CollectionElement owner, int from, int to)
                : base(owner.Body, Mathf.Max(0, to - from), true, owner is TableElement table ? table.UniformRowHeight : 0f)
            {
                this.owner = owner;
                this.from = from;
            }

            protected override VisualElement Create(int position)
            {
                var filtered = owner.filtered;
                if (filtered == null) return owner.BuildRow(from + position, from);

                if (from + position >= filtered.Count) return null;
                var index = filtered[from + position];
                return owner.BuildRow(index, index - position);
            }
        }

        protected List<VisualElement> Rows()
        {
            var rows = new List<VisualElement>();
            BuildSequence.CollectItems(Body, rows);
            rows.RemoveAll(static item => !item.ClassListContains("ki-collection__row"));
            return rows;
        }

        protected virtual void BuildHead()
        {
        }

        protected void ForceRebuild()
        {
            builtSize = -1;
            Sync();
        }

        bool positionalRefreshQueued;

        internal bool CanRefreshPositionalRows(VisualElement requester)
        {
            if (panel == null || requester.panel != panel || Property.serializedObject.hasModifiedProperties) return false;
            return !(focusController.focusedElement is VisualElement focused) ||
                focused == requester || requester.Contains(focused);
        }

        internal void RefreshPositionalRowsAfterConflict(VisualElement requester)
        {
            if (positionalRefreshQueued || !CanRefreshPositionalRows(requester)) return;
            positionalRefreshQueued = true;
            schedule.Execute(() =>
            {
                positionalRefreshQueued = false;
                if (!CanRefreshPositionalRows(requester)) return;
                Property.serializedObject.UpdateIfRequiredOrScript();
                ForceRebuild();
            });
        }

        protected abstract VisualElement BuildRow(int index, int firstOnPage);

        internal ValueDropdownAttribute AddDropdown =>
            Context.Layout.Get<ValueDropdownAttribute>() is { DisableListAddButtonBehaviour: false } dropdown ? dropdown : null;

        void OnAddClicked(VisualElement anchor)
        {
            var dropdown = AddDropdown;
            if (dropdown == null)
            {
                AddElement(null, false);
                return;
            }

            var choices = CollectAddChoices(dropdown);
            if (choices == null) return;
            ChoiceMenu.Show(anchor, choices, dropdown, AddChoice);
        }

        internal List<DropdownChoice> CollectAddChoices(ValueDropdownAttribute dropdown)
        {
            if (DropdownSelection.RequiresSingleTarget(Context, Property, adding: true)) return null;
            var resolver = Context.Resolve(dropdown.ValuesGetter);
            if (!resolver.IsValid) return null;
            return DropdownSelection.Collect(Context, resolver, dropdown, ElementType, adding: true);
        }

        internal static bool CanAddListChoice(SerializedProperty list, ValueDropdownAttribute dropdown, object value)
        {
            return !(dropdown.IsUniqueList || dropdown.ExcludeExistingValuesInList) || !ContainsChoice(list, value, -1);
        }

        internal static bool CanWriteListChoice(SerializedProperty element, ValueDropdownAttribute dropdown, object value)
        {

            if (!dropdown.IsUniqueList) return true;
            const string marker = ".Array.data[";
            var path = element.propertyPath;
            if (!path.EndsWith("]", StringComparison.Ordinal)) return true;
            var start = path.LastIndexOf(marker, StringComparison.Ordinal);
            if (start < 0) return false;
            var digits = start + marker.Length;
            if (!int.TryParse(path.Substring(digits, path.Length - digits - 1), out var index)) return false;
            using var list = element.serializedObject.FindProperty(path.Substring(0, start));
            return list != null && list.isArray && index >= 0 && index < list.arraySize && !ContainsChoice(list, value, index);
        }

        static bool ContainsChoice(SerializedProperty list, object value, int skip)
        {
            var count = list.arraySize;
            for (var i = 0; i < count; i++)
            {
                if (i == skip) continue;
                using var item = list.GetArrayElementAtIndex(i);
                var candidate = value ?? (item.propertyType == SerializedPropertyType.String ? string.Empty : null);
                if (DropdownChoices.SameValue(PropertyValues.Get(item), candidate)) return true;
            }
            return false;
        }

        bool addingChoice;

        internal void AddChoice(DropdownChoice choice)
        {
            var dropdown = AddDropdown;
            bool CanAcceptChoice() => panel != null && ChoiceField.CanShowPicker(this) && CanAdd;
            if (addingChoice || !CanAcceptChoice() || dropdown == null) return;
            addingChoice = true;
            try
            {
                var resolver = Context.Resolve(dropdown.ValuesGetter);
                if (!resolver.IsValid || !DropdownSelection.Allows(Context, resolver, dropdown, ElementType, choice, adding: true) ||
                    !CanAcceptChoice()) return;

                var shared = Property.serializedObject;
                var path = Property.propertyPath;
                using var edit = new SerializedObject(Context.Tree.Targets);
                using var list = edit.FindProperty(path);
                if (list == null || !list.isArray || !list.editable || shared.hasModifiedProperties) return;
                var index = list.arraySize;
                if (edit.isEditingMultipleObjects && index >= edit.maxArraySizeForMultiEditing) return;
                if (!StageChoice(list, choice.Value)) return;
                var change = new CollectionChangeInfo(CollectionChangeType.Add, index);
                if (!string.IsNullOrEmpty(Context.Layout.Get<OnCollectionChangedAttribute>()?.Before))
                {
                    NotifyChange(true, change);

                    if (!CanAcceptChoice() || !DropdownSelection.Allows(Context, resolver, dropdown, ElementType, choice, adding: true) ||
                        !CanAcceptChoice()) return;
                    edit.Update();
                    using var current = edit.FindProperty(path);
                    if (current == null || !current.isArray || !current.editable || current.arraySize != index ||
                        !StageChoice(current, choice.Value)) return;
                }
                if (shared.hasModifiedProperties || !edit.ApplyModifiedProperties()) return;
                shared.Update();
                RememberElementValues();
                NotifyChange(false, change);
                if (ShowPaging) page = PageCount(Property.arraySize) - 1;
                Expand();
            }
            finally { addingChoice = false; }
        }

        static bool StageChoice(SerializedProperty list, object value)
        {
            var index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            if (list.arraySize != index + 1) return false;
            using var element = list.GetArrayElementAtIndex(index);
            return PropertyValues.TrySet(element, value);
        }

        void AddElement(object value, bool hasValue)
        {
            var tree = Context.Tree;
            var size = Property.arraySize;
            if (!CanAdd || !CanChangeStructure(size) || size == int.MaxValue || !FitsMultiEditLimit(size + 1)) return;
            if (!hasValue && !string.IsNullOrEmpty(CustomAddFunction))
            {
                if (tree.Targets.Length > 1) return;
                var resolver = Context.Resolve(CustomAddFunction);
                if (!resolver.IsValid)
                {
                    Debug.LogError("BoiledInspector: " + resolver.Error);
                    return;
                }

                var isAction = resolver.ResultType == typeof(void);
                var customChange = new CollectionChangeInfo(CollectionChangeType.Add, Property.arraySize);
                if (isAction) NotifyCustomChange(true, customChange);
                if (!CanChangeStructure(size)) return;
                tree.BeginDirectChange("Add Element");
                if (!isAction) value = Context.Evaluate(resolver);
                else Context.Evaluate(resolver);
                if (isAction) CompleteCustomChange(customChange);
                else tree.EndDirectChange();

                if (isAction)
                {
                    Expand();
                    return;
                }

                hasValue = true;
            }

            if (!CanChangeStructure(size) || (hasValue && !PropertyValues.CanAssign(ElementType, value))) return;
            var change = new CollectionChangeInfo(CollectionChangeType.Add, size);
            NotifyChange(true, change);
            if (!CanChangeStructure(size)) return;

            using var edit = OpenStructureEdit();
            using var list = edit.FindProperty(Property.propertyPath);
            if (list == null || !list.isArray || !list.editable || list.arraySize != size) return;
            list.InsertArrayElementAtIndex(size);
            if (list.arraySize != size + 1) return;
            using var element = list.GetArrayElementAtIndex(size);
            if (hasValue)
            {
                if (!PropertyValues.TrySet(element, value)) return;
            }
            else if (!AddCopiesLastElement) PropertyValues.Reset(element, ElementType);
            if (Property.serializedObject.hasModifiedProperties || !edit.ApplyModifiedProperties()) return;
            Property.serializedObject.Update();
            RememberElementValues();
            NotifyChange(false, change);

            if (ShowPaging) page = PageCount(Property.arraySize) - 1;
            Expand();
        }

        void NotifyChanged(bool before)
        {
            var attribute = Context.Layout.Get<OnCollectionChangedAttribute>();
            var source = before ? attribute?.Before : attribute?.After;
            if (string.IsNullOrEmpty(source)) return;

            var resolver = Context.Resolve(source);
            if (!resolver.IsValid)
            {
                Debug.LogError("BoiledInspector: " + resolver.Error);
                return;
            }

            var tree = Context.Tree;
            Undo.RecordObjects(tree.Targets, "Collection Changed");
            for (var i = 0; i < tree.Targets.Length; i++)
            {
                try
                {
                    Context.Evaluate(resolver, i);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }

            tree.EndDirectChange();
        }

        void Expand()
        {
            if (!expanded && foldout != null) foldout.value = true;
            else Sync();
        }

        protected void RemoveElement(int index)
        {
            var size = Property.arraySize;
            if (!CanRemove || index < 0 || index >= size || !CanChangeStructure(size) || !CanDeleteTogether()) return;
            if (!string.IsNullOrEmpty(CustomRemoveIndexFunction))
            {
                var resolver = Context.Resolve(CustomRemoveIndexFunction);
                if (!resolver.IsValid)
                {
                    Debug.LogError("BoiledInspector: " + resolver.Error);
                    return;
                }

                var tree = Context.Tree;
                var customChange = new CollectionChangeInfo(CollectionChangeType.Remove, index);
                if (!PrepareIndexedChange(customChange, size, true)) return;
                tree.BeginDirectChange("Remove Element");
                for (var i = 0; i < tree.Targets.Length; i++)
                {
                    resolver.Invoke(Context.Scope.Owner.Get(i), Context.Value.Get(i), tree.Targets[i], index);
                }

                CompleteCustomChange(customChange);
                Sync();
                return;
            }

            if (!string.IsNullOrEmpty(CustomRemoveElementFunction))
            {
                var resolver = Resolver.Get(CustomRemoveElementFunction, Context.Scope.OwnerType, ElementType);
                if (!resolver.IsValid)
                {
                    Debug.LogError("BoiledInspector: " + resolver.Error);
                    return;
                }

                var tree = Context.Tree;
                var customChange = new CollectionChangeInfo(CollectionChangeType.Remove, index);
                if (!PrepareIndexedChange(customChange, size, true)) return;
                tree.BeginDirectChange("Remove Element");
                for (var i = 0; i < tree.Targets.Length; i++)
                {
                    var element = new ElementValueNode(Context.Value, ElementType, index).Get(i);
                    resolver.Invoke(Context.Scope.Owner.Get(i), element, tree.Targets[i], index);
                }

                CompleteCustomChange(customChange);
                Sync();
                return;
            }

            var change = new CollectionChangeInfo(CollectionChangeType.Remove, index);
            if (!PrepareIndexedChange(change, size)) return;
            var serializedObject = Property.serializedObject;
            serializedObject.Update();
            Property.DeleteArrayElementAtIndex(index);
            if (!serializedObject.ApplyModifiedProperties() || Property.arraySize != size - 1) return;
            RememberElementValues();
            RemapSelection(change);
            NotifyChange(false, change);
            Sync();
        }

        protected void Move(int from, int to)
        {
            var size = Property.arraySize;
            if (from == to || from < 0 || from >= size || to < 0 || to >= size || IsFiltering || !CanChangeStructure(size)) return;
            var change = new CollectionChangeInfo(CollectionChangeType.Move, to, from);
            if (!PrepareIndexedChange(change, size)) return;
            var serializedObject = Property.serializedObject;
            serializedObject.Update();
            if (!Property.MoveArrayElement(from, to) || !serializedObject.ApplyModifiedProperties()) return;
            RememberElementValues();
            RemapSelection(change);
            NotifyChange(false, change);

            ForceRebuild();
        }

        protected void AddRowChrome(VisualElement row, int index, int firstIndexOnPage, bool grip, bool gripEnabled, bool remove)
        {

            if (grip && !gripEnabled) row.AddToClassList(RowChrome.GripSpaceClass);
            grip &= gripEnabled;
            if (!grip && !remove) return;
            if (grip) row.AddToClassList(RowChrome.GripClass);
            if (remove) row.AddToClassList(RowChrome.RemoveClass);
            row.generateVisualContent += RowChrome.PaintRow;

            var reached = false;

            void Reach()
            {
                if (reached || !Context.Tree.CanResume(row)) return;
                reached = true;
                WorkCounters.RowsReached++;
                row.generateVisualContent -= RowChrome.PaintRow;
                if (grip)
                {
                    row.RemoveFromClassList(RowChrome.GripClass);
                    var handle = new RowChrome.Grip();
                    row.Insert(0, handle);
                    MakeDraggable(handle, row, index, firstIndexOnPage);
                    if (Context.Tree.Targets.Length > 1)
                        Context.Tree.AddUpdater(handle, () => handle.SetEnabled(!mixedSizes));
                }

                if (remove)
                {
                    row.RemoveFromClassList(RowChrome.RemoveClass);
                    var mark = new RowChrome.RemoveMark(() =>
                    {
                        if (Body.Contains(row)) RemoveElement(index);
                    });
                    row.Add(mark);
                    if (Context.Tree.Targets.Length > 1)
                        Context.Tree.AddUpdater(mark, () =>
                        {
                            mark.SetEnabled(!mixedSizes && !mixedDeletion);
                            mark.tooltip = mixedSizes || mixedDeletion ? "Select matching lists to remove a row." : "Remove";
                        });
                }

                row.MarkDirtyRepaint();
            }

            row.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (Context.Tree.IsScrolling) Context.Tree.DeferHoverActivation(row, Reach);
                else Reach();
            });
            row.RegisterCallback<FocusInEvent>(_ => Reach());
        }

        protected void MakeDraggable(VisualElement handle, VisualElement row, int index, int firstIndexOnPage)
        {
            if (listOptions?.ReorderMode == ListReorderMode.Animated)
            {
                MakeAnimatedDraggable(handle, row, index, firstIndexOnPage);
                return;
            }
            var dragging = false;
            var target = index;
            var startSize = 0;
            uint[] startHashes = null;
            VisualElement indicator = null;

            handle.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0 || dragging) return;
                if (!Body.Contains(row) || rows == null || !Context.Tree.CanResume(row)) return;
                startSize = Property.arraySize;
                startHashes = CanChangeStructure(startSize) ? ReadCollectionHashes(startSize) : null;
                if (startHashes == null) return;
                dragging = true;
                target = index;
                handle.CapturePointer(evt.pointerId);
                row.AddToClassList("ki-collection__row--dragging");
                indicator = new VisualElement { pickingMode = PickingMode.Ignore };
                indicator.AddToClassList("ki-collection__drop-indicator");
                Body.Add(indicator);
                evt.StopPropagation();
            });

            handle.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!dragging) return;
                var pointerY = evt.position.y;
                var rows = Rows();
                var slot = rows.Count;
                for (var i = 0; i < rows.Count; i++)
                {
                    if (pointerY >= rows[i].worldBound.center.y) continue;
                    slot = i;
                    break;
                }

                var local = slot < rows.Count ? rows[slot].worldBound.yMin : rows[rows.Count - 1].worldBound.yMax;
                slot = this.rows.PageSlot(slot, pointerY, ref local);
                if (slot < 0)
                {
                    indicator.style.display = DisplayStyle.None;
                    target = index;
                    return;
                }

                indicator.style.display = DisplayStyle.Flex;
                indicator.style.top = local - Body.worldBound.yMin - 1f;
                var localIndex = index - firstIndexOnPage;
                target = firstIndexOnPage + (slot > localIndex ? slot - 1 : slot);
            });

            void End(bool commit)
            {
                if (!dragging) return;
                dragging = false;
                row.RemoveFromClassList("ki-collection__row--dragging");
                indicator?.RemoveFromHierarchy();
                indicator = null;
                var hashes = startHashes;
                startHashes = null;
                if (commit && index != target && CollectionStillMatches(startSize, hashes)) Move(index, target);
            }

            handle.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!dragging) return;

                End(Body.Contains(row) && rows != null && !rows.IsPendingDrop(evt.position.y));
                handle.ReleasePointer(evt.pointerId);
            });
            handle.RegisterCallback<PointerCaptureOutEvent>(_ => End(false));
            handle.RegisterCallback<PointerCancelEvent>(_ => End(false));
            handle.RegisterCallback<DetachFromPanelEvent>(_ => End(false));
        }
    }

    internal sealed class ListElement : CollectionElement
    {
        readonly bool draggable;
        readonly bool showIndexLabels;
        readonly Resolver beginElementGui;
        readonly Resolver endElementGui;
        readonly Resolver elementColor;
        readonly Resolver elementLabel;

        public ListElement(MemberContext context, Type elementType) : base(context, elementType)
        {
            AddToClassList("ki-list");
            var settings = context.Layout.Get<ListDrawerSettingsAttribute>();
            draggable = true;
            if (settings != null)
            {
                IsReadOnly = settings.IsReadOnly;
                HideAddButton = settings.HideAddButton;
                HideRemoveButton = settings.HideRemoveButton;
                ShowPaging = settings.ShowPaging;
                ShowFoldout = settings.ShowFoldout;
                ShowItemCount = settings.ShowItemCount;
                StartExpanded = settings.Expanded;
                AddCopiesLastElement = settings.AddCopiesLastElement;
                ItemsPerPage = settings.NumberOfItemsPerPage;
                CustomAddFunction = settings.CustomAddFunction;
                CustomRemoveIndexFunction = settings.CustomRemoveIndexFunction;
                CustomRemoveElementFunction = settings.CustomRemoveElementFunction;
                OnTitleBarGUI = settings.OnTitleBarGUI;
                draggable = settings.DraggableItems && !settings.IsReadOnly;
                showIndexLabels = settings.ShowIndexLabels;
                beginElementGui = ResolveOptional(settings.OnBeginListElementGUI);
                endElementGui = ResolveOptional(settings.OnEndListElementGUI);
                elementColor = ResolveOptional(settings.ElementColor);
                if (!string.IsNullOrEmpty(settings.ListElementLabelName))
                {
                    var resolver = Resolver.Get(settings.ListElementLabelName, elementType, null);
                    if (resolver.IsValid) elementLabel = resolver;
                    else context.ReportError(resolver.Error);
                }
            }

            ConfigureListOptions(settings);
#if !UNITY_6000_3_OR_NEWER
            if (draggable && settings?.ReorderMode == ListReorderMode.Animated)
                Body.usageHints |= UsageHints.GroupTransform;
#endif
            Initialize();
        }

        static Action<string> FindLabelSetter(VisualElement element)
        {
            switch (element)
            {
                case UnityEditor.UIElements.PropertyField field: return text => field.label = text;
                case Foldout foldout: return text => foldout.text = text;
                case InlineRow row: return text => row.label = text;
                case ILabeled labeled: return labeled.SetLabel;
                default: return null;
            }
        }

        Resolver ResolveOptional(string source)
        {
            if (string.IsNullOrEmpty(source)) return null;
            var resolver = Context.Resolve(source);
            if (resolver.IsValid) return resolver;
            Context.ReportError(resolver.Error);
            return null;
        }

        object EvaluateAt(Resolver resolver, int index)
        {
            return resolver.Invoke(Context.Scope.Owner.Get(0), Context.Value.Get(0), Context.Tree.Targets[0], index);
        }

        protected override VisualElement BuildRow(int i, int from)
        {
            var index = i;
            var row = new VisualElement();
            row.AddToClassList("ki-collection__row");
            row.AddToClassList("ki-list__row");

            var column = new VisualElement();
            column.AddToClassList("ki-list__content");
            row.Add(column);
            ApplyListRowOptions(row, column, index, from);

            if (beginElementGui != null) column.Add(ImguiHost.Create(Context.Tree, () => EvaluateAt(beginElementGui, index)));

            var hasLabel = showIndexLabels || elementLabel != null;
            var elementProperty = Property.GetArrayElementAtIndex(i);
            var element = InspectorBuilder.BuildElement(Context, elementProperty, ElementType, i, hasLabel ? i.ToString() : null);
            column.Add(element);
            if (elementProperty.propertyType == SerializedPropertyType.Generic || beginElementGui != null || endElementGui != null)
                row.AddToClassList("ki-list__row--complex");

            if (elementLabel != null && FindLabelSetter(element) != null)
            {
                var setLabel = FindLabelSetter(element);
                var node = new ElementValueNode(Context.Value, ElementType, index);
                string shown = null;
                Context.Tree.AddUpdater(element, () =>
                {
                    var instance = node.Get(0);
                    if (instance == null) return;
                    var text = elementLabel.Invoke(instance, instance, Context.Tree.Targets[0], index)?.ToString() ?? string.Empty;
                    if (text == shown) return;
                    shown = text;
                    setLabel(text);
                });
            }

            if (endElementGui != null) column.Add(ImguiHost.Create(Context.Tree, () => EvaluateAt(endElementGui, index)));

            var canDrag = draggable && !IsFiltering;
            AddRowChrome(row, index, from, canDrag, canDrag, CanRemove);

            if (elementColor != null)
            {
                Context.Tree.AddUpdater(row, () =>
                {
                    if (EvaluateAt(elementColor, index) is Color color) row.style.backgroundColor = color;
                });
            }

            return row;
        }
    }
}
