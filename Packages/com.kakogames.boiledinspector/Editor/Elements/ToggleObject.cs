using System;
using System.Reflection;
using UnityEditor;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class ToggleObject : VisualElement, ILabeled
    {
        readonly MemberContext context;
        readonly BuildScope children;
        readonly MemberInfo member;
        readonly Foldout disclosure;
        readonly VisualElement body;
        bool built;

        public ToggleObject(MemberContext context, ToggleAttribute definition, in BuildScope children, bool expanded)
        {
            this.context = context;
            this.children = children;
            name = context.Layout.Name;
            AddToClassList("ki-box");
            AddToClassList("ki-toggle-object");
            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            Add(header);

            disclosure = new Foldout { text = context.Label, value = expanded, tooltip = context.Tooltip };
            disclosure.AddToClassList("ki-nested");
            disclosure.style.flexGrow = 1;
            header.Add(disclosure);

            body = new VisualElement();
            body.AddToClassList("ki-box__content");
            member = context.Layout.IsStatic ? null : FindSwitch(children.OwnerType, definition.ToggleMemberName);
            if (member == null)
            {
                Add(new InspectorMessageBox($"BoiledInspector: Toggle needs an instance bool field or property named '{definition.ToggleMemberName}' on {children.OwnerType.Name}.", HelpBoxMessageType.Error));
            }
            else
            {
                var check = new Toggle { tooltip = "Enable " + context.DisplayName };
                check.AddToClassList("ki-toggle-object__check");

                var gate = new VisualElement();
                gate.Add(check);
                var flag = new MemberValueNode(context.Value, member);
                Decorators.GuardPicker(body, () =>
                {
                    var count = flag.WritesToTargets ? Math.Max(1, context.Tree.Targets.Length) : 1;
                    for (var i = 0; i < count; i++)
                        if (!TryRead(flag, i, out var on) || !on) return false;
                    return true;
                });
                var layout = SwitchLayout();
                var property = member is FieldInfo && !layout.IsKSerialized ? children.Find(member.Name) : null;
                var control = new MemberContext(layout, children, property, flag) { Content = gate };
                Decorators.Apply(control);
                header.Add(control.Root);
                if (property != null && property.propertyType == SerializedPropertyType.Boolean)
                {
                    check.bindingPath = property.propertyPath;
                    check.RegisterValueChangedCallback(evt => SetEditing(evt.newValue));
                    context.Tree.AddUpdater(check, () => SetEditing(property.boolValue && !property.hasMultipleDifferentValues));
                }
                else BindReflected(check, flag, layout);
            }

            Add(body);
            ShowBody(expanded);
            disclosure.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != disclosure) return;
                if (context.Property != null) context.Property.isExpanded = evt.newValue;
                if (evt.newValue && definition.CollapseOthersOnExpand)
                    context.Tree.Root.Query<ToggleObject>().ForEach(CloseSibling);
                ShowBody(evt.newValue);
            });
        }

        public void SetLabel(string text) => disclosure.text = text;

        void CloseSibling(ToggleObject other)
        {
            if (other == this || other.context.Scope.Owner != context.Scope.Owner) return;

            if ((context.Value is ElementValueNode || other.context.Value is ElementValueNode) && context.Layout != other.context.Layout) return;
            other.disclosure.value = false;
        }

        void ShowBody(bool open)
        {
            Decorators.SetVisible(body, open);
            if (!open || built) return;
            built = true;
            var layout = TypeLayout.Get(children.OwnerType);
            InspectorBuilder.BuildNodes(body, member == null ? layout.Root : layout.WithoutSwitch(member), children);
        }

        void SetEditing(bool enabled)
        {
            if (body.enabledSelf != enabled) body.SetEnabled(enabled);
        }

        MemberLayout SwitchLayout()
        {
            foreach (var layout in TypeLayout.Get(children.OwnerType).Members)
                if (layout.Member == member) return layout;

            var kind = member is FieldInfo ? MemberKind.Field : MemberKind.Property;
            return new MemberLayout(member, kind, typeof(bool), Attribute.GetCustomAttributes(member, true));
        }

        void BindReflected(Toggle check, MemberValueNode flag, MemberLayout layout)
        {
            var writableOwner = !context.Value.Type.IsValueType || context.Value.CanWrite;
            var canWrite = flag.CanWrite;
            var tooltip = check.tooltip;
            var count = flag.WritesToTargets ? Math.Max(1, context.Tree.Targets.Length) : 1;
            check.RegisterValueChangedCallback(evt =>
            {
                if (!canWrite || !check.enabledInHierarchy || LegacyPrefabEdits.WriteBlock(layout, children, true) != null)
                {
                    if (TryRead(flag, 0, out var current)) check.SetValueWithoutNotify(current);
                    return;
                }

                for (var i = 0; i < count; i++)
                {
                    if (TryRead(flag, i, out _)) continue;
                    context.Tree.Refresh();
                    return;
                }
                ReflectedWrites.ForEachTarget(context, "Toggle " + context.DisplayName, index => flag.Set(index, evt.newValue));
            });
            context.Tree.AddUpdater(check, () =>
            {
                var ready = TryRead(flag, 0, out var on);
                var mixed = false;
                for (var i = 1; i < count && ready; i++)
                {
                    ready = TryRead(flag, i, out var next);
                    mixed |= on != next;
                }
                var block = LegacyPrefabEdits.WriteBlock(layout, children);
                var editable = ready && canWrite && block == null;
                if (check.enabledSelf != editable) check.SetEnabled(editable);
                check.tooltip = block ?? tooltip;
                if (check.showMixedValue != mixed) check.showMixedValue = mixed;
                if (check.value != on) check.SetValueWithoutNotify(on);
                SetEditing(ready && on && !mixed && writableOwner);
            });
        }

        static bool TryRead(MemberValueNode flag, int index, out bool value)
        {
            try
            {
                if (flag.Get(index) is bool state)
                {
                    value = state;
                    return true;
                }
            }
            catch (TargetInvocationException e) when (!(e.InnerException is UnityEngine.ExitGUIException))
            {

            }

            value = false;
            return false;
        }

        static MemberInfo FindSwitch(Type type, string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            for (; type != null; type = type.BaseType)
            {
                var field = type.GetField(name, flags);
                if (field != null) return field.FieldType == typeof(bool) ? field : null;
                var property = type.GetProperty(name, flags, null, typeof(bool), Type.EmptyTypes, null);
                if (property != null && property.GetGetMethod(true) != null) return property;
            }
            return null;
        }
    }
}
