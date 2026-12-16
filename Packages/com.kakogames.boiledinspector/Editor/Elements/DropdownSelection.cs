using System;
using System.Collections.Generic;
using BoiledInspector.Editor.Expressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class DropdownSelection
    {
        const string Row = ".Array.data[";
        internal const string SingleTargetNotice = "Select one object to edit managed references.";

        internal static bool RequiresSingleTarget(MemberContext context, SerializedProperty field, bool adding = false) =>
            context.Tree.Targets.Length > 1 && (field.propertyType == SerializedPropertyType.ManagedReference ||
                adding && field.isArray && context.Layout.Member.IsDefined(typeof(SerializeReference), false));

        readonly MemberContext context;
        readonly string path;
        readonly uint[] hashes;
        readonly List<object>[] containers;
        readonly List<int> sizes = new List<int>();

        DropdownSelection(MemberContext context)
        {
            this.context = context;
            path = context.Property.propertyPath;
            hashes = new uint[context.Tree.Targets.Length];
            containers = new List<object>[hashes.Length];
        }

        public static List<DropdownChoice> Collect(MemberContext context, Resolver resolver,
            ValueDropdownAttribute dropdown, Type type, bool adding = false)
        {
            var choices = new List<DropdownChoice>();
            if (!Check(context, resolver, dropdown, type, adding, null, choices)) choices.Clear();
            return choices;
        }

        public static bool Allows(MemberContext context, Resolver resolver, ValueDropdownAttribute dropdown,
            Type type, DropdownChoice choice, bool adding = false)
        {
            return Check(context, resolver, dropdown, type, adding, choice, null);
        }

        public static bool TryApply(MemberContext context, Resolver resolver, ValueDropdownAttribute dropdown,
            DropdownChoice choice, VisualElement control)
        {
            bool IsAvailable() => control.panel != null && ChoiceField.CanShowPicker(control);

            if (!IsAvailable() || !Allows(context, resolver, dropdown, context.Layout.ValueType, choice) || !IsAvailable()) return false;
            var data = context.Tree.SerializedObject;
            var path = context.Property.propertyPath;
            data.Update();
            using var property = data.FindProperty(path);
            return property != null && PropertyValues.TrySet(property, choice.Value) && data.ApplyModifiedProperties();
        }

        static bool Check(MemberContext context, Resolver resolver, ValueDropdownAttribute dropdown, Type type,
            bool adding, DropdownChoice? picked, List<DropdownChoice> menu)
        {
            ManagedReferenceProtection.ClearNotice(context.Content);
            if (!resolver.IsValid || context.Tree.Targets.Length == 0) return false;
            try
            {

                var data = context.Tree.SerializedObject;
                if (data.hasModifiedProperties) return false;
                var targets = data.targetObjects;
                if (targets.Length != context.Tree.Targets.Length) return false;
                for (var i = 0; i < targets.Length; i++)
                    if (targets[i] == null || targets[i] != context.Tree.Targets[i]) return false;

                var selection = new DropdownSelection(context);
                var previous = picked?.Selection;
                if (previous != null && (previous.context != context || previous.path != selection.path)) return false;

                var changed = adding;
                for (var i = 0; i < targets.Length; i++)
                {
                    using var single = new SerializedObject(targets[i]);
                    using var field = single.FindProperty(selection.path);
                    if (field == null || !field.editable || RequiresSingleTarget(context, field, adding) ||
                        !selection.Matches(field, i, adding, previous, out var current)) return false;

                    var choices = DropdownChoices.Collect(context, resolver, i == 0 && menu != null && dropdown.SortDropdownItems, i);
                    bool Valid(object value) => !(value is UnityEngine.Object obj && obj == null)
                        && PropertyValues.CanAssign(type, value)
                        && RestrictedObjectFields.AllowsChoice(context, targets[i], type, value)
                        && (adding ? CollectionElement.CanAddListChoice(field, dropdown, value)
                                   : CollectionElement.CanWriteListChoice(field, dropdown, value));

                    if (picked.HasValue)
                    {
                        var choice = picked.Value;
                        if (!Valid(choice.Value) || !choices.Exists(item => Equals(item.Value, choice.Value)
                            && (i != 0 || previous == null || item.Text == choice.Text))) return false;
                        var next = type == typeof(string) ? choice.Value ?? string.Empty : choice.Value;
                        if (!adding && !DropdownChoices.SameValue(current, next)) changed = true;
                    }
                    else if (i == 0)
                    {
                        foreach (var item in choices)
                            if (Valid(item.Value)) menu.Add(new DropdownChoice(item.Text, item.Value, selection));
                    }
                    else
                    {

                        var available = new HashSet<object>();
                        foreach (var item in choices) available.Add(item.Value);
                        menu.RemoveAll(item => !available.Contains(item.Value) || !Valid(item.Value));
                    }
                    if (menu != null && menu.Count == 0) return false;
                }

                if (data.hasModifiedProperties) return false;
                if (menu != null) return true;
                if (!changed || !Decorators.AllowsPickerCommit(context.Content)) return false;

                var final = new DropdownSelection(context);
                for (var i = 0; i < targets.Length; i++)
                {
                    if (targets[i] == null || !RestrictedObjectFields.AllowsChoice(context, targets[i], type, picked.Value.Value)) return false;
                    using var single = new SerializedObject(targets[i]);
                    using var field = single.FindProperty(selection.path);
                    if (field == null || !field.editable || !final.Matches(field, i, adding, selection, out _)) return false;
                }
                return !data.hasModifiedProperties;
            }
            catch (Exception e) when (e is NullReferenceException || e is InvalidOperationException ||
                                       e is ArgumentException || e is UnityEngine.MissingReferenceException)
            {

                return false;
            }
        }

        bool Matches(SerializedProperty field, int index, bool adding, DropdownSelection previous, out object current)
        {

            current = null;
            hashes[index] = field.contentHash;
            var depth = 0;
            for (var at = path.IndexOf(Row, StringComparison.Ordinal); at >= 0; at = path.IndexOf(Row, at + Row.Length, StringComparison.Ordinal))
            {
                using var list = field.serializedObject.FindProperty(path.Substring(0, at));
                if (list == null || !SameSize(list, index, depth)) return false;
                if (depth++ == 0) hashes[index] = list.contentHash;
            }
            if (adding && !SameSize(field, index, depth)) return false;
            if (previous != null && hashes[index] != previous.hashes[index]) return false;

            var chain = containers[index] = new List<object>();
            if (!PropertyPaths.TryResolve(field, out var layout, out var owner, out current, out _, chain) ||
                !Equals(layout.Member, context.Layout.Member) || owner.GetType() != context.Scope.OwnerType) return false;
            if (field.propertyType == SerializedPropertyType.ManagedReference &&
                ManagedReferenceProtection.BlocksReplacement(field, current, context.Content)) return false;
            if (adding) chain.Add(current);
            if (previous == null) return true;
            var original = previous.containers[index];
            if (original.Count != chain.Count) return false;
            for (var i = 0; i < chain.Count; i++)
                if (!ReferenceEquals(chain[i], original[i])) return false;
            return true;
        }

        bool SameSize(SerializedProperty list, int index, int depth)
        {

            if (!list.isArray) return false;
            if (index == 0)
            {

                using var shared = context.Tree.SerializedObject.FindProperty(list.propertyPath);
                if (shared == null || shared.arraySize != list.arraySize) return false;
                sizes.Add(list.arraySize);
            }
            return sizes[depth] == list.arraySize;
        }
    }
}
