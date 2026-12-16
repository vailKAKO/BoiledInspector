using System;
using BoiledInspector.Editor.Expressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class MemberContext
    {
        public readonly MemberLayout Layout;
        public readonly BuildScope Scope;

        public readonly SerializedProperty Property;

        public readonly ValueNode Value;

        public string Label;

        public string Tooltip;

        public VisualElement Content;

        internal VisualElement AccessoryRow;

        VisualElement wrapper;
        VisualElement after;

        public MemberContext(MemberLayout layout, in BuildScope scope, SerializedProperty property, ValueNode value)
        {
            Layout = layout;
            Scope = scope;
            Property = property;
            Value = value;
            Tooltip = layout.Get<PropertyTooltipAttribute>()?.Tooltip ?? layout.Get<TooltipAttribute>()?.tooltip;
            Label = ResolveStaticLabel();
        }

        public InspectorTree Tree => Scope.Tree;

        public VisualElement Root => wrapper ?? AccessoryRow ?? Content;

        public float ExplicitLabelWidth => Layout.GetLast<LabelWidthAttribute>()?.Width ?? 0f;

        public string DisplayName => Property != null ? Property.displayName : ObjectNames.NicifyVariableName(Layout.Name);

        string ResolveStaticLabel()
        {
            if (Scope.HideLabels || Layout.Has<HideLabelAttribute>()) return null;
            var labelText = Layout.Get<LabelTextAttribute>();
            if (labelText == null) return DisplayName;

            if (string.IsNullOrEmpty(labelText.Text)) return null;
            return Resolver.IsDynamicText(labelText.Text) ? DisplayName : FormatLabel(labelText, labelText.Text);
        }

        internal static string FormatLabel(LabelTextAttribute attribute, string text)
        {
            return attribute.NicifyText && !string.IsNullOrEmpty(text) ? ObjectNames.NicifyVariableName(text) : text;
        }

        public enum Slot
        {
            Heading,
            Message,
            Extra,
        }

        readonly int[] slotCounts = new int[3];

        public void AddBefore(VisualElement element, Slot slot = Slot.Extra)
        {
            EnsureWrapper();
            var index = 0;
            for (var i = 0; i <= (int)slot; i++) index += slotCounts[i];
            wrapper.Insert(index, element);
            slotCounts[(int)slot]++;
        }

        public void AddAfter(VisualElement element)
        {
            EnsureWrapper();
            if (after == null)
            {
                after = new VisualElement();
                wrapper.Add(after);
            }

            after.Add(element);
        }

        internal void EnsureWrapper()
        {
            if (wrapper != null) return;
            wrapper = new VisualElement();
            wrapper.AddToClassList("ki-member");
            wrapper.Add(AccessoryRow ?? Content);
        }

        public Resolver Resolve(string source)
        {
            return Resolver.Get(source, Scope.OwnerType, Layout.ValueType);
        }

        public object Evaluate(Resolver resolver) => Evaluate(resolver, 0);

        public object Evaluate(Resolver resolver, int targetIndex)
        {
            var root = Tree.Targets != null && targetIndex < Tree.Targets.Length ? (object)Tree.Targets[targetIndex] : Tree.DirectTarget;
            return resolver.Invoke(Scope.Owner.Get(targetIndex), Value?.Get(targetIndex), root, Scope.ListIndex);
        }

        public bool TryEvaluate(Resolver resolver, out object result) => TryEvaluate(resolver, 0, out result);

        internal bool TryEvaluate(Resolver resolver, int targetIndex, out object result)
        {
            try
            {
                result = Evaluate(resolver, targetIndex);
                return true;
            }
            catch (Exception e)
            {

                if (!(e is NullReferenceException)) ReportOnce(resolver, e);
                result = null;
                return false;
            }
        }

        bool reported;

        internal void ReportOnce(Resolver resolver, Exception exception)
        {
            if (!reported) ReportOnce(resolver, $"threw {exception.GetType().Name}: {exception.Message}");
        }

        internal void ReportOnce(Resolver resolver, string problem)
        {
            if (reported) return;
            reported = true;
            Debug.LogError($"BoiledInspector: '{resolver.Source}' on {Scope.OwnerType.Name}.{Layout.Name} {problem}");
        }

        public string ResolveText(string text) => ResolveText(text, 0);

        public string ResolveText(string text, int targetIndex)
        {
            if (!Resolver.IsDynamicText(text)) return text;
            var resolver = Resolve(text);
            if (!resolver.IsValid) return resolver.Error;
            return TryEvaluate(resolver, targetIndex, out var result) ? result?.ToString() ?? string.Empty : text;
        }

        public void LockWithError(string message, bool hideContent)
        {

            var guard = new VisualElement();
            guard.SetEnabled(false);
            Content.SetEnabled(false);
            if (hideContent) guard.style.display = DisplayStyle.None;
            guard.Add(Root);
            wrapper = new VisualElement();
            wrapper.AddToClassList("ki-member");
            wrapper.Add(new InspectorMessageBox("BoiledInspector: " + message, HelpBoxMessageType.Error));
            wrapper.Add(guard);
        }

        public void ReportError(string message)
        {
            AddBefore(new InspectorMessageBox("BoiledInspector: " + message, HelpBoxMessageType.Error), Slot.Message);
        }
    }
}
