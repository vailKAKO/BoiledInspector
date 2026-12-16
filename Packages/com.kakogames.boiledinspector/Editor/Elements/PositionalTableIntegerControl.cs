using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{
    internal static class PositionalTableIntegerControl
    {
        sealed class ActiveEditor { public PositionalTableIntegerDraftWindow Window; }
        static readonly ConditionalWeakTable<InspectorTree, ActiveEditor> LeaseByTree = new();
        public static VisualElement CreateInline(MemberContext context)
        {
            if (context.Scope.ParentReference != null || !Supports(context)) return null;
            var path = context.Property.propertyPath;
            var element = path.LastIndexOf(".Array.data[", StringComparison.Ordinal);
            if (element < 0) return null;
            var end = path.IndexOf(']', element);
            if (end < 0) return null;
            var rowPath = path.Substring(0, end + 1);
            var property = context.Property;
            if (context.Layout.ValueType == typeof(int) && property.numericType == SerializedPropertyNumericType.Int32)
                return CreateInline(context, rowPath, new IntegerField { isDelayed = true },
                    p => p.numericType == SerializedPropertyNumericType.Int32, p => p.intValue, (p, value) => p.intValue = value,
                    (left, right) => left == right, _ => true);
            if (context.Layout.ValueType == typeof(float) && property.numericType == SerializedPropertyNumericType.Float)
                return CreateInline(context, rowPath, new FloatField { isDelayed = true },
                    p => p.numericType == SerializedPropertyNumericType.Float, p => p.floatValue, (p, value) => p.floatValue = value,
                    (left, right) => BitConverter.SingleToInt32Bits(left) == BitConverter.SingleToInt32Bits(right),
                    value => !float.IsNaN(value) && !float.IsInfinity(value));
            if (context.Layout.ValueType == typeof(string) && property.propertyType == SerializedPropertyType.String)
                return CreateInline(context, rowPath, new TextField { isDelayed = true },
                    p => p.propertyType == SerializedPropertyType.String, p => p.stringValue, (p, value) => p.stringValue = value,
                    (left, right) => string.Equals(left, right, StringComparison.Ordinal), _ => true);
            return null;
        }

        static VisualElement CreateInline<T>(MemberContext context, string rowPath, BaseField<T> field,
            Func<SerializedProperty, bool> matchesType, Func<SerializedProperty, T> read,
            Action<SerializedProperty, T> write, Func<T, T, bool> equals, Func<T, bool> valid)
        {
            var tree = context.Tree;
            var source = tree.SerializedObject;
            var target = tree.Targets[0];
            var path = context.Property.propertyPath;
            field.label = context.Label;
            field.tooltip = context.Tooltip;
            FieldLabels.Apply(field, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            var shownValue = read(context.Property);
            field.SetValueWithoutNotify(shownValue);
            if (tree.Targets.Length != 1)
            {
                field.showMixedValue = context.Property.hasMultipleDifferentValues;
                field.SetEnabled(false);
                field.tooltip = "Select one object to edit a delayed value in this list.";
                return field;
            }
            var shownStamp = EditorUtility.GetDirtyCount(target);
            var paintedStamp = shownStamp;
            var status = context.Tooltip;
            SerializedObject captured = null;
            int capturedStamp = 0, capturedUndo = 0;
            IPanel capturedPanel = null;
            bool editing = false, awaitingRefocus = false;
            int focusEpoch = 0;

            void Release()
            {
                captured?.Dispose();
                captured = null;
                capturedPanel = null;
            }

            bool Allowed()
            {
                if (!target || field.panel == null || !ChoiceField.CanShowPicker(field) || source.hasModifiedProperties ||
                    source.targetObject != target) return false;
                return Decorators.AllowsPickerCommit(field) && !source.hasModifiedProperties;
            }

            void Remember()
            {
                if (!editing || awaitingRefocus || captured != null || !Allowed() ||
                    shownStamp != EditorUtility.GetDirtyCount(target)) return;
                var snapshot = new SerializedObject(target);
                try
                {
                    using var shown = source.FindProperty(rowPath);
                    using var row = snapshot.FindProperty(rowPath);
                    using var selected = snapshot.FindProperty(path);
                    if (shown == null || row == null || selected == null || !selected.editable ||
                        !matchesType(selected) || !equals(read(selected), shownValue) ||
                        !SerializedProperty.DataEquals(shown, row)) return;
                    captured = snapshot;
                    capturedStamp = shownStamp;
                    capturedUndo = tree.UndoVersion;
                    capturedPanel = field.panel;
                }
                finally { if (captured != snapshot) snapshot.Dispose(); }
            }

            bool Current() => captured != null && !awaitingRefocus && field.panel == capturedPanel &&
                capturedUndo == tree.UndoVersion && target && capturedStamp == EditorUtility.GetDirtyCount(target);

            void Restore(bool stale)
            {
                if (stale)
                {
                    awaitingRefocus = true;
                    field.style.borderBottomColor = new Color(0.9f, 0.6f, 0.1f);
                    field.style.borderBottomWidth = 1;
                    field.tooltip = source.hasModifiedProperties
                        ? "Not saved. Finish the other inspector edit before trying again."
                        : "Not saved. The row changed or the value could not be confirmed. Select the refreshed row.";
                }
                else
                {
                    field.SetValueWithoutNotify(shownValue);
                    field.style.borderBottomColor = StyleKeyword.Null;
                    field.style.borderBottomWidth = StyleKeyword.Null;
                    field.tooltip = status;
                }
                Release();
            }

            field.RegisterCallback<FocusInEvent>(_ =>
            {
                if (editing) return;
                Release();

                ++focusEpoch;
                editing = true;
                awaitingRefocus = false;
                Restore(false);
                if (target && shownStamp != EditorUtility.GetDirtyCount(target))
                {
                    Restore(true);
                    field.GetFirstAncestorOfType<CollectionElement>()?.RefreshPositionalRowsAfterConflict(field);
                    return;
                }
                Remember();
            });
            field.RegisterCallback<FocusOutEvent>(evt =>
            {
                if (evt.relatedTarget is VisualElement next && (next == field || field.Contains(next))) return;
                editing = false;
                var epoch = ++focusEpoch;
                field.schedule.Execute(() => { if (epoch == focusEpoch) Release(); });
            });
            field.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                ++focusEpoch;
                editing = false;
                awaitingRefocus = true;
                Release();
            });
            field.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape)
                {
                    Restore(false);
                    return;
                }
                Remember();
            }, TrickleDown.TrickleDown);
            field.RegisterCallback<ChangeEvent<T>>(evt =>
            {
                if (evt.target != field) return;
                evt.StopImmediatePropagation();
                if (!Current() || !Allowed() || !Current())
                {
                    Restore(true);
                    return;
                }

                using var current = new SerializedObject(target);
                using var oldRow = captured.FindProperty(rowPath);
                using var row = current.FindProperty(rowPath);
                using var ownerRow = source.FindProperty(rowPath);
                using var selected = current.FindProperty(path);
                using var expected = captured.FindProperty(path);
                if (expected == null || oldRow == null || row == null || ownerRow == null || selected == null || !selected.editable ||
                    !matchesType(selected) || !valid(evt.newValue) ||
                    !SerializedProperty.DataEquals(oldRow, row) || !SerializedProperty.DataEquals(ownerRow, row) ||
                    !Current())
                {
                    Restore(true);
                    return;
                }

                if (equals(read(selected), evt.newValue))
                {
                    Restore(false);
                    return;
                }

                write(selected, evt.newValue);
                if (!equals(read(selected), evt.newValue))
                {
                    Restore(true);
                    return;
                }
                write(expected, evt.newValue);
                Undo.IncrementCurrentGroup();
                Undo.SetCurrentGroupName("Edit table value");
                bool changed;
                try { changed = current.ApplyModifiedProperties(); }
                finally { Undo.IncrementCurrentGroup(); }
                if (!changed)
                {
                    Restore(true);
                    return;
                }

                if (!target || field.panel == null || captured == null)
                {
                    Release();
                    return;
                }

                using var after = new SerializedObject(target);
                using var committed = after.FindProperty(path);
                using var afterRow = after.FindProperty(rowPath);
                var canContinue = captured != null && afterRow != null &&
                    SerializedProperty.DataEquals(oldRow, afterRow) && !source.hasModifiedProperties;
                if (canContinue) source.Update();
                var latestStamp = EditorUtility.GetDirtyCount(target);
                Release();
                shownValue = committed == null ? evt.newValue : read(committed);
                if (canContinue) shownStamp = latestStamp;
                paintedStamp = latestStamp;
                field.SetValueWithoutNotify(shownValue);
                tree.MarkDataChanged();
            });
            tree.AddUpdater(field, () =>
            {
                if (editing || captured != null || !target || source.hasModifiedProperties) return;
                var currentStamp = EditorUtility.GetDirtyCount(target);
                if (currentStamp == paintedStamp) return;
                var live = tree.PrefabOverrideView(0);
                if (live == null) return;
                using var liveProperty = live.FindProperty(path);
                using var ownerRow = source.FindProperty(rowPath);
                using var liveRow = live.FindProperty(rowPath);
                if (ownerRow == null || liveRow == null || liveProperty == null || !matchesType(liveProperty) ||
                    !SerializedProperty.DataEquals(ownerRow, liveRow)) return;
                shownValue = read(liveProperty);
                paintedStamp = currentStamp;
                field.SetValueWithoutNotify(shownValue);
            });
            return field;
        }

        static bool Supports(MemberContext context, bool popup = false)
        {
            foreach (var attribute in context.Layout.Attributes)
                if (!(attribute is DelayedPropertyAttribute || attribute is SerializeField ||
                      attribute is TooltipAttribute || attribute is TableColumnWidthAttribute ||
                      attribute is LabelTextAttribute || !popup && (attribute is DelayedAttribute ||
                      attribute is ConditionAttribute || attribute is ReadOnlyAttribute ||
                      attribute is HideLabelAttribute || attribute is LabelWidthAttribute ||
                      attribute is PropertyGroupAttribute || attribute is PropertyTooltipAttribute))) return false;
            return true;
        }

        public static VisualElement Create(MemberContext context, Func<string> readClipboard = null)
        {
            if (!Supports(context, true)) return null;
            var rowPath = context.Scope.Parent.propertyPath;
            var suffix = rowPath.LastIndexOf(".Array.data[", StringComparison.Ordinal);
            if (suffix < 0) return null;
            var listPath = rowPath.Substring(0, suffix);
            var index = context.Scope.ListIndex;
            var source = context.Tree.SerializedObject;
            var target = context.Tree.Targets[0];
            var propertyPath = context.Property.propertyPath;
            var valueField = context.Layout.Member.Name;
            var value = context.Property.intValue;
            var stamp = context.Scope.TableDisplayStamp;
            var leaseGeneration = 0;
            var active = LeaseByTree.GetValue(context.Tree, _ => new ActiveEditor());

            var trigger = new Button { name = "ki-delayed-table-integer", text = "Edit " + value.ToString(CultureInfo.InvariantCulture) };
            trigger.AddToClassList("ki-delayed-table-integer");
            trigger.style.unityTextAlign = TextAnchor.MiddleLeft;
            trigger.tooltip = context.Tooltip ?? "Edit this value";

            void Open(string seed = null)
            {
                if (trigger.panel == null || !ChoiceField.CanShowPicker(trigger) ||
                    !Decorators.AllowsPickerCommit(trigger)) return;
                if (active.Window != null)
                {
                    active.Window.Focus();
                    return;
                }

                var panel = trigger.panel;
                var generation = leaseGeneration;
                var openedStamp = stamp;
                bool LeaseIsCurrent() => trigger.panel == panel && leaseGeneration == generation &&
                    ChoiceField.CanShowPicker(trigger);
                var draft = PositionalTableIntegerDraft.Open(source, listPath, index, valueField, value, stamp, LeaseIsCurrent);
                if (draft == null)
                {
                    trigger.tooltip = "The displayed row changed. Wait for the inspector to refresh, then edit it again.";
                    return;
                }

                if (seed != null) draft.DraftText = seed;
                var assetPath = AssetDatabase.GetAssetPath(target);
                var ownerDisplay = string.IsNullOrEmpty(assetPath) ? target.name : $"{target.name} ({assetPath})";
                var column = context.Scope.GuardedTableColumnName ?? context.DisplayName;
                var location = $"Asset: {ownerDisplay}\nTable: {listPath}\nRow index: {index}\nColumn: {column}";
                active.Window = PositionalTableIntegerDraftWindow.ShowDraft(draft, returnFocus: committed =>
                {
                    active.Window = null;
                    if (!LeaseIsCurrent() || target == null ||
                        (!committed && openedStamp != EditorUtility.GetDirtyCount(target))) return;
                    var closeStamp = EditorUtility.GetDirtyCount(target);
                    trigger.schedule.Execute(() =>
                    {
                        if (LeaseIsCurrent() && target != null && closeStamp == EditorUtility.GetDirtyCount(target)) trigger.Focus();
                    });
                }, selectAll: seed == null, location: location);
            }

            trigger.clicked += () => Open();
            trigger.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.F2 || evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                {
                    evt.StopImmediatePropagation();
                    Open();
                }
                else if (!evt.altKey && !evt.commandKey && !evt.ctrlKey &&
                    (evt.character is >= '0' and <= '9' || evt.character == '-'))
                {
                    evt.StopImmediatePropagation();
                    Open(evt.character.ToString());
                }
            }, TrickleDown.TrickleDown);
            trigger.RegisterCallback<ValidateCommandEvent>(evt =>
            {
                if (evt.commandName == "Paste") evt.StopImmediatePropagation();
            });
            trigger.RegisterCallback<ExecuteCommandEvent>(evt =>
            {
                if (evt.commandName != "Paste") return;
                evt.StopImmediatePropagation();
                Open(readClipboard != null ? readClipboard() : EditorGUIUtility.systemCopyBuffer);
            });
            trigger.RegisterCallback<DetachFromPanelEvent>(_ => leaseGeneration++);

            context.Tree.AddUpdater(trigger, () =>
            {
                if (target == null || source.hasModifiedProperties) return;
                using var current = source.FindProperty(propertyPath);
                if (current == null || current.propertyType != SerializedPropertyType.Integer) return;

                if (stamp != EditorUtility.GetDirtyCount(target))
                {
                    trigger.tooltip = "The table changed. Reopen the inspector before editing this row.";
                    return;
                }
                if (value == current.intValue) return;
                value = current.intValue;
                trigger.text = "Edit " + value.ToString(CultureInfo.InvariantCulture);
            });
            return trigger;
        }
    }
}
