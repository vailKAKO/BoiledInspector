using System;
using System.Collections.Generic;

namespace BoiledInspector
{

    [Serializable]
    public struct SerializableTuple<T1, T2> : IEquatable<SerializableTuple<T1, T2>>
    {

        public T1 Item1;

        public T2 Item2;

        public SerializableTuple(T1 item1, T2 item2)
        {
            Item1 = item1;
            Item2 = item2;
        }

        public void Deconstruct(out T1 item1, out T2 item2)
        {
            item1 = Item1;
            item2 = Item2;
        }

        public static implicit operator SerializableTuple<T1, T2>((T1, T2) value) =>
            new SerializableTuple<T1, T2>(value.Item1, value.Item2);

        public static implicit operator (T1, T2)(SerializableTuple<T1, T2> value) =>
            (value.Item1, value.Item2);

        public bool Equals(SerializableTuple<T1, T2> other) =>
            EqualityComparer<T1>.Default.Equals(Item1, other.Item1) &&
            EqualityComparer<T2>.Default.Equals(Item2, other.Item2);

        public override bool Equals(object obj) => obj is SerializableTuple<T1, T2> other && Equals(other);

        public override int GetHashCode() => (Item1, Item2).GetHashCode();

        public override string ToString() => (Item1, Item2).ToString();
    }

    [Serializable]
    public struct SerializableTuple<T1, T2, T3> : IEquatable<SerializableTuple<T1, T2, T3>>
    {

        public T1 Item1;

        public T2 Item2;

        public T3 Item3;

        public SerializableTuple(T1 item1, T2 item2, T3 item3)
        {
            Item1 = item1;
            Item2 = item2;
            Item3 = item3;
        }

        public void Deconstruct(out T1 item1, out T2 item2, out T3 item3)
        {
            item1 = Item1;
            item2 = Item2;
            item3 = Item3;
        }

        public static implicit operator SerializableTuple<T1, T2, T3>((T1, T2, T3) value) =>
            new SerializableTuple<T1, T2, T3>(value.Item1, value.Item2, value.Item3);

        public static implicit operator (T1, T2, T3)(SerializableTuple<T1, T2, T3> value) =>
            (value.Item1, value.Item2, value.Item3);

        public bool Equals(SerializableTuple<T1, T2, T3> other) =>
            EqualityComparer<T1>.Default.Equals(Item1, other.Item1) &&
            EqualityComparer<T2>.Default.Equals(Item2, other.Item2) &&
            EqualityComparer<T3>.Default.Equals(Item3, other.Item3);

        public override bool Equals(object obj) => obj is SerializableTuple<T1, T2, T3> other && Equals(other);

        public override int GetHashCode() => (Item1, Item2, Item3).GetHashCode();

        public override string ToString() => (Item1, Item2, Item3).ToString();
    }
}
