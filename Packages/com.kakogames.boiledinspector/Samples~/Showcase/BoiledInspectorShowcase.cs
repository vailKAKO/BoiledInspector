using System;
using System.Collections.Generic;
using BoiledInspector;
using UnityEngine;

namespace BoiledInspector.Samples
{
    public enum ElementKind
    {
        Physical,
        Fire,
        Ice,
        Lightning,
    }

    [Serializable]
    public sealed class EnemyEntry
    {
        [TableColumnWidth(110)] public string Name = "Slime";
        [TableColumnWidth(70, Resizable = false)] public int Level = 1;
        public ElementKind Element = ElementKind.Physical;
        [MinValue(1)] public int Health = 100;
    }

    [CreateAssetMenu(fileName = "BoiledInspectorShowcase", menuName = "BoiledInspector/Showcase Asset")]
    [TypeInfoBox("Select any field or type in the search bar above to explore BoiledInspector's UI Toolkit inspector.")]
    [Searchable]
    public sealed class BoiledInspectorShowcase : ScriptableObject
    {
        [TabGroup("General")]
        [Title("Identity", "Labels, pickers, and validation")]
        [Required] public string displayName = "Hero Config";

        [TabGroup("General")]
        [Tag] public string targetTag = "Player";

        [TabGroup("General")]
        [Layer] public int hitLayer;

        [TabGroup("General")]
        [Scene] public string startScene = string.Empty;

        [TabGroup("General")]
        [HorizontalLine]
        [Blockquote("Physical values are stored in base units (meters, seconds) and can be switched on the fly.")]
        [Unit(Units.Meter, Units.Centimeter)] public float jumpHeightMeters = 1.8f;

        [TabGroup("General")]
        [Unit(Units.Second, Units.Millisecond)] public float cooldownSeconds = 0.35f;

        [TabGroup("General")]
        [ProgressBar(0, 100, 0.2f, 0.7f, 0.35f)] public float charge = 65f;

        [TabGroup("General")]
        [EnumToggleButtons] public ElementKind affinity = ElementKind.Lightning;

        [TabGroup("General")]
        public SerializableNullable<float> overrideGravity = new SerializableNullable<float>(9.81f);

        [TabGroup("Collections")]
        [Title("Tables & Sets", "Drag column edges to resize; double-click to reset")]
        [Searchable]
        [TableList(AlwaysExpanded = true)]
        public List<EnemyEntry> enemies = new List<EnemyEntry>
        {
            new EnemyEntry { Name = "Goblin", Level = 2, Element = ElementKind.Physical, Health = 80 },
            new EnemyEntry { Name = "Ember Imp", Level = 5, Element = ElementKind.Fire, Health = 140 },
            new EnemyEntry { Name = "Frost Golem", Level = 9, Element = ElementKind.Ice, Health = 320 },
        };

        [TabGroup("Collections")]
        [DictionaryDrawerSettings(KeyLabel = "Stat", ValueLabel = "Multiplier")]
        public SerializableDictionary<string, float> statMultipliers = new SerializableDictionary<string, float>();

        [TabGroup("Collections")]
        public SerializableHashSet<string> unlockedTraits = new SerializableHashSet<string>();

        [TabGroup("Matrix")]
        [ShowInInspector]
        [TableMatrix(HorizontalTitle = "Defender", VerticalTitle = "Attacker", RowHeight = 22)]
        public float[,] elementChart = new float[4, 4]
        {
            { 1.0f, 1.0f, 1.0f, 1.0f },
            { 1.0f, 0.5f, 2.0f, 1.0f },
            { 1.0f, 0.5f, 0.5f, 2.0f },
            { 1.0f, 1.0f, 0.5f, 0.5f },
        };

        [TabGroup("Logic")]
        [ToggleGroup(nameof(enableSpecial), "Special Ability")]
        public bool enableSpecial = true;

        [TabGroup("Logic")]
        [ToggleGroup(nameof(enableSpecial))]
        [ValueDropdown(nameof(AvailableAbilities))]
        public string selectedAbility = "Thunder Strike";

        [TabGroup("Logic")]
        [ToggleGroup(nameof(enableSpecial))]
        [MinMaxSlider(0f, 100f, ShowFields = true)]
        public Vector2 damageRange = new Vector2(20f, 55f);

        [TabGroup("Logic")]
        [InfoBox("@\"DPS estimate: \" + ((damageRange.x + damageRange.y) * 0.5f / Mathf.Max(0.05f, cooldownSeconds)).ToString(\"F1\")")]
        [ButtonGroup("Actions")]
        [Button("Reset Defaults")]
        void ResetDefaults()
        {
            jumpHeightMeters = 1.8f;
            cooldownSeconds = 0.35f;
            charge = 65f;
        }

        [TabGroup("Logic")]
        [ButtonGroup("Actions")]
        [Button("Heal To Full")]
        void FillCharge() => charge = 100f;

        static string[] AvailableAbilities() => new[] { "Thunder Strike", "Frost Nova", "Meteor Fall", "Aegis Shield" };
    }
}
