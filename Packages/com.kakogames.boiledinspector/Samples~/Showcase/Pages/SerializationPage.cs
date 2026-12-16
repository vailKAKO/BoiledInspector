using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector.Samples
{

    [TypeInfoBox("Serialization: fields Unity does not serialize, saved without changing their type. The page derives from KSerializedScriptableObject; " +
                 "a class that keeps its own base class is declared partial instead (Squad below). " +
                 "ShowSerializedData adds what was saved, the JSON and the asset references, at the end.")]
    [ShowSerializedData]
    public sealed class SerializationPage : KSerializedScriptableObject
    {
        [Title("KSerializeField", "Dictionaries, sets, tuples and nullable values, kept in the asset")]
        [KSerializeField, NonSerialized] public Dictionary<string, int> prices = new Dictionary<string, int> { { "apple", 3 }, { "pear", 5 } };
        [KSerializeField, NonSerialized] HashSet<string> unlockedAreas = new HashSet<string> { "forest", "cave" };
        [KSerializeField, NonSerialized] public (int level, string player) bestRun = (12, "Ada");
        [KSerializeField, NonSerialized] [LabelText("Time limit (seconds)")] public float? timeLimit = 90f;
        [KSerializeField, NonSerialized] public Vector3? spawnOverride;

        [Title("Nested", "Collections in collections, classes that hold them, and references to assets")]
        [KSerializeField, NonSerialized] [DictionaryDrawerSettings(KeyLabel = "Difficulty")]
        Dictionary<Difficulty, List<int>> wavesByDifficulty = new Dictionary<Difficulty, List<int>>
        {
            { Difficulty.Easy, new List<int> { 3, 5 } },
            { Difficulty.Hard, new List<int> { 8, 13, 21 } },
        };

        [KSerializeField, NonSerialized] Dictionary<string, Loadout> loadouts = new Dictionary<string, Loadout> { { "starter", new Loadout() } };
        [KSerializeField, NonSerialized] public Dictionary<string, ShowcaseNote> notesByTopic = new Dictionary<string, ShowcaseNote>();

        [Title("Without changing the base class", "Squad derives from Formation and is partial: BoiledInspector's source generator adds the code that saves its fields")]
        public Squad squad = new Squad();

        [Serializable]
        public sealed class Loadout
        {
            public int gold = 100;
            public HashSet<string> items = new HashSet<string> { "sword", "rope" };
            public Dictionary<string, int> stats = new Dictionary<string, int> { { "attack", 4 }, { "defence", 2 } };
        }
    }

    [Serializable]
    public class Formation
    {
        public string banner = "Blue";
    }

    [Serializable]
    public partial class Squad : Formation
    {
        [KSerializeField, NonSerialized] public Dictionary<string, int> membersByRole = new Dictionary<string, int> { { "scout", 2 }, { "healer", 1 } };
        [KSerializeField, NonSerialized] public HashSet<string> badges = new HashSet<string> { "veteran" };
        [KSerializeField, NonSerialized] public (string name, int level)? leader = ("Mira", 7);
    }
}
