using UnityEngine;

namespace BoiledInspector.Samples
{

    [TypeInfoBox("Conditions are re-evaluated about ten times a second, not on every repaint. Toggle the checkboxes and watch.")]
    public sealed class ConditionsPage : ShowcasePage
    {
        [Title("ShowIf, HideIf")]
        public bool advanced;
        [ShowIf(nameof(advanced))] public float shownWhileAdvanced = 1f;
        [HideIf(nameof(advanced))] public float hiddenWhileAdvanced = 2f;

        public Difficulty difficulty = Difficulty.Normal;
        [ShowIf(nameof(difficulty), Difficulty.Hard)] public int onlyOnHard = 3;
        [ShowIf("@difficulty != Difficulty.Easy && advanced")] public int advancedAndNotEasy = 7;

        [Title("EnableIf, DisableIf, ReadOnly")]
        public bool locked;
        [DisableIf(nameof(locked))] public string editableUnlessLocked = "DisableIf(locked)";
        [EnableIf(nameof(locked))] public string editableOnlyWhileLocked = "EnableIf(locked)";
        [ReadOnly] public string neverEditable = "ReadOnly";

        [Title("VisibleWhen, EditableWhen", "Locked prevents edits even when the setting is visible.")]
        public bool showSetting = true;
        [VisibleWhen(nameof(showSetting)), EditableWhen(nameof(locked), false)]
        public float advancedSetting = 1f;

        [Title("Play mode and edit mode", "DisableInPlayMode, DisableInEditorMode, HideInPlayMode, HideInEditorMode")]
        [DisableInPlayMode] public int setBeforePlaying = 1;
        [DisableInEditorMode] public int tuneWhilePlaying = 1;
        [HideInPlayMode] public string goneWhilePlaying = "HideInPlayMode";
        [HideInEditorMode] public string onlyWhilePlaying = "HideInEditorMode";

        [Title("Whole groups on a condition", "ShowIfGroup, HideIfGroup")]
        public bool useOverrides;
        [ShowIfGroup("Overrides", Condition = nameof(useOverrides))] public float gravityOverride = 9.81f;
        [ShowIfGroup("Overrides")] public float dragOverride = 0.1f;
        [HideIfGroup("Defaults", Condition = nameof(useOverrides))] [ReadOnly] public string usingDefaults = "The defaults are in use.";
    }
}
