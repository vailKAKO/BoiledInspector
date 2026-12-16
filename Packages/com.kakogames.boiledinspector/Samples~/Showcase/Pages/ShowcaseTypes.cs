using System;
using UnityEngine;

namespace BoiledInspector.Samples
{

    public abstract class ShowcasePage : ScriptableObject
    {
    }

    public enum Difficulty
    {
        Easy,
        Normal,
        Hard,
        Nightmare,
    }

    [Flags]
    public enum Weakness
    {
        None = 0,
        Fire = 1,
        Ice = 2,
        Lightning = 4,
        Poison = 8,
    }

    [Serializable]
    public struct MinMax
    {
        [HorizontalGroup("Row"), LabelWidth(28)] public float min;
        [HorizontalGroup("Row"), LabelWidth(28)] public float max;
    }
}
