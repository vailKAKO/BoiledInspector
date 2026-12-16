using System;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class FieldLabels
    {
        public const string AlignedClass = "unity-base-field__aligned";
        const string BaseFieldClass = "unity-base-field";
        const string LabelClass = "unity-base-field__label";

        public static void WhenBuilt(PropertyField field, Action<PropertyField> patch)
        {
            if (field.childCount > 0)
            {
                patch(field);
                return;
            }

            EventCallback<GeometryChangedEvent> callback = null;
            callback = _ =>
            {
                if (field.childCount == 0) return;
                field.UnregisterCallback(callback);
                patch(field);
            };
            field.RegisterCallback(callback);
        }

        public static void Apply(VisualElement fieldRoot, in BuildScope scope, bool hideLabel, float explicitWidth)
        {
            var baseField = fieldRoot.ClassListContains(BaseFieldClass) ? fieldRoot : fieldRoot.Q(className: BaseFieldClass);
            if (baseField == null) return;
            var label = baseField.Q<Label>(className: LabelClass);
            if (label == null || label.parent != baseField) return;

            if (hideLabel)
            {
                label.style.display = DisplayStyle.None;
                return;
            }

            if (explicitWidth > 0f)
            {
                baseField.RemoveFromClassList(AlignedClass);
                SetWidth(label, explicitWidth);
                return;
            }

            switch (scope.LabelMode)
            {
                case LabelMode.Aligned:
                    baseField.AddToClassList(AlignedClass);
                    break;
                case LabelMode.Fixed:
                    baseField.RemoveFromClassList(AlignedClass);
                    SetWidth(label, scope.LabelWidth);
                    break;
                case LabelMode.Column:
                    baseField.RemoveFromClassList(AlignedClass);
                    scope.Column.Add(width => SetWidth(label, width));
                    break;
                case LabelMode.Follow:
                    baseField.RemoveFromClassList(AlignedClass);
                    Follow(scope.LabelReference, width => SetWidth(label, width));
                    break;
            }
        }

        public static void SetWidth(VisualElement label, float width)
        {
            label.style.width = width;
            label.style.minWidth = width;
            label.style.maxWidth = width;
            label.style.flexShrink = 0f;
        }

        public static void Follow(VisualElement reference, Action<float> setWidth)
        {
            void Sync()
            {
                var width = reference.resolvedStyle.width;
                if (!float.IsNaN(width) && width > 0f) setWidth(width);
            }

            reference.RegisterCallback<GeometryChangedEvent>(_ => Sync());
            Sync();
        }
    }
}
