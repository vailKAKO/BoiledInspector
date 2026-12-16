using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class ListDrawerSettingsAttribute : BoiledInspectorAttribute
    {
        bool showPaging = true;
        bool draggableItems = true;
        bool showFoldout = true;
        bool showItemCount = true;
        int numberOfItemsPerPage;

        public bool IsReadOnly { get; set; }

        public bool HideAddButton { get; set; }
        public bool HideRemoveButton { get; set; }

        public bool ShowIndexLabels { get; set; }

        public bool Expanded { get; set; }

        public bool AddCopiesLastElement { get; set; }

        public bool ShowPaging
        {
            get => showPaging;
            set => showPaging = value;
        }

        public bool DraggableItems
        {
            get => draggableItems;
            set => draggableItems = value;
        }

        public bool ShowFoldout
        {
            get => showFoldout;
            set => showFoldout = value;
        }

        public bool ShowItemCount
        {
            get => showItemCount;
            set => showItemCount = value;
        }

        public bool ShowItemCountField { get; set; }

        public ListRowBackgrounds AlternatingRowBackgrounds { get; set; } = ListRowBackgrounds.All;

        public bool ShowBorder { get; set; } = true;

        public ListSelectionMode SelectionMode { get; set; }

        public string OnSelectionChanged { get; set; }

        public string OnSelectionConfirmed { get; set; }

        public ListReorderMode ReorderMode { get; set; }

        public int NumberOfItemsPerPage
        {
            get => numberOfItemsPerPage;
            set => numberOfItemsPerPage = value;
        }

        public string ListElementLabelName { get; set; }

        public string OnTitleBarGUI { get; set; }

        public string OnBeginListElementGUI { get; set; }

        public string OnEndListElementGUI { get; set; }

        public string ElementColor { get; set; }

        public string CustomAddFunction { get; set; }

        public string CustomRemoveIndexFunction { get; set; }

        public string CustomRemoveElementFunction { get; set; }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class TableListAttribute : BoiledInspectorAttribute
    {
        bool showPaging = true;

        public bool IsReadOnly { get; set; }

        public bool AlwaysExpanded { get; set; }

        public bool GuardDelayedIntegers { get; set; }

        public bool ShowIndexLabels { get; set; }
        public bool HideToolbar { get; set; }

        public int NumberOfItemsPerPage { get; set; }

        public bool ShowPaging
        {
            get => showPaging;
            set => showPaging = value;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class TableColumnWidthAttribute : BoiledInspectorAttribute
    {
        bool resizable = true;

        public int Width { get; }

        public bool Resizable
        {
            get => resizable;
            set => resizable = value;
        }

        public TableColumnWidthAttribute(int width, bool resizable = true)
        {
            Width = width;
            this.resizable = resizable;
        }
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class HideInTablesAttribute : BoiledInspectorAttribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class TableMatrixAttribute : BoiledInspectorAttribute
    {
        bool resizableColumns = true;

        public string HorizontalTitle { get; set; }

        public string VerticalTitle { get; set; }

        public bool SquareCells { get; set; }

        public int RowHeight { get; set; }

        public bool ResizableColumns
        {
            get => resizableColumns;
            set => resizableColumns = value;
        }

        public bool HideColumnIndices { get; set; }
        public bool HideRowIndices { get; set; }
        public bool IsReadOnly { get; set; }

        public bool Transpose { get; set; }

        public string DrawElementMethod { get; set; }
    }
}

namespace BoiledInspector
{

    [System.AttributeUsage(System.AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public sealed class DictionaryDrawerSettingsAttribute : BoiledInspectorAttribute
    {

        public string KeyLabel { get; set; } = "Key";

        public string ValueLabel { get; set; } = "Value";

        public bool IsReadOnly { get; set; }
    }
}
