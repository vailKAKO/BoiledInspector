using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class LightCell : TextElement
    {
        readonly SerializedProperty property;

        readonly bool isPopup;

        long shownInteger;
        double shownNumber;
        string shownString;
        bool hasShown;
        float widthBound;
        bool clips;

        LightCell(SerializedProperty property, bool isPopup)
        {
            this.property = property;
            this.isPopup = isPopup;
            AddToClassList("ki-light-cell");

            AddToClassList("unity-base-field__input");
            AddToClassList(isPopup ? "unity-base-popup-field__input" : "unity-base-text-field__input");
            if (isPopup) AddToClassList("unity-popup-field__input");
            focusable = true;

            if (isPopup) AddToClassList("ki-light-cell--popup");

            Refresh();
        }

        public static bool Supports(MemberLayout member)
        {
            if (member.Kind != MemberKind.Field) return false;

            if (member.DrawerBindings.Length > 0 || member.DecoratorBindings.Length > 0) return false;
            var type = member.ValueType;
            var simple = type.IsEnum || type == typeof(string) || type == typeof(int) || type == typeof(float) || type == typeof(long) || type == typeof(double) ||
                         type == typeof(short) || type == typeof(byte) || type == typeof(uint);
            if (!simple || type.IsEnum && type.IsDefined(typeof(FlagsAttribute), false)) return false;

            foreach (var attribute in member.Attributes)
            {
                switch (attribute)
                {
                    case TableColumnWidthAttribute _:
                    case LabelTextAttribute _:
                    case LabelWidthAttribute _:
                    case HideLabelAttribute _:
                    case PropertyOrderAttribute _:
                    case PropertyTooltipAttribute _:
                        continue;
                    case BoiledInspectorAttribute _:
                    case PropertyAttribute _ when !(attribute is TooltipAttribute):
                        return false;
                }
            }

            return !DrawerRegistry.HasDrawer(member);
        }

        public static LightCell TryCreate(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Float:
                case SerializedPropertyType.String:
                    return new LightCell(property, false);
                case SerializedPropertyType.Enum:
                    return new LightCell(property, true);
                default:
                    return null;
            }
        }

        public void Refresh()
        {
            if (property.hasMultipleDifferentValues)
            {
                Show("—");
                hasShown = false;
                return;
            }

            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                    var integer = property.longValue;
                    if (hasShown && integer == shownInteger) return;
                    shownInteger = integer;
                    Show(integer.ToString(CultureInfo.InvariantCulture), numeric: true);
                    break;
                case SerializedPropertyType.Float:
                    var number = property.doubleValue;
                    if (hasShown && number == shownNumber) return;
                    shownNumber = number;

                    var isSingle = property.numericType == SerializedPropertyNumericType.Float;
                    Show(isSingle ? ((float)number).ToString("g7", CultureInfo.InvariantCulture) : number.ToString("R", CultureInfo.InvariantCulture), numeric: true);
                    break;
                case SerializedPropertyType.Enum:
                    var index = property.enumValueIndex;
                    if (hasShown && index == shownInteger) return;
                    shownInteger = index;
                    var names = property.enumDisplayNames;
                    Show(index >= 0 && index < names.Length ? names[index] : string.Empty);
                    break;
                default:
                    var value = property.stringValue;
                    if (hasShown && value == shownString) return;
                    shownString = value;
                    Show(value);
                    break;
            }

            hasShown = true;
        }

        static bool IsAsciiNumber(string value)
        {
            foreach (var c in value)
            {
                if (c >= '0' && c <= '9' || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E') continue;
                return false;
            }
            return value.Length != 0;
        }

        void Show(string value, bool numeric = false)
        {
            if (text == value) return;
#if UNITY_6000_3_OR_NEWER


            EnableInClassList("ki-light-cell--number", numeric && IsAsciiNumber(value));
#endif
            text = value;
            widthBound = TextFit.WidthBound(value) + (isPopup ? TextFit.PopupArrowWidth : 0f);
            FitToBox();
        }

        public void FitToBox()
        {

            if (panel == null) return;
            var room = contentRect.width;
            if (float.IsNaN(room)) return;
            var needed = widthBound > room;
            if (needed == clips) return;
            clips = needed;
            style.overflow = needed ? Overflow.Hidden : StyleKeyword.Null;
        }
    }
}
