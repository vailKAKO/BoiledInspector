using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector.Samples
{

    [TypeInfoBox("Values: limits, validation, change callbacks, and members Unity does not serialize.")]
    public sealed class ValuesPage : ShowcasePage
    {
        [Title("MinValue, MaxValue, Wrap")]
        [MinValue(0)] public int neverNegative = 5;
        [MaxValue(100)] public int atMostAHundred = 40;
        public int partyLimit = 6;
        [MinValue(1)] [MaxValue(nameof(partyLimit))] public int partySize = 3;
        [Wrap(0, 360)] public float angle = 350f;

        [Title("Required, ValidateInput")]
        [Required] public GameObject mustBeAssigned;
        [Required("Give the save file a name.")] public string saveName = "";
        [ValidateInput(nameof(IsEven), "Use an even number.")] public int evenOnly = 3;
        [ValidateInput("@$value.Length <= 8", "At most 8 characters.", InfoMessageType.Warning)] public string shortCode = "ABCDEFGHIJ";

        [Title("OnValueChanged, DelayedProperty")]
        [OnValueChanged(nameof(Recount))] public string countMyCharacters = "hello";
        [ReadOnly] public int characters = 5;
        [DelayedProperty] [OnValueChanged(nameof(CountCommit))] public string appliedOnEnter = "type, then press Enter";
        [ReadOnly] public int timesApplied;

        [TitleGroup("ShowInInspector, EnableGUI, DisplayAsString", "Properties, and fields Unity does not serialize")]
        public float width = 4f;
        [TitleGroup("ShowInInspector, EnableGUI, DisplayAsString")] public float height = 2.5f;
        [TitleGroup("ShowInInspector, EnableGUI, DisplayAsString")] [ShowInInspector] float Area => width * height;
        [TitleGroup("ShowInInspector, EnableGUI, DisplayAsString")] [ShowInInspector] [EnableGUI] string NotGreyedOut => "EnableGUI keeps a getter-only property from being greyed out";
        [TitleGroup("ShowInInspector, EnableGUI, DisplayAsString")] [ShowInInspector] int HeightInCentimetres { get => Mathf.RoundToInt(height * 100f); set => height = value / 100f; }
        [TitleGroup("ShowInInspector, EnableGUI, DisplayAsString")] [DisplayAsString] public string buildId = "2026.12-a";
        [TitleGroup("ShowInInspector, EnableGUI, DisplayAsString")] [ShowInInspector] Dictionary<string, int> scoresThisSession = new Dictionary<string, int> { { "alice", 12 }, { "bob", 7 } };
        [TitleGroup("ShowInInspector, EnableGUI, DisplayAsString")] [ShowInInspector] List<string> logThisSession = new List<string> { "opened", "edited" };

        [Title("InlineProperty")]
        [InlineProperty] public MinMax damage = new MinMax { min = 3f, max = 9f };
        public MinMax sameTypeWithoutInlineProperty = new MinMax { min = 1f, max = 2f };

        bool IsEven(int value) => value % 2 == 0;
        void Recount() => characters = countMyCharacters.Length;
        void CountCommit() => timesApplied++;
    }
}
