using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector.Samples
{

    [Serializable]
    [HorizontalGroup(LabelWidth = 50)]
    public sealed class LootDrop
    {
        [HideLabel] public string item = "Potion";
        public float chance = 0.5f;
        public int amount = 1;
    }

    [Serializable]
    [BoxGroup("Spawn rule")]
    public sealed class SpawnRule
    {
        public string enemy = "Slime";
        [HorizontalGroup("Count", LabelWidth = 30)] public int min = 2;
        [HorizontalGroup("Count", LabelWidth = 30)] public int max = 5;
        [SuffixLabel("sec")] public float interval = 1.5f;
    }

    [Serializable]
    public sealed class WaveBonus
    {
        public bool active;
        public int points = 50;
        public float multiplier = 1.5f;
    }

    [TypeInfoBox("Groups. Members with the same group path are drawn together; a path like \"Outer/Inner\" nests one group in another.")]
    public sealed class GroupsPage : ShowcasePage
    {
        [BoxGroup("BoxGroup")] public string inABox = "first";
        [BoxGroup("BoxGroup")] public int alsoInTheBox = 2;

        [BoxGroup("Centred label", true, true)] public float underACentredLabel = 0.5f;

        [FoldoutGroup("FoldoutGroup")] public int foldedAway = 1;
        [FoldoutGroup("FoldoutGroup")] public int untilOpened = 2;
        [FoldoutGroup("FoldoutGroup, open from the start", true)] public string visibleAtOnce = "expanded: true";

        [TitleGroup("TitleGroup", "A heading that owns its members")] public int ownedByTheTitle = 3;
        [TitleGroup("TitleGroup")] public int soIsThis = 4;

        [HorizontalGroup("Row", LabelWidth = 16)] public float x = 1f;
        [HorizontalGroup("Row")] public float y = 2f;
        [HorizontalGroup("Row")] public float z = 3f;

        [HorizontalGroup("Split", Width = 120, Title = "HorizontalGroup with VerticalGroups")] [VerticalGroup("Split/Left")] [HideLabel] [PreviewField(96)] public Texture2D portrait;
        [VerticalGroup("Split/Right")] [LabelWidth(60)] [LabelText("Name")] public string characterName = "Ember";
        [VerticalGroup("Split/Right")] [LabelWidth(60)] public Difficulty rank = Difficulty.Hard;
        [VerticalGroup("Split/Right")] [LabelWidth(60)] [PropertyRange(1, 99)] public int level = 42;
        [VerticalGroup("Split/Right")] [LabelWidth(60)] [MultiLineProperty(2)] public string motto = "The left column is 120 pixels wide;\nthis one takes the rest.";

        [TabGroup("Tabs", "Stats")] public int strength = 5;
        [TabGroup("Tabs", "Stats")] public int agility = 7;
        [TabGroup("Tabs", "Notes")] [MultiLineProperty(3)] public string notes = "On the second tab.";
        [TabGroup("Tabs", "Loot")] public string drops = "On the third tab.";

        [ToggleGroup(nameof(useLimits), "ToggleGroup: Limits")] public bool useLimits = true;
        [ToggleGroup(nameof(useLimits))] public float lowerLimit;
        [ToggleGroup(nameof(useLimits))] public float upperLimit = 1f;

        [Title("Toggle", "Use the checkbox to enable editing. Expand one bonus to close the other.")]
        [Toggle(nameof(WaveBonus.active), CollapseOthersOnExpand = true)]
        public WaveBonus firstWave = new WaveBonus { active = true };

        [Toggle(nameof(WaveBonus.active), CollapseOthersOnExpand = true)]
        public WaveBonus lastWave = new WaveBonus { points = 100 };

        [BoxGroup("Nested")] public string outer = "BoxGroup(\"Nested\")";
        [HorizontalGroup("Nested/Row")] public int left = 1;
        [HorizontalGroup("Nested/Row")] public int right = 2;
        [FoldoutGroup("Nested/More")] public string inner = "FoldoutGroup(\"Nested/More\")";

        [Title("A group on a class", "[HorizontalGroup] on LootDrop puts its members in one row, in a field and in each element of a list")]
        [InlineProperty] public LootDrop bonusDrop = new LootDrop { item = "Gem", chance = 0.05f };
        [ListDrawerSettings(Expanded = true)]
        public List<LootDrop> lootTable = new List<LootDrop>
        {
            new LootDrop { item = "Potion", chance = 0.5f, amount = 2 },
            new LootDrop { item = "Ether", chance = 0.2f },
        };

        [Title("A group on a class, around the groups of its members", "[BoxGroup] on SpawnRule; [HorizontalGroup(\"Count\")] on two of its members")]
        [HideLabel] public SpawnRule spawnRule = new SpawnRule();

        [ButtonGroup("ButtonGroup")] void Save() => Debug.Log("Save");
        [ButtonGroup("ButtonGroup")] void Load() => Debug.Log("Load");

        [ButtonGroup("ButtonGroup")] [Button("Reset")] void ResetValues() => Debug.Log("Reset");

        [ResponsiveButtonGroup("ResponsiveButtonGroup")] void Import() => Debug.Log("Import");
        [ResponsiveButtonGroup("ResponsiveButtonGroup")] void Export() => Debug.Log("Export");
        [ResponsiveButtonGroup("ResponsiveButtonGroup")] void Validate() => Debug.Log("Validate");
        [ResponsiveButtonGroup("ResponsiveButtonGroup")] void Rebuild() => Debug.Log("Rebuild");
        [ResponsiveButtonGroup("ResponsiveButtonGroup")] void Publish() => Debug.Log("Publish");
    }
}
