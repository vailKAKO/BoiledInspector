using System;
using System.IO;
using System.Collections.Generic;
using BoiledInspector.Editor.Expressions;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class ValueDrawers
    {
        public static VisualElement TryCreate(MemberContext context)
        {
            var type = context.Property.propertyType;
            var isNumber = type == SerializedPropertyType.Integer || type == SerializedPropertyType.Float;

            foreach (var attribute in context.Layout.Attributes)
            {
                switch (attribute)
                {
                    case PropertyRangeAttribute range when isNumber: return CreateRange(context, range);
                    case ProgressBarAttribute bar when isNumber: return CreateProgressBar(context, bar);
                    case MinMaxSliderAttribute minMax when type == SerializedPropertyType.Vector2 || type == SerializedPropertyType.Vector2Int:
                        return CreateMinMax(context, minMax);
                    case EnumToggleButtonsAttribute _ when type == SerializedPropertyType.Enum: return CreateEnumButtons(context);
                    case ToggleLeftAttribute _ when type == SerializedPropertyType.Boolean: return CreateToggleLeft(context);
                    case MultiLinePropertyAttribute multiLine when type == SerializedPropertyType.String: return CreateMultiLine(context, multiLine);
                    case FilePathAttribute file when type == SerializedPropertyType.String:
                        return CreatePath(context, false, file.AbsolutePath, file.ParentFolder, file.Extensions, file.RequireExistingPath);
                    case FolderPathAttribute folder when type == SerializedPropertyType.String:
                        return CreatePath(context, true, folder.AbsolutePath, folder.ParentFolder, null, folder.RequireExistingPath);
                    case PreviewFieldAttribute preview when type == SerializedPropertyType.ObjectReference: return CreatePreview(context, preview);
                    case InlineEditorAttribute inline when type == SerializedPropertyType.ObjectReference: return CreateInlineEditor(context, inline);
                    case DisplayAsStringAttribute display: return CreateDisplayString(context, display);
                    case EnumPagingAttribute _ when type == SerializedPropertyType.Enum: return CreateEnumPaging(context);
                    case ColorPaletteAttribute palette when type == SerializedPropertyType.Color: return CreateColorPalette(context, palette);
                    case AssetListAttribute assetList when type == SerializedPropertyType.ObjectReference: return AssetDrawers.CreateAssetDropdown(context, assetList);
                    case UnitAttribute unit when isNumber: return UnitDrawer.Create(context, unit);
                    case TagAttribute _ when type == SerializedPropertyType.String: return CreateTagField(context);
                    case LayerAttribute _ when type == SerializedPropertyType.Integer: return CreateLayerField(context);
                    case SceneAttribute scene when type == SerializedPropertyType.String || type == SerializedPropertyType.Integer: return CreateSceneField(context, scene);
                    case CustomValueDrawerAttribute custom: return CreateCustomValueDrawer(context, custom);
                }
            }

            return null;
        }

        static void Setup<TValue>(BaseField<TValue> field, MemberContext context, bool bind = true)
        {
            field.label = context.Label;
            field.tooltip = context.Tooltip;
            if (bind) field.bindingPath = context.Property.propertyPath;
            FieldLabels.Apply(field, context.Scope, context.Label == null, context.ExplicitLabelWidth);
        }

        static InlineRow Row(MemberContext context)
        {
            var row = new InlineRow(context.Label) { tooltip = context.Tooltip };
            FieldLabels.Apply(row, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            PropertyChrome.Attach(context, row, true);
            row.Body.style.flexDirection = FlexDirection.Row;
            row.Body.style.alignItems = Align.Center;
            return row;
        }

        static double Limit(MemberContext context, Resolver resolver, double fixedValue)
        {
            if (resolver == null) return fixedValue;
            return context.TryEvaluate(resolver, out var result) && result is IConvertible convertible ? convertible.ToDouble(null) : fixedValue;
        }

        static Resolver Optional(MemberContext context, string source)
        {
            if (string.IsNullOrEmpty(source)) return null;
            var resolver = context.Resolve(source);
            if (resolver.IsValid) return resolver;
            context.ReportError(resolver.Error);
            return null;
        }

        static VisualElement CreateRange(MemberContext context, PropertyRangeAttribute attribute)
        {
            var hasGetters = attribute.MinGetter != null || attribute.MaxGetter != null;
            var minResolver = Optional(context, attribute.MinGetter);
            var maxResolver = Optional(context, attribute.MaxGetter);
            var min = attribute.Min;
            var max = attribute.Max;

            if (context.Property.propertyType == SerializedPropertyType.Integer)
            {
                var slider = new SliderInt((int)min, (int)max) { showInputField = true };
                Setup(slider, context, !hasGetters);
                if (hasGetters)
                    BindDynamicRange(slider, context, attribute, minResolver, maxResolver, value => value,
                        property => property.intValue, (low, high) =>
                    {
                        slider.lowValue = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, Math.Ceiling(low)));
                        slider.highValue = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, Math.Floor(high)));
                    });

                return slider;
            }
            else
            {
                var slider = new Slider((float)min, (float)max) { showInputField = true };
                Setup(slider, context, !hasGetters);
                if (hasGetters)
                    BindDynamicRange(slider, context, attribute, minResolver, maxResolver, value => value,
                        property => property.floatValue, (low, high) =>
                    {
                        slider.lowValue = (float)low;
                        slider.highValue = (float)high;
                    });

                return slider;
            }
        }

        static void BindDynamicRange<T>(BaseField<T> slider, MemberContext context, PropertyRangeAttribute attribute,
            Resolver minResolver, Resolver maxResolver, Func<T, double> number, Func<SerializedProperty, T> read, Action<double, double> updateLimits)
        {
            var property = context.Property.Copy();
            slider.name = property.propertyPath;
            PropertyChrome.Attach(context, slider);
            var syncing = false;
            void Sync()
            {
                syncing = true;
                try
                {
                    if (TrySliderLimit(context, 0, attribute.MinGetter, minResolver, attribute.Min, out var min) &&
                        TrySliderLimit(context, 0, attribute.MaxGetter, maxResolver, attribute.Max, out var max) && min <= max)
                        updateLimits(min, max);
                    slider.SetValueWithoutNotify(read(property));
                    slider.showMixedValue = property.hasMultipleDifferentValues;
                }
                finally { syncing = false; }
            }

            slider.RegisterValueChangedCallback(evt =>
            {
                if (syncing || evt.target != slider) return;
                if (slider.enabledInHierarchy)
                    EditEach(context, property, (item, index) =>
                        TrySliderLimit(context, index, attribute.MinGetter, minResolver, attribute.Min, out var min) &&
                        TrySliderLimit(context, index, attribute.MaxGetter, maxResolver, attribute.Max, out var max) &&
                        TryWriteNumber(item, number(evt.newValue), min, max));
                Sync();
            });
            context.Tree.AddUpdater(slider, Sync);
        }

        internal static bool EditEach(MemberContext context, SerializedProperty property, Func<SerializedProperty, int, bool> stage)
        {
            var targets = context.Tree.Targets;
            foreach (var target in targets)
                if (target == null) return false;

            var shared = context.Tree.SerializedObject;

            if (shared.hasModifiedProperties) return false;
            var path = property.propertyPath;
            var views = new SerializedObject[targets.Length];
            try
            {
                for (var i = 0; i < targets.Length; i++)
                {

                    if (!context.Scope.OwnerType.IsInstanceOfType(context.Scope.Owner.Get(i))) return false;
                    var view = views[i] = new SerializedObject(targets[i]);
                    using var item = view.FindProperty(path);
                    if (item == null || !item.editable || item.propertyType != property.propertyType ||
                        item.type != property.type || !stage(item, i)) return false;
                }

                if (shared.hasModifiedProperties) return false;
                foreach (var view in views) view.ApplyModifiedProperties();
                if (!shared.hasModifiedProperties)
                {
                    shared.SetIsDifferentCacheDirty();
                    shared.Update();
                }
                return true;
            }
            finally
            {
                foreach (var view in views) view?.Dispose();
            }
        }

        internal static bool TryWriteNumber(SerializedProperty item, double value, double min, double max)
        {
            if (min > max) return false;
            if (item.propertyType == SerializedPropertyType.Integer) value = Math.Round(value);
            else if (item.numericType == SerializedPropertyNumericType.Float)
            {

                value = (float)value;
                min = (float)min;
                max = (float)max;
            }
            return !double.IsInfinity(value) && value >= min && value <= max && PropertyValues.TrySet(item, value);
        }

        static bool TrySliderLimit(MemberContext context, int index, string getter, Resolver resolver, double fixedLimit, out double limit)
        {
            limit = fixedLimit;
            if (getter != null)
            {
                if (resolver == null || !context.TryEvaluate(resolver, index, out var result) || !(result is IConvertible number)) return false;
                try { limit = number.ToDouble(null); }
                catch (Exception e) when (e is InvalidCastException || e is FormatException || e is OverflowException) { return false; }
            }

            return !double.IsInfinity(limit) && !double.IsNaN(limit);
        }

        static VisualElement CreateMinMax(MemberContext context, MinMaxSliderAttribute attribute)
        {
            var property = context.Property.Copy();
            var isInt = property.propertyType == SerializedPropertyType.Vector2Int;
            var minResolver = Optional(context, attribute.MinValueGetter);
            var maxResolver = Optional(context, attribute.MaxValueGetter);

            var row = Row(context);
            var slider = new MinMaxSlider(0f, 0f, (float)Limit(context, minResolver, attribute.MinValue), (float)Limit(context, maxResolver, attribute.MaxValue));
            slider.style.flexGrow = 1f;

            if (attribute.ShowFields) row.Body.Add(EndField(property, "x", isInt));
            row.Body.Add(slider);
            if (attribute.ShowFields) row.Body.Add(EndField(property, "y", isInt));

            var syncing = false;
            void Sync()
            {
                syncing = true;
                try
                {
                    slider.lowLimit = (float)Limit(context, minResolver, attribute.MinValue);
                    slider.highLimit = (float)Limit(context, maxResolver, attribute.MaxValue);
                    var value = isInt ? (Vector2)property.vector2IntValue : property.vector2Value;
                    if (slider.value != value) slider.SetValueWithoutNotify(value);
                }
                finally
                {
                    syncing = false;
                }
            }

            slider.RegisterValueChangedCallback(evt =>
            {
                if (syncing || evt.target != slider) return;
                var before = evt.previousValue;
                var after = evt.newValue;
                var lower = before.x != after.x;
                var upper = before.y != after.y;
                if (!lower && !upper) return;

                bool Move(SerializedProperty item, int index)
                {
                    if (!TrySliderLimit(context, index, attribute.MinValueGetter, minResolver, attribute.MinValue, out var min) ||
                        !TrySliderLimit(context, index, attribute.MaxValueGetter, maxResolver, attribute.MaxValue, out var max)) return false;
                    if (isInt)
                    {
                        var current = item.vector2IntValue;
                        long x = current.x;
                        long y = current.y;

                        const double boundary = (double)int.MaxValue + 1;
                        if (!(Math.Abs((double)before.x) <= boundary && Math.Abs((double)after.x) <= boundary &&
                              Math.Abs((double)after.y) <= boundary)) return false;
                        if (lower && upper)
                        {

                            var delta = (long)Math.Round(after.x) - (long)Math.Round(before.x);
                            x += delta;
                            y += delta;
                        }
                        else if (lower) x = (long)Math.Round(after.x);
                        else y = (long)Math.Round(after.y);
                        if (x > y || x < int.MinValue || y > int.MaxValue || x < min || y > max) return false;
                        item.vector2IntValue = new Vector2Int((int)x, (int)y);
                    }
                    else
                    {
                        var current = item.vector2Value;
                        var next = lower && upper ? current + (after - before) :
                            new Vector2(lower ? after.x : current.x, upper ? after.y : current.y);
                        if (!(next.x <= next.y && next.x >= min && next.y <= max)) return false;
                        item.vector2Value = next;
                    }
                    return true;
                }

                if (!EditEach(context, property, Move)) slider.SetValueWithoutNotify(before);
            });
            context.Tree.AddUpdater(slider, Sync);
            return row;
        }

        static VisualElement EndField(SerializedProperty vector, string component, bool isInt)
        {
            var path = vector.propertyPath + "." + component;
            VisualElement field = isInt ? new IntegerField { bindingPath = path } : (VisualElement)new FloatField { bindingPath = path };
            field.AddToClassList("ki-minmax__field");
            return field;
        }

        static VisualElement CreateProgressBar(MemberContext context, ProgressBarAttribute attribute)
        {
            var property = context.Property.Copy();
            var isInt = property.propertyType == SerializedPropertyType.Integer;
            var minResolver = Optional(context, attribute.MinGetter);
            var maxResolver = Optional(context, attribute.MaxGetter);
            var colorResolver = Optional(context, attribute.ColorGetter);

            var row = Row(context);
            var bar = new VisualElement();
            bar.AddToClassList("ki-progress");
            if (attribute.Height > 0) bar.style.height = attribute.Height;
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList("ki-progress__fill");
            if (attribute.HasExplicitColor)
                fill.style.backgroundColor = new Color(attribute.R, attribute.G, attribute.B);
            bar.Add(fill);
            var text = new Label { pickingMode = PickingMode.Ignore };
            text.AddToClassList("ki-progress__text");
            row.Body.Add(bar);
            if (attribute.DrawValueLabel) row.Body.Add(text);

            double Min() => Limit(context, minResolver, attribute.Min);
            double Max() => Limit(context, maxResolver, attribute.Max);

            void SetFromPointer(float localX)
            {
                var width = bar.resolvedStyle.width;
                if (!bar.enabledInHierarchy || float.IsNaN(width) || width <= 0f ||
                    !TrySliderLimit(context, 0, attribute.MinGetter, minResolver, attribute.Min, out var firstMin) ||
                    !TrySliderLimit(context, 0, attribute.MaxGetter, maxResolver, attribute.Max, out var firstMax) ||
                    firstMin > firstMax) return;
                var value = firstMin + (firstMax - firstMin) * Mathf.Clamp01(localX / width);

                EditEach(context, property, (item, index) =>
                    TrySliderLimit(context, index, attribute.MinGetter, minResolver, attribute.Min, out var min) &&
                    TrySliderLimit(context, index, attribute.MaxGetter, maxResolver, attribute.Max, out var max) &&
                    TryWriteNumber(item, value, min, max));
            }

            var dragging = false;
            bar.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                dragging = true;
                bar.CapturePointer(evt.pointerId);
                SetFromPointer(evt.localPosition.x);
                evt.StopPropagation();
            });
            bar.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (dragging) SetFromPointer(evt.localPosition.x);
            });
            bar.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!dragging) return;
                dragging = false;
                bar.ReleasePointer(evt.pointerId);
            });
            bar.RegisterCallback<PointerCaptureOutEvent>(_ => dragging = false);

            context.Tree.AddUpdater(bar, () =>
            {
                var value = isInt ? property.longValue : property.doubleValue;
                var min = Min();
                var range = Max() - min;
                var ratio = range <= 0.0 ? 0f : Mathf.Clamp01((float)((value - min) / range));
                fill.style.width = Length.Percent(ratio * 100f);
                var shown = isInt ? ((long)value).ToString() : value.ToString("0.###");
                if (text.text != shown) text.text = shown;
                if (colorResolver != null && context.TryEvaluate(colorResolver, out var color) && color is Color resolved) fill.style.backgroundColor = resolved;
            });
            return row;
        }

        static VisualElement CreateEnumButtons(MemberContext context)
        {
            var property = context.Property.Copy();
            var enumType = context.Layout.ValueType;
            var isFlags = enumType.IsDefined(typeof(FlagsAttribute), false);
            var values = Enum.GetValues(enumType);
            var names = Enum.GetNames(enumType);

            var row = Row(context);
            var group = new VisualElement();
            group.AddToClassList("ki-enum-buttons");
            row.Body.Add(group);

            var buttons = new Button[values.Length];
            var numbers = new long[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                var number = Convert.ToInt64(values.GetValue(i));
                numbers[i] = number;
                var button = new Button { text = ObjectNames.NicifyVariableName(names[i]) };
                button.AddToClassList("ki-enum-buttons__button");

                if (i == 0) button.AddToClassList("ki-enum-buttons__button--first");
                if (i == values.Length - 1) button.AddToClassList("ki-enum-buttons__button--last");
                button.clicked += () =>
                {
                    EditEach(context, property, (item, _) =>
                    {
                        var current = item.longValue;

                        item.longValue = !isFlags ? number : number == 0 ? 0 : (current & number) == number ? current & ~number : current | number;
                        return true;
                    });
                };
                buttons[i] = button;
                group.Add(button);
            }

            context.Tree.AddUpdater(group, () =>
            {
                var current = property.longValue;
                var mixed = property.hasMultipleDifferentValues;
                for (var i = 0; i < buttons.Length; i++)
                {
                    var selected = !mixed && (isFlags ? numbers[i] == 0 ? current == 0 : (current & numbers[i]) == numbers[i] : current == numbers[i]);
                    buttons[i].EnableInClassList("ki-enum-buttons__button--selected", selected);
                }
            });
            return row;
        }

        static VisualElement CreateToggleLeft(MemberContext context)
        {
            var toggle = new Toggle { text = context.Label, tooltip = context.Tooltip, bindingPath = context.Property.propertyPath };
            toggle.AddToClassList("ki-toggle-left");
            return toggle;
        }

        static VisualElement CreateMultiLine(MemberContext context, MultiLinePropertyAttribute attribute)
        {
            var field = new TextField { multiline = true };
            Setup(field, context);
            field.AddToClassList("ki-multiline");
            var input = field.Q(className: "unity-base-text-field__input");
            if (input != null) input.style.minHeight = attribute.Lines * 14f + 6f;
            return field;
        }

        static VisualElement CreateDisplayString(MemberContext context, DisplayAsStringAttribute attribute)
        {
            var property = context.Property.Copy();
            var row = Row(context);
            var label = new Label();
            label.AddToClassList("ki-display-text");
            if (!attribute.Overflow) label.style.whiteSpace = WhiteSpace.Normal;
            row.Body.Add(label);

            context.Tree.AddUpdater(label, () =>
            {
                string text;
                if (property.hasMultipleDifferentValues) text = "—";
                else if (property.propertyType == SerializedPropertyType.Enum && property.enumValueIndex >= 0) text = property.enumDisplayNames[property.enumValueIndex];
                else text = DropdownChoices.Describe(PropertyValues.Get(property));
                if (label.text != text) label.text = text;
            });
            return row;
        }

        static VisualElement CreateEnumPaging(MemberContext context)
        {
            var property = context.Property.Copy();
            var row = Row(context);

            void Step(int direction)
            {
                EditEach(context, property, (item, _) =>
                {
                    var count = item.enumNames.Length;
                    var index = item.enumValueIndex;
                    if (index < 0 || index >= count) return false;
                    item.enumValueIndex = (index + direction + count) % count;
                    return true;
                });
            }

            var previous = new Button(() => Step(-1)) { text = "\u2039", tooltip = "Previous" };
            previous.AddToClassList("ki-inline-button");
            var field = new UnityEditor.UIElements.PropertyField(property, string.Empty);
            field.style.flexGrow = 1f;
            FieldLabels.WhenBuilt(field, built =>
            {
                var label = built.Q<Label>(className: "unity-base-field__label");
                if (label != null) label.style.display = DisplayStyle.None;
            });
            var next = new Button(() => Step(1)) { text = "\u203A", tooltip = "Next" };
            next.AddToClassList("ki-inline-button");
            row.Body.Add(previous);
            row.Body.Add(field);
            row.Body.Add(next);
            return row;
        }

        static VisualElement CreateColorPalette(MemberContext context, ColorPaletteAttribute attribute)
        {
            var property = context.Property.Copy();
            var row = Row(context);
            row.Body.style.flexWrap = Wrap.Wrap;
            var field = new ColorField { bindingPath = property.propertyPath };
            field.AddToClassList("ki-palette__field");
            row.Body.Add(field);

            var colors = BoiledInspectorSettings.instance.GetPalette(attribute.PaletteName);
            foreach (var color in colors)
            {
                var captured = color;
                var swatch = new Button(() => EditEach(context, property, (item, _) =>
                {
                    item.colorValue = captured;
                    return true;
                }));
                swatch.AddToClassList("ki-palette__swatch");
                swatch.style.backgroundColor = color;
                row.Body.Add(swatch);
            }

            return row;
        }

        static VisualElement CreateTagField(MemberContext context)
        {
            var field = new TagField();
            Setup(field, context);
            return field;
        }

        static VisualElement CreateLayerField(MemberContext context)
        {
            var field = new LayerField();
            Setup(field, context);
            return field;
        }

        static VisualElement CreateSceneField(MemberContext context, SceneAttribute attribute)
        {
            var property = context.Property.Copy();
            var isInt = property.propertyType == SerializedPropertyType.Integer;
            var row = Row(context);
            row.AddToClassList("unity-base-popup-field");

            var picker = new VisualElement();
            picker.AddToClassList("unity-base-field__input");
            picker.AddToClassList("unity-base-popup-field__input");
            picker.AddToClassList("ki-reference__picker");
            var label = new TextElement { pickingMode = PickingMode.Ignore };
            label.AddToClassList("unity-base-popup-field__text");
            picker.Add(label);
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            arrow.AddToClassList("unity-base-popup-field__arrow");
            picker.Add(arrow);
            row.Body.Add(picker);

            void Refresh()
            {
                if (property.hasMultipleDifferentValues)
                {
                    label.text = "—";
                    return;
                }

                if (isInt)
                {
                    DropdownChoices.TryInteger(PropertyValues.Get(property), out var index);
                    var path = index >= 0 && index <= int.MaxValue
                        ? ScenePickerEdit.BuildIndexPath((int)index, EditorBuildSettings.scenes)
                        : null;
                    label.text = path != null ? $"{index}: {Path.GetFileNameWithoutExtension(path)}" : index == -1 ? "None" : $"{index} (Missing)";
                }
                else
                {
                    var current = property.stringValue;
                    label.text = string.IsNullOrEmpty(current) ? "None" : current;
                }
            }

            IReadOnlyList<ScenePickerEdit.Scene> Available() => ScenePickerEdit.CurrentScenes(isInt, attribute.IncludeAllProjectScenes);
            ScenePickerEdit active = null;
            picker.RegisterCallback<DetachFromPanelEvent>(_ => active = null);
            ChoiceField.RegisterPopupPicker(row, picker, () =>
            {
                var edit = active = ScenePickerEdit.Begin(context, picker);
                if (edit == null) return;
                var choices = edit.Collect(Available());
                if (choices.Count == 0) return;
                ChoiceMenu.Show(picker, choices, "Scenes", true, choice =>
                {
                    if (!ReferenceEquals(active, edit)) return;
                    active = null;
                    if (edit.Apply((string)choice.Value, Available)) Refresh();
                });
            });

            context.Tree.AddUpdater(picker, Refresh);
            return row;
        }

        static VisualElement CreateCustomValueDrawer(MemberContext context, CustomValueDrawerAttribute attribute)
        {
            var property = context.Property.Copy();
            var valueType = context.Layout.ValueType;
            System.Reflection.MethodInfo method = null;
            var takesLabel = false;
            for (var type = context.Scope.OwnerType; type != null && method == null; type = type.BaseType)
            {
                foreach (var candidate in type.GetMethods(System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                {
                    if (candidate.Name != attribute.Action) continue;
                    var parameters = candidate.GetParameters();
                    if (parameters.Length == 0 || parameters.Length > 2 || !parameters[0].ParameterType.IsAssignableFrom(valueType)) continue;
                    if (parameters.Length == 2 && parameters[1].ParameterType != typeof(GUIContent)) continue;
                    method = candidate;
                    takesLabel = parameters.Length == 2;
                    break;
                }
            }

            if (method == null)
            {
                return new InspectorMessageBox($"BoiledInspector: CustomValueDrawer needs a method '{attribute.Action}({valueType.Name} value, GUIContent label)' on {context.Scope.OwnerType.Name}", HelpBoxMessageType.Error);
            }

            var label = new GUIContent(context.Label ?? string.Empty, context.Tooltip);
            return ImguiHost.Create(context.Tree, () =>
            {
                var owner = method.IsStatic ? null : context.Scope.Owner.Get(0);
                if (owner == null && !method.IsStatic) return;
                var value = context.Value.Get(0);
                using var change = new EditorGUI.ChangeCheckScope();
                var previousMixed = EditorGUI.showMixedValue;
                object result;
                try
                {
                    EditorGUI.showMixedValue = property.hasMultipleDifferentValues;
                    result = method.Invoke(owner, takesLabel ? new[] { value, label } : new[] { value });
                }
                finally
                {
                    EditorGUI.showMixedValue = previousMixed;
                }
                if (!change.changed || method.ReturnType == typeof(void)) return;

                EditEach(context, property, (item, _) =>
                {
                    PropertyValues.Set(item, result);
                    return true;
                });
            });
        }

        static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        static VisualElement CreatePath(MemberContext context, bool folder, bool absolute, string parentFolder, string extensions, bool requireExisting)
        {
            var property = context.Property.Copy();
            var field = new TextField();
            Setup(field, context);
            field.AddToClassList("ki-path");

            string BaseFolder() => string.IsNullOrEmpty(parentFolder) ? ProjectRoot : Path.GetFullPath(Path.Combine(ProjectRoot, parentFolder));

            string ToAbsolute(string path)
            {
                if (string.IsNullOrEmpty(path)) return BaseFolder();
                return Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(BaseFolder(), path));
            }

            var browse = new Button { text = "…", tooltip = folder ? "Choose a folder" : "Choose a file" };
            browse.AddToClassList("ki-path__browse");
            browse.clicked += () =>
            {
                if (context.Tree.SerializedObject.hasModifiedProperties) return;
                var start = ToAbsolute(property.stringValue);
                if (!folder) start = Path.GetDirectoryName(start) ?? BaseFolder();
                if (!Directory.Exists(start)) start = BaseFolder();
                var picked = folder
                    ? EditorUtility.OpenFolderPanel("Choose a folder", start, string.Empty)
                    : EditorUtility.OpenFilePanel("Choose a file", start, extensions ?? string.Empty);
                if (string.IsNullOrEmpty(picked)) return;

                var result = absolute ? picked : Path.GetRelativePath(BaseFolder(), picked);
                var normalized = result.Replace('\\', '/');
                EditEach(context, property, (item, _) =>
                {
                    item.stringValue = normalized;
                    return true;
                });
            };
            field.Add(browse);

            if (!requireExisting) return field;

            var column = new VisualElement();
            var error = new InspectorMessageBox(folder ? "The folder does not exist" : "The file does not exist", HelpBoxMessageType.Error);
            column.Add(error);
            column.Add(field);
            context.Tree.AddUpdater(error, () =>
            {
                var path = ToAbsolute(property.stringValue);
                var exists = !string.IsNullOrEmpty(property.stringValue) && (folder ? Directory.Exists(path) : File.Exists(path));
                Decorators.SetVisible(error, !exists);
            });
            return column;
        }

        static VisualElement CreatePreview(MemberContext context, PreviewFieldAttribute attribute)
        {
            var property = context.Property.Copy();
            var size = attribute.Height > 0f ? attribute.Height : 50f;

            var row = Row(context);
            var field = new ObjectField { objectType = ObjectTypeOf(context), bindingPath = property.propertyPath, allowSceneObjects = !context.Layout.Has<AssetsOnlyAttribute>() };
            field.style.flexGrow = 1f;
            field.style.flexShrink = 1f;
            var image = new Image { scaleMode = ScaleMode.ScaleToFit };
            image.AddToClassList("ki-preview");
            image.style.width = size;
            image.style.height = size;

            VisualElement previewRoot = row;
            if (attribute.Below || attribute.Alignment == ObjectFieldAlignment.Center)
            {
                previewRoot = new VisualElement();
                previewRoot.Add(row);
                row.Body.Add(field);
                image.style.marginLeft = 0;
                image.style.alignSelf = attribute.Alignment == ObjectFieldAlignment.Left ? Align.FlexStart :
                    attribute.Alignment == ObjectFieldAlignment.Center ? Align.Center : Align.FlexEnd;
                previewRoot.Add(image);
            }
            else if (attribute.Alignment == ObjectFieldAlignment.Left)
            {
                row.Body.Add(image);
                row.Body.Add(field);
            }
            else
            {
                row.Body.Add(field);
                row.Body.Add(image);
            }

            UnityEngine.Object shown = null;
            var hasPreview = false;
            context.Tree.AddUpdater(image, () =>
            {
                var current = property.hasMultipleDifferentValues ? null : property.objectReferenceValue;

                if (current == shown && (hasPreview || current == null)) return;
                shown = current;
                if (current == null)
                {
                    image.image = null;
                    hasPreview = false;
                    return;
                }

                var preview = AssetPreview.GetAssetPreview(current);
                hasPreview = preview != null || !AssetPreview.IsLoadingAssetPreview(SerializedReferenceIdentity.Get(current));
                image.image = preview != null ? preview : AssetPreview.GetMiniThumbnail(current);
            });
            return previewRoot;
        }

        static Type ObjectTypeOf(MemberContext context)
        {
            var type = context.Layout.ValueType;
            return typeof(UnityEngine.Object).IsAssignableFrom(type) ? type : typeof(UnityEngine.Object);
        }

        const int MaxInlineEditorDepth = 8;

        sealed class InlineEditorBody : VisualElement
        {
            internal readonly UnityEngine.Object[] Hosts;

            internal InlineEditorBody(UnityEngine.Object[] hosts) => Hosts = hosts;
        }

        static string InlineEditorBlockReason(InlineEditorBody body, UnityEngine.Object target)
        {
            if (Array.IndexOf(body.Hosts, target) >= 0)
                return "This inline inspector would open an object that is already being inspected above it.";

            var depth = 0;
            for (var parent = body.parent; parent != null; parent = parent.parent)
            {
                if (!(parent is InlineEditorBody ancestor)) continue;
                if (Array.IndexOf(ancestor.Hosts, target) >= 0)
                    return "This inline inspector would open an object that is already being inspected above it.";
                depth++;
            }

            return depth < MaxInlineEditorDepth ? null : $"Only {MaxInlineEditorDepth} inline inspectors can be nested.";
        }

        static VisualElement CreateInlineEditor(MemberContext context, InlineEditorAttribute attribute)
        {
            var property = context.Property.Copy();
            var container = new VisualElement { name = property.propertyPath };
            container.AddToClassList("ki-inline-editor");

            var header = new VisualElement();
            header.AddToClassList("ki-inline-editor__header");
            var arrow = new Toggle { value = attribute.Expanded || property.isExpanded };
            arrow.AddToClassList(Foldout.toggleUssClassName);
            arrow.AddToClassList("ki-inline-editor__arrow");
            header.Add(arrow);

            var field = new PropertyField(property, context.Label ?? string.Empty);
            field.style.flexGrow = 1f;
            var scope = context.Scope;
            var hideLabel = context.Label == null;
            var explicitWidth = context.ExplicitLabelWidth;
            FieldLabels.WhenBuilt(field, built => FieldLabels.Apply(built, scope, hideLabel, explicitWidth));
            header.Add(field);
            container.Add(header);

            var body = new InlineEditorBody(context.Tree.Targets);
            body.AddToClassList("ki-box");
            body.AddToClassList("ki-inline-editor__body");
            container.Add(body);

            UnityEngine.Object shown = null;
            var built = false;
            var building = false;

            void Sync()
            {
                var target = property.hasMultipleDifferentValues ? null : property.objectReferenceValue;
                var open = arrow.value && target != null;
                Decorators.SetVisible(body, open);
                Decorators.SetVisible(arrow, target != null);

                if (!open || built && target == shown || building || container.panel == null) return;

                building = true;
                try
                {
                    body.Clear();
                    var reason = InlineEditorBlockReason(body, target);
                    if (reason != null)
                    {
                        var warning = new InspectorMessageBox(reason + " Open the reference in a separate Inspector to edit it.", HelpBoxMessageType.Warning);
                        warning.AddToClassList("ki-inline-editor__limit");
                        body.Add(warning);
                    }
                    else
                    {

                        BoiledInspectorEditor.InlineEditorDepth++;
                        try
                        {
                            body.Add(new InspectorElement(target));
                        }
                        finally
                        {
                            BoiledInspectorEditor.InlineEditorDepth--;
                        }
                    }

                    shown = target;
                    built = true;
                }
                finally
                {
                    building = false;
                }
            }

            arrow.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != arrow) return;
                property.isExpanded = evt.newValue;
                Sync();
            });
            context.Tree.AddUpdater(container, Sync);
            container.schedule.Execute(Sync);
            return container;
        }
    }
}
