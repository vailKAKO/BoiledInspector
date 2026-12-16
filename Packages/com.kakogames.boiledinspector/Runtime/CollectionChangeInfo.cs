using System;
using System.Collections.Generic;

namespace BoiledInspector
{

    public enum CollectionChangeType
    {

        Add,

        Remove,

        Move,

        Value,
    }

    public readonly struct CollectionChangeInfo
    {

        public CollectionChangeType ChangeType { get; }

        public int Index { get; }

        public int PreviousIndex { get; }

        public int Count { get; }

        public object Value { get; }

        public IReadOnlyList<int> Indices { get; }

        public CollectionChangeInfo(CollectionChangeType changeType, int index, int previousIndex = -1, int count = 1, object value = null)
        {
            ChangeType = changeType;
            Index = index;
            PreviousIndex = previousIndex;
            Count = count;
            Value = value;
            var indices = new int[count];
            for (var i = 0; i < count; i++) indices[i] = index + i;
            Indices = Array.AsReadOnly(indices);
        }
    }

    public sealed class ListSelectionInfo
    {

        public IReadOnlyList<int> Indices { get; }

        public IReadOnlyList<object> Values { get; }

        public ListSelectionInfo(int[] indices, object[] values)
        {
            Indices = Array.AsReadOnly((int[])indices.Clone());
            Values = Array.AsReadOnly((object[])values.Clone());
        }
    }

    public enum ListSelectionMode
    {

        None,

        Single,

        Multiple,
    }

    public enum ListRowBackgrounds
    {

        None,

        ContentColumn,

        All,
    }

    public enum ListReorderMode
    {

        Simple,

        Animated,
    }
}
