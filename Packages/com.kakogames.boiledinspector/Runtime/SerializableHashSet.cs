using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector
{

    [Serializable]
    public class SerializableHashSet<T> : ISet<T>, IReadOnlyCollection<T>, ISerializationCallbackReceiver
    {
        [SerializeField] List<T> items = new List<T>();

        HashSet<T> set;

        HashSet<T> Set
        {
            get
            {
                if (set != null) return set;
                set = new HashSet<T>(items.Count);
                for (var i = 0; i < items.Count; i++) set.Add(items[i]);
                return set;
            }
        }

        public int Count => Set.Count;
        public bool IsReadOnly => false;

        public bool Add(T item)
        {
            if (!Set.Add(item)) return false;
            items.Add(item);
            return true;
        }

        void ICollection<T>.Add(T item) => Add(item);

        public bool Remove(T item)
        {
            if (!Set.Remove(item)) return false;
            var comparer = EqualityComparer<T>.Default;
            for (var i = items.Count - 1; i >= 0; i--)
                if (comparer.Equals(items[i], item)) items.RemoveAt(i);
            return true;
        }

        public bool Contains(T item) => Set.Contains(item);

        public void Clear()
        {
            items.Clear();
            set = null;
        }

        public void CopyTo(T[] array, int arrayIndex) => Set.CopyTo(array, arrayIndex);

        public void UnionWith(IEnumerable<T> other)
        {
            foreach (var item in other) Add(item);
        }

        public void IntersectWith(IEnumerable<T> other)
        {
            Set.IntersectWith(other);
            SyncListFromSet();
        }

        public void ExceptWith(IEnumerable<T> other)
        {
            Set.ExceptWith(other);
            SyncListFromSet();
        }

        public void SymmetricExceptWith(IEnumerable<T> other)
        {
            Set.SymmetricExceptWith(other);
            SyncListFromSet();
        }

        public bool IsSubsetOf(IEnumerable<T> other) => Set.IsSubsetOf(other);
        public bool IsSupersetOf(IEnumerable<T> other) => Set.IsSupersetOf(other);
        public bool IsProperSupersetOf(IEnumerable<T> other) => Set.IsProperSupersetOf(other);
        public bool IsProperSubsetOf(IEnumerable<T> other) => Set.IsProperSubsetOf(other);
        public bool Overlaps(IEnumerable<T> other) => Set.Overlaps(other);
        public bool SetEquals(IEnumerable<T> other) => Set.SetEquals(other);

        public IEnumerator<T> GetEnumerator() => Set.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        void SyncListFromSet()
        {
            items.Clear();
            foreach (var item in set) items.Add(item);
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            set = null;
        }
    }
}
