using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector.Samples
{

    [TypeInfoBox("Expressions. A string that starts with @ is an expression over the object's members. $value is the member's own value, $index its position in a list.")]
    public sealed class ExpressionsPage : ShowcasePage
    {
        [Title("In messages")]
        public float baseDamage = 12f;
        public float multiplier = 1.5f;
        [InfoBox("@\"Damage per hit: \" + (baseDamage * multiplier).ToString(\"F1\")")]
        [InfoBox("@\"That is a lot.\"", InfoMessageType.Warning, "@baseDamage * multiplier > 40")]
        public int hitsPerSecond = 2;

        [Title("In conditions")]
        public int level = 5;
        public string title = "Knight";
        [ShowIf("@level >= 5 && title.Length > 0")] public string shownFromLevelFive = "level >= 5 && title.Length > 0";
        [EnableIf("@!Application.isPlaying")] public string editableOutsidePlayMode = "!Application.isPlaying";

        [Title("In limits and colours")]
        public int cap = 20;
        [MinValue(0)] [MaxValue("@cap * 2")] public int atMostTwiceTheCap = 30;
        [PropertyRange(0, "@cap")] public int sliderUpToTheCap = 8;
        [Button] [GUIColor("@Color.Lerp(Color.red, Color.green, sliderUpToTheCap / (float)cap)")] void ColourFollowsTheSlider() => sliderUpToTheCap = (sliderUpToTheCap + 4) % (cap + 1);
        [ProgressBar("@0", "@cap", ColorGetter = "@$value > cap / 2 ? Color.green : Color.yellow")] public int progress = 12;

        [Title("In validation", "The member's own value is $value")]
        [ValidateInput("@$value % 5 == 0", "Use a multiple of five.")] public int multipleOfFive = 12;
        [ValidateInput("@$value.StartsWith(\"KI-\")", "Codes start with KI-.", InfoMessageType.Warning)] public string code = "AB-001";

        [Title("In lists", "The position in the list is $index")]
        [ListDrawerSettings(ElementColor = "@$index < 3 ? new Color(1f, 0.85f, 0.2f, 0.15f) : Color.clear", Expanded = true)]
        public List<string> ranking = new List<string> { "gold", "silver", "bronze", "fourth", "fifth" };
    }
}
