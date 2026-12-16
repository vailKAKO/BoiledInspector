using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class PositionalTableIntegerDraftWindow : EditorWindow
    {
        System.IDisposable ownedDraft;
        System.Action<string> updateDraft;
        System.Func<PositionalTableIntegerDraft.Result> tryApply;
        [SerializeField] string draftText;
        System.Action<bool> returnFocus;
        bool committed;
        bool selectAll = true;
        [SerializeField] string location;

        public static PositionalTableIntegerDraftWindow ShowDraft(PositionalTableIntegerDraft draft, Rect? initialPosition = null, System.Action<bool> returnFocus = null, bool selectAll = true, string location = null)
            => draft == null ? null : ShowCore(draft, draft.DraftText, text => draft.DraftText = text, draft.TryApply, initialPosition, returnFocus, selectAll, location);

        static PositionalTableIntegerDraftWindow ShowCore(System.IDisposable owned, string text, System.Action<string> update,
            System.Func<PositionalTableIntegerDraft.Result> apply, Rect? initialPosition, System.Action<bool> returnFocus = null, bool selectAll = true, string location = null)
        {
            var window = CreateInstance<PositionalTableIntegerDraftWindow>();
            window.titleContent = new GUIContent("Edit Table Value");
            window.minSize = new Vector2(320, 110);
            if (initialPosition.HasValue) window.position = initialPosition.Value;
            window.draftText = text;
            window.ownedDraft = owned;
            window.updateDraft = update;
            window.tryApply = apply;
            window.returnFocus = returnFocus;
            window.selectAll = selectAll;
            window.location = location;
            window.ShowUtility();
            return window;
        }

        void CreateGUI()
        {
            var field = new TextField("Value") { name = "table-draft-input", value = draftText ?? string.Empty };
            field.RegisterValueChangedCallback(evt =>
            {
                draftText = evt.newValue;
                updateDraft?.Invoke(draftText);
            });
            if (!string.IsNullOrEmpty(location))
            {
                var label = new Label(location) { name = "table-draft-context" };
                label.style.whiteSpace = WhiteSpace.Normal;
                rootVisualElement.Add(label);
            }
            rootVisualElement.Add(field);

            var status = new HelpBox(ownedDraft == null ? "The original editor is no longer available. Copy the draft before reopening this editor." : "",
                HelpBoxMessageType.Info) { name = "table-draft-status" };
            status.style.display = ownedDraft == null ? DisplayStyle.Flex : DisplayStyle.None;
            rootVisualElement.Add(status);

            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.Add(new Button(() => EditorGUIUtility.systemCopyBuffer = draftText ?? string.Empty)
                { text = "Copy Draft", name = "table-draft-copy" });
            void Submit()
            {
                if (ownedDraft == null || tryApply == null) return;
                var outcome = tryApply();
                if (outcome == PositionalTableIntegerDraft.Result.Success || outcome == PositionalTableIntegerDraft.Result.Unchanged)
                {
                    committed = true;
                    Close();
                    return;
                }

                status.text = outcome switch
                {
                    PositionalTableIntegerDraft.Result.InvalidInput =>
                        "Enter an integer or an expression with a result in the 32-bit integer range.",
                    PositionalTableIntegerDraft.Result.Pending =>
                        "Another edit is pending. Cancel it and retry, or apply it and reopen this row using Copy Draft.",
                    _ => "The row or value could not be confirmed. Copy your draft before reopening the row."
                };
                status.style.display = DisplayStyle.Flex;
            }
            var apply = new Button(Submit) { text = "Apply", name = "table-draft-apply" };
            apply.SetEnabled(ownedDraft != null);
            buttons.Add(apply);
            buttons.Add(new Button(Close) { text = "Cancel", name = "table-draft-cancel" });
            rootVisualElement.Add(buttons);
            rootVisualElement.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape)
                {
                    evt.StopImmediatePropagation();
                    Close();
                }
                else if ((evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) &&
                    (evt.target == field || evt.target is VisualElement leaf && field.Contains(leaf)))
                {
                    evt.StopImmediatePropagation();
                    Submit();
                }
            }, TrickleDown.TrickleDown);
            field.schedule.Execute(() =>
            {
                field.Focus();
                if (selectAll) field.SelectAll();
                else field.SelectRange(field.value.Length, field.value.Length);
            });
        }

        void OnDisable()
        {
            ownedDraft?.Dispose();
            ownedDraft = null;
            updateDraft = null;
            tryApply = null;
            var focus = returnFocus;
            returnFocus = null;
            focus?.Invoke(committed);
        }
    }
}
