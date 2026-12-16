using System;
using UnityEngine;

namespace BoiledInspector.Samples
{

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class StarsAttribute : Attribute
    {
        public int Max { get; }

        public StarsAttribute(int max) => Max = max;
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class BadgeAttribute : Attribute
    {
        public string Text { get; }

        public BadgeAttribute(string text) => Text = text;
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class FirstNoteAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)]
    public sealed class CardGroupAttribute : PropertyGroupAttribute
    {

        public string Accent { get; set; } = "#3C8CE7";

        public CardGroupAttribute(string groupId) : base(groupId)
        {
        }
    }

    [TypeInfoBox("Extending. These sample attributes are not part of BoiledInspector: they are defined in this sample, with an AttributeDrawer, two AttributeDecorators and an AttributeGroupDrawer in its Editor folder.")]
    public sealed class ExtensionPage : ShowcasePage
    {
        [Title("AttributeDrawer", "Replaces how the value is drawn")]
        [Stars(5)] public int rating = 3;
        [Stars(10)] public int outOfTen = 7;

        [Title("AttributeDecorator", "Adds around a member and leaves its drawing alone")]
        [Badge("second: Order 0"), FirstNote] public int orderedDecorators = 1;
        [Badge("beta")] public float experimentalSetting = 0.5f;
        [Badge("deprecated")] [PropertyRange(0, 10)] public int oldSetting = 4;

        [TitleGroup("AttributeGroupDrawer", "Draws a group of your own. It nests by path inside the built-in groups, and they nest inside it")]
        [CardGroup("AttributeGroupDrawer/Ember", Accent = "#E8743B")] [LabelText("Class")] public string emberClass = "Mage";
        [CardGroup("AttributeGroupDrawer/Ember")] [LabelText("Level")] [PropertyRange(1, 99)] public int emberLevel = 12;
        [HorizontalGroup("AttributeGroupDrawer/Ember/Stats", LabelWidth = 30)] [LabelText("HP")] public int emberHp = 120;
        [HorizontalGroup("AttributeGroupDrawer/Ember/Stats", LabelWidth = 30)] [LabelText("MP")] public int emberMp = 80;

        [CardGroup("AttributeGroupDrawer/Bramble", Accent = "#4CAF50")] [LabelText("Class")] public string brambleClass = "Ranger";
        [CardGroup("AttributeGroupDrawer/Bramble")] [LabelText("Level")] [PropertyRange(1, 99)] public int brambleLevel = 9;
        [HorizontalGroup("AttributeGroupDrawer/Bramble/Stats", LabelWidth = 30)] [LabelText("HP")] public int brambleHp = 95;
        [HorizontalGroup("AttributeGroupDrawer/Bramble/Stats", LabelWidth = 30)] [LabelText("MP")] public int brambleMp = 40;
    }
}
