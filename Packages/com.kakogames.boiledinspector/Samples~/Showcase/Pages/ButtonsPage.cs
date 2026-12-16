using UnityEngine;

namespace BoiledInspector.Samples
{

    [TypeInfoBox("Buttons and callbacks. Buttons write to the Console unless they change a value on this page.")]
    public sealed class ButtonsPage : ShowcasePage
    {

        [TitleGroup("Button")] [ReadOnly] public int counter;

        [TitleGroup("Button")] [Button] void Increment() => counter++;
        [TitleGroup("Button")] [Button(DirtyOnClick = false)] int PreviewTotal(int amount = 1) => counter + amount;
        [TitleGroup("Button")] [Button("A button with its own label")] void Decrement() => counter--;
        [TitleGroup("Button")] [Button(ButtonSizes.Large)] void LargeButton() => counter += 10;
        [TitleGroup("Button")] [Button("Forty pixels tall", 40)] void TallButton() => counter = 0;
        [TitleGroup("Button")] [Button] [GUIColor(0.95f, 0.45f, 0.4f)] void TintedWithGUIColor() => counter = 0;
        [TitleGroup("Button")] [Button] [EnableIf("@counter > 0")] void EnabledWhileTheCounterIsPositive() => counter--;

        [TitleGroup("Button")]
        [Button("With parameters")]
        void Greet(string who = "world", int times = 2)
        {
            for (var i = 0; i < times; i++) Debug.Log("Hello, " + who);
        }

        [System.Serializable]
        public sealed class CounterChange
        {
            [LabelText("Amount to add")] public int amount = 3;
            public string note = "Changed from a class parameter";
        }

        [TitleGroup("Button")]
        [Button("With a class parameter")]
        void ApplyChange(CounterChange change)
        {
            counter += change.amount;
            Debug.Log(change.note);
        }

        [TitleGroup("OnInspectorGUI", "IMGUI inside the UI Toolkit inspector, with KGUI helpers")]
        [OnInspectorGUI(nameof(DrawBefore), nameof(DrawAfter))] public int betweenTwoImguiCalls = 5;



#if UNITY_EDITOR
        [TitleGroup("OnInspectorGUI")]
        [OnInspectorGUI]
        void DrawSummary()
        {
            KGUI.BeginBox("Drawn by an [OnInspectorGUI] method");
            GUILayout.Label("Counter: " + counter + "   Between: " + betweenTwoImguiCalls);
            KGUI.EndBox();
        }
#endif


        [TitleGroup("Inspector callbacks")]
        [InfoBox("OnInspectorInit: built. OnInspectorDispose: panel detached. OnInspectorDisable: Editor disabled. OnInspectorDestroy: Editor destroyed.")]
        [ShowInInspector] [ReadOnly] int timesOpened;
        [TitleGroup("Inspector callbacks")]
        [ShowInInspector] [ReadOnly] int timesClosed;
        [TitleGroup("Inspector callbacks")]
        [ShowInInspector] [DisplayAsString] [OnStateUpdate(nameof(Tick))] string clock = "";

        [TitleGroup("Inspector callbacks")]
        [ShowInInspector, ReadOnly] int editorsDestroyed;
        [TitleGroup("Inspector callbacks")]
        [ShowInInspector, ReadOnly] int editorsDisabled;
        [OnInspectorDisable] void EditorDisabled() => editorsDisabled++;
        [OnInspectorDestroy] void EditorDestroyed() => editorsDestroyed++;

        [OnInspectorInit] void Opened() => timesOpened++;
        [OnInspectorDispose] void Closed() => timesClosed++;
        void Tick() => clock = System.DateTime.Now.ToString("HH:mm:ss");

        [Title("CustomContextMenu, DisableContextMenu", "Right-click the labels")]
        [CustomContextMenu("Set to 100", nameof(SetScoreToHundred))] public int score = 50;
        [DisableContextMenu] public int noRightClickMenu = 1;

        void DrawBefore() => GUILayout.Label("drawn before the field", GUI.skin.label);
        void DrawAfter() => GUILayout.Label("drawn after the field", GUI.skin.label);
        void SetScoreToHundred() => score = 100;
    }
}
