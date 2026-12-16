using System;
using System.Collections;
using System.Collections.Generic;
using BoiledInspector.Editor.Expressions;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{
    internal readonly struct DropdownChoice
    {
        public readonly string Text;
        public readonly object Value;

        internal readonly DropdownSelection Selection;

        public DropdownChoice(string text, object value, DropdownSelection selection = null)
        {
            Text = text;
            Value = value;
            Selection = selection;
        }
    }

    internal static class DropdownChoices
    {
        const double SharedLifetimeSeconds = 0.5;
        const int MaxChoices = 100_000;

        static readonly Dictionary<Resolver, (double Time, List<DropdownChoice> Choices)> Shared =
            new Dictionary<Resolver, (double, List<DropdownChoice>)>();

        public static List<DropdownChoice> CollectForDisplay(MemberContext context, Resolver resolver)
        {
            if (!resolver.IsContextFree) return Collect(context, resolver, false);

            var now = EditorApplication.timeSinceStartup;
            if (Shared.TryGetValue(resolver, out var cached) && now - cached.Time < SharedLifetimeSeconds) return cached.Choices;
            var choices = Collect(context, resolver, false);
            Shared[resolver] = (now, choices);
            return choices;
        }

        public static bool CanNameChoices(Resolver resolver)
        {
            var type = resolver.ResultType;
            if (type == null) return true;
            if (type.IsArray) return typeof(IValueDropdownItem).IsAssignableFrom(type.GetElementType());
            foreach (var candidate in type.IsInterface ? Append(type.GetInterfaces(), type) : type.GetInterfaces())
            {
                if (!candidate.IsGenericType || candidate.GetGenericTypeDefinition() != typeof(IEnumerable<>)) continue;
                return typeof(IValueDropdownItem).IsAssignableFrom(candidate.GetGenericArguments()[0]) || candidate.GetGenericArguments()[0] == typeof(object);
            }

            return true;
        }

        static Type[] Append(Type[] types, Type extra)
        {
            var result = new Type[types.Length + 1];
            types.CopyTo(result, 0);
            result[types.Length] = extra;
            return result;
        }

        public static List<DropdownChoice> Collect(MemberContext context, Resolver resolver, bool sort, int targetIndex = 0)
        {
            var result = new List<DropdownChoice>();
            if (!context.TryEvaluate(resolver, targetIndex, out var source) || !(source is IEnumerable enumerable)) return result;

            try
            {
                var iterator = enumerable.GetEnumerator();
                using var release = iterator as IDisposable;
                while (iterator.MoveNext())
                {

                    if (result.Count >= MaxChoices)
                    {
                        result.Clear();
                        context.ReportOnce(resolver, $"returned more than {MaxChoices} choices. Filter the source or check the iterator's exit condition.");
                        return result;
                    }
                    var item = iterator.Current;
                    if (item is IValueDropdownItem named)
                    {
                        var value = named.GetValue();
                        result.Add(new DropdownChoice(named.GetText() ?? value?.ToString() ?? "null", value));
                    }
                    else result.Add(new DropdownChoice(Describe(item), item));
                }
            }
            catch (Exception e)
            {

                context.ReportOnce(resolver, e);
                result.Clear();
            }

            if (sort) result.Sort(static (a, b) => string.CompareOrdinal(a.Text, b.Text));
            return result;
        }

        public static string Describe(object value)
        {
            switch (value)
            {
                case null: return "None";
                case UnityEngine.Object unityObject: return unityObject != null ? unityObject.name : "None";
                default: return value.ToString();
            }
        }

        public static bool SameValue(object a, object b)
        {
            if (Equals(a, b)) return true;
            if (a == null || b == null || a.GetType() == b.GetType()) return false;
            if (a is float f && b is double d) return d.Equals((double)f);
            if (a is double x && b is float y) return x.Equals((double)y);

            return TryInteger(a, out var left) && TryInteger(b, out var right) && left == right;
        }

        internal static bool TryInteger(object value, out decimal integer)
        {
            integer = 0;
            switch (Type.GetTypeCode(value?.GetType()))
            {
                case >= TypeCode.SByte and <= TypeCode.UInt64:
                    integer = Convert.ToDecimal(value);
                    return true;
                case TypeCode.Decimal:
                    integer = (decimal)value;
                    return decimal.Truncate(integer) == integer;
                case TypeCode.Single:
                case TypeCode.Double:
                    var number = Convert.ToDouble(value);

                    if (!(number >= long.MinValue && number < 18446744073709551616d) || number != Math.Truncate(number)) return false;
                    integer = number < 0 ? (decimal)(long)number : (ulong)number;
                    return true;
                default:
                    return false;
            }
        }
    }

    internal static class PropertyValues
    {
        public static object Get(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Enum:
                    switch (property.numericType)
                    {
                        case SerializedPropertyNumericType.UInt64: return property.ulongValue;
                        case SerializedPropertyNumericType.UInt32:
                        case SerializedPropertyNumericType.UInt16:
                        case SerializedPropertyNumericType.UInt8: return property.uintValue;
                        default: return property.longValue;
                    }
                case SerializedPropertyType.Float: return property.doubleValue;
                case SerializedPropertyType.Boolean: return property.boolValue;
                case SerializedPropertyType.String: return property.stringValue;
                case SerializedPropertyType.ObjectReference: return property.objectReferenceValue;
                default: return property.boxedValue;
            }
        }

        public static bool CanAssign(Type targetType, object value)
        {
            var code = Type.GetTypeCode(targetType);
            if (code >= TypeCode.SByte && code <= TypeCode.Double) return TryNumber(code, value, out _);
            return value == null ? !targetType.IsValueType : targetType.IsInstanceOfType(value);
        }

        public static void Set(SerializedProperty property, object value)
        {
            if (!TrySet(property, value)) throw new ArgumentException($"Cannot assign the supplied value to {property.propertyPath}.", nameof(value));
        }

        public static bool TrySet(SerializedProperty property, object value)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Enum:
                case SerializedPropertyType.Float:
                    if (!TryNumber(NumberCode(property.numericType), value, out var number)) return false;
                    switch (number)
                    {
                        case ulong u: property.ulongValue = u; break;
                        case uint i: property.uintValue = i; break;
                        case long l: property.longValue = l; break;
                        case double d: property.doubleValue = d; break;
                    }
                    break;
                case SerializedPropertyType.Boolean:
                    if (!(value is bool flag)) return false;
                    property.boolValue = flag;
                    break;
                case SerializedPropertyType.String:
                    if (value != null && !(value is string)) return false;
                    property.stringValue = (string)value ?? string.Empty;
                    break;
                case SerializedPropertyType.ObjectReference:
                    if (value != null && !(value is UnityEngine.Object)) return false;
                    property.objectReferenceValue = (UnityEngine.Object)value;
                    break;
                default:
                    property.boxedValue = value;
                    break;
            }

            return true;
        }

        static TypeCode NumberCode(SerializedPropertyNumericType type) => type switch
        {
            SerializedPropertyNumericType.Int8 => TypeCode.SByte,
            SerializedPropertyNumericType.UInt8 => TypeCode.Byte,
            SerializedPropertyNumericType.Int16 => TypeCode.Int16,
            SerializedPropertyNumericType.UInt16 => TypeCode.UInt16,
            SerializedPropertyNumericType.Int32 => TypeCode.Int32,
            SerializedPropertyNumericType.UInt32 => TypeCode.UInt32,
            SerializedPropertyNumericType.Int64 => TypeCode.Int64,
            SerializedPropertyNumericType.UInt64 => TypeCode.UInt64,
            SerializedPropertyNumericType.Float => TypeCode.Single,
            SerializedPropertyNumericType.Double => TypeCode.Double,
            _ => TypeCode.Empty
        };

        static bool TryNumber(TypeCode code, object value, out object number)
        {
            number = null;
            if (code == TypeCode.Single || code == TypeCode.Double)
            {
                if (!(value is float || value is double) && !DropdownChoices.TryInteger(value, out _)) return false;
                var real = Convert.ToDouble(value);
                if (code == TypeCode.Single) real = (float)real;
                number = real;
                return DropdownChoices.SameValue(value, number);
            }

            if (!DropdownChoices.TryInteger(value, out var integer)) return false;
            number = code switch
            {
                TypeCode.SByte when integer >= sbyte.MinValue && integer <= sbyte.MaxValue => (long)integer,
                TypeCode.Int16 when integer >= short.MinValue && integer <= short.MaxValue => (long)integer,
                TypeCode.Int32 when integer >= int.MinValue && integer <= int.MaxValue => (long)integer,
                TypeCode.Int64 when integer >= long.MinValue && integer <= long.MaxValue => (long)integer,
                TypeCode.Byte when integer >= 0 && integer <= byte.MaxValue => (uint)integer,
                TypeCode.UInt16 when integer >= 0 && integer <= ushort.MaxValue => (uint)integer,
                TypeCode.UInt32 when integer >= 0 && integer <= uint.MaxValue => (uint)integer,
                TypeCode.UInt64 when integer >= 0 && integer <= ulong.MaxValue => (ulong)integer,
                _ => null
            };
            return number != null;
        }

        public static void Reset(SerializedProperty property, Type type)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.ObjectReference:
                    property.objectReferenceValue = null;
                    break;
                case SerializedPropertyType.ManagedReference:
                    property.managedReferenceValue = null;
                    break;
                case SerializedPropertyType.String:
                    property.stringValue = string.Empty;
                    break;
                default:
                    var fresh = CreateDefault(type);
                    if (fresh != null) property.boxedValue = fresh;
                    break;
            }
        }

        static object CreateDefault(Type type)
        {
            if (type.IsValueType) return Activator.CreateInstance(type);
            if (type.IsAbstract || type.IsInterface) return null;
            if (type.GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null) != null)
            {
                return Activator.CreateInstance(type, true);
            }

            return System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
        }
    }

    internal class ChoiceMenu : AdvancedDropdown
    {
        sealed class ChoiceItem : AdvancedDropdownItem
        {
            public readonly int Index;

            public ChoiceItem(string name, int index) : base(name)
            {
                Index = index;
            }
        }

        readonly List<DropdownChoice> choices;
        readonly string title;
        readonly bool flatten;
        Action<DropdownChoice> onSelected;
        readonly bool confirmOnce;
        readonly int width;
        readonly int height;

        protected ChoiceMenu(List<DropdownChoice> choices, ValueDropdownAttribute attribute, Action<DropdownChoice> onSelected)
            : this(choices, attribute.DropdownTitle, attribute.FlattenTreeView, onSelected)
        {
            confirmOnce = attribute.OnlyChangeValueOnConfirm;
            width = attribute.DropdownWidth;
            height = attribute.DropdownHeight;
        }

        ChoiceMenu(List<DropdownChoice> choices, string title, bool flatten, Action<DropdownChoice> onSelected) : base(new AdvancedDropdownState())
        {
            this.choices = choices;
            this.title = title;
            this.flatten = flatten;
            this.onSelected = onSelected;
        }

        public static void Show(VisualElement anchor, List<DropdownChoice> choices, string title, bool flatten, Action<DropdownChoice> onSelected)
        {
            new ChoiceMenu(choices, title, flatten, onSelected).OpenAt(anchor);
        }

        public static void Show(VisualElement anchor, List<DropdownChoice> choices, ValueDropdownAttribute attribute, Action<DropdownChoice> onSelected)
        {
            new ChoiceMenu(choices, attribute, onSelected).OpenAt(anchor);
        }

        void OpenAt(VisualElement anchor)
        {

            if (anchor.panel == null || !ChoiceField.CanShowPicker(anchor)) return;
            var rect = ToShowRect(anchor);
            if (!IsFinite(rect.x) || !IsFinite(rect.y) || !IsFinite(rect.width) || !IsFinite(rect.height) ||
                rect.width <= 0f || rect.height <= 0f) return;
            base.Show(PreparePopup(rect));
        }

        static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        protected Rect PreparePopup(Rect anchor)
        {

            if (width > 0) anchor.width = Mathf.Clamp(width, 120, 4096);
            minimumSize = new Vector2(
                width > 0 ? anchor.width : Mathf.Max(anchor.width, 200f),
                height > 0 ? Mathf.Clamp(height, 80, 4096) : Mathf.Clamp(choices.Count * 20f + 60f, 120f, 420f));
            return anchor;
        }

        static Rect ToShowRect(VisualElement anchor)
        {
            var bounds = anchor.worldBound;
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                var root = window.rootVisualElement;
                if (root?.panel == null || root.panel != anchor.panel) continue;
                var screen = new Rect(window.position.position + bounds.position - root.worldBound.position, bounds.size);
                return GUIUtility.ScreenToGUIRect(screen);
            }

            return bounds;
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem(string.IsNullOrEmpty(title) ? "Select" : title);
            var folders = new Dictionary<string, AdvancedDropdownItem>();
            for (var i = 0; i < choices.Count; i++)
            {
                var text = choices[i].Text ?? "None";
                var parent = root;
                var name = text;
                var slash = flatten ? -1 : FolderSeparator(text);
                if (slash > 0 && slash < text.Length - 1)
                {
                    parent = FolderFor(root, folders, text.Substring(0, slash));
                    name = text.Substring(slash + 1);
                }

                parent.AddChild(new ChoiceItem(name, i));
            }

            return root;
        }

        static int FolderSeparator(string text)
        {

            const int maxDepth = 64;
            var last = text.LastIndexOf('/');
            var depth = 0;
            for (var i = last; i > 0; i = text.LastIndexOf('/', i - 1))
                if (++depth > maxDepth) return -1;
            return last;
        }

        static AdvancedDropdownItem FolderFor(AdvancedDropdownItem root, Dictionary<string, AdvancedDropdownItem> folders, string path)
        {
            if (folders.TryGetValue(path, out var folder)) return folder;
            var slash = path.LastIndexOf('/');
            var parent = slash > 0 ? FolderFor(root, folders, path.Substring(0, slash)) : root;
            folder = new AdvancedDropdownItem(slash > 0 ? path.Substring(slash + 1) : path);
            parent.AddChild(folder);
            folders[path] = folder;
            return folder;
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            if (!(item is ChoiceItem choice)) return;

            var confirm = onSelected;
            if (confirmOnce) onSelected = null;
            confirm?.Invoke(choices[choice.Index]);
        }
    }

    internal sealed class AppendedChoiceButton : Button
    {
        readonly MemberContext context;
        readonly Resolver resolver;
        readonly ValueDropdownAttribute attribute;

        public AppendedChoiceButton(MemberContext context, ValueDropdownAttribute attribute)
        {
            this.context = context;
            this.attribute = attribute;
            text = "\u25BE";
            tooltip = "Choose a value";
            AddToClassList("ki-inline-button");
            resolver = context.Resolve(attribute.ValuesGetter);
            if (DropdownSelection.RequiresSingleTarget(context, context.Property))
            {
                SetEnabled(false);
                tooltip = DropdownSelection.SingleTargetNotice;
                return;
            }
            if (!resolver.IsValid)
            {
                SetEnabled(false);
                tooltip = attribute.ValuesGetter == null ? "ValuesGetter requires a member name or expression." : resolver.Error;
                return;
            }

            clicked += () =>
            {
                if (panel == null || !ChoiceField.CanShowPicker(this)) return;
                var choices = CollectChoices();
                if (choices.Count != 0 || !ManagedReferenceProtection.HasNotice(context.Content))
                    ChoiceMenu.Show(this, choices, attribute, SelectChoice);
            };
        }

        internal List<DropdownChoice> CollectChoices() => DropdownSelection.Collect(context, resolver, attribute, context.Layout.ValueType);

        internal void SelectChoice(DropdownChoice choice)
        {
            DropdownSelection.TryApply(context, resolver, attribute, choice, this);
        }
    }

    internal sealed class ChoiceField : BaseField<string>, ILabeled
    {
        readonly MemberContext context;
        readonly SerializedProperty property;
        readonly ValueDropdownAttribute attribute;
        readonly Resolver resolver;
        readonly TextElement text;
        readonly bool choicesHaveNames;

        object shownValue;
        bool hasShownValue;

        public ChoiceField(MemberContext context) : this(context, new VisualElement())
        {
        }

        ChoiceField(MemberContext context, VisualElement input) : base(context.Label, input)
        {
            this.context = context;
            property = context.Property.Copy();
            attribute = context.Layout.Get<ValueDropdownAttribute>();
            tooltip = context.Tooltip;

            AddToClassList("unity-base-popup-field");
            AddToClassList("unity-popup-field");
            AddToClassList("ki-dropdown");
            input.AddToClassList("unity-base-popup-field__input");
            input.AddToClassList("unity-popup-field__input");

            text = new TextElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("unity-base-popup-field__text");
            input.Add(text);
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            arrow.AddToClassList("unity-base-popup-field__arrow");
            input.Add(arrow);

            FieldLabels.Apply(this, context.Scope, context.Label == null, context.ExplicitLabelWidth);
            PropertyChrome.Attach(context, this);

            resolver = context.Resolve(attribute.ValuesGetter);
            if (DropdownSelection.RequiresSingleTarget(context, property))
            {
                tooltip = DropdownSelection.SingleTargetNotice;
                input.SetEnabled(false);
            }
            else
            {
                if (!resolver.IsValid)
                {
                    text.text = resolver.Error;
                    return;
                }

                choicesHaveNames = DropdownChoices.CanNameChoices(resolver);
                input.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (evt.button != 0) return;
                    evt.StopPropagation();
                    Open(input);
                });
                RegisterKeyboard(this, () => Open(input));
            }

            context.Tree.AddUpdater(this, UpdateText);
        }

        internal static void RegisterPopupPicker(VisualElement row, VisualElement picker, Action open)
        {

            row.focusable = true;
            row.tabIndex = 0;
            row.delegatesFocus = false;
            row.AddToClassList("ki-keyboard-picker");
            picker.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0 || picker.panel == null || !CanShowPicker(picker)) return;
                evt.StopPropagation();
                row.Focus();
                if (picker.panel != null && CanShowPicker(picker)) open();
            });

            RegisterKeyboard(row, open, () => picker.panel != null &&
                ReferenceEquals(row.focusController?.focusedElement, row) && CanShowPicker(picker));
        }

        internal static bool CanShowPicker(VisualElement node)
        {
            if (!node.enabledInHierarchy) return false;
            for (var element = node; element != null; element = element.parent)
                if (element.style.display == DisplayStyle.None || element.ClassListContains(InspectorSearchBar.HiddenClass)) return false;
            return node.panel == null ||
                (node.resolvedStyle.visibility != Visibility.Hidden && node.resolvedStyle.display != DisplayStyle.None);
        }

        internal static void RegisterKeyboard(VisualElement field, Action open, Func<bool> canOpen = null)
        {
            var opening = false;
            void OpenOnce()
            {

                if (opening) return;
                opening = true;
                field.schedule.Execute(() => opening = false);
                open();
            }

            field.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                if (!field.enabledInHierarchy || canOpen != null && !canOpen()) return;

                evt.StopPropagation();
                OpenOnce();
            });
            field.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (!field.enabledInHierarchy ||
                    (evt.keyCode != KeyCode.Space && evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter) ||
                    canOpen != null && !canOpen()) return;
                evt.StopPropagation();
                OpenOnce();
            });
        }

        public void SetLabel(string value) => label = value;

        void UpdateText()
        {
            if (property.hasMultipleDifferentValues)
            {
                text.text = "—";
                hasShownValue = false;
                return;
            }

            var value = PropertyValues.Get(property);
            if (hasShownValue && DropdownChoices.SameValue(value, shownValue)) return;
            shownValue = value;
            hasShownValue = true;

            if (choicesHaveNames)
            {
                foreach (var choice in DropdownChoices.CollectForDisplay(context, resolver))
                {
                    if (!DropdownChoices.SameValue(choice.Value, value)) continue;
                    text.text = choice.Text;
                    return;
                }
            }

            text.text = DropdownChoices.Describe(context.Value.Get(0) ?? value);
        }

        void Open(VisualElement anchor)
        {
            if (anchor.panel == null || !CanShowPicker(anchor)) return;
            var choices = CollectChoices();
            if (choices.Count != 0 || !ManagedReferenceProtection.HasNotice(context.Content))
                ChoiceMenu.Show(anchor, choices, attribute, SelectChoice);
        }

        internal List<DropdownChoice> CollectChoices() => DropdownSelection.Collect(context, resolver, attribute, context.Layout.ValueType);

        internal void SelectChoice(DropdownChoice choice)
        {
            if (!DropdownSelection.TryApply(context, resolver, attribute, choice, this)) return;
            hasShownValue = false;
            UpdateText();
        }
    }
}
