using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector.Samples
{
    [Serializable]
    public sealed class Waypoint
    {
        public string name = "Point";
        public Vector2 position;
        [SuffixLabel("sec")] public float wait = 1f;
    }

    [Serializable]
    public sealed class Spawn
    {
        [HorizontalGroup("Row"), HideLabel] public string enemy = "Slime";
        [HorizontalGroup("Row", Width = 90), LabelWidth(40)] public int count = 3;
    }

    [Serializable]
    public sealed class Wave
    {
        public string name = "Wave";
        [SuffixLabel("sec")] public float delay = 2f;
        public List<Spawn> spawns = new List<Spawn> { new Spawn() };
    }

    [TypeInfoBox("Lists. Rows are built as they come into view; the grip and the remove mark become real when the pointer reaches a row.")]
    public sealed class ListsPage : ShowcasePage
    {
        [Title("A list", "Drag the grip to reorder; + adds, x removes")]
        [ListDrawerSettings(Expanded = true)]
        public List<string> tags = new List<string> { "fast", "flying", "boss" };

        [Title("ListDrawerSettings", "Index labels and pages of five")]
        [ListDrawerSettings(Expanded = true, ShowIndexLabels = true, NumberOfItemsPerPage = 5)]
        public List<int> scores = new List<int> { 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120 };

        [Title("ListDrawerSettings", "Each element labelled by one of its members")]
        [ListDrawerSettings(ListElementLabelName = "name", Expanded = true)]
        public List<Waypoint> route = new List<Waypoint>
        {
            new Waypoint { name = "Gate", position = new Vector2(0f, 0f), wait = 0.5f },
            new Waypoint { name = "Bridge", position = new Vector2(12f, 3f), wait = 2f },
        };

        [Title("ListDrawerSettings", "Fixed: no add, no remove, no dragging")]
        [ListDrawerSettings(Expanded = true, HideAddButton = true, HideRemoveButton = true, DraggableItems = false)]
        public List<string> slots = new List<string> { "Head", "Body", "Feet" };

        [ListDrawerSettings(Expanded = true, IsReadOnly = true)]
        public List<string> readOnlyList = new List<string> { "IsReadOnly = true" };

        [Title("ListDrawerSettings", "Row colour, a custom add function and an IMGUI title bar; a list inside each element")]
        [ListDrawerSettings(Expanded = true, ShowPaging = false, ListElementLabelName = "name", ElementColor = nameof(WaveColor), CustomAddFunction = nameof(NewWave), OnTitleBarGUI = nameof(DrawWaveTools))]
        public List<Wave> waves = new List<Wave>
        {
            new Wave { name = "Wave 1", delay = 0f, spawns = new List<Spawn> { new Spawn { enemy = "Slime", count = 6 } } },
            new Wave { name = "Wave 2", delay = 8f, spawns = new List<Spawn> { new Spawn { enemy = "Bat", count = 4 }, new Spawn { enemy = "Golem", count = 1 } } },
        };

        [Title("RequiredListLength", "Between two and four")]
        [RequiredListLength(2, 4)] [ListDrawerSettings(Expanded = true)] public List<string> party = new List<string> { "Ember" };

        [Title("Searchable")]
        [Searchable] [ListDrawerSettings(Expanded = true, ShowPaging = false)]
        public List<string> fruits = new List<string> { "apple", "apricot", "banana", "blueberry", "cherry", "fig", "grape", "lemon", "mango", "peach" };

        [Title("OnCollectionChanged")]
        [OnCollectionChanged(nameof(CountChange))] [ListDrawerSettings(Expanded = true)] public List<string> watched = new List<string> { "add, remove or drag me" };
        [ReadOnly] public int changesSeen;

        [Title("ListDrawerSettings.SelectionMode / OnCollectionChanged", "Cmd/Ctrl toggles, Shift selects a range; double-click or Enter confirms")]
        [ListDrawerSettings(Expanded = true, ShowItemCountField = true, SelectionMode = ListSelectionMode.Multiple,
            ReorderMode = ListReorderMode.Animated, OnSelectionChanged = nameof(SelectionChanged),
            OnSelectionConfirmed = nameof(SelectionConfirmed))]
        [OnCollectionChanged(nameof(DescribeChange))]
        public List<string> selectable = new List<string> { "Copper", "Silver", "Gold" };

        [NonSerialized, ShowInInspector, ReadOnly] public string lastSelection = "No selection";
        [NonSerialized, ShowInInspector, ReadOnly] public string lastConfirmation = "None";
        [ReadOnly] public string lastListChange = "None";

        [Title("ListDrawerSettings.AlternatingRowBackgrounds / ShowBorder", "ContentColumn colours the label and value column; grips and remove marks stay uncoloured")]
        [ListDrawerSettings(Expanded = true, ShowBorder = false, AlternatingRowBackgrounds = ListRowBackgrounds.ContentColumn,
            SelectionMode = ListSelectionMode.Single, ShowIndexLabels = true)]
        public List<string> contentStripes = new List<string> { "First", "Second", "Third" };

        [ListDrawerSettings(Expanded = true, AlternatingRowBackgrounds = ListRowBackgrounds.None)]
        public List<int> plainRows = new List<int> { 1, 2, 3 };

        void SelectionChanged(ListSelectionInfo selection) => lastSelection = string.Join(", ", selection.Indices);
        void SelectionConfirmed(ListSelectionInfo selection) => lastConfirmation = string.Join(", ", selection.Values);
        void DescribeChange(CollectionChangeInfo change) => lastListChange = change.ChangeType == CollectionChangeType.Move
            ? $"Move {change.PreviousIndex} → {change.Index}"
            : $"{change.ChangeType}: index {change.Index}, count {change.Count}, value {change.Value}";

        Color WaveColor(int index) => index % 2 == 0 ? new Color(0.25f, 0.55f, 1f, 0.10f) : new Color(1f, 0.6f, 0.2f, 0.10f);

        Wave NewWave() => new Wave { name = "Wave " + (waves.Count + 1), delay = waves.Count * 8f };

        void DrawWaveTools()
        {
            if (GUILayout.Button("Sort by delay", GUILayout.Width(96f))) waves.Sort((a, b) => a.delay.CompareTo(b.delay));
        }

        void CountChange() => changesSeen++;
    }
}
