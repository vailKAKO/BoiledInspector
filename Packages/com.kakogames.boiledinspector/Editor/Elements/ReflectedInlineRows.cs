using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class ReflectedInlineRows
    {
        static readonly Type[] TupleDefinitions =
        {
            typeof(ValueTuple<>), typeof(ValueTuple<,>), typeof(ValueTuple<,,>), typeof(ValueTuple<,,,>),
            typeof(ValueTuple<,,,,>), typeof(ValueTuple<,,,,,>), typeof(ValueTuple<,,,,,,>), typeof(ValueTuple<,,,,,,,>),
        };

        static readonly Dictionary<Type, FieldInfo[][]> TupleItems = new Dictionary<Type, FieldInfo[][]>();

        public static bool IsValueTuple(Type type)
        {
            return type.IsValueType && type.IsGenericType && Array.IndexOf(TupleDefinitions, type.GetGenericTypeDefinition()) >= 0;
        }

        public static VisualElement CreateTuple(MemberContext context)
        {
            var items = ItemsOf(context.Layout.ValueType);
            var names = ItemNames(context, items);
            var row = new InlineRow(context.Label) { tooltip = context.Tooltip };
            FieldLabels.Apply(row, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            row.AddToClassList("ki-tuple");
            row.Body.AddToClassList("ki-tuple__body");

            for (var i = 0; i < items.Length; i++)
            {
                var path = items[i];
                var cell = new VisualElement();
                cell.AddToClassList("ki-tuple__item");
                if (names != null && names[i] != null)
                {
                    var name = new Label(names[i]);
                    name.AddToClassList("ki-tuple__name");
                    cell.Add(name);
                }

                cell.Add(CreateInner(context, new TupleItemValueNode(context.Value, path), path[path.Length - 1].FieldType));
                row.Body.Add(cell);
            }

            return row;
        }

        public static VisualElement CreateNullable(MemberContext context)
        {
            var underlying = Nullable.GetUnderlyingType(context.Layout.ValueType);
            var row = new InlineRow(context.Label) { tooltip = context.Tooltip };
            FieldLabels.Apply(row, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            row.AddToClassList("ki-nullable");
            row.Body.style.flexDirection = FlexDirection.Row;
            row.Body.style.alignItems = Align.Center;

            var toggle = new Toggle { tooltip = "Has value" };
            toggle.AddToClassList("ki-nullable__toggle");
            row.Body.Add(toggle);

            var count = context.Value.WritesToTargets ? Math.Max(1, context.Tree.Targets.Length) : 1;
            var node = new NullableValueNode(context.Value, underlying, count);
            var value = CreateInner(context, node, underlying);
            value.style.flexGrow = 1f;
            value.style.flexShrink = 1f;
            row.Body.Add(value);

            var canWrite = context.Value.CanWrite;
            toggle.SetEnabled(canWrite);
            toggle.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != toggle || !canWrite || !toggle.enabledInHierarchy) return;
                var present = evt.newValue;
                ReflectedWrites.ForEachTarget(context, "Change " + context.DisplayName, i => node.SetPresence(i, present));
            });

            context.Tree.AddUpdater(row, () =>
            {
                var present = 0;
                try
                {
                    for (var i = 0; i < count; i++)
                        if (context.Value.Get(i) != null) present++;
                }
                catch (Exception e) when (!(e is UnityEngine.ExitGUIException))
                {

                    return;
                }

                var hasValue = present == count;
                if (toggle.value != hasValue) toggle.SetValueWithoutNotify(hasValue);
                toggle.showMixedValue = present > 0 && !hasValue;
                var enabled = hasValue && canWrite;
                if (value.enabledSelf != enabled) value.SetEnabled(enabled);
            });
            return row;
        }

        static VisualElement CreateInner(MemberContext owner, ValueNode node, Type type)
        {
            var layout = new MemberLayout(owner.Layout.Member, owner.Layout.Kind, type, Array.Empty<Attribute>());
            var scope = owner.Scope;
            if (node is NullableValueNode) scope.NullableParent = owner;
            var context = new MemberContext(layout, scope, null, node) { Label = null };
            context.Content = ReflectedField.Create(context);
            return context.Root;
        }

        static FieldInfo[][] ItemsOf(Type type)
        {
            if (TupleItems.TryGetValue(type, out var items)) return items;
            var collected = new List<FieldInfo[]>();
            Collect(type, Array.Empty<FieldInfo>(), collected);
            items = collected.ToArray();
            TupleItems[type] = items;
            return items;
        }

        static void Collect(Type type, FieldInfo[] prefix, List<FieldInfo[]> items)
        {
            var count = type.GetGenericArguments().Length;
            for (var i = 0; i < count; i++)
            {
                var field = type.GetField(i < 7 ? "Item" + (i + 1) : "Rest");
                var path = new FieldInfo[prefix.Length + 1];
                Array.Copy(prefix, path, prefix.Length);
                path[prefix.Length] = field;
                if (i < 7) items.Add(path);
                else Collect(field.FieldType, path, items);
            }
        }

        static string[] ItemNames(MemberContext context, FieldInfo[][] items)
        {

            var names = context.Layout.Get<TupleElementNamesAttribute>()?.TransformNames;
            if (names == null || names.Count < items.Length || items.Length > 7) return null;
            var result = new string[items.Length];
            for (var i = 0; i < items.Length; i++)
            {
                if (IsValueTuple(items[i][0].FieldType)) return null;
                result[i] = names[i];
            }

            return result;
        }

        sealed class TupleItemValueNode : ValueNode
        {
            readonly ValueNode tuple;
            readonly FieldInfo[] path;

            public TupleItemValueNode(ValueNode tuple, FieldInfo[] path)
            {
                this.tuple = tuple;
                this.path = path;
            }

            public override Type Type => path[path.Length - 1].FieldType;

            public override bool CanWrite => tuple.CanWrite;

            public override bool WritesToTargets => tuple.WritesToTargets;

            public override object Get(int targetIndex)
            {
                var value = tuple.Get(targetIndex);
                foreach (var field in path)
                {
                    if (value == null) return null;
                    value = field.GetValue(value);
                }

                return value;
            }

            public override void Set(int targetIndex, object value)
            {
                var root = tuple.Get(targetIndex);
                if (root == null) return;

                var boxes = new object[path.Length];
                boxes[0] = root;
                for (var i = 1; i < path.Length; i++) boxes[i] = path[i - 1].GetValue(boxes[i - 1]);
                path[path.Length - 1].SetValue(boxes[path.Length - 1], value);
                for (var i = path.Length - 1; i > 0; i--) path[i - 1].SetValue(boxes[i - 1], boxes[i]);
                tuple.Set(targetIndex, root);
            }
        }

        sealed class NullableValueNode : ValueNode
        {
            readonly ValueNode nullable;

            readonly object[] remembered;

            public NullableValueNode(ValueNode nullable, Type type, int count)
            {
                this.nullable = nullable;
                Type = type;
                remembered = new object[count];
            }

            public override Type Type { get; }

            public void SetPresence(int targetIndex, bool present)
            {
                var current = nullable.Get(targetIndex);
                if (present == (current != null)) return;
                if (present) nullable.Set(targetIndex, remembered[targetIndex] ?? Activator.CreateInstance(Type));
                else
                {
                    remembered[targetIndex] = current;
                    nullable.Set(targetIndex, null);
                }
            }

            public override bool CanWrite => nullable.CanWrite;

            public override bool WritesToTargets => nullable.WritesToTargets;

            public override object Get(int targetIndex)
            {
                var value = nullable.Get(targetIndex);
                if (value != null) remembered[targetIndex] = value;
                return remembered[targetIndex] ??= Activator.CreateInstance(Type);
            }

            public override void Set(int targetIndex, object value) => nullable.Set(targetIndex, value);
        }
    }
}
