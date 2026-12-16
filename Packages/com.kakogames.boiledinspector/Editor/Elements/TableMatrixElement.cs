using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class TableMatrixElement
    {

        const int MaxInlineCells = 256;
        const int PageColumns = 8;
        const int PageRows = 20;

        public static bool IsMatrixType(Type type)
        {
            if (type == null) return false;
            if (type.IsArray && type.GetArrayRank() == 2) return true;
            if (type.IsArray && type.GetArrayRank() == 1 && type.GetElementType().IsArray && type.GetElementType().GetArrayRank() == 1) return true;
            return false;
        }

        internal sealed class View : VisualElement
        {
            internal readonly VisualElement Grid = new VisualElement();
            internal VisualElement Accessories;
        }

        sealed class Pager : VisualElement
        {
            readonly string axis;
            readonly int pageSize;
            readonly Label range;
            readonly Label totalLabel;
            readonly IntegerField input;
            readonly Button previous;
            readonly Button forward;
            readonly Action<int> select;
            int page;
            int pages;

            public Pager(string axis, string name, int pageSize, Action<int> select)
            {
                this.axis = axis;
                this.pageSize = pageSize;
                this.select = select;
                style.flexDirection = FlexDirection.Row;
                style.alignItems = Align.Center;
                range = new Label();
                range.style.flexGrow = 1;
                input = new IntegerField { name = name, isDelayed = true, tooltip = "Go to page" };
                input.style.width = 52;
                previous = new Button(() => Turn(page)) { text = "‹", tooltip = "Previous page" };
                forward = new Button(() => Turn(page + 2)) { text = "›", tooltip = "Next page" };
                totalLabel = new Label();
                input.RegisterValueChangedCallback(evt => Turn(evt.newValue));
                Add(range);
                Add(previous);
                Add(input);
                Add(totalLabel);
                Add(forward);
            }

            public void Refresh(int current, int total)
            {
                page = current;
                pages = 1 + (total - 1) / pageSize;
                var first = page * pageSize;
                range.text = $"{axis} {first}–{first + Math.Min(total - first, pageSize) - 1}";
                totalLabel.text = $"/ {pages}";
                input.SetValueWithoutNotify(page + 1);
                previous.SetEnabled(page > 0);
                forward.SetEnabled(page + 1 < pages);
            }

            void Turn(int requested)
            {
                if (pages <= 1 || !Decorators.IsAvailableForInput(input))
                {
                    input.SetValueWithoutNotify(page + 1);
                    return;
                }

                var next = Math.Max(1, Math.Min(pages, requested)) - 1;
                input.SetValueWithoutNotify(next + 1);
                if (next == page) return;
                var focused = focusController?.focusedElement;
                select(next);
                if ((focused == previous && !previous.enabledInHierarchy || focused == forward && !forward.enabledInHierarchy)
                    && input.panel != null && input.enabledInHierarchy) input.Focus();
            }
        }

        public static VisualElement Create(MemberContext context, TableMatrixAttribute attribute)
        {
            var valueType = context.Layout.ValueType;
            var isRectArray = valueType.IsArray && valueType.GetArrayRank() == 2;
            var elementType = isRectArray ? valueType.GetElementType() : valueType.GetElementType().GetElementType();
            var customDrawer = FindDrawMethod(context.Scope.OwnerType, attribute.DrawElementMethod, elementType);

            var box = new View();
            box.AddToClassList("ki-collection");
            box.AddToClassList("ki-matrix");

            var header = new VisualElement();
            header.AddToClassList("ki-collection__header");
            var title = new Label(context.Label ?? context.DisplayName) { tooltip = context.Tooltip };
            title.AddToClassList("ki-collection__title");
            header.Add(title);

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1f;
            header.Add(spacer);

            var countLabel = new Label();
            countLabel.AddToClassList("ki-collection__count");
            header.Add(countLabel);
            box.Add(header);

            var body = new VisualElement();
            body.AddToClassList("ki-collection__body");
            body.AddToClassList("ki-matrix__body");
            box.Add(body);

            object builtMatrix = null;
            var builtCols = -1;
            var builtRows = -1;
            var columnPage = 0;
            var rowPage = 0;
            var cells = new List<MatrixCell>();
            var matrices = new Array[context.Value.WritesToTargets ? Math.Max(1, context.Tree.Targets.Length) : 1];
            var protectMixed = customDrawer != null || ReflectedField.IsCompositeEdit(elementType);

            void Write(MatrixCell target, object updated)
            {
                if (!target.CanCommit(context, updated))
                {
                    context.Tree.Refresh();

                    if (target.Field != null && target.Element.panel != null) target.Refresh(matrices);
                    return;
                }

                ReflectedWrites.ForEachTarget(context, "Edit Matrix Cell", i => target.Set(i, updated));
            }

            void PageChanged()
            {
                builtCols = -1;
                context.Tree.Refresh();
            }

            Pager columns = null;
            Pager rowsPager = null;
            body.Add(box.Grid);

            void Rebuild(object matrix, int cols, int rows)
            {
                builtMatrix = matrix;
                builtCols = cols;
                builtRows = rows;
                cells.Clear();
                box.Grid.Clear();
                var paged = (long)cols * rows > MaxInlineCells;
                columnPage = paged ? Math.Min(columnPage, (cols - 1) / PageColumns) : 0;
                rowPage = paged ? Math.Min(rowPage, (rows - 1) / PageRows) : 0;
                if (paged && cols > PageColumns)
                {
                    columns ??= new Pager("Columns", "ki-matrix-columns-page", PageColumns, next =>
                    {
                        columnPage = next;
                        PageChanged();
                    });
                    if (columns.parent == null) body.Insert(0, columns);
                    columns.Refresh(columnPage, cols);
                }
                else columns?.RemoveFromHierarchy();

                if (paged && rows > PageRows)
                {
                    rowsPager ??= new Pager("Rows", "ki-matrix-rows-page", PageRows, next =>
                    {
                        rowPage = next;
                        PageChanged();
                    });
                    if (rowsPager.parent == null) body.Insert(columns?.parent != null ? 1 : 0, rowsPager);
                    rowsPager.Refresh(rowPage, rows);
                }
                else rowsPager?.RemoveFromHierarchy();

                if (matrix == null)
                {
                    var empty = new Label("null");
                    empty.AddToClassList("ki-matrix__empty");
                    box.Grid.Add(empty);
                    return;
                }

                if (cols == 0 || rows == 0)
                {
                    var empty = new Label("Empty (0 × 0)");
                    empty.AddToClassList("ki-matrix__empty");
                    box.Grid.Add(empty);
                    return;
                }

                var firstCol = 0;
                var firstRow = 0;
                var lastCol = cols;
                var lastRow = rows;
                if (paged)
                {
                    firstCol = columnPage * PageColumns;
                    firstRow = rowPage * PageRows;
                    lastCol = firstCol + Math.Min(cols - firstCol, PageColumns);
                    lastRow = firstRow + Math.Min(rows - firstRow, PageRows);
                }

                var hasRowIndices = !attribute.HideRowIndices;
                var hasColIndices = !attribute.HideColumnIndices;
                var hasHorizTitle = !string.IsNullOrEmpty(attribute.HorizontalTitle);
                var hasVertTitle = !string.IsNullOrEmpty(attribute.VerticalTitle);

                var gridHost = new VisualElement();
                gridHost.AddToClassList("ki-matrix__host");

                if (hasVertTitle)
                {
                    var vTitle = new Label(context.ResolveText(attribute.VerticalTitle));
                    vTitle.AddToClassList("ki-matrix__vtitle");
                    gridHost.Add(vTitle);
                }

                var table = new VisualElement();
                table.AddToClassList("ki-matrix__grid");
                gridHost.Add(table);
                box.Grid.Add(gridHost);

                if (hasHorizTitle)
                {
                    var hTitle = new Label(context.ResolveText(attribute.HorizontalTitle));
                    hTitle.AddToClassList("ki-matrix__htitle");
                    table.Add(hTitle);
                }

                if (hasColIndices)
                {
                    var headRow = new VisualElement();
                    headRow.AddToClassList("ki-matrix__row");
                    headRow.AddToClassList("ki-matrix__head-row");
                    if (hasRowIndices)
                    {
                        var corner = new VisualElement();
                        corner.AddToClassList("ki-matrix__index-cell");
                        headRow.Add(corner);
                    }

                    for (var c = firstCol; c < lastCol; c++)
                    {
                        var colLabel = new Label(c.ToString());
                        colLabel.AddToClassList("ki-matrix__cell");
                        colLabel.AddToClassList("ki-matrix__head-cell");
                        ApplyCellSize(colLabel, attribute, true);
                        headRow.Add(colLabel);
                    }

                    table.Add(headRow);
                }

                for (var r = firstRow; r < lastRow; r++)
                {
                    var rowEl = new VisualElement();
                    rowEl.AddToClassList("ki-matrix__row");
                    if (r % 2 == 1) rowEl.AddToClassList("ki-collection__row--alternate");

                    if (hasRowIndices)
                    {
                        var rowLabel = new Label(r.ToString());
                        rowLabel.AddToClassList("ki-matrix__index-cell");
                        if (attribute.RowHeight > 0) rowLabel.style.height = attribute.RowHeight;
                        rowEl.Add(rowLabel);
                    }

                    for (var c = firstCol; c < lastCol; c++)
                    {
                        var col = c;
                        var row = r;
                        var cell = new VisualElement();
                        cell.AddToClassList("ki-matrix__cell");
                        ApplyCellSize(cell, attribute, false);

                        var slot = new MatrixCell(matrices.Length, attribute.Transpose ? row : col,
                            attribute.Transpose ? col : row, attribute.IsReadOnly || !context.Value.AllowsChildWrites, protectMixed);
                        if (customDrawer != null)
                        {
                            var takesCoords = customDrawer.GetParameters().Length == 4;
                            var imgui = ImguiHost.Create(context.Tree, () =>
                            {
                                if (!slot.HasValue) return;
                                var owner = customDrawer.IsStatic ? null : context.Scope.Owner.Get(0);
                                var currentVal = slot.Displayed;
                                var rect = GUILayoutUtility.GetRect(attribute.SquareCells ? (attribute.RowHeight > 0 ? attribute.RowHeight : 28f) : 40f, attribute.RowHeight > 0 ? attribute.RowHeight : 22f, GUILayout.ExpandWidth(true));
                                using var disabled = new EditorGUI.DisabledScope(!slot.Element.enabledInHierarchy);
                                using var changes = new EditorGUI.ChangeCheckScope();
                                var args = takesCoords ? new object[] { rect, currentVal, col, row } : new object[] { rect, currentVal };
                                var updated = customDrawer.Invoke(owner, args);
                                if (changes.changed && slot.Element.enabledInHierarchy && customDrawer.ReturnType != typeof(void)) Write(slot, updated);
                            });
                            slot.Element = imgui;
                        }
                        else
                        {
                            slot.Field = ValueFields.Create(elementType, null, attribute.IsReadOnly ? null : updated => Write(slot, updated));
                            slot.Element = slot.Field.Element;
                        }

                        slot.Refresh(matrices);
                        cells.Add(slot);
                        cell.Add(slot.Element);
                        rowEl.Add(cell);
                    }

                    table.Add(rowEl);
                }

                if (attribute.SquareCells && attribute.RowHeight <= 0)
                {
                    table.RegisterCallback<GeometryChangedEvent>(_ =>
                    {
                        var firstCell = table.Q(className: "ki-matrix__head-cell") ?? table.Q(className: "ki-matrix__cell");
                        if (firstCell == null) return;
                        var width = firstCell.resolvedStyle.width;
                        if (float.IsNaN(width) || width <= 4f) return;
                        table.Query<VisualElement>(className: "ki-matrix__row").ForEach(rowEl =>
                        {
                            if (!rowEl.ClassListContains("ki-matrix__head-row")) rowEl.style.height = width;
                        });
                    });
                }
            }

            context.Tree.AddUpdater(box, () =>
            {
                object matrix;
                try
                {
                    for (var i = 0; i < matrices.Length; i++) matrices[i] = context.Value.Get(i) as Array;
                    matrix = matrices[0];
                }
                catch (Exception e) when (!(e is ExitGUIException))
                {
                    return;
                }

                GetDimensions(matrix, isRectArray, attribute.Transpose, out var cols, out var rows);
                var summary = matrix == null ? "null" : $"{cols} × {rows}";
                if (countLabel.text != summary) countLabel.text = summary;

                if (!ReferenceEquals(matrix, builtMatrix) || cols != builtCols || rows != builtRows)
                {
                    Rebuild(matrix, cols, rows);
                    return;
                }

                if (matrix == null) return;
                for (var i = 0; i < cells.Count; i++)
                {
                    var slot = cells[i];
                    if (slot.Field?.IsBeingEdited() != true) slot.Refresh(matrices);
                }
            });

            return box;
        }

        static void ApplyCellSize(VisualElement cell, TableMatrixAttribute attribute, bool isHeader)
        {
            if (attribute.ResizableColumns)
            {
                cell.style.flexGrow = 1f;
                cell.style.flexBasis = 0f;
                cell.style.minWidth = 28f;
            }
            else
            {
                cell.style.width = attribute.RowHeight > 0 ? attribute.RowHeight : 56f;
                cell.style.flexGrow = 0f;
                cell.style.flexShrink = 0f;
            }

            if (!isHeader && attribute.RowHeight > 0) cell.style.height = attribute.RowHeight;
        }

        static void GetDimensions(object matrix, bool isRectArray, bool transpose, out int cols, out int rows)
        {
            if (matrix == null)
            {
                cols = 0;
                rows = 0;
                return;
            }

            if (isRectArray)
            {
                var array = (Array)matrix;
                var d0 = array.GetLength(0);
                var d1 = array.GetLength(1);
                cols = transpose ? d1 : d0;
                rows = transpose ? d0 : d1;
                return;
            }

            var jagged = (Array[])matrix;
            var outer = jagged.Length;
            var maxInner = 0;
            for (var i = 0; i < outer; i++)
            {
                if (jagged[i] is Array inner && inner.Length > maxInner) maxInner = inner.Length;
            }

            cols = transpose ? maxInner : outer;
            rows = transpose ? outer : maxInner;
        }

        sealed class MatrixCell
        {
            readonly int x;
            readonly int y;
            readonly bool readOnly;
            readonly bool protectMixed;
            readonly Array[] owners;
            readonly object[] values;
            public ValueField Field;
            public VisualElement Element;
            public bool HasValue => owners[0] != null;
            public object Displayed => values[0];

            public MatrixCell(int count, int x, int y, bool readOnly, bool protectMixed)
            {
                this.x = x;
                this.y = y;
                this.readOnly = readOnly;
                this.protectMixed = protectMixed;
                owners = new Array[count];
                values = new object[count];
            }

            Array Owner(Array matrix)
            {
                if (matrix == null || x >= matrix.GetLength(0)) return null;
                if (matrix.Rank == 2) return y < matrix.GetLength(1) ? matrix : null;
                return matrix.GetValue(x) is Array inner && y < inner.Length ? inner : null;
            }

            object Read(Array owner) => owner.Rank == 2 ? owner.GetValue(x, y) : owner.GetValue(y);

            public void Refresh(Array[] matrices)
            {
                var complete = true;
                var mixed = false;
                for (var i = 0; i < owners.Length; i++)
                {
                    var owner = owners[i] = Owner(matrices[i]);
                    if (owner == null) complete = false;
                    values[i] = owner == null ? null : Read(owner);
                    if (i > 0 && !ReflectedCollections.RowGuard.SameRow(Displayed, values[i])) mixed = true;
                }

                var enabled = !readOnly && complete && (!mixed || !protectMixed);
                if (Element.enabledSelf != enabled) Element.SetEnabled(enabled);
                var hint = !complete ? "This cell is missing on one or more selected objects." :
                    mixed && protectMixed ? "Select one object to edit cells with different component values." : null;
                if (Element.tooltip != hint) Element.tooltip = hint;
                Field?.Show(Displayed);
                if (Element is IMixedValueSupport control && control.showMixedValue != mixed) control.showMixedValue = mixed;
            }

            public bool CanCommit(MemberContext context, object updated)
            {
                bool CanEdit() => Decorators.IsAvailableForInput(Element) &&
                    (!context.Value.WritesToTargets || context.Tree.SerializedObject?.hasModifiedProperties != true);
                if (readOnly || !CanEdit() || !Decorators.AllowsPickerCommit(Element)) return false;
                for (var i = 0; i < owners.Length; i++)
                {
                    var owner = Owner(context.Value.Get(i) as Array);
                    if (owner == null || !ReferenceEquals(owner, owners[i]) ||
                        !ReflectedCollections.RowGuard.SameRow(Read(owner), values[i])) return false;

                    var type = owner.GetType().GetElementType();
                    if (updated == null ? type.IsValueType && Nullable.GetUnderlyingType(type) == null :
                        !type.IsInstanceOfType(updated)) return false;
                }

                return CanEdit();
            }

            public void Set(int i, object value)
            {
                if (owners[i].Rank == 2) owners[i].SetValue(value, x, y);
                else owners[i].SetValue(value, y);
                values[i] = value;
            }
        }

        static MethodInfo FindDrawMethod(Type ownerType, string methodName, Type elementType)
        {
            if (string.IsNullOrEmpty(methodName)) return null;
            const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            for (var type = ownerType; type != null; type = type.BaseType)
            {
                foreach (var candidate in type.GetMethods(flags))
                {
                    if (candidate.Name != methodName) continue;
                    var parameters = candidate.GetParameters();
                    if (parameters.Length != 2 && parameters.Length != 4) continue;
                    if (parameters[0].ParameterType != typeof(Rect)) continue;
                    if (!parameters[1].ParameterType.IsAssignableFrom(elementType)) continue;
                    if (parameters.Length == 4 && (parameters[2].ParameterType != typeof(int) || parameters[3].ParameterType != typeof(int))) continue;
                    return candidate;
                }
            }

            return null;
        }
    }
}
