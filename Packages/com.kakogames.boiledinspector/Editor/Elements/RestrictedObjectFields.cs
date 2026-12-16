using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{
    internal static class RestrictedObjectFields
    {
        public static bool Applies(MemberContext context) =>
            context.Property != null && context.Property.propertyType == SerializedPropertyType.ObjectReference &&
            (context.Layout.Has<SceneObjectsOnlyAttribute>() || context.Layout.Has<ChildGameObjectsOnlyAttribute>());

        public static ObjectField Create(MemberContext context)
        {
            var property = context.Property.Copy();
            var source = property.serializedObject;
            var targets = context.Tree.Targets;
            var path = property.propertyPath;
            var locations = path.IndexOf('.') < 0 ? null : new PropertyLocation[targets.Length];
            int locationVersion = -1;
            bool valid = false;

            bool CheckLocations(SerializedProperty current, bool capture)
            {
                if (locations == null) return true;
                for (var i = 0; i < targets.Length; i++)
                {
                    if (targets[i] == null) return false;
                    var location = locations[i] ??= new PropertyLocation(path);
                    if (targets.Length == 1)
                    {
                        if (!location.Check(current, capture)) return false;
                        continue;
                    }
                    using var single = new SerializedObject(targets[i]);
                    using var targetField = single.FindProperty(path);
                    if (targetField == null || targetField.propertyType != SerializedPropertyType.ObjectReference ||
                        !location.Check(targetField, capture)) return false;
                }
                return true;
            }

            var field = new ObjectField(context.Label ?? string.Empty)
            {
                tooltip = context.Tooltip,
                objectType = context.Layout.ValueType,
                allowSceneObjects = !context.Layout.Has<AssetsOnlyAttribute>() && !System.Array.Exists(targets, EditorUtility.IsPersistent)
            };
            FieldLabels.Apply(field, context.Scope, context.Label == null, context.ExplicitLabelWidth);

            var holding = false;
            var shownId = SerializedReferenceIdentity.Get(property);
            var shownMixed = false;
            Object[] mixedValues = null;
            Object ReadTarget(int index) => context.Scope.OwnerType.IsInstanceOfType(context.Scope.Owner.Get(index))
                ? context.Value.Get(index) as Object : null;

            void Sync()
            {

                using var nested = locations == null ? null : source.FindProperty(path);
                var current = locations == null ? property : nested;
                if (current == null || current.propertyType != SerializedPropertyType.ObjectReference)
                {
                    valid = false;
                    field.SetValueWithoutNotify(null);
                    return;
                }
                var value = current.objectReferenceValue;
                if (field.value != value) field.SetValueWithoutNotify(value);
                field.showMixedValue = current.hasMultipleDifferentValues;
                if (holding) return;

                if (!valid || locationVersion != context.Tree.DataVersion)
                {
                    valid = CheckLocations(current, true);
                    locationVersion = context.Tree.DataVersion;
                }
                shownId = SerializedReferenceIdentity.Get(current);
                shownMixed = field.showMixedValue;
                if (!shownMixed) return;
                mixedValues ??= new Object[targets.Length];
                for (var i = 0; i < targets.Length; i++) mixedValues[i] = ReadTarget(i);
            }

            bool MatchesDisplay(SerializedProperty current)
            {
                if (!valid || current == null || current.propertyType != SerializedPropertyType.ObjectReference ||
                    shownId != SerializedReferenceIdentity.Get(current) ||
                    shownMixed != current.hasMultipleDifferentValues || !CheckLocations(current, false)) return false;
                if (!shownMixed) return true;
                for (var i = 0; i < targets.Length; i++)
                    if (!ReferenceEquals(mixedValues[i], ReadTarget(i))) return false;
                return true;
            }

            PropertyChrome.Attach(context, field, matchesDisplay: MatchesDisplay);

            void StartInput()
            {
                if (holding)
                {
                    holding = false;
                    valid = false;
                    Sync();
                }
                holding = true;
            }

            field.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button == 0) StartInput();
            }, TrickleDown.TrickleDown);
            field.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Space || evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter ||
                    evt.keyCode == KeyCode.Backspace || evt.keyCode == KeyCode.Delete) StartInput();
            }, TrickleDown.TrickleDown);
            if (context.Layout.Has<SceneObjectsOnlyAttribute>())
            {

                var display = field.Q(className: ObjectField.objectUssClassName);
                bool RejectAssetDrag(EventBase evt, Vector2 mousePosition)
                {
                    if (!field.enabledInHierarchy || display == null || !(evt.target is VisualElement target)) return false;
                    var overDisplay = target == display || display.Contains(target);
#if !UNITY_6000_0_OR_NEWER
                    overDisplay |= target == field && display.worldBound.Contains(mousePosition);
#endif
                    if (!overDisplay) return false;
                    var references = DragAndDrop.objectReferences;
                    if (references.Length == 0) return false;
                    foreach (var reference in references)
                        if (reference == null || !EditorUtility.IsPersistent(reference)) return false;

                    DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
#if !UNITY_6000_0_OR_NEWER
                    evt.PreventDefault();
#endif
                    evt.StopImmediatePropagation();
                    return true;
                }

                field.RegisterCallback<DragUpdatedEvent>(evt => RejectAssetDrag(evt, evt.mousePosition), TrickleDown.TrickleDown);
                field.RegisterCallback<DragPerformEvent>(evt =>
                {
                    if (!RejectAssetDrag(evt, evt.mousePosition)) StartInput();
                }, TrickleDown.TrickleDown);
            }
            else field.RegisterCallback<DragPerformEvent>(_ => StartInput(), TrickleDown.TrickleDown);

            void FinishInput()
            {
                holding = false;
                valid = false;
                if (field.panel != null) Sync();
            }

            field.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != field) return;
                if (System.Array.Exists(targets, target => target == null)) return;
                holding = true;
                var candidate = evt.newValue;

                bool Ready() => field.panel != null && ChoiceField.CanShowPicker(field) && !source.hasModifiedProperties;
                if (!Ready() || !Decorators.AllowsPickerCommit(field) || !Ready())
                {
                    FinishInput();
                    evt.StopImmediatePropagation();
                    return;
                }

                if (targets.Length > 1) source.SetIsDifferentCacheDirty();
                source.Update();
                using var current = source.FindProperty(path);
                if (!MatchesDisplay(current))
                {
                    FinishInput();
                    evt.StopImmediatePropagation();
                    return;
                }
                for (var i = 0; i < targets.Length; i++)
                {
                    if (current.editable && context.Scope.OwnerType.IsInstanceOfType(context.Scope.Owner.Get(i)) &&
                        Accepts(context, targets[i], context.Layout.ValueType, candidate)) continue;
                    FinishInput();
                    evt.StopImmediatePropagation();
                    Debug.LogWarning($"BoiledInspector: {context.DisplayName} cannot take this reference on every selected object. Nothing was changed.");
                    return;
                }

                current.objectReferenceValue = candidate;
                source.ApplyModifiedProperties();
                FinishInput();
            });
            context.Tree.AddUpdater(field, Sync);
            return field;
        }

        internal static bool AllowsChoice(MemberContext context, Object target, System.Type targetType, object value)
        {

            if (!typeof(Object).IsAssignableFrom(targetType)) return true;
            return value == null || value is Object candidate && Accepts(context, target, targetType, candidate);
        }

        static bool Accepts(MemberContext context, Object target, System.Type targetType, Object value)
        {
            if (value == null) return ReferenceEquals(value, null);
            if (!targetType.IsInstanceOfType(value)) return false;
            var persistent = EditorUtility.IsPersistent(value);
            if (persistent && context.Layout.Has<SceneObjectsOnlyAttribute>()) return false;
            if (!persistent && (context.Layout.Has<AssetsOnlyAttribute>() || EditorUtility.IsPersistent(target))) return false;

            var candidate = value is Component component ? component.transform : (value as GameObject)?.transform;
            var rule = context.Layout.Get<ChildGameObjectsOnlyAttribute>();
            if (!(target is Component host)) return rule == null;
            if (candidate != null && !persistent && candidate.gameObject.scene != host.gameObject.scene) return false;
            return rule == null || candidate != null && candidate.IsChildOf(host.transform) &&
                (rule.IncludeSelf || candidate != host.transform);
        }

        public static void Watch(MemberContext context)
        {
            var warning = new InspectorMessageBox(
                context.Layout.Has<ChildGameObjectsOnlyAttribute>()
                    ? $"{context.DisplayName} must be in each selected object's hierarchy."
                    : $"{context.DisplayName} must be a scene object.",
                HelpBoxMessageType.Warning);
            context.AddBefore(warning, MemberContext.Slot.Message);

            void Check(SerializedProperty property)
            {
                var targets = context.Tree.Targets;
                var mixed = property.hasMultipleDifferentValues;
                for (var i = 0; i < targets.Length; i++)
                {
                    if (targets[i] == null) continue;
                    if (mixed && !context.Scope.OwnerType.IsInstanceOfType(context.Scope.Owner.Get(i)))
                    {
                        Decorators.SetVisible(warning, true);
                        return;
                    }
                    var value = mixed ? context.Value.Get(i) as Object : property.objectReferenceValue;
                    if (Accepts(context, targets[i], context.Layout.ValueType, value)) continue;
                    Decorators.SetVisible(warning, true);
                    return;
                }
                Decorators.SetVisible(warning, false);
            }

            Check(context.Property);
            context.Content.TrackPropertyValue(context.Property.Copy(), Check);
        }
    }
}
