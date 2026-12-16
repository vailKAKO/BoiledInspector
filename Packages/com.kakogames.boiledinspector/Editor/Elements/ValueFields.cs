using System;
using System.Collections.Generic;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class ValueField
    {
        public VisualElement Element;

        public Action<object> Show;

        public Func<bool> IsBeingEdited;
    }

    internal static class ValueFields
    {

        public static ValueField Create(Type type, string label, Action<object> onChanged, bool asText = false)
        {
            if (asText) return Text(label);
            if (type == typeof(int)) return Make<IntegerField, int>(label, onChanged);
            if (type == typeof(float)) return Make<FloatField, float>(label, onChanged);
            if (type == typeof(bool)) return Make<Toggle, bool>(label, onChanged);
            if (type == typeof(string)) return Make<TextField, string>(label, onChanged);
            if (type == typeof(double)) return Make<DoubleField, double>(label, onChanged);
            if (type == typeof(long)) return Make<LongField, long>(label, onChanged);
            if (type == typeof(uint)) return Make<UnsignedIntegerField, uint>(label, onChanged);
            if (type == typeof(ulong)) return Make<UnsignedLongField, ulong>(label, onChanged);
            if (type == typeof(Vector2)) return Make<Vector2Field, Vector2>(label, onChanged);
            if (type == typeof(Vector3)) return Make<Vector3Field, Vector3>(label, onChanged);
            if (type == typeof(Vector4)) return Make<Vector4Field, Vector4>(label, onChanged);
            if (type == typeof(Vector2Int)) return Make<Vector2IntField, Vector2Int>(label, onChanged);
            if (type == typeof(Vector3Int)) return Make<Vector3IntField, Vector3Int>(label, onChanged);
            if (type == typeof(Rect)) return Make<RectField, Rect>(label, onChanged);
            if (type == typeof(Bounds)) return Make<BoundsField, Bounds>(label, onChanged);
            if (type == typeof(Color)) return Make<ColorField, Color>(label, onChanged);
            if (type == typeof(AnimationCurve)) return Make<CurveField, AnimationCurve>(label, onChanged);
            if (type == typeof(Gradient)) return Make<GradientField, Gradient>(label, onChanged);
            if (type.IsEnum)
            {
                var first = (Enum)Enum.ToObject(type, 0);
                BaseField<Enum> field = type.IsDefined(typeof(FlagsAttribute), false) ? new EnumFlagsField(first) : (BaseField<Enum>)new EnumField(first);
                return Wire(field, label, onChanged, value => value as Enum ?? first);
            }

            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
            {
                var field = new ObjectField { objectType = type, allowSceneObjects = true };
                return Wire(field, label, onChanged, static value => value as UnityEngine.Object);
            }

            return Text(label);
        }

        public static bool HasDedicatedField(Type type)
        {
            return type.IsPrimitive || type.IsEnum || type == typeof(string) || typeof(UnityEngine.Object).IsAssignableFrom(type) ||
                   type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4) || type == typeof(Vector2Int) || type == typeof(Vector3Int) ||
                   type == typeof(Rect) || type == typeof(Bounds) || type == typeof(Color) || type == typeof(AnimationCurve) || type == typeof(Gradient);
        }

        static ValueField Make<TField, TValue>(string label, Action<object> onChanged) where TField : BaseField<TValue>, new()
        {
            return Wire(new TField(), label, onChanged, static value => value is TValue typed ? typed : default);
        }

        static ValueField Text(string label)
        {
            var field = new TextField { isReadOnly = true };
            field.AddToClassList("ki-display-string");
            return Wire(field, label, null, static value => value?.ToString() ?? "null");
        }

        static ValueField Wire<TValue>(BaseField<TValue> field, string label, Action<object> onChanged, Func<object, TValue> convert)
        {
            field.label = label;
            var comparer = EqualityComparer<TValue>.Default;
            if (onChanged != null)
            {
                field.RegisterValueChangedCallback(evt =>
                {
                    if (evt.target == field) onChanged(evt.newValue);
                });
            }

            return new ValueField
            {
                Element = field,
                Show = value =>
                {
                    var typed = convert(value);
                    if (!comparer.Equals(field.value, typed)) field.SetValueWithoutNotify(typed);
                },
                IsBeingEdited = () => field.focusController?.focusedElement is VisualElement focused && (focused == field || field.Contains(focused)),
            };
        }
    }
}
