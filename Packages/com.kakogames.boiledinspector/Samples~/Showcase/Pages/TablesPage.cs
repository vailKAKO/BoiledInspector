using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector.Samples
{
    [Serializable]
    public sealed class EnemyRow
    {
        [TableColumnWidth(120)] public string name = "Slime";
        [TableColumnWidth(60, Resizable = false)] public int level = 1;
        public Difficulty tier = Difficulty.Normal;
        [MinValue(1)] public int health = 100;
        [PropertyRange(0, 1)] public float dropRate = 0.25f;
        [HideInTables] public string notesOnlyInTheListView = "HideInTables";
    }

    [Serializable]
    public sealed class ItemRow
    {
        public string name;
        public int price;
        public bool stackable;
    }

    [TypeInfoBox("Tables. Cells start as stand-ins and become fields when the pointer reaches their row. Drag a column's edge to resize it; double-click to reset.")]
    public sealed class TablesPage : ShowcasePage
    {
        [Title("TableList", "TableColumnWidth, HideInTables, and a slider as a cell")]
        [TableList(AlwaysExpanded = true, ShowIndexLabels = true)]
        public List<EnemyRow> enemies = new List<EnemyRow>
        {
            new EnemyRow { name = "Goblin", level = 2, tier = Difficulty.Easy, health = 80, dropRate = 0.4f },
            new EnemyRow { name = "Ember Imp", level = 5, tier = Difficulty.Normal, health = 140, dropRate = 0.25f },
            new EnemyRow { name = "Frost Golem", level = 9, tier = Difficulty.Hard, health = 320, dropRate = 0.1f },
            new EnemyRow { name = "Storm Drake", level = 14, tier = Difficulty.Nightmare, health = 900, dropRate = 0.02f },
        };

        [Title("TableList", "Pages of five, with a search box")]
        [Searchable] [TableList(AlwaysExpanded = true, ShowPaging = true, NumberOfItemsPerPage = 5)]
        public List<ItemRow> shop = new List<ItemRow>
        {
            new ItemRow { name = "Potion", price = 50, stackable = true }, new ItemRow { name = "Ether", price = 120, stackable = true },
            new ItemRow { name = "Iron Sword", price = 400 }, new ItemRow { name = "Oak Bow", price = 380 },
            new ItemRow { name = "Leather Cap", price = 90 }, new ItemRow { name = "Chain Mail", price = 650 },
            new ItemRow { name = "Antidote", price = 30, stackable = true }, new ItemRow { name = "Torch", price = 10, stackable = true },
            new ItemRow { name = "Rope", price = 25, stackable = true }, new ItemRow { name = "Silver Ring", price = 1200 },
            new ItemRow { name = "Map", price = 75 }, new ItemRow { name = "Tent", price = 300 },
        };

        [Title("SerializableDictionary", "DictionaryDrawerSettings")]
        [DictionaryDrawerSettings(KeyLabel = "Stat", ValueLabel = "Multiplier")]
        public SerializableDictionary<string, float> multipliers = new SerializableDictionary<string, float> { { "Attack", 1.2f }, { "Defence", 0.9f }, { "Speed", 1f } };

        [Title("SerializableHashSet, SerializableNullable")]
        public SerializableHashSet<string> unlocked = new SerializableHashSet<string> { "Dash", "Double jump" };
        public SerializableNullable<float> gravityOverride = new SerializableNullable<float>(9.81f);

        [Title("SerializableTuple", "Two or three values in one row")]
        public SerializableTuple<string, int> reward = ("Gold", 100);
        public SerializableTuple<Difficulty, Vector3, GameObject> spawn = (Difficulty.Normal, new Vector3(1, 2, 3), null);
        public List<SerializableTuple<string, float>> checkpoints = new List<SerializableTuple<string, float>>
        {
            ("Start", 0f), ("Bridge", 12.5f), ("Finish", 30f),
        };

        [Title("TableMatrix", "A two-dimensional array as a grid")]
        [ShowInInspector] [TableMatrix(HorizontalTitle = "Defender", VerticalTitle = "Attacker", RowHeight = 22)]
        float[,] damageChart =
        {
            { 1.0f, 1.0f, 1.0f, 1.0f },
            { 1.0f, 0.5f, 2.0f, 1.0f },
            { 1.0f, 0.5f, 0.5f, 2.0f },
            { 1.0f, 1.0f, 0.5f, 0.5f },
        };

        [Title("TableMatrix", "Cells drawn by your own IMGUI method: click to toggle")]
        [ShowInInspector] [TableMatrix(SquareCells = true, HideColumnIndices = true, HideRowIndices = true, DrawElementMethod = nameof(DrawTile))]
        bool[,] pattern = MakePattern(12, 6);

        static bool[,] MakePattern(int columns, int rows)
        {
            var cells = new bool[columns, rows];
            for (var x = 0; x < columns; x++)
            {
                for (var y = 0; y < rows; y++) cells[x, y] = (x + y) % 2 == 0;
            }

            return cells;
        }

        static bool DrawTile(Rect rect, bool value)
        {
            var previous = GUI.color;
            GUI.color = value ? new Color(0.35f, 0.8f, 0.55f) : new Color(1f, 1f, 1f, 0.08f);
            GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), Texture2D.whiteTexture);
            GUI.color = previous;
            return GUI.Button(rect, GUIContent.none, GUIStyle.none) ? !value : value;
        }
    }
}
