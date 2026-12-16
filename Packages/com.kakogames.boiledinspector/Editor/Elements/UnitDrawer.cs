using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class UnitDrawer
    {
        enum Category
        {
            None,
            Length,
            Time,
            Angle,
            Mass,
            Speed,
            Data,
            Frequency,
            Temperature,
            Ratio,
            Graphics,
        }

        readonly struct UnitInfo
        {
            public readonly Category Category;
            public readonly string Symbol;
            public readonly double ToCanonicalScale;

            public UnitInfo(Category category, string symbol, double toCanonicalScale)
            {
                Category = category;
                Symbol = symbol;
                ToCanonicalScale = toCanonicalScale;
            }
        }

        static readonly Dictionary<Units, UnitInfo> Table = new Dictionary<Units, UnitInfo>
        {

            { Units.Nanometer, new UnitInfo(Category.Length, "nm", 1e-9) },
            { Units.Micrometer, new UnitInfo(Category.Length, "µm", 1e-6) },
            { Units.Millimeter, new UnitInfo(Category.Length, "mm", 1e-3) },
            { Units.Centimeter, new UnitInfo(Category.Length, "cm", 1e-2) },
            { Units.Decimeter, new UnitInfo(Category.Length, "dm", 1e-1) },
            { Units.Meter, new UnitInfo(Category.Length, "m", 1.0) },
            { Units.Kilometer, new UnitInfo(Category.Length, "km", 1e3) },
            { Units.Inch, new UnitInfo(Category.Length, "in", 0.0254) },
            { Units.Foot, new UnitInfo(Category.Length, "ft", 0.3048) },
            { Units.Yard, new UnitInfo(Category.Length, "yd", 0.9144) },
            { Units.Mile, new UnitInfo(Category.Length, "mi", 1609.344) },

            { Units.Microsecond, new UnitInfo(Category.Time, "µs", 1e-6) },
            { Units.Millisecond, new UnitInfo(Category.Time, "ms", 1e-3) },
            { Units.Second, new UnitInfo(Category.Time, "s", 1.0) },
            { Units.Minute, new UnitInfo(Category.Time, "min", 60.0) },
            { Units.Hour, new UnitInfo(Category.Time, "h", 3600.0) },
            { Units.Day, new UnitInfo(Category.Time, "d", 86400.0) },

            { Units.Degree, new UnitInfo(Category.Angle, "°", 1.0) },
            { Units.Radian, new UnitInfo(Category.Angle, "rad", 180.0 / Math.PI) },
            { Units.Turn, new UnitInfo(Category.Angle, "turn", 360.0) },

            { Units.Milligram, new UnitInfo(Category.Mass, "mg", 1e-6) },
            { Units.Gram, new UnitInfo(Category.Mass, "g", 1e-3) },
            { Units.Kilogram, new UnitInfo(Category.Mass, "kg", 1.0) },
            { Units.MetricTon, new UnitInfo(Category.Mass, "t", 1e3) },
            { Units.Ounce, new UnitInfo(Category.Mass, "oz", 0.028349523125) },
            { Units.Pound, new UnitInfo(Category.Mass, "lb", 0.45359237) },

            { Units.MetersPerSecond, new UnitInfo(Category.Speed, "m/s", 1.0) },
            { Units.KilometersPerHour, new UnitInfo(Category.Speed, "km/h", 1.0 / 3.6) },
            { Units.MilesPerHour, new UnitInfo(Category.Speed, "mph", 0.44704) },
            { Units.Knots, new UnitInfo(Category.Speed, "kn", 1852.0 / 3600.0) },

            { Units.Bit, new UnitInfo(Category.Data, "b", 0.125) },
            { Units.Byte, new UnitInfo(Category.Data, "B", 1.0) },
            { Units.Kilobyte, new UnitInfo(Category.Data, "KB", 1024.0) },
            { Units.Megabyte, new UnitInfo(Category.Data, "MB", 1024.0 * 1024.0) },
            { Units.Gigabyte, new UnitInfo(Category.Data, "GB", 1024.0 * 1024.0 * 1024.0) },
            { Units.Terabyte, new UnitInfo(Category.Data, "TB", 1024.0 * 1024.0 * 1024.0 * 1024.0) },

            { Units.Hertz, new UnitInfo(Category.Frequency, "Hz", 1.0) },
            { Units.Kilohertz, new UnitInfo(Category.Frequency, "kHz", 1e3) },
            { Units.Megahertz, new UnitInfo(Category.Frequency, "MHz", 1e6) },
            { Units.Gigahertz, new UnitInfo(Category.Frequency, "GHz", 1e9) },

            { Units.Celsius, new UnitInfo(Category.Temperature, "°C", 1.0) },
            { Units.Fahrenheit, new UnitInfo(Category.Temperature, "°F", 1.0) },
            { Units.Kelvin, new UnitInfo(Category.Temperature, "K", 1.0) },

            { Units.Ratio, new UnitInfo(Category.Ratio, "×", 1.0) },
            { Units.Percent, new UnitInfo(Category.Ratio, "%", 0.01) },

            { Units.Pixel, new UnitInfo(Category.Graphics, "px", 1.0) },
            { Units.Point, new UnitInfo(Category.Graphics, "pt", 4.0 / 3.0) },
        };

        public static double Convert(double value, Units from, Units to)
        {
            if (from == to || from == Units.Undefined || to == Units.Undefined) return value;
            if (!Table.TryGetValue(from, out var src) || !Table.TryGetValue(to, out var dst)) return value;
            if (src.Category != dst.Category) return value;

            if (src.Category == Category.Temperature)
            {
                var celsius = from == Units.Celsius ? value : from == Units.Fahrenheit ? (value - 32.0) * (5.0 / 9.0) : value - 273.15;
                return to == Units.Celsius ? celsius : to == Units.Fahrenheit ? celsius * 1.8 + 32.0 : celsius + 273.15;
            }

            return value * src.ToCanonicalScale / dst.ToCanonicalScale;
        }

        static bool TryConvertWide(decimal value, Units from, Units to, out decimal converted)
        {
            converted = value;
            if (from == to || !Table.TryGetValue(from, out var src) || !Table.TryGetValue(to, out var dst) ||
                src.Category != dst.Category) return true;
            try
            {
                if (src.Category == Category.Temperature)
                {
                    var celsius = from == Units.Celsius ? value : from == Units.Fahrenheit ? (value - 32m) * 5m / 9m : value - 273.15m;
                    converted = to == Units.Celsius ? celsius : to == Units.Fahrenheit ? celsius * 1.8m + 32m : celsius + 273.15m;
                }
                else converted = value * ((decimal)src.ToCanonicalScale / (decimal)dst.ToCanonicalScale);
                return true;
            }
            catch (OverflowException) { return false; }
        }

        static Func<bool> TrackFocus(VisualElement field)
        {

            var focused = false;
            field.RegisterCallback<FocusInEvent>(_ => focused = true);
            field.RegisterCallback<FocusOutEvent>(evt =>
                focused = evt.relatedTarget is VisualElement next && (next == field || field.Contains(next)));
            field.RegisterCallback<DetachFromPanelEvent>(_ => focused = false);
            return () => focused;
        }

        static (PropertyLocation Location, decimal Value)[] CaptureWideEdit(SerializedProperty property, bool unsigned)
        {
            try
            {
                var path = property.propertyPath;
                var targets = property.serializedObject.targetObjects;
                var snapshot = new (PropertyLocation, decimal)[targets.Length];
                for (var i = 0; i < targets.Length; i++)
                {
                    if (targets[i] == null) return null;
                    using var view = new SerializedObject(targets[i]);
                    using var field = view.FindProperty(path);
                    var location = new PropertyLocation(path);
                    if (!location.Check(field, true)) return null;
                    snapshot[i] = (location, ReadWide(field, unsigned));
                }
                return snapshot;
            }
            catch (Exception e) when (Unavailable(e)) { return null; }
        }

        static bool Unavailable(Exception error) => error is InvalidOperationException || error is ArgumentException ||
            error is NullReferenceException || error is MissingReferenceException;

        static decimal ReadWide(SerializedProperty field, bool unsigned) => unsigned ? (decimal)field.ulongValue : field.longValue;

        public static string SymbolOf(Units unit, string customUnit = null)
        {
            if (!string.IsNullOrEmpty(customUnit)) return customUnit;
            return Table.TryGetValue(unit, out var info) ? info.Symbol : string.Empty;
        }

        public static VisualElement Create(MemberContext context, UnitAttribute attribute)
        {
            var property = context.Property.Copy();
            var isInt = property.propertyType == SerializedPropertyType.Integer;
            var numberType = property.numericType;
            var isUnsigned64 = isInt && numberType == SerializedPropertyNumericType.UInt64;
            var isWide = isUnsigned64 || isInt && numberType == SerializedPropertyNumericType.Int64;
            var baseUnit = attribute.BaseUnit;
            var displayUnit = attribute.DisplayUnit != Units.Undefined ? attribute.DisplayUnit : baseUnit;
            var canSwitch = !attribute.ForceDisplayUnit && baseUnit != Units.Undefined && Table.ContainsKey(baseUnit);

            var row = new InlineRow(context.Label) { tooltip = context.Tooltip };
            FieldLabels.Apply(row, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            PropertyChrome.Attach(context, row, true);
            row.Body.style.flexDirection = FlexDirection.Row;
            row.Body.style.alignItems = Align.Center;

            var isSingle = !isInt && numberType == SerializedPropertyNumericType.Float;
            var lastSingle = float.NaN;
            var lastSingleAsDouble = 0.0;

            decimal ReadWideValue() => ReadWide(property, isUnsigned64);

            double ReadBase()
            {
                if (isWide) return (double)ReadWideValue();
                if (isInt)
                {
                    switch (numberType)
                    {
                        case SerializedPropertyNumericType.UInt8:
                        case SerializedPropertyNumericType.UInt16:
                        case SerializedPropertyNumericType.UInt32: return property.uintValue;
                        default: return property.longValue;
                    }
                }
                if (!isSingle) return property.doubleValue;

                var single = property.floatValue;
                if (float.IsNaN(single) || float.IsInfinity(single)) return single;
                if (single != lastSingle)
                {
                    lastSingle = single;
                    lastSingleAsDouble = double.Parse(single.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                }

                return lastSingleAsDouble;
            }

            if (attribute.DisplayAsString)
            {
                var displayLabel = new Label();
                displayLabel.AddToClassList("ki-display-text");
                displayLabel.style.flexGrow = 1f;
                row.Body.Add(displayLabel);

                context.Tree.AddUpdater(displayLabel, () =>
                {
                    var text = "—";
                    if (!property.hasMultipleDifferentValues)
                    {
                        var symbol = SymbolOf(displayUnit, attribute.CustomUnit);
                        text = isWide && TryConvertWide(ReadWideValue(), baseUnit, displayUnit, out var converted)
                            ? $"{converted:0.###} {symbol}".Trim()
                            : $"{(isWide ? "≈ " : string.Empty)}{Convert(ReadBase(), baseUnit, displayUnit):0.###} {symbol}".Trim();
                    }
                    if (displayLabel.text != text) displayLabel.text = text;
                });

                if (canSwitch) AddUnitBadge(row.Body, baseUnit, () => displayUnit, u => displayUnit = u, attribute.CustomUnit, true);
                return row;
            }

            if (isWide)
            {
                var wideField = new TextField { isDelayed = true };
                var wideFocused = TrackFocus(wideField);
                wideField.style.flexGrow = 1f;
                wideField.style.flexShrink = 1f;
                row.Body.Add(wideField);

                decimal lastRaw = 0m;
                Units lastUnit = Units.Undefined;
                CultureInfo lastCulture = null;
                string lastText = null;
                string valueHint = null;
                var staleHint = false;

                bool TryReadCurrent(out decimal raw)
                {
                    raw = 0m;
                    try
                    {
                        if (!context.Tree.CanResume(wideField)) return false;
                        raw = ReadWideValue();
                        return true;
                    }
                    catch (Exception e) when (Unavailable(e)) { return false; }
                }

                void RefreshWide(bool force)
                {
                    if ((!force && wideFocused()) || !TryReadCurrent(out var raw)) return;
                    var culture = CultureInfo.CurrentCulture;
                    if (lastText == null || lastRaw != raw || lastUnit != displayUnit || !ReferenceEquals(lastCulture, culture))
                    {
                        lastRaw = raw;
                        lastUnit = displayUnit;
                        lastCulture = culture;
                        var exact = TryConvertWide(raw, baseUnit, displayUnit, out var converted) &&
                                    TryConvertWide(converted, displayUnit, baseUnit, out var roundTrip) &&
                                    Math.Round(roundTrip) == raw;
                        wideField.isReadOnly = !exact;
                        valueHint = exact ? context.Tooltip :
                            $"Cannot edit this value in the selected unit without losing precision. Stored value: {raw} {SymbolOf(baseUnit, attribute.CustomUnit)}".TrimEnd();
                        lastText = exact ? converted.ToString("0.############################", culture) :
                            "≈ " + Convert((double)raw, baseUnit, displayUnit).ToString("G", culture);
                    }

                    wideField.tooltip = staleHint
                        ? "The stored data changed while you were editing. Check the current value and try again."
                        : valueHint;
                    if (wideField.value != lastText) wideField.SetValueWithoutNotify(lastText);
                    wideField.showMixedValue = property.hasMultipleDifferentValues;
                }

                (PropertyLocation Location, decimal Value)[] snapshot = null;
                var editing = false;
                var focusVersion = 0;
                wideField.RegisterCallback<FocusInEvent>(evt =>
                {
                    if (evt.relatedTarget is VisualElement previous && (previous == wideField || wideField.Contains(previous))) return;
                    focusVersion++;
                    editing = true;
                    staleHint = false;
                    wideField.tooltip = valueHint;
                    snapshot = CaptureWideEdit(property, isUnsigned64);
                });
                wideField.RegisterCallback<FocusOutEvent>(_ =>
                {
                    var version = focusVersion;

                    wideField.schedule.Execute(() =>
                    {
                        if (version != focusVersion || wideFocused()) return;
                        editing = false;
                        snapshot = null;
                    });
                });
                wideField.RegisterCallback<DetachFromPanelEvent>(_ =>
                {
                    focusVersion++;
                    editing = false;
                    snapshot = null;
                });

                bool CanCommit() => wideField.panel != null && !wideField.isReadOnly &&
                    ChoiceField.CanShowPicker(wideField) && TryReadCurrent(out _);

                wideField.RegisterValueChangedCallback(evt =>
                {
                    if (evt.target != wideField || wideField.panel == null || !TryReadCurrent(out _)) return;
                    var stale = false;

                    if (decimal.TryParse(evt.newValue, NumberStyles.Float, CultureInfo.CurrentCulture, out var parsed) &&
                        TryConvertWide(parsed, displayUnit, baseUnit, out var value) && CanCommit() &&
                        Decorators.AllowsPickerCommit(wideField) && CanCommit())
                    {
                        var written = ValueDrawers.EditEach(context, property, (item, index) =>
                        {
                            if (editing && (snapshot == null || index >= snapshot.Length ||
                                ReadWide(item, isUnsigned64) != snapshot[index].Value ||
                                !snapshot[index].Location.Check(item, false)))
                            {
                                stale = true;
                                return false;
                            }
                            return PropertyValues.TrySet(item, Math.Round(value));
                        });
                        if (stale)
                        {

                            var shared = context.Tree.SerializedObject;
                            if (!shared.hasModifiedProperties)
                            {
                                shared.SetIsDifferentCacheDirty();
                                shared.Update();
                            }
                        }
                        if ((written || stale) && editing) snapshot = CaptureWideEdit(property, isUnsigned64);
                        if (stale || written) staleHint = stale;
                    }
                    RefreshWide(true);
                });
                AddUnitBadge(row.Body, baseUnit, () => displayUnit, u =>
                {
                    displayUnit = u;
                    RefreshWide(false);
                }, attribute.CustomUnit, canSwitch);
                context.Tree.AddUpdater(wideField, () => RefreshWide(false));
                return row;
            }

            var field = new DoubleField();
            var fieldFocused = TrackFocus(field);
            field.style.flexGrow = 1f;
            field.style.flexShrink = 1f;
            row.Body.Add(field);

            void RefreshField()
            {
                if (fieldFocused()) return;
                var display = Convert(ReadBase(), baseUnit, displayUnit);

                var rounded = Math.Round(display, 6);
                if (Math.Abs(display - rounded) <= Math.Abs(display) * 1e-15) display = rounded;
                if (!field.value.Equals(display)) field.SetValueWithoutNotify(display);
                field.showMixedValue = property.hasMultipleDifferentValues;
            }

            field.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != field) return;
                var value = Convert(evt.newValue, displayUnit, baseUnit);
                if (!field.enabledInHierarchy || !ValueDrawers.EditEach(context, property, (item, _) =>
                    ValueDrawers.TryWriteNumber(item, value, double.NegativeInfinity, double.PositiveInfinity)))
                    field.SetValueWithoutNotify(evt.previousValue);
                RefreshField();
            });

            AddUnitBadge(row.Body, baseUnit, () => displayUnit, u =>
            {
                displayUnit = u;
                RefreshField();
            }, attribute.CustomUnit, canSwitch);

            context.Tree.AddUpdater(field, RefreshField);
            return row;
        }

        static void AddUnitBadge(VisualElement container, Units baseUnit, Func<Units> getDisplay, Action<Units> setDisplay, string customUnit, bool canSwitch)
        {
            var symbol = SymbolOf(getDisplay(), customUnit);
            if (!canSwitch)
            {
                var badge = new Label(symbol);
                badge.AddToClassList("ki-unit-badge");
                container.Add(badge);
                return;
            }

            var button = new Button { text = symbol, tooltip = "Click to change display unit" };
            button.AddToClassList("ki-unit-badge");
            button.AddToClassList("ki-unit-badge--switchable");
            button.clicked += () =>
            {
                if (!Table.TryGetValue(baseUnit, out var baseInfo)) return;
                var menu = new GenericMenu();
                var current = getDisplay();
                foreach (var pair in Table)
                {
                    if (pair.Value.Category != baseInfo.Category) continue;
                    var candidate = pair.Key;
                    var label = $"{candidate} ({pair.Value.Symbol})";
                    menu.AddItem(new GUIContent(label), candidate == current, () =>
                    {
                        setDisplay(candidate);
                        button.text = SymbolOf(candidate, null);
                    });
                }

                menu.ShowAsContext();
            };
            container.Add(button);
        }
    }
}
