using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class ReflectedField
    {
        public static VisualElement Create(MemberContext context, bool expanded = false)
        {
            var valueType = context.Layout.ValueType;
            var allowReflected = !context.Scope.IsButtonArgument || TypeLayout.GetArgumentType(valueType).IsReflected;
            var matrix = context.Layout.Get<TableMatrixAttribute>();
            if (matrix != null && TableMatrixElement.IsMatrixType(valueType)) return TableMatrixElement.Create(context, matrix);

            if (allowReflected && !context.Layout.Has<DisplayAsStringAttribute>() && !ValueFields.HasDedicatedField(valueType))
            {
                if (ReflectedInlineRows.IsValueTuple(valueType)) return ReflectedInlineRows.CreateTuple(context);
                if (Nullable.GetUnderlyingType(valueType) != null) return ReflectedInlineRows.CreateNullable(context);
                if (typeof(System.Collections.IDictionary).IsAssignableFrom(valueType)) return ReflectedCollections.CreateDictionary(context);
                if (typeof(System.Collections.IList).IsAssignableFrom(valueType)) return ReflectedCollections.CreateList(context);
                if (ReflectedCollections.IsSet(valueType)) return ReflectedCollections.CreateSet(context);
                var isPlainObject = !typeof(System.Collections.IEnumerable).IsAssignableFrom(valueType) && valueType != typeof(object) &&
                                    !valueType.IsAbstract && !valueType.IsInterface && !valueType.IsPointer && !typeof(Delegate).IsAssignableFrom(valueType);
                if (isPlainObject) return ReflectedCollections.CreateObject(context, expanded);
            }

            var canWrite = context.Value.CanWrite;
            var multiple = context.Value.WritesToTargets && context.Tree.Targets.Length > 1;
            var protectComponents = multiple && IsCompositeEdit(valueType);

            bool HasMixedValues(object first = null, bool readFirst = true)
            {
                if (!multiple) return false;
                try
                {
                    if (readFirst) first = context.Value.Get(0);
                    for (var index = 1; index < context.Tree.Targets.Length; index++)
                        if (!Equals(first, context.Value.Get(index))) return true;
                    return false;
                }
                catch (Exception e) when (!(e is ExitGUIException))
                {
                    return true;
                }
            }

            ValueField field = null;
            Action<object> write = null;
            if (canWrite)
            {
                write = value =>
                {
                    var tree = context.Tree;
                    if (!ChoiceField.CanShowPicker(field.Element))
                    {
                        tree.Refresh();
                        return;
                    }
                    if (!ReflectedWrites.AllowsWrite(context)) return;

                    if (protectComponents && HasMixedValues())
                    {
                        tree.Refresh();
                        return;
                    }

                    if (!context.Value.WritesToTargets)
                    {
                        context.Value.Set(0, value);
                        context.Scope.ReflectedRow?.Capture();
                        tree.Refresh();
                        return;
                    }

                    tree.BeginDirectChange("Change " + context.DisplayName);
                    var count = tree.Targets.Length > 0 ? tree.Targets.Length : 1;
                    for (var i = 0; i < count; i++) context.Value.Set(i, value);
                    context.Scope.ReflectedRow?.Capture();
                    tree.EndDirectChange();
                };
            }

            var asText = context.Layout.Has<DisplayAsStringAttribute>();
            field = ValueFields.Create(context.Layout.ValueType, context.Label, write, asText);
            var element = field.Element;
            element.tooltip = context.Tooltip;
            element.AddToClassList("ki-reflected");
            FieldLabels.Apply(element, context.Scope, context.Label == null, context.ExplicitLabelWidth);

            if (!canWrite && !asText && ValueFields.HasDedicatedField(context.Layout.ValueType)) element.SetEnabled(false);

            var guarded = canWrite && protectComponents && !asText;
            if (guarded)
            {

                var guard = new VisualElement();
                guard.Add(element);
                context.Tree.AddUpdater(element, () =>
                {
                    var mixed = HasMixedValues();
                    if (element.enabledSelf == mixed) element.SetEnabled(!mixed);
                    element.tooltip = mixed ? "Select one object to edit a field with different component values." : context.Tooltip;
                });
                context.Tree.AddUpdater(element, RefreshValue);
                return guard;
            }

            context.Tree.AddUpdater(element, RefreshValue);
            return element;

            void RefreshValue()
            {
                if (field.IsBeingEdited()) return;
                object value;
                try
                {
                    value = context.Value.Get(0);
                }
                catch (Exception e) when (!(e is ExitGUIException))
                {

                    return;
                }

                field.Show(value);
                if (multiple && !protectComponents && element is IMixedValueSupport control)
                {
                    var mixed = HasMixedValues(value, readFirst: false);
                    if (control.showMixedValue != mixed) control.showMixedValue = mixed;
                }
            }
        }

        internal static bool IsCompositeEdit(Type type) =>
            type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4) ||
            type == typeof(Vector2Int) || type == typeof(Vector3Int) || type == typeof(Rect) ||
            type == typeof(Bounds) || type == typeof(Color) || type == typeof(AnimationCurve) ||
            type == typeof(Gradient) || type.IsEnum && type.IsDefined(typeof(FlagsAttribute), false);
    }

    internal static class ReflectedWrites
    {
        internal static bool AllowsWrite(MemberContext context)
        {
            if (!ReflectedCollections.RowGuard.Current(context) || !LegacyPrefabEdits.AllowsWrite(context)) return false;

            if (context.Value?.WritesToTargets == false || context.Tree.SerializedObject?.hasModifiedProperties != true) return true;
            context.Tree.Refresh();
            return false;
        }

        public static void ForEachTarget(MemberContext context, string undoName, Action<int> change)
        {
            if (!AllowsWrite(context)) return;
            var tree = context.Tree;
            if (!context.Value.WritesToTargets)
            {
                change(0);
                context.Scope.ReflectedRow?.Capture();
                tree.MarkDataChanged();
                tree.Refresh();
                return;
            }

            tree.BeginDirectChange(undoName);
            var count = tree.Targets.Length > 0 ? tree.Targets.Length : 1;
            for (var i = 0; i < count; i++) change(i);
            context.Scope.ReflectedRow?.Capture();
            tree.EndDirectChange();
        }
    }
}
