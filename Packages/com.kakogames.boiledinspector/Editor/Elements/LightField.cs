using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal interface IAlignedRow
    {
        bool IsAlive { get; }
        VisualElement Element { get; }
        void SetAlignedLabelWidth(float width);
    }

    internal sealed class LightField : TextElement, ILabeled, IAlignedRow
    {

        internal const float ValueOffset = 1f;

        static readonly Dictionary<MemberLayout, float> LastLabelWidths = new Dictionary<MemberLayout, float>();
        static Texture2D darkToggleOn;
        static Texture2D darkToggleOff;
        static Texture2D lightToggleOn;
        static Texture2D lightToggleOff;

        readonly MemberContext context;
        readonly SerializedProperty property;
        readonly VisualElement value;
        readonly TextElement valueText;
        readonly VisualElement checkmark;
        readonly bool selfToggle;
        readonly bool hasLabel;

        bool activated;
        bool shownBool;
        string label;
        LightLabel fittedLabelText;
        float labelWidth = -1f;
        PropertyField real;

        long shownInteger;
        double shownNumber;
        string shownString;
        bool hasShown;

        public LightField(MemberContext context)
        {
            this.context = context;
            property = context.Property.Copy();
            label = context.Label;
            hasLabel = label != null;
            if (hasLabel) fittedLabelText = new LightLabel(label, context.Tooltip);

            AddToClassList("ki-light");
            if (!hasLabel) AddToClassList("ki-light--no-label");
            text = label ?? string.Empty;
            tooltip = context.Tooltip;
            focusable = true;

            switch (property.propertyType)
            {
                case SerializedPropertyType.Boolean:
                    AddToClassList("ki-light--toggle");
                    if (hasLabel)
                    {

                        AddToClassList("ki-light--toggle-labelled");
                        RegisterCallback(ToggleGeometryChanged);
                        checkmark = new VisualElement { pickingMode = PickingMode.Ignore };
                        checkmark.AddToClassList("ki-light__checkmark");
                        checkmark.AddToClassList("unity-toggle__checkmark");
                        value = checkmark;
                    }
                    else
                    {

                        selfToggle = true;
                        AddToClassList("ki-light--self-toggle");
                    }

                    break;
                case SerializedPropertyType.Enum:
                    valueText = new TextElement { pickingMode = PickingMode.Ignore };
                    valueText.AddToClassList("unity-base-field__input");
                    valueText.AddToClassList("unity-base-popup-field__input");
                    valueText.AddToClassList("unity-popup-field__input");
                    valueText.AddToClassList("ki-light__value");

                    valueText.AddToClassList("ki-light__value--popup");
#if UNITY_2023_1 || UNITY_2023_2
                    valueText.style.height = 19f;
#endif
                    valueText.RegisterCallback(ValueGeometryChanged);
                    value = valueText;
                    break;
                default:
                    valueText = new TextElement { pickingMode = PickingMode.Ignore };
                    valueText.AddToClassList("unity-base-field__input");
                    valueText.AddToClassList("unity-base-text-field__input");
                    valueText.AddToClassList("ki-light__value");
                    valueText.RegisterCallback(ValueGeometryChanged);
                    value = valueText;
                    break;
            }

            if (value != null) Add(value);
            Refresh();
            ApplyLabelMode();

            RegisterCallback<PointerEnterEvent>(_ =>
            {
                if (context.Tree.IsScrolling) context.Tree.DeferHoverActivation(this, () => Activate(false));
                else Activate(false);
            });
            RegisterCallback<FocusInEvent>(_ => Activate(true));
            context.Tree.RegisterLight(this);
        }

        public bool IsActivated => activated;
        public bool IsAlive => !activated;
        public VisualElement Element => this;
        internal bool ShownBool => shownBool;
        internal bool IsSelfToggle => selfToggle;

        static Texture2D ToggleTexture(bool on)
        {
            if (EditorGUIUtility.isProSkin) return on ? darkToggleOn ??= (Texture2D)EditorGUIUtility.Load("d_toggle_on") : darkToggleOff ??= (Texture2D)EditorGUIUtility.Load("d_toggle_bg");
            return on ? lightToggleOn ??= (Texture2D)EditorGUIUtility.Load("toggle_on") : lightToggleOff ??= (Texture2D)EditorGUIUtility.Load("toggle_bg");
        }

        public static bool Supports(MemberContext context)
        {
            var tree = context.Tree;
            if (!tree.UseLightFields || context.Scope.HideLabels || tree.Targets.Length != 1) return false;

            var property = context.Property;
            var type = context.Layout.ValueType;
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                    if (type == typeof(char)) return false;
                    break;
                case SerializedPropertyType.Float:
                case SerializedPropertyType.String:
                case SerializedPropertyType.Boolean:
                    break;
                case SerializedPropertyType.Enum:
                    if (type == null || !type.IsEnum || type.IsDefined(typeof(FlagsAttribute), false)) return false;
                    break;
                default:
                    return false;
            }

            foreach (var attribute in context.Layout.Attributes)
            {
                switch (attribute)
                {
                    case TooltipAttribute _:
                        continue;

                    case PropertyAttribute _ when !(attribute is BoiledInspectorAttribute):
                    case GUIColorAttribute _:
                    case DelayedPropertyAttribute _:
                    case SuffixLabelAttribute { Overlay: true }:
                        return false;
                }

                if (!(attribute is BoiledInspectorAttribute) && ExtensionRegistry.Handles(attribute.GetType())) return false;
            }

            if (type != null && type.IsEnum && DrawerRegistry.HasDrawer(type)) return false;
            if (AnimationMode.InAnimationMode()) return false;
            return !(tree.IsPrefabInstance && property.prefabOverride);
        }

        public void SetLabel(string newLabel)
        {
            label = newLabel;
            if (activated)
            {
                if (real != null) real.label = newLabel;
            }
            else if (hasLabel)
            {
                fittedLabelText.SetName(this, newLabel, labelWidth);

                if (checkmark != null && panel != null && ClassListContains("ki-light--toggle-labelled")) FitToggleToLabel();
            }
        }

        void ApplyLabelMode()
        {
            if (!hasLabel) return;

            var explicitWidth = context.ExplicitLabelWidth;
            if (explicitWidth > 0f)
            {
                SetLabelWidth(explicitWidth);
                return;
            }

            var scope = context.Scope;
            switch (scope.LabelMode)
            {
                case LabelMode.Fixed:
                    SetLabelWidth(scope.LabelWidth);
                    break;
                case LabelMode.Column:
                    scope.Column.Add(SetLabelWidth);
                    break;
                case LabelMode.Follow:
                    FieldLabels.Follow(scope.LabelReference, SetLabelWidth);
                    break;
                default:

                    if (LastLabelWidths.TryGetValue(context.Layout, out var last)) SetLabelWidth(last);
                    context.Tree.Aligner.Add(this);
                    break;
            }
        }

        public void SetLabelWidth(float width)
        {
            if (activated || value == null) return;
            if (Mathf.Abs(width - labelWidth) >= 0.5f)
            {
                labelWidth = width;
                value.style.marginLeft = width + ValueOffset;
            }
            FitLabel();
        }

        public void SetAlignedLabelWidth(float width)
        {
            LastLabelWidths[context.Layout] = width;
            SetLabelWidth(width);
        }

        public void Refresh()
        {
            if (activated) return;
            switch (property.propertyType)
            {
                case SerializedPropertyType.Boolean:
                    var flag = property.boolValue;
                    if (hasShown && flag == shownBool) return;
                    shownBool = flag;
                    hasShown = true;
                    var host = checkmark ?? (VisualElement)this;
                    host.style.backgroundImage = new StyleBackground(ToggleTexture(flag));
                    return;
                case SerializedPropertyType.Integer:
                    var integer = property.longValue;
                    if (hasShown && integer == shownInteger) return;
                    shownInteger = integer;
                    ShowValue(integer.ToString(CultureInfo.InvariantCulture));
                    break;
                case SerializedPropertyType.Float:
                    var number = property.doubleValue;
                    if (hasShown && number == shownNumber) return;
                    shownNumber = number;

                    var isSingle = property.numericType == SerializedPropertyNumericType.Float;
                    ShowValue(isSingle ? ((float)number).ToString("g7", CultureInfo.InvariantCulture) : number.ToString("R", CultureInfo.InvariantCulture));
                    break;
                case SerializedPropertyType.Enum:
                    var index = property.enumValueIndex;
                    if (hasShown && index == shownInteger) return;
                    shownInteger = index;
                    var names = property.enumDisplayNames;
                    ShowValue(index >= 0 && index < names.Length ? names[index] : string.Empty);
                    break;
                default:
                    var current = property.stringValue;
                    if (hasShown && current == shownString) return;
                    shownString = current;
                    ShowValue(current);
                    break;
            }

            hasShown = true;
        }

        const float CheckmarkSize = 14f;
        const float ToggleBottomMargin = 3f;
        const float UsualLabelHeight = 15f;

        static readonly EventCallback<GeometryChangedEvent> ToggleGeometryChanged = evt =>
        {
            var field = (LightField)evt.target;
            field.FitLabel();
            field.FitToggleToLabel();
        };

        void FitLabel()
        {
            if (!activated && hasLabel) fittedLabelText.Fit(this, labelWidth);
        }

        string fittedLabel;
        float fittedLabelHeight = UsualLabelHeight;

        void FitToggleToLabel()
        {
            if (activated || ReferenceEquals(fittedLabel, label)) return;
            fittedLabel = label;
            var labelHeight = Mathf.Round(MeasureTextSize(label ?? string.Empty, 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined).y);
#if UNITY_2022_3 || UNITY_2023_2
            labelHeight = Mathf.Max(UsualLabelHeight, labelHeight);
#endif
            if (labelHeight == fittedLabelHeight) return;
            fittedLabelHeight = labelHeight;

            var extra = Mathf.Max(0f, labelHeight - CheckmarkSize);
            var above = Mathf.Floor(extra * 0.5f + 0.5f);
            checkmark.style.marginTop = above;
            checkmark.style.marginBottom = ToggleBottomMargin + (extra - above);
        }

        float widthBound;
        bool clips;

        static readonly EventCallback<GeometryChangedEvent> ValueGeometryChanged = evt =>
        {
            if (!(((VisualElement)evt.target).parent is LightField field)) return;
            field.FitLabel();
            field.FitValueToBox();
        };

        void ShowValue(string shown)
        {
            valueText.text = shown;
            widthBound = TextFit.WidthBound(shown) + (property.propertyType == SerializedPropertyType.Enum ? TextFit.PopupArrowWidth : 0f);
            FitValueToBox();
        }

        void FitValueToBox()
        {
            if (valueText.panel == null) return;
            var room = valueText.contentRect.width;
            if (float.IsNaN(room)) return;
            var needed = widthBound > room;
            if (needed == clips) return;
            clips = needed;
            valueText.style.overflow = needed ? Overflow.Hidden : StyleKeyword.Null;
        }

        void Activate(bool takeFocus)
        {
            if (activated || !context.Tree.CanResume(this)) return;
            activated = true;
            WorkCounters.StandInsMadeReal++;

            if (hasLabel) fittedLabelText.Clear(this);
            if (value != null) value.RemoveFromHierarchy();
            if (selfToggle)
            {
                RemoveFromClassList("ki-light--self-toggle");
                style.backgroundImage = StyleKeyword.Null;
            }

            AddToClassList("ki-light--active");
            focusable = false;

            context.Label = hasLabel ? label : null;
            real = InspectorBuilder.BuildPropertyField(context);
            real.AddToClassList("ki-light__real");
            real.style.flexGrow = 1f;
            Add(real);

            real.Bind(property.serializedObject);
            if (takeFocus) real.schedule.Execute(() => real.Q(className: "unity-base-field")?.Focus());
        }
    }

    internal sealed class LabelAligner
    {
        readonly InspectorTree tree;
        readonly List<IAlignedRow> rows = new List<IAlignedRow>();
        InlineRow probe;

        public LabelAligner(InspectorTree tree) => this.tree = tree;

        public void Add(IAlignedRow row)
        {
            if (probe == null) CreateProbe();
            rows.Add(row);
        }

        internal void Prune() => tree.PruneLightRows(rows);

        void CreateProbe()
        {
            probe = new InlineRow(" ") { pickingMode = PickingMode.Ignore };
            probe.AddToClassList("ki-probe");
            tree.Root.Insert(0, probe);

            probe.labelElement.RegisterCallback<GeometryChangedEvent>(_ => Apply());
            tree.Root.RegisterCallback<GeometryChangedEvent>(_ => Apply());
        }

        public void Apply()
        {
            if (probe == null || probe.panel == null) return;
            var baseWidth = probe.labelElement.resolvedStyle.width;
            if (float.IsNaN(baseWidth) || baseWidth <= 0f) return;

            var isAligned = probe.labelElement.style.width.keyword == StyleKeyword.Undefined;
            var origin = probe.worldBound.x;
            for (var i = rows.Count - 1; i >= 0; i--)
            {
                var row = rows[i];
                if (!row.IsAlive)
                {
                    rows.RemoveAt(i);
                    continue;
                }

                var element = row.Element;
                if (element.panel == null) continue;

                var indent = isAligned ? element.worldBound.x + 3f - origin : 0f;
                row.SetAlignedLabelWidth(Mathf.Max(0f, baseWidth - indent));
            }
        }
    }
}
