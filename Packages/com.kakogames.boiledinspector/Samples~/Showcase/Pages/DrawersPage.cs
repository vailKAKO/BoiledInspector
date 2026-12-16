using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector.Samples
{

    [HideMonoScript]
    [Searchable]
    [TypeInfoBox("Drawers. This page also carries [Searchable] (the search box above) and [HideMonoScript] (no Script row).")]
    public sealed class DrawersPage : ShowcasePage
    {
        [DrawWithUnity, ReadOnly, PropertyRange(0, 10), LabelText("Ignored label")]
        public int unityDefaultField = 42;

        [Title("Sliders and bars", "PropertyRange, MinMaxSlider, ProgressBar")]
        [PropertyRange(0, 10)] public int level = 3;
        public float maxSpeed = 8f;
        [PropertyRange(0, nameof(maxSpeed))] public float speed = 2f;
        [MinMaxSlider(0, 20, true)] public Vector2 spawnRange = new Vector2(4f, 12f);
        [ProgressBar(0, 100)] public int health = 65;
        [ProgressBar(0, 1, 0.9f, 0.6f, 0.1f, Height = 8, DrawValueLabel = false)] public float charge = 0.4f;
        [ProgressBar(0, 100, ColorGetter = nameof(StaminaColor))] public int stamina = 30;

        [Title("Enums and toggles", "EnumToggleButtons, EnumPaging, ToggleLeft")]
        [EnumToggleButtons] public Difficulty difficulty = Difficulty.Normal;
        [EnumToggleButtons] public Weakness weakTo = Weakness.Fire | Weakness.Poison;
        [EnumPaging] public Difficulty pagedThrough = Difficulty.Hard;
        [ToggleLeft] public bool enabledFromTheStart = true;

        [Title("Text and paths", "MultiLineProperty, FilePath, FolderPath, InlineButton")]
        [MultiLineProperty(4)] public string description = "First line.\nSecond line.";
        [FolderPath] public string outputFolder = "Assets";
        [FilePath(Extensions = "txt,md")] public string notesFile = "";
        [InlineButton(nameof(NextName), "Next")] public string displayName = "Ember";

        [Title("Units", "Unit")]
        [Unit(Units.Meter)] public float bodyHeight = 1.8f;
        [Unit(Units.Meter, Units.Centimeter)] public float jumpHeight = 0.45f;
        [Unit(Units.Second, Units.Millisecond)] public float inputDelay = 0.12f;
        [Unit("rpm")] public float spin = 1200f;

        [Title("Unity pickers", "Tag, Layer, Scene, ColorPalette")]
        [Tag] public string targetTag = "Player";
        [Layer] public int hitLayer;
        [Scene] public string startScene = "";
        [ColorPalette] public Color tint = new Color(0.9f, 0.4f, 0.2f);

        [Title("Dropdowns", "ValueDropdown")]
        [ValueDropdown(nameof(Abilities))] public string ability = "Frost Nova";
        [ValueDropdown(nameof(FrameRates))] public int frameRate = 60;
        [ValueDropdown(nameof(FrameRates), OnlyChangeValueOnConfirm = true, DropdownWidth = 300, DropdownHeight = 180)]
        public int sizedFrameRatePicker = 60;
        [ValueDropdown(nameof(FrameRates), AppendNextDrawer = true, DisableGUIInAppendedDrawer = true)]
        public int presetOnlyFrameRate = 60;
        [ValueDropdown(nameof(Items), DropdownTitle = "Pick an item")] public string item = "Weapons/Sword";
        [ValueDropdown(nameof(Abilities), IsUniqueList = true, ExcludeExistingValuesInList = true)]
        public List<string> loadout = new List<string> { "Frost Nova" };
        [ValueDropdown(nameof(Abilities), DrawDropdownForListElements = false)]
        public List<string> pickOnAddOnly = new List<string> { "Meteor Fall" };
        [ValueDropdown(nameof(Abilities), DisableListAddButtonBehaviour = true)]
        public string[] pickOnRowsOnly = { "Aegis Shield" };

        [Title("Your own IMGUI", "CustomValueDrawer")]
        [CustomValueDrawer(nameof(DrawStars))] public int rating = 3;

        static readonly string[] Names = { "Ember", "Frost", "Gale", "Quake" };
        static readonly string[] Items = { "Weapons/Sword", "Weapons/Bow", "Armour/Shield", "Armour/Helmet", "Potions/Health" };
        static readonly ValueDropdownList<int> FrameRates = new ValueDropdownList<int> { { "30 fps", 30 }, { "60 fps", 60 }, { "120 fps", 120 }, { "Unlimited", -1 } };

        static string[] Abilities() => new[] { "Thunder Strike", "Frost Nova", "Meteor Fall", "Aegis Shield" };

        Color StaminaColor => stamina < 35 ? new Color(0.9f, 0.3f, 0.3f) : new Color(0.3f, 0.7f, 0.4f);

        void NextName() => displayName = Names[(System.Array.IndexOf(Names, displayName) + 1) % Names.Length];

        int DrawStars(int value, GUIContent label)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(150f));
            for (var star = 1; star <= 5; star++)
            {
                if (GUILayout.Button(star <= value ? "★" : "☆", GUILayout.Width(26f))) value = star;
            }

            GUILayout.EndHorizontal();
            return value;
        }
    }
}
