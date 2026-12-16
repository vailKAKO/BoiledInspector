using System;
using System.Collections.Generic;
using System.Reflection;
using BoiledInspector.Editor.Expressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    public sealed class InspectorMember
    {
        readonly MemberContext context;

        internal InspectorMember(MemberContext context) => this.context = context;

        public MemberInfo Member => context.Layout.Member;
        public string Name => context.Layout.Name;

        public Type ValueType => context.Layout.ValueType;

        public SerializedProperty Property => context.Property;

        public SerializedObject SerializedObject => context.Tree.SerializedObject;
        public IReadOnlyList<UnityEngine.Object> Targets => context.Tree.Targets;

        public string Label => context.Label;

        public string Tooltip => context.Tooltip;

        public string DisplayName => context.DisplayName;

        public int ListIndex => context.Scope.ListIndex;

        public T GetAttribute<T>() where T : Attribute => context.Layout.Get<T>();

        public object GetValue(int targetIndex = 0) => context.Value?.Get(targetIndex);

        public object GetOwner(int targetIndex = 0) => context.Scope.Owner.Get(targetIndex);

        public void SetValue(object value)
        {

            if (SerializedObject != null && SerializedObject.hasModifiedProperties) return;
            if (!LegacyPrefabEdits.AllowsWrite(context)) return;
            if (context.Property != null)
            {
                var property = context.Property;
                property.serializedObject.Update();
                PropertyValues.Set(property, value);
                property.serializedObject.ApplyModifiedProperties();
                return;
            }

            if (context.Value == null || !ReflectedCollections.RowGuard.Current(context)) return;
            var tree = context.Tree;
            tree.BeginDirectChange("Change " + context.DisplayName);
            for (var i = 0; i < tree.Targets.Length; i++) context.Value.Set(i, value);
            context.Scope.ReflectedRow?.Capture();
            tree.EndDirectChange();
        }

        public bool TrySetValue(object value)
        {
            var view = context.Content;
            var targets = context.Tree.Targets;
            if (view == null || view.panel == null || !ChoiceField.CanShowPicker(view) ||
                context.Property == null || targets.Length != 1 || targets[0] == null) return false;

            var target = targets[0];
            var shared = context.Tree.SerializedObject;
            SerializedObject edit = null;
            try
            {
                try
                {
                    if (shared.hasModifiedProperties || shared.isEditingMultipleObjects || shared.targetObject != target ||
                        !LegacyPrefabEdits.AllowsWrite(context) || !PropertyValues.CanAssign(ValueType, value) ||
                        !AllowsReference(target, value)) return false;

                    edit = new SerializedObject(target);
                    using var property = edit.FindProperty(context.Property.propertyPath);
                    if (property == null || !property.editable ||
                        property.isArray && property.propertyType != SerializedPropertyType.String ||
                        property.propertyType is SerializedPropertyType.Generic or SerializedPropertyType.ManagedReference or SerializedPropertyType.ExposedReference ||
                        !PropertyPaths.TryResolve(property, out var layout, out var owner, out _, out _) ||
                        !Equals(layout.Member, Member) || owner.GetType() != context.Scope.OwnerType) return false;

                    var stored = ValueType == typeof(string) ? value ?? string.Empty : value;
                    if (DropdownChoices.SameValue(PropertyValues.Get(property), stored) ||
                        !PropertyValues.TrySet(property, value) ||
                        !DropdownChoices.SameValue(PropertyValues.Get(property), stored) ||
                        shared.hasModifiedProperties) return false;
                }
                catch (Exception e) when (IsInvalidSerializedEdit(e))
                {

                    return false;
                }

                if (!edit.ApplyModifiedProperties()) return false;

                try { if (target != null && shared.targetObject == target && !shared.hasModifiedProperties) shared.Update(); }
                catch (Exception e) when (IsInvalidSerializedEdit(e)) { }
                return true;
            }
            finally { edit?.Dispose(); }
        }

        bool AllowsReference(UnityEngine.Object target, object value)
        {
            if (value is UnityEngine.Object reference)
            {
                if (reference == null || EditorUtility.IsPersistent(target) && !EditorUtility.IsPersistent(reference)) return false;
                var candidate = reference is Component component ? component.gameObject : reference as GameObject;
                if (target is Component host && candidate != null && !EditorUtility.IsPersistent(reference) &&
                    candidate.scene != host.gameObject.scene) return false;
            }
            return RestrictedObjectFields.AllowsChoice(context, target, ValueType, value);
        }

        static bool IsInvalidSerializedEdit(Exception e) => e is NullReferenceException or InvalidOperationException or
            ArgumentException or InvalidCastException or MissingReferenceException;

        public bool TryResolve(string source, out object result)
        {
            result = null;
            if (string.IsNullOrEmpty(source)) return false;
            var resolver = context.Resolve(source);
            if (resolver.IsValid) return context.TryEvaluate(resolver, out result);
            ReportError(resolver.Error);
            return false;
        }

        public void Invoke(string source)
        {
            if (!ReflectedWrites.AllowsWrite(context)) return;
            var resolver = context.Resolve(source);
            if (!resolver.IsValid)
            {
                Debug.LogError("BoiledInspector: " + resolver.Error);
                return;
            }

            var tree = context.Tree;
            tree.BeginDirectChange(context.DisplayName);
            for (var i = 0; i < tree.Targets.Length; i++)
            {
                try
                {
                    context.Evaluate(resolver, i);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }

            tree.EndDirectChange();
        }

        public void AddUpdater(VisualElement owner, Action update) => context.Tree.AddUpdater(owner, update);

        public void ApplyLabel(VisualElement field)
        {
            FieldLabels.Apply(field, context.Scope, context.Label == null, context.ExplicitLabelWidth);
        }

        public VisualElement CreateRow(out VisualElement body)
        {
            var row = new InlineRow(context.Label) { tooltip = context.Tooltip };
            FieldLabels.Apply(row, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            body = row.Body;
            return row;
        }

        public VisualElement CreateDefaultElement() => InspectorBuilder.CreateContent(context, false);

        public void AddAbove(VisualElement element) => context.AddBefore(element, MemberContext.Slot.Extra);

        public void AddBelow(VisualElement element) => context.AddAfter(element);

        public void ReportError(string message) => context.ReportError(message);
    }
}
