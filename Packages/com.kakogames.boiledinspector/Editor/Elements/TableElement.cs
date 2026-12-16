using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class TableElement : CollectionElement
    {
        const float DefaultColumnWidth = 80f;
        const float MinColumnWidth = 24f;
        const float HandleWidth = 16f;

        bool CanReorder => !IsReadOnly;

        const float ButtonColumnWidth = 22f;

        readonly struct Column
        {
            public readonly MemberLayout Member;
            public readonly string Title;
            public readonly string Tooltip;
            public readonly float Width;
            public readonly bool Resizable;

            public readonly bool Light;

            public Column(MemberLayout member, string title, string tooltip, float width, bool resizable)
            {
                Member = member;
                Title = title;
                Tooltip = tooltip;
                Width = width;
                Resizable = resizable;
                Light = LightCell.Supports(member);
            }
        }

        static readonly Regex ArrayIndex = new Regex(@"\.Array\.data\[[0-9]+\]", RegexOptions.CultureInvariant);

        readonly List<Column> columns = new List<Column>();
        readonly bool showIndexLabels;
        readonly string nestedWidthPrefix;
        float[] columnWidths;
        bool[] columnPinned;
        VisualElement[] headCells;
        string[] columnTitles;

        public void SetColumnTitles(params string[] titles)
        {
            columnTitles = titles;
            ForceRebuild();
        }

        readonly bool guardDelayedIntegers;
        readonly int initialTableDisplayStamp;

        public TableElement(MemberContext context, Type elementType) : base(context, elementType)
        {
            var targets = context.Tree.Targets;
            guardDelayedIntegers = context.Layout.Get<TableListAttribute>()?.GuardDelayedIntegers == true &&
                targets.Length == 1 && targets[0] is ScriptableObject;
            if (guardDelayedIntegers) initialTableDisplayStamp = EditorUtility.GetDirtyCount(targets[0]);
            AddToClassList("ki-table");
            var settings = context.Layout.Get<TableListAttribute>();
            IsReadOnly = settings.IsReadOnly;
            ShowFoldout = !settings.AlwaysExpanded;
            ShowPaging = settings.ShowPaging;
            ItemsPerPage = settings.NumberOfItemsPerPage;
            showIndexLabels = settings.ShowIndexLabels;
            HideHeader = settings.HideToolbar;

            var listSettings = context.Layout.Get<ListDrawerSettingsAttribute>();
            if (listSettings != null)
            {
                IsReadOnly |= listSettings.IsReadOnly;
                HideAddButton = listSettings.HideAddButton;
                HideRemoveButton = listSettings.HideRemoveButton;
                AddCopiesLastElement = listSettings.AddCopiesLastElement;
                CustomAddFunction = listSettings.CustomAddFunction;
                CustomRemoveIndexFunction = listSettings.CustomRemoveIndexFunction;
                CustomRemoveElementFunction = listSettings.CustomRemoveElementFunction;
                OnTitleBarGUI = listSettings.OnTitleBarGUI;
            }

            var path = Property.propertyPath;
            if (path != context.Layout.Name)
            {
                var layoutPath = ArrayIndex.Replace(path, ".Array.data[]");
                var root = context.Tree.TargetType;
                var owner = context.Scope.OwnerType;
                nestedWidthPrefix = "tablecol-path:v1:" + KeyPart(root.Assembly.GetName().Name) + KeyPart(root.FullName) +
                    KeyPart(owner.Assembly.GetName().Name) + KeyPart(owner.FullName) + KeyPart(layoutPath);
            }

            CollectColumns(TypeLayout.Get(elementType).Root);
            InitColumnWidths();
            Initialize();
        }

        internal float UniformRowHeight
        {
            get
            {
                if (!Context.Tree.UseLightFields || !Context.Tree.IsProgressive || Context.Tree.Targets.Length != 1) return 0f;
                if (ShowPaging || IsFiltering || showIndexLabels || !ElementType.IsValueType || columns.Count == 0) return 0f;
                if (Context.Layout.Has<ListDrawerSettingsAttribute>()) return 0f;
                foreach (var column in columns)
                {
                    if (!column.Light || column.Member.Member.IsDefined(typeof(NonSerializedAttribute), false)) return 0f;
                }

                return 22f;
            }
        }

        void InitColumnWidths()
        {
            columnWidths = new float[columns.Count];
            columnPinned = new bool[columns.Count];
            for (var c = 0; c < columns.Count; c++)
            {
                var saved = columns[c].Resizable ? ReadColumnWidth(c) : 0;
                if (saved > 0)
                {
                    columnWidths[c] = Mathf.Max(MinColumnWidth, saved);
                    columnPinned[c] = true;
                }
                else
                {
                    columnWidths[c] = columns[c].Width;
                }
            }
        }

        string LegacyColumnWidthKey(int columnIndex) => Context.Scope.StateKey("tablecol:" + Context.Layout.Name + ":" + columns[columnIndex].Member.Name);

        string ColumnWidthKey(int columnIndex) => nestedWidthPrefix == null ? LegacyColumnWidthKey(columnIndex) :
            nestedWidthPrefix + KeyPart(columns[columnIndex].Member.Name);

        static string KeyPart(string value) => (value?.Length ?? 0).ToString(CultureInfo.InvariantCulture) + ":" + value;

        int ReadColumnWidth(int columnIndex)
        {
            var state = BoiledInspectorState.instance;
            var width = state.GetInt(ColumnWidthKey(columnIndex), -1);

            return width < 0 && nestedWidthPrefix != null ? state.GetInt(LegacyColumnWidthKey(columnIndex), 0) : width;
        }

        internal void ResizeColumn(int columnIndex, float width, bool persist = true)
        {
            if (columnIndex < 0 || columnIndex >= columns.Count || !columns[columnIndex].Resizable) return;
            width = Mathf.Max(MinColumnWidth, width);
            columnWidths[columnIndex] = width;
            columnPinned[columnIndex] = true;
            ApplyColumnWidthToVisuals(columnIndex);
            if (persist) BoiledInspectorState.instance.SetInt(ColumnWidthKey(columnIndex), Mathf.RoundToInt(width));
        }

        internal void ResetColumnWidth(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= columns.Count || !columns[columnIndex].Resizable) return;
            columnWidths[columnIndex] = columns[columnIndex].Width;
            columnPinned[columnIndex] = false;
            ApplyColumnWidthToVisuals(columnIndex);
            BoiledInspectorState.instance.SetInt(ColumnWidthKey(columnIndex), 0);
        }

        void ApplyColumnWidthToVisuals(int columnIndex)
        {
            if (headCells != null && columnIndex < headCells.Length && headCells[columnIndex] != null)
                SizeCell(headCells[columnIndex], columnIndex);

            foreach (var row in Rows()) SizeRowCell(row, columnIndex);
        }

        void SizeRowCell(VisualElement row, int columnIndex)
        {
            if (!row.ClassListContains("ki-table__row")) return;
            var offset = (showIndexLabels ? 1 : 0) + (row.childCount > 0 && row[0] is RowChrome.Grip ? 1 : 0);
            var cellIndex = offset + columnIndex;
            if (cellIndex < 0 || cellIndex >= row.childCount) return;
            var cell = row[cellIndex];
            SizeCell(cell, columnIndex, cell is LightCell ? LightCellInset : 0f);
        }

        void CollectColumns(List<LayoutNode> nodes)
        {
            foreach (var node in nodes)
            {
                if (node is GroupNode group)
                {
                    CollectColumns(group.Children);
                    continue;
                }

                var member = ((MemberNode)node).Member;
                if (member.Has<HideInTablesAttribute>() || member.Has<HideInInspector>()) continue;
                if (member.Kind == MemberKind.Method && !member.Has<ButtonAttribute>()) continue;

                if (member.Kind != MemberKind.Method && !member.Has<ShowInInspectorAttribute>() && !IsSerialized(member)) continue;

                var width = member.Get<TableColumnWidthAttribute>();
                var label = member.Get<LabelTextAttribute>();
                var title = string.IsNullOrEmpty(label?.Text) ? ObjectNames.NicifyVariableName(member.Name)
                    : Expressions.Resolver.IsDynamicText(label.Text) ? label.Text : MemberContext.FormatLabel(label, label.Text);
                var tooltip = member.Get<TooltipAttribute>()?.tooltip ?? member.Get<PropertyTooltipAttribute>()?.Tooltip;
                columns.Add(new Column(member, member.Kind == MemberKind.Method ? string.Empty : title, tooltip, width?.Width ?? DefaultColumnWidth, width?.Resizable ?? true));
            }
        }

        static bool IsSerialized(MemberLayout member)
        {
            return member.Kind == MemberKind.Field && member.Member is System.Reflection.FieldInfo field && !field.IsStatic &&
                   (field.IsPublic || field.IsDefined(typeof(SerializeField), false) || field.IsDefined(typeof(SerializeReference), false));
        }

        void SizeCell(VisualElement cell, int columnIndex, float inset = 0f)
        {

            cell.style.flexBasis = columnWidths[columnIndex] - inset;
            var fixedWidth = !columns[columnIndex].Resizable || columnPinned[columnIndex];
            cell.EnableInClassList("ki-table__fixed", fixedWidth);
            cell.EnableInClassList("ki-table__grow", !fixedWidth);
        }

        static VisualElement FixedCell(float width)
        {
            var cell = new VisualElement();
            cell.AddToClassList("ki-table__cell");
            cell.style.width = width;
            cell.style.flexGrow = 0f;
            cell.style.flexShrink = 0f;
            return cell;
        }

        protected override void ClearRows()
        {
            lightRows.Clear();
            base.ClearRows();
        }

        protected override void BuildHead()
        {
            var head = new VisualElement();
            head.AddToClassList("ki-table__head");
            if (CanReorder) head.Add(FixedCell(HandleWidth));
            if (showIndexLabels) head.Add(FixedCell(28f));
            headCells = new VisualElement[columns.Count];
            var headColumnCount = 0;
            for (var c = 0; c < columns.Count; c++)
            {
                var column = columns[c];
                var title = columnTitles != null && c < columnTitles.Length && columnTitles[c] != null ? columnTitles[c] : column.Title;
                var cell = new Label(title) { tooltip = column.Tooltip };
                cell.AddToClassList("ki-table__cell");
                cell.AddToClassList("ki-table__head-cell");
                SizeCell(cell, c);
                headCells[c] = cell;
                head.Add(cell);
            }

            if (CanRemove) head.Add(FixedCell(ButtonColumnWidth));
            headColumnCount = head.childCount;
            Body.Add(head);

            var handles = new List<(int ColumnIndex, VisualElement Handle)>();
            for (var c = 0; c < columns.Count; c++)
            {
                if (!columns[c].Resizable) continue;
                var columnIndex = c;
                var handle = new VisualElement { tooltip = "Drag to resize column (double-click to reset)" };
                handle.AddToClassList("ki-table__resize-handle");
                AttachColumnResize(handle, columnIndex);
                head.Add(handle);
                handles.Add((columnIndex, handle));
            }

            head.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                for (var i = 0; i < handles.Count; i++)
                {
                    var (col, handle) = handles[i];
                    handle.style.left = headCells[col].layout.xMax - 3f;
                }
            });
        }

        void AttachColumnResize(VisualElement handle, int columnIndex)
        {
            var dragging = false;
            var startX = 0f;
            var startWidth = 0f;

            handle.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                if (evt.clickCount >= 2)
                {
                    ResetColumnWidth(columnIndex);
                    evt.StopPropagation();
                    return;
                }

                dragging = true;
                startX = evt.position.x;
                startWidth = headCells[columnIndex].layout.width;
                if (float.IsNaN(startWidth) || startWidth <= 0f) startWidth = columnWidths[columnIndex];
                handle.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });

            handle.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!dragging) return;
                ResizeColumn(columnIndex, startWidth + (evt.position.x - startX), false);
            });

            void Finish(bool save)
            {
                if (!dragging) return;
                dragging = false;
                if (save) BoiledInspectorState.instance.SetInt(ColumnWidthKey(columnIndex), Mathf.RoundToInt(columnWidths[columnIndex]));
            }

            handle.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!dragging) return;
                handle.ReleasePointer(evt.pointerId);
                Finish(true);
            });
            handle.RegisterCallback<PointerCaptureOutEvent>(_ => Finish(true));
        }

        const float LightCellInset = 3f;

        VisualElement MakeCell(int columnIndex, in BuildScope scope)
        {
            var cell = new VisualElement();
            cell.AddToClassList("ki-table__cell");
            SizeCell(cell, columnIndex);
            var cellScope = scope;
            if (cellScope.GuardDelayedIntegers)
                cellScope.GuardedTableColumnName = columnTitles != null && columnIndex < columnTitles.Length &&
                    columnTitles[columnIndex] != null ? columnTitles[columnIndex] : columns[columnIndex].Title;
            var content = InspectorBuilder.BuildMember(columns[columnIndex].Member, cellScope);
            if (content != null) cell.Add(content);
            return cell;
        }

        readonly List<List<(int ColumnIndex, LightCell Light)>> lightRows = new List<List<(int, LightCell)>>();
        bool refreshRegistered;

        void ActivateOnDemand(VisualElement row, List<(int ColumnIndex, LightCell Light)> lights, BuildScope scope)
        {
            void Activate(LightCell focused)
            {
                if (lights.Count == 0 || lights[0].Light.parent != row || !Context.Tree.CanResume(row)) return;
                WorkCounters.StandInsMadeReal += lights.Count;
                foreach (var (columnIndex, light) in lights)
                {
                    var cell = MakeCell(columnIndex, scope);
                    row.Insert(row.IndexOf(light), cell);
                    light.RemoveFromHierarchy();
                    cell.Bind(Property.serializedObject);

                    if (light == focused) cell.schedule.Execute(() => cell.Q(className: "unity-base-field")?.Focus());
                }

                lights.Clear();
            }

            row.RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (Context.Tree.IsScrolling) Context.Tree.DeferHoverActivation(row, () => Activate(null));
                else Activate(null);
            });
            row.RegisterCallback<FocusInEvent>(evt => Activate(evt.target as LightCell));

            row.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                foreach (var (_, light) in lights) light.FitToBox();
            });

            lightRows.Add(lights);
            if (refreshRegistered) return;
            refreshRegistered = true;

            Context.Tree.AddUpdater(this, RefreshLightRows);
        }

        int refreshedVersion = -1;

        void RefreshLightRows()
        {
            var version = Context.Tree.DataVersion;
            if (version == refreshedVersion) return;
            refreshedVersion = version;
            for (var i = lightRows.Count - 1; i >= 0; i--)
            {
                var lights = lightRows[i];

                if (lights.Count == 0 || lights[0].Light.panel == null && lights[0].Light.parent == null)
                {
                    lightRows.RemoveAt(i);
                    continue;
                }

                foreach (var (_, light) in lights) light.Refresh();
            }
        }

        protected override VisualElement BuildRow(int i, int from)
        {
            var row = new VisualElement();
            row.AddToClassList("ki-collection__row");
            row.AddToClassList("ki-table__row");
            if ((i - from) % 2 == 1) row.AddToClassList("ki-collection__row--alternate");

            if (showIndexLabels)
            {
                var indexCell = FixedCell(28f);
                var indexLabel = new Label(i.ToString());
                indexLabel.AddToClassList("ki-list__index");
                indexCell.Add(indexLabel);
                row.Add(indexCell);
            }

            var scope = Context.Scope;
            scope.Owner = new ElementValueNode(Context.Value, ElementType, i);
            scope.OwnerType = ElementType;
            scope.Parent = Property.GetArrayElementAtIndex(i);
            scope.ListIndex = i;
            scope.HideLabels = true;
            scope.GuardDelayedIntegers = guardDelayedIntegers;
            scope.TableDisplayStamp = initialTableDisplayStamp;
            scope.LabelMode = LabelMode.Aligned;

            Context.Tree.SpendUnit();
            List<(int ColumnIndex, LightCell Light)> lights = null;
            for (var c = 0; c < columns.Count; c++)
            {
                var column = columns[c];
                LightCell light = null;
                if (column.Light)
                {
                    var cellProperty = scope.Parent.FindPropertyRelative(column.Member.Name);
                    if (cellProperty != null) light = LightCell.TryCreate(cellProperty);
                }

                if (light != null)
                {
                    SizeCell(light, c, LightCellInset);
                    row.Add(light);
                    lights ??= new List<(int, LightCell)>(columns.Count);
                    lights.Add((c, light));
                }
                else row.Add(MakeCell(c, scope));
            }

            if (lights != null) ActivateOnDemand(row, lights, scope);

            AddRowChrome(row, i, from, CanReorder, !IsFiltering, CanRemove);

            return row;
        }
    }
}
