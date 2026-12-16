using UnityEngine;

namespace BoiledInspector.Samples
{

    [TypeInfoBox("Labels and decoration. Each heading names the attributes used under it. TypeInfoBox drew this box.")]
    public sealed class LabelsAndDecorationPage : ShowcasePage
    {
        [Title("LabelText, LabelWidth, HideLabel", "What the label says and how much room it takes")]
        [LabelText("Hit points")] public int hp = 120;
        [LabelWidth(260)] public float aLabelThatNeedsMoreRoomThanUsual = 1.5f;
        [HideLabel] public string noLabel = "HideLabel: the value takes the whole row";

        [Title("SuffixLabel, PropertyTooltip")]
        [SuffixLabel("sec")] public float cooldown = 0.35f;
        [SuffixLabel("px", true)] public int iconSize = 64;
        [PropertyTooltip("Shown when the pointer rests on the label.")] public int restThePointerOnMyLabel = 3;

        [Title("Title", "Centred, with a subtitle and without the line", TitleAlignments.Centered, false)]
        public int underACentredTitle;

        [Title("InfoBox, DetailedInfoBox")]
        [InfoBox("An info box above a member.")]
        public int info;

        [InfoBox("This warning is only there while the number is negative.", InfoMessageType.Warning, nameof(IsNegative))]
        public int tryANegativeNumber = -1;

        [DetailedInfoBox("Click this box to read more.", "The second text appears after a click. Use it for the long explanation nobody needs every time.")]
        public int details;

        [Title("Blockquote, HorizontalLine")]
        [Blockquote("A quote-styled note for guidance between fields.")]
        public int afterAQuote;

        [HorizontalLine(0.2f, 0.6f, 1f, 1f, 2f)]
        public int afterAColouredLine;

        [Title("GUIColor, PropertySpace, Indent")]
        [GUIColor(0.4f, 0.9f, 0.5f)] public string tinted = "GUIColor(r, g, b)";
        [GUIColor(nameof(HealthColor))] [PropertyRange(0, 100)] public int tintFollowsTheValue = 80;
        [PropertySpace(12, 12)] public int spaceAboveAndBelow;
        [Indent] public int indentedOnce;
        [Indent(2)] public int indentedTwice;

        [Title("PropertyOrder, ShowDrawerChain")]
        [PropertyOrder(100)] public string declaredHereDrawnLast = "PropertyOrder(100) moved me to the end";
        [ShowDrawerChain] [PropertyRange(0, 1)] public float whoDrawsMe = 0.5f;

        bool IsNegative => tryANegativeNumber < 0;
        Color HealthColor => Color.Lerp(new Color(1f, 0.4f, 0.4f), new Color(0.5f, 1f, 0.6f), tintFollowsTheValue / 100f);
    }
}
