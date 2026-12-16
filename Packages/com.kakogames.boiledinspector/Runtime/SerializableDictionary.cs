using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector
{

    [Serializable]
    public struct SerializableKeyValue<TKey, TValue>
    {
        public TKey Key;
        public TValue Value;

        public SerializableKeyValue(TKey key, TValue value)
        {
            Key = key;
            Value = value;
        }
    }

    [Serializable]
    public class SerializableDictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>, ISerializationCallbackReceiver
    {
        [SerializeField] [TableList] List<SerializableKeyValue<TKey, TValue>> entries = new List<SerializableKeyValue<TKey, TValue>>();

        Dictionary<TKey, int> indices;

        Dictionary<TKey, int> Indices
        {
            get
            {
                if (indices != null) return indices;
                indices = new Dictionary<TKey, int>(entries.Count);
                for (var i = 0; i < entries.Count; i++)
                {
                    var key = entries[i].Key;
                    if (key != null && !indices.ContainsKey(key)) indices.Add(key, i);
                }

                return indices;
            }
        }

        public int Count => Indices.Count;
        public bool IsReadOnly => false;

        public TValue this[TKey key]
        {
            get => Indices.TryGetValue(key, out var index) ? entries[index].Value : throw new KeyNotFoundException($"The key '{key}' is not in the dictionary.");
            set
            {
                if (Indices.TryGetValue(key, out var index)) entries[index] = new SerializableKeyValue<TKey, TValue>(key, value);
                else Add(key, value);
            }
        }

        public void Add(TKey key, TValue value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (Indices.ContainsKey(key)) throw new ArgumentException($"The key '{key}' is already in the dictionary.", nameof(key));
            entries.Add(new SerializableKeyValue<TKey, TValue>(key, value));
            indices.Add(key, entries.Count - 1);
        }

        public bool Remove(TKey key)
        {
            if (!Indices.TryGetValue(key, out var index)) return false;
            entries.RemoveAt(index);

            indices = null;
            return true;
        }

        public bool ContainsKey(TKey key) => key != null && Indices.ContainsKey(key);

        public bool TryGetValue(TKey key, out TValue value)
        {
            if (key != null && Indices.TryGetValue(key, out var index))
            {
                value = entries[index].Value;
                return true;
            }

            value = default;
            return false;
        }

        public void Clear()
        {
            entries.Clear();
            indices = null;
        }

        public ICollection<TKey> Keys
        {
            get
            {
                var keys = new List<TKey>(Count);
                foreach (var pair in this) keys.Add(pair.Key);
                return keys;
            }
        }

        public ICollection<TValue> Values
        {
            get
            {
                var values = new List<TValue>(Count);
                foreach (var pair in this) values.Add(pair.Value);
                return values;
            }
        }

        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;
        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
        {
            var lookup = Indices;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];

                if (entry.Key != null && lookup.TryGetValue(entry.Key, out var index) && index == i) yield return new KeyValuePair<TKey, TValue>(entry.Key, entry.Value);
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

        bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item)
        {
            return TryGetValue(item.Key, out var value) && EqualityComparer<TValue>.Default.Equals(value, item.Value);
        }

        void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
        {
            foreach (var pair in this) array[arrayIndex++] = pair;
        }

        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
        {
            return ((ICollection<KeyValuePair<TKey, TValue>>)this).Contains(item) && Remove(item.Key);
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            indices = null;
        }
    }
}
