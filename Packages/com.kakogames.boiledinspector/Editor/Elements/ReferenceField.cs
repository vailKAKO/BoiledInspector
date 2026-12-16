using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BoiledInspector.Editor.Expressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{
    internal static class ManagedReferenceProtection
    {
        const string RecoveryNotice = "Managed references cannot be replaced while this object has missing reference types. Restore the missing type and reload the object.";

        sealed class Notice
        {
            public string Tooltip;
        }

        static readonly ConditionalWeakTable<VisualElement, Notice> Notices = new ConditionalWeakTable<VisualElement, Notice>();

        internal static bool HasNotice(VisualElement anchor) => anchor != null && Notices.TryGetValue(anchor, out _);

        internal static void ClearNotice(VisualElement anchor)
        {
            if (anchor == null || !Notices.TryGetValue(anchor, out var notice)) return;
            if (anchor.tooltip == RecoveryNotice) anchor.tooltip = notice.Tooltip;
            Notices.Remove(anchor);
        }

        public static bool BlocksReplacement(SerializedProperty field, object value, VisualElement anchor)
        {
            var target = field.serializedObject.targetObject;

            if (value == null && field.managedReferenceId != UnityEngine.Serialization.ManagedReferenceUtility.RefIdNull ||
                target != null && SerializationUtility.HasManagedReferencesWithMissingTypes(target))
            {
                if (anchor == null) return true;
                if (!HasNotice(anchor)) Notices.Add(anchor, new Notice { Tooltip = anchor.tooltip });
                anchor.tooltip = RecoveryNotice;
                if (Application.isBatchMode || anchor.panel == null) return true;
                foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                {
                    if (window.rootVisualElement.panel != anchor.panel) continue;
                    window.ShowNotification(new GUIContent(RecoveryNotice));
                    break;
                }

                return true;
            }

            return false;
        }
    }

    internal sealed class ReferenceField : VisualElement
    {
        readonly MemberContext context;
        readonly SerializedProperty property;
        readonly Type declaredType;
        readonly TextElement typeText;
        readonly InlineRow pickerRow;
        readonly bool hidePickerWhenAssigned;
        readonly VisualElement body;
        readonly Resolver filter;

        readonly string path;
        object builtInstance;
        bool initialized;
        bool wasMixed;
        int menuVersion;

        public ReferenceField(MemberContext context)
        {
            this.context = context;
            property = context.Property.Copy();
            path = property.propertyPath;
            declaredType = context.Layout.ValueType;
            AddToClassList("ki-reference");

            pickerRow = new InlineRow(context.Label ?? string.Empty) { tooltip = context.Tooltip };
            FieldLabels.Apply(pickerRow, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            PropertyChrome.Attach(context, pickerRow);
            pickerRow.AddToClassList("unity-base-popup-field");
            var picker = new VisualElement();
            picker.AddToClassList("unity-base-field__input");
            picker.AddToClassList("unity-base-popup-field__input");
            picker.AddToClassList("ki-reference__picker");
            typeText = new TextElement { pickingMode = PickingMode.Ignore };
            typeText.AddToClassList("unity-base-popup-field__text");
            picker.Add(typeText);
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            arrow.AddToClassList("unity-base-popup-field__arrow");
            picker.Add(arrow);
            pickerRow.Body.Add(picker);
            Add(pickerRow);

            hidePickerWhenAssigned = context.Layout.Has<HideReferenceObjectPickerAttribute>();

            body = new VisualElement();
            body.AddToClassList("ki-reference__body");
            if (hidePickerWhenAssigned) body.style.marginLeft = 0f;
            Add(body);

            var typeFilter = context.Layout.Get<TypeFilterAttribute>();
            if (typeFilter != null)
            {
                filter = context.Resolve(typeFilter.FilterGetter);
                if (!filter.IsValid)
                {
                    Add(new InspectorMessageBox("BoiledInspector: " + filter.Error, HelpBoxMessageType.Error));
                    pickerRow.SetEnabled(false);
                }
            }

            ChoiceField.RegisterPopupPicker(pickerRow, picker, () => Open(picker, typeFilter?.DropdownTitle));

            if (context.Tree.Targets.Length != 1) pickerRow.SetEnabled(false);
            RegisterCallback<DetachFromPanelEvent>(_ => ++menuVersion);
            context.Tree.AddStructureUpdater(this, Sync);
        }

        void Sync()
        {
            var mixed = property.hasMultipleDifferentValues;
            var instance = mixed ? null : property.managedReferenceValue;
            if (initialized && mixed == wasMixed && ReferenceEquals(instance, builtInstance)) return;
            initialized = true;
            wasMixed = mixed;
            builtInstance = instance;
            ++menuVersion;

            body.Clear();
            typeText.text = mixed ? "—" : instance == null ? "None" : ObjectNames.NicifyVariableName(instance.GetType().Name);
            if (hidePickerWhenAssigned) Decorators.SetVisible(pickerRow, instance == null);
            if (instance == null) return;

            var depth = 0;
            for (var parentField = context.Scope.ParentReference; parentField != null; parentField = parentField.context.Scope.ParentReference)
            {
                var cycle = ReferenceEquals(parentField.builtInstance, instance);
                if (!cycle && ++depth < 32) continue;
                body.Add(new Label(cycle ? "Reference to ancestor" : "Reference depth limit"));
                return;
            }

            var scope = InspectorBuilder.ChildScope(context);
            scope.OwnerType = instance.GetType();
            scope.ParentReference = this;
            InspectorBuilder.BuildMembers(body, scope.OwnerType, scope);
        }

        void Open(VisualElement anchor, string title)
        {
            var choices = CollectChoices(out var select);
            if (choices.Count != 0)
                ChoiceMenu.Show(anchor, choices, title ?? declaredType.Name, true, choice => select((Type)choice.Value));
        }

        internal List<DropdownChoice> CollectChoices(out Func<Type, bool> select)
        {
            select = _ => false;
            var choices = new List<DropdownChoice>();
            var version = ++menuVersion;
            if (!TryRead(out var original, out var hash) || !ReferenceEquals(original, builtInstance)) return choices;
            var types = CandidateTypes();
            if (types == null) return choices;
            choices.Add(new DropdownChoice("None", null));
            foreach (var type in types) choices.Add(new DropdownChoice(ObjectNames.NicifyVariableName(type.Name), type));

            bool Unchanged() => version == menuVersion && TryRead(out var current, out var now)
                && ReferenceEquals(original, current) && hash == now;

            select = type =>
            {

                if (type == original?.GetType() || (type != null && !types.Contains(type)) || !Unchanged()) return false;
                var allowed = CandidateTypes();
                if (allowed == null || (type != null && !allowed.Contains(type)) || !Unchanged()) return false;
                object replacement;
                try
                {
                    replacement = type == null ? null : Activator.CreateInstance(type, true);
                }
                catch (Exception error)
                {
                    Debug.LogError($"BoiledInspector: cannot create {type}: {error.GetBaseException().Message}");
                    return false;
                }

                if (!Unchanged()) return false;
                ++menuVersion;
                var data = context.Tree.SerializedObject;
                data.Update();
                using var field = data.FindProperty(path);
                if (field == null || field.propertyType != SerializedPropertyType.ManagedReference || !field.editable ||
                    !ReferenceEquals(field.managedReferenceValue, original)) return false;
                field.managedReferenceValue = replacement;
                if (!data.ApplyModifiedProperties()) return false;
                Sync();
                return true;
            };
            return choices;
        }

        bool TryRead(out object current, out uint hash)
        {
            current = null;
            hash = 0;
            ManagedReferenceProtection.ClearNotice(this);
            if (!ChoiceField.CanShowPicker(pickerRow) || context.Tree.Targets.Length != 1 || context.Tree.Targets[0] == null) return false;
            try
            {
                var data = context.Tree.SerializedObject;
                if (data.hasModifiedProperties || data.targetObject != context.Tree.Targets[0] || data.isEditingMultipleObjects) return false;
                using var fresh = new SerializedObject(data.targetObject);
                using var field = fresh.FindProperty(path);
                if (field == null || !field.editable || field.propertyType != SerializedPropertyType.ManagedReference ||
                    !PropertyPaths.TryResolve(field, out var layout, out var owner, out current, out _) ||
                    !Equals(layout.Member, context.Layout.Member) || owner.GetType() != context.Scope.OwnerType ||
                    !ReferenceEquals(field.managedReferenceValue, current)) return false;
                if (ManagedReferenceProtection.BlocksReplacement(field, current, this)) return false;
                var row = path.IndexOf(".Array.data[", StringComparison.Ordinal);
                using var outer = row < 0 ? null : fresh.FindProperty(path.Substring(0, row));
                if (row >= 0 && outer == null) return false;
                hash = (outer ?? field).contentHash;
                return !data.hasModifiedProperties;
            }
            catch (Exception e) when (e is NullReferenceException || e is InvalidOperationException ||
                                       e is ArgumentException || e is MissingReferenceException)
            {
                return false;
            }
        }

        List<Type> CandidateTypes()
        {
            var result = new List<Type>();
            if (filter == null)
            {
                if (IsCreatable(declaredType)) result.Add(declaredType);
                foreach (var type in TypeCache.GetTypesDerivedFrom(declaredType))
                    if (IsCreatable(type)) result.Add(type);
                return result;
            }

            if (!filter.IsValid || !context.TryEvaluate(filter, out var filtered) || !(filtered is IEnumerable types) || filtered is string) return null;
            try
            {
                foreach (var item in types)
                    if (item is Type type && IsCreatable(type) && !result.Contains(type)) result.Add(type);
                return result;
            }
            catch (Exception error)
            {
                context.ReportOnce(filter, error);
                return null;
            }
        }

        bool IsCreatable(Type type)
        {
            if (!declaredType.IsAssignableFrom(type) || !type.IsClass || type.IsAbstract || type.ContainsGenericParameters ||
                typeof(Delegate).IsAssignableFrom(type) || typeof(UnityEngine.Object).IsAssignableFrom(type)) return false;
            if (!type.IsDefined(typeof(SerializableAttribute), false)) return false;
            return type.GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null) != null;
        }
    }
}
