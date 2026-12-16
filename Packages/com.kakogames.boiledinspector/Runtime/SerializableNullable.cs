using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector
{

    [Serializable]
    public struct SerializableNullable<T> : IEquatable<SerializableNullable<T>>
    {
        [SerializeField] bool hasValue;
        [SerializeField] T value;

        public bool HasValue => hasValue;
        public T Value => hasValue ? value : throw new InvalidOperationException("SerializableNullable has no value.");

        public SerializableNullable(T value)
        {
            hasValue = true;
            this.value = value;
        }

        public T GetValueOrDefault(T fallback = default) => hasValue ? value : fallback;

        public static implicit operator SerializableNullable<T>(T value) => new SerializableNullable<T>(value);

        public bool Equals(SerializableNullable<T> other)
        {
            if (hasValue != other.hasValue) return false;
            return !hasValue || EqualityComparer<T>.Default.Equals(value, other.value);
        }

        public override bool Equals(object obj) => obj is SerializableNullable<T> other && Equals(other);

        public override int GetHashCode() => hasValue ? EqualityComparer<T>.Default.GetHashCode(value) : 0;

        public override string ToString() => hasValue ? value?.ToString() ?? string.Empty : "null";
    }
}
