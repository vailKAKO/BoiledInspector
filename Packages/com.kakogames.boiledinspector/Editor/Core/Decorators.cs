using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BoiledInspector.Editor.Expressions;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class Decorators
    {
        public static void Apply(MemberContext context)
        {
            var layout = context.Layout;
            var drawsOwnDecorators = context.Content is PropertyField;
            var visibility = new PrefabRule();
            var editability = new PrefabRule();

            foreach (var attribute in layout.Attributes)
            {
                switch (attribute)
                {
                    case ShowInAttribute show:
                        visibility.Add(show.PrefabKind, true);
                        break;
                    case HideInAttribute hide:
                        visibility.Add(hide.PrefabKind, false);
                        break;
                    case EnableInAttribute enable:
                        editability.Add(enable.PrefabKind, true);
                        break;
                    case DisableInAttribute disable:
                        editability.Add(disable.PrefabKind, false);
                        break;
                    case TitleAttribute title:
                        context.AddBefore(new TitleElement(context.ResolveText(title.Title), context.ResolveText(title.Subtitle), title.TitleAlignment, title.HorizontalLine, title.Bold), MemberContext.Slot.Heading);
                        break;
                    case HorizontalLineAttribute line:
                        AddHorizontalLine(context, line);
                        break;
                    case BlockquoteAttribute quote:
                        AddBlockquote(context, quote);
                        break;
                    case ShowDrawerChainAttribute _:
                        AddDrawerChain(context);
                        break;

                    case HeaderAttribute header when !drawsOwnDecorators && context.Property != null:
                        context.AddBefore(MakeHeader(header.header), MemberContext.Slot.Heading);
                        break;
                    case SpaceAttribute space when !drawsOwnDecorators && context.Property != null:
                        context.AddBefore(new VisualElement { style = { height = space.height } }, MemberContext.Slot.Heading);
                        break;
                    case InfoBoxAttribute infoBox:
                        AddInfoBox(context, infoBox);
                        break;
                    case RequiredInAttribute requiredIn:
                        AddRequiredIn(context, requiredIn);
                        break;
                    case RequiredAttribute required:
                        AddRequired(context, required);
                        break;
                    case ValidateInputAttribute validate:
                        AddValidation(context, validate);
                        break;
                    case OnInspectorGUIAttribute gui when layout.Kind != MemberKind.Method:
                        AddImguiCallbacks(context, gui);
                        break;
                    case SuffixLabelAttribute suffix:
                        AddSuffix(context, suffix);
                        break;
                    case OnValueChangedAttribute changed:
                        AddValueChanged(context, changed);
                        break;
                    case GUIColorAttribute color:
                        AddColor(context, color);
                        break;
                    case LabelTextAttribute labelText when Resolver.IsDynamicText(labelText.Text):
                        AddDynamicLabel(context, labelText);
                        break;
                    case DetailedInfoBoxAttribute detailed:
                        AddDetailedInfoBox(context, detailed);
                        break;
                    case RequiredListLengthAttribute listLength:
                        AddRequiredListLength(context, listLength);
                        break;
                    case DelayedPropertyAttribute _:
                        MakeDelayed(context);
                        break;
                    case WrapAttribute wrap:
                        AddWrap(context, wrap);
                        break;
                    case OnInspectorInitAttribute init when layout.Kind != MemberKind.Method && !string.IsNullOrEmpty(init.Action):
                        RunOnce(context, init.Action);
                        break;
                    case OnInspectorDisposeAttribute dispose when layout.Kind != MemberKind.Method && !string.IsNullOrEmpty(dispose.Action):
                        RunOnDispose(context, dispose.Action);
                        break;
                    case OnStateUpdateAttribute stateUpdate:
                        AddStateUpdate(context, stateUpdate);
                        break;
                    case InlineButtonAttribute inlineButton:
                        AddInlineButton(context, inlineButton);
                        break;
                    case AssetSelectorAttribute selector when context.Property != null && context.Property.propertyType == SerializedPropertyType.ObjectReference:
                        AppendToRow(context, AssetDrawers.CreateSelectorButton(context, selector));
                        break;
                }
            }

            if (layout.DecoratorBindings.Length > 0)
            {
                InspectorMember member = null;
                foreach (var binding in layout.DecoratorBindings)
                {
                    try
                    {
                        var decorator = binding.CreateDecorator();
                        member ??= new InspectorMember(context);
                        decorator.Decorate(member, context.Content);
                    }
                    catch (Exception exception) when (ExtensionRegistry.CanIsolate(exception))
                    {
                        ExtensionRegistry.ReportFailure(binding.Type, "decoration", exception);
                    }
                }
            }

            ApplyValueRules(context);
            ApplyObjectRules(context);
            var lockedKinds = layout.Get<DisallowModificationsInAttribute>()?.PrefabKind ?? PrefabKind.None;

            if (lockedKinds != PrefabKind.None) context.EnsureWrapper();
            if (visibility.UnknownBits == 0) ApplyVisibility(context, visibility);
            var unknown = visibility.UnknownBits | editability.UnknownBits | (lockedKinds & ~PrefabKind.All);
            if (unknown != 0)
            {
                context.LockWithError($"Unknown PrefabKind bits in {context.DisplayName}: {(int)unknown}. Use named flags.", visibility.UnknownBits != 0);
                return;
            }

            ApplyEnabled(context, editability);
            if (lockedKinds != PrefabKind.None) ApplyPrefabLock(context, lockedKinds);
            ApplySpacing(context);
        }

        public static void ApplyValueRules(MemberContext context)
        {
            var min = context.Layout.Get<MinValueAttribute>();
            var max = context.Layout.Get<MaxValueAttribute>();
            if (min == null && max == null || context.Property == null) return;

            var property = context.Property.Copy();
            if (property.propertyType != SerializedPropertyType.Integer && property.propertyType != SerializedPropertyType.Float) return;

            var minResolver = min?.Expression != null ? ResolveOrReport(context, min.Expression) : null;
            var maxResolver = max?.Expression != null ? ResolveOrReport(context, max.Expression) : null;

            void Clamp(SerializedProperty changed)
            {
                var data = changed.serializedObject;
                if (data.hasModifiedProperties || changed.hasMultipleDifferentValues) return;

                if (changed.propertyType == SerializedPropertyType.Integer)
                {
                    if (!TryIntegerLimit(context, minResolver, min?.Expression, min?.MinValue, true, out var low) ||
                        !TryIntegerLimit(context, maxResolver, max?.Expression, max?.MaxValue, false, out var high) ||
                        low > high || data.hasModifiedProperties ||
                        !DropdownChoices.TryInteger(PropertyValues.Get(changed), out var value)) return;

                    var clamped = value < low ? low : value > high ? high : value;

                    if (clamped == value || !PropertyValues.TrySet(changed, clamped)) return;
                }
                else
                {
                    var low = min == null ? double.NegativeInfinity : minResolver != null ? ToDouble(context, minResolver, double.NegativeInfinity) : min.MinValue;
                    var high = max == null ? double.PositiveInfinity : maxResolver != null ? ToDouble(context, maxResolver, double.PositiveInfinity) : max.MaxValue;
                    var value = changed.doubleValue;
                    var clamped = value < low ? low : value > high ? high : value;
                    if (clamped == value || data.hasModifiedProperties) return;
                    changed.doubleValue = clamped;
                }

                data.ApplyModifiedProperties();
            }

            context.Content.TrackPropertyValue(property, Clamp);
        }

        static bool TryIntegerLimit(MemberContext context, Resolver resolver, string expression, double? fixedValue,
            bool minimum, out decimal limit)
        {
            limit = minimum ? decimal.MinValue : decimal.MaxValue;
            object raw;
            if (expression != null)
            {
                if (resolver == null || !context.TryEvaluate(resolver, out raw) || !(raw is IConvertible)) return false;
            }
            else if (fixedValue.HasValue) raw = fixedValue.Value;
            else return true;

            if (raw is decimal decimalLimit)
            {
                limit = minimum ? Math.Ceiling(decimalLimit) : Math.Floor(decimalLimit);
                return true;
            }

            if (DropdownChoices.TryInteger(raw, out limit)) return true;

            double real;
            try { real = ((IConvertible)raw).ToDouble(null); }
            catch (Exception e) when (e is InvalidCastException || e is FormatException || e is OverflowException) { return false; }
            if (double.IsNaN(real)) return false;
            var rounded = minimum ? Math.Ceiling(real) : Math.Floor(real);

            if (rounded < long.MinValue) limit = decimal.MinValue;
            else if (rounded >= 18446744073709551616d) limit = decimal.MaxValue;
            else return DropdownChoices.TryInteger(rounded, out limit);
            return true;
        }

        static void AddRequiredListLength(MemberContext context, RequiredListLengthAttribute attribute)
        {
            if (context.Property == null || !context.Property.isArray) return;
            var property = context.Property.Copy();
            var minResolver = string.IsNullOrEmpty(attribute.MinLengthGetter) ? null : ResolveOrReport(context, attribute.MinLengthGetter);
            var maxResolver = string.IsNullOrEmpty(attribute.MaxLengthGetter) ? null : ResolveOrReport(context, attribute.MaxLengthGetter);

            var box = new InspectorMessageBox(string.Empty, HelpBoxMessageType.Error);
            context.AddBefore(box, MemberContext.Slot.Message);
            context.Tree.AddUpdater(box, () =>
            {
                var min = minResolver != null ? (int)ToDouble(context, minResolver, attribute.MinLength) : attribute.MinLength;
                var max = maxResolver != null ? (int)ToDouble(context, maxResolver, attribute.MaxLength) : attribute.MaxLength;
                var size = property.arraySize;
                var ok = size >= min && size <= max;
                SetVisible(box, !ok);
                if (ok) return;
                var text = min == max ? $"{context.DisplayName} needs exactly {min} element(s). It has {size}."
                    : $"{context.DisplayName} needs between {min} and {max} elements. It has {size}.";
                if (box.text != text) box.text = text;
            });
        }

        static void MakeDelayed(MemberContext context)
        {
            void Apply(VisualElement root)
            {
                root.Query<TextField>().ForEach(field => field.isDelayed = true);
                root.Query<IntegerField>().ForEach(field => field.isDelayed = true);
                root.Query<FloatField>().ForEach(field => field.isDelayed = true);
                root.Query<DoubleField>().ForEach(field => field.isDelayed = true);
                root.Query<LongField>().ForEach(field => field.isDelayed = true);
            }

            if (context.Content is PropertyField propertyField) FieldLabels.WhenBuilt(propertyField, Apply);
            else Apply(context.Content);
        }

        static void AddWrap(MemberContext context, WrapAttribute attribute)
        {
            if (context.Property == null) return;
            var type = context.Property.propertyType;
            if (type != SerializedPropertyType.Integer && type != SerializedPropertyType.Float) return;
            var range = attribute.Max - attribute.Min;
            if (range <= 0.0) return;

            context.Content.TrackPropertyValue(context.Property.Copy(), changed =>
            {
                if (changed.hasMultipleDifferentValues) return;
                var value = changed.propertyType == SerializedPropertyType.Integer ? changed.longValue : changed.doubleValue;
                if (value >= attribute.Min && value < attribute.Max) return;
                var wrapped = attribute.Min + ((value - attribute.Min) % range + range) % range;
                if (changed.propertyType == SerializedPropertyType.Integer) changed.longValue = (long)wrapped;
                else changed.doubleValue = wrapped;
                changed.serializedObject.ApplyModifiedProperties();
            });
        }

        static void RunOnce(MemberContext context, string action)
        {
            var resolver = ResolveOrReport(context, action);
            if (resolver != null) RunLifecycle(context, resolver, InspectorLifecycle.Phase.Initialize);
        }

        static void RunOnDispose(MemberContext context, string action)
        {
            var resolver = ResolveOrReport(context, action);
            if (resolver == null) return;

            context.Tree.Root.RegisterCallback<DetachFromPanelEvent>(_ => RunLifecycle(context, resolver, InspectorLifecycle.Phase.Detach));
        }

        static void RunLifecycle(MemberContext context, Resolver resolver, InspectorLifecycle.Phase phase)
        {
            for (var i = 0; i < context.Tree.Targets.Length; i++)
            {
                using var lifecycle = new InspectorLifecycle(context.Tree.Targets[i], phase);
                if (!lifecycle.Entered) continue;
                try
                {
                    context.Evaluate(resolver, i);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        static void AddStateUpdate(MemberContext context, OnStateUpdateAttribute attribute)
        {
            var resolver = ResolveOrReport(context, attribute.Action);
            if (resolver == null) return;
            context.Tree.AddUpdater(context.Content, () => context.TryEvaluate(resolver, out _));
        }

        public static void ApplyObjectRules(MemberContext context)
        {
            var assetsOnly = context.Layout.Has<AssetsOnlyAttribute>();
            var sceneOnly = context.Layout.Has<SceneObjectsOnlyAttribute>();
            var childrenOnly = context.Layout.Get<ChildGameObjectsOnlyAttribute>();
            if (!assetsOnly && !sceneOnly && childrenOnly == null || context.Property == null || context.Property.propertyType != SerializedPropertyType.ObjectReference) return;

            if (childrenOnly != null || sceneOnly) RestrictedObjectFields.Watch(context);

            if (assetsOnly)
            {
                void Restrict(VisualElement root)
                {
                    var objectField = root as ObjectField ?? root.Q<ObjectField>();
                    if (objectField != null) objectField.allowSceneObjects = false;
                }

                if (context.Content is PropertyField propertyField) FieldLabels.WhenBuilt(propertyField, Restrict);
                else Restrict(context.Content);
            }
        }

        static void AddDetailedInfoBox(MemberContext context, DetailedInfoBoxAttribute attribute)
        {
            var box = new InspectorMessageBox(context.ResolveText(attribute.Message), ToHelpBoxType(attribute.InfoMessageType));
            box.AddToClassList("ki-infobox--detailed");
            box.tooltip = "Click to show details";
            var expanded = false;
            box.RegisterCallback<ClickEvent>(_ =>
            {
                expanded = !expanded;
                box.text = expanded ? context.ResolveText(attribute.Message) + "\n\n" + context.ResolveText(attribute.Details) : context.ResolveText(attribute.Message);
            });
            context.AddBefore(box, MemberContext.Slot.Message);

            var visibleIf = string.IsNullOrEmpty(attribute.VisibleIf) ? null : ResolveOrReport(context, attribute.VisibleIf);
            if (visibleIf == null) return;
            context.Tree.AddUpdater(box, () => SetVisible(box, !context.TryEvaluate(visibleIf, out var result) || Resolver.IsTruthy(result)));
        }

        static void AddInlineButton(MemberContext context, InlineButtonAttribute attribute)
        {
            var resolver = ResolveOrReport(context, attribute.Action);
            if (resolver == null) return;

            var text = attribute.Label != null ? context.ResolveText(attribute.Label) : ObjectNames.NicifyVariableName(attribute.Action.TrimStart('@', '$'));
            var button = new Button { text = text };
            button.AddToClassList("ki-inline-button");
            var showIf = string.IsNullOrEmpty(attribute.ShowIf) ? null : ResolveOrReport(context, attribute.ShowIf);
            if (showIf != null)
            {
                bool Visible(bool committing) => context.TryEvaluate(showIf, out var result) ? Resolver.IsTruthy(result) : !committing;
                PickerGuards.GetValue(button, static _ => new PickerGuard()).Visible = () => Visible(true);
                context.Tree.AddUpdater(button, () => SetVisible(button, Visible(false)));
            }

            button.clicked += () =>
            {
                if (!CanInvokeButton(button, context)) return;
                var tree = context.Tree;
                tree.BeginDirectChange(text);
                for (var i = 0; i < tree.Targets.Length; i++)
                {
                    try
                    {
                        context.Evaluate(resolver, i);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                }

                tree.EndDirectChange();
            };

            AppendToRow(context, button);
        }

        static void AppendToRow(MemberContext context, VisualElement element)
        {
            var content = context.Content;
            var matrix = content as TableMatrixElement.View;
            if (matrix?.Accessories != null)
            {
                matrix.Accessories.Add(element);
                return;
            }

            if (context.AccessoryRow != null)
            {
                context.AccessoryRow.Add(element);
                return;
            }

            var row = new VisualElement();
            row.AddToClassList("ki-suffix-row");
            var parent = content.parent;
            var index = parent?.IndexOf(content) ?? -1;
            row.Add(content);
            if (matrix == null) row.Add(element);
            else
            {
                matrix.Accessories = new VisualElement();
                matrix.Accessories.style.flexDirection = FlexDirection.Row;
                matrix.Accessories.Add(element);
                row.Add(matrix.Accessories);
            }
            content.style.flexGrow = 1f;
            content.style.flexShrink = 1f;
            if (parent != null) parent.Insert(index, row);
            context.AccessoryRow = row;
        }

        static double ToDouble(MemberContext context, Resolver resolver, double fallback)
        {
            return context.TryEvaluate(resolver, out var result) && result is IConvertible convertible ? convertible.ToDouble(null) : fallback;
        }

        static Resolver ResolveOrReport(MemberContext context, string source)
        {
            var resolver = context.Resolve(source);
            if (resolver.IsValid) return resolver;
            context.ReportError(resolver.Error);
            return null;
        }

        static VisualElement MakeHeader(string text)
        {
            var label = new Label(text);
            label.AddToClassList("ki-header");
            return label;
        }

        static void AddHorizontalLine(MemberContext context, HorizontalLineAttribute attribute)
        {
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.AddToClassList("ki-hline");
            line.style.height = attribute.Height;
            line.style.marginTop = attribute.SpaceBefore;
            line.style.marginBottom = attribute.SpaceAfter;
            if (attribute.HasColor) line.style.backgroundColor = new Color(attribute.R, attribute.G, attribute.B, attribute.A);
            context.AddBefore(line, MemberContext.Slot.Heading);
        }

        static void AddBlockquote(MemberContext context, BlockquoteAttribute attribute)
        {
            var block = new Label(context.ResolveText(attribute.Text));
            block.AddToClassList("ki-blockquote");
            if (attribute.HasAccentColor) block.style.borderLeftColor = new Color(attribute.R, attribute.G, attribute.B, 1f);
            context.AddBefore(block, MemberContext.Slot.Message);

            var isDynamicText = Resolver.IsDynamicText(attribute.Text);
            var visibleIf = string.IsNullOrEmpty(attribute.VisibleIf) ? null : ResolveOrReport(context, attribute.VisibleIf);
            if (!isDynamicText && visibleIf == null) return;

            context.Tree.AddUpdater(block, () =>
            {
                if (isDynamicText)
                {
                    var text = context.ResolveText(attribute.Text);
                    if (block.text != text) block.text = text;
                }

                if (visibleIf != null) SetVisible(block, !context.TryEvaluate(visibleIf, out var result) || Resolver.IsTruthy(result));
            });
        }

        static void AddDrawerChain(MemberContext context)
        {
            var parts = new List<string>();
            if (context.Content != null) parts.Add(context.Content.GetType().Name);
            foreach (var attr in context.Layout.Attributes)
            {
                if (attr is ShowDrawerChainAttribute) continue;
                var name = attr.GetType().Name;
                if (name.EndsWith("Attribute", StringComparison.Ordinal)) name = name.Substring(0, name.Length - "Attribute".Length);
                parts.Add("[" + name + "]");
            }

            var label = new Label(string.Join(" → ", parts));
            label.AddToClassList("ki-drawer-chain");
            context.AddAfter(label);
        }

        static void AddInfoBox(MemberContext context, InfoBoxAttribute attribute)
        {
            var box = new InspectorMessageBox(context.ResolveText(attribute.Message), ToHelpBoxType(attribute.InfoMessageType));
            context.AddBefore(box, MemberContext.Slot.Message);

            var isDynamicText = Resolver.IsDynamicText(attribute.Message);
            var visibleIf = string.IsNullOrEmpty(attribute.VisibleIf) ? null : ResolveOrReport(context, attribute.VisibleIf);
            if (!isDynamicText && visibleIf == null) return;

            context.Tree.AddUpdater(box, () =>
            {
                if (isDynamicText) box.text = context.ResolveText(attribute.Message);
                if (visibleIf != null) SetVisible(box, !context.TryEvaluate(visibleIf, out var result) || Resolver.IsTruthy(result));
            });
        }

        static void AddRequired(MemberContext context, RequiredAttribute attribute)
        {
            if (context.Property == null) return;
            var property = context.Property.Copy();
            var message = attribute.ErrorMessage != null ? context.ResolveText(attribute.ErrorMessage) : $"{ValidationDisplayName(context)} is required";
            var box = new InspectorMessageBox(message, ToHelpBoxType(attribute.MessageType));
            context.AddBefore(box, MemberContext.Slot.Message);

            context.Tree.AddUpdater(box, () =>
            {
                var missing = IsRequiredValueMissing(property) &&
                    (property.propertyType == SerializedPropertyType.ManagedReference || !property.hasMultipleDifferentValues);
                SetVisible(box, missing);
            });
        }

        static bool IsRequiredValueMissing(SerializedProperty property)
        {
            return property.propertyType switch
            {
                SerializedPropertyType.ObjectReference => property.objectReferenceValue == null,
                SerializedPropertyType.String => string.IsNullOrEmpty(property.stringValue),
                SerializedPropertyType.ManagedReference => property.managedReferenceValue == null,
                _ => false,
            };
        }

        static void AddRequiredIn(MemberContext context, RequiredInAttribute attribute)
        {
            var unknown = attribute.PrefabKind & ~PrefabKind.All;
            if (unknown != 0)
            {
                context.ReportError($"Unknown PrefabKind bits in RequiredIn on {context.DisplayName}: {(int)unknown}. Use named flags.");
                return;
            }

            var targets = context.Tree.Targets;
            if (attribute.PrefabKind == PrefabKind.None || targets.Length == 0) return;
            var property = context.Property?.Copy();
            var type = property?.propertyType;
            var supported = context.Value != null && (type == SerializedPropertyType.String ||
                type == SerializedPropertyType.ObjectReference || type == SerializedPropertyType.ManagedReference);
            var fallback = $"{context.DisplayName} is required";
            var box = supported
                ? new InspectorMessageBox(fallback, HelpBoxMessageType.Error) { name = "ki-required-in" }
                : new InspectorMessageBox("RequiredIn only checks serialized strings, object references and managed references.",
                    HelpBoxMessageType.Warning);
            context.AddBefore(box, MemberContext.Slot.Message);
            var lastMissing = -1;
            var lastMatching = -1;
            var lastMessage = string.Empty;
            context.Tree.AddUpdater(box, () =>
            {
                var selection = context.Tree.SelectedPrefabs;
                var matching = 0;
                var missing = 0;
                var first = -1;

                var mixed = supported && targets.Length > 1 && property.hasMultipleDifferentValues;
                var sharedEmpty = supported && !mixed && IsRequiredValueMissing(property);
                for (var i = 0; i < targets.Length; i++)
                {
                    if (!selection.Matches(i, attribute.PrefabKind)) continue;
                    matching++;
                    var empty = mixed ? IsMissing(context.Value.Get(i)) : sharedEmpty;
                    if (!empty) continue;
                    if (first < 0) first = i;
                    missing++;
                }

                SetVisible(box, supported ? missing > 0 : matching > 0);
                if (missing == 0) return;
                var message = attribute.ErrorMessage == null ? fallback : context.ResolveText(attribute.ErrorMessage, first);
                if (lastMissing == missing && lastMatching == matching && lastMessage == message) return;
                lastMissing = missing;
                lastMatching = matching;
                lastMessage = message;
                box.text = targets.Length == 1 ? message : $"{message} ({missing} of {matching} matching objects missing)";
            });

            static bool IsMissing(object value) =>
                value == null || value is string text && text.Length == 0 || value is UnityEngine.Object reference && reference == null;
        }

        static string ValidationDisplayName(MemberContext context)
        {

            var label = context.Layout.Get<LabelTextAttribute>()?.Text;
            return !string.IsNullOrWhiteSpace(context.Label) && !string.IsNullOrWhiteSpace(label) &&
                !Resolver.IsDynamicText(label) ? context.Label : context.DisplayName;
        }

        static void AddValidation(MemberContext context, ValidateInputAttribute attribute)
        {
            var resolver = ResolveOrReport(context, attribute.Condition);
            if (resolver == null) return;

            var box = new InspectorMessageBox(attribute.DefaultMessage ?? $"{ValidationDisplayName(context)} is not valid", ToHelpBoxType(attribute.MessageType));
            context.AddBefore(box, MemberContext.Slot.Message);
            context.Tree.AddUpdater(box, () => SetVisible(box, context.TryEvaluate(resolver, out var result) && !Resolver.IsTruthy(result)));
        }

        static void AddImguiCallbacks(MemberContext context, OnInspectorGUIAttribute attribute)
        {
            if (!string.IsNullOrEmpty(attribute.Prepend))
            {
                var resolver = ResolveOrReport(context, attribute.Prepend);
                if (resolver != null) context.AddBefore(ImguiHost.Create(context.Tree, () => context.Evaluate(resolver)));
            }

            if (!string.IsNullOrEmpty(attribute.Append))
            {
                var resolver = ResolveOrReport(context, attribute.Append);
                if (resolver != null) context.AddAfter(ImguiHost.Create(context.Tree, () => context.Evaluate(resolver)));
            }
        }

        static void AddSuffix(MemberContext context, SuffixLabelAttribute attribute)
        {
            var label = new Label(context.ResolveText(attribute.Label));
            label.AddToClassList("ki-suffix");
            label.pickingMode = PickingMode.Ignore;

            var content = context.Content;
            if (attribute.Overlay)
            {
                label.AddToClassList("ki-suffix--overlay");
                content.Add(label);
            }
            else AppendToRow(context, label);

            if (Resolver.IsDynamicText(attribute.Label)) context.Tree.AddUpdater(label, () => label.text = context.ResolveText(attribute.Label));
        }

        static void AddValueChanged(MemberContext context, OnValueChangedAttribute attribute)
        {
            if (context.Property == null) return;
            var resolver = ResolveOrReport(context, attribute.Action);
            if (resolver == null) return;

            context.Content.TrackPropertyValue(context.Property.Copy(), _ =>
            {
                var tree = context.Tree;

                Undo.RecordObjects(tree.Targets, "Value Changed");
                for (var i = 0; i < tree.Targets.Length; i++)
                {
                    try
                    {
                        context.Evaluate(resolver, i);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                }

                tree.EndDirectChange();
            });
        }

        static void AddColor(MemberContext context, GUIColorAttribute attribute)
        {
            if (attribute.GetColor == null)
            {
                Tint.Apply(context.Content, new Color(attribute.R, attribute.G, attribute.B, attribute.A));
                return;
            }

            var resolver = ResolveOrReport(context, attribute.GetColor);
            if (resolver == null) return;
            var content = context.Content;
            var last = Color.clear;
            context.Tree.AddUpdater(content, () =>
            {
                if (!context.TryEvaluate(resolver, out var result) || !(result is Color color) || color == last) return;
                last = color;
                Tint.Apply(content, color);
            });
        }

        static void AddDynamicLabel(MemberContext context, LabelTextAttribute attribute)
        {
            var resolver = ResolveOrReport(context, attribute.Text);
            if (resolver == null || context.Label == null) return;

            var content = context.Content;
            string last = null;
            context.Tree.AddUpdater(content, () =>
            {
                if (!context.TryEvaluate(resolver, out var result)) return;
                var text = result?.ToString() ?? string.Empty;
                if (text == last) return;
                last = text;
                text = MemberContext.FormatLabel(attribute, text);
                switch (content)
                {
                    case PropertyField field:
                        field.label = text;
                        break;
                    case Foldout foldout:
                        foldout.text = text;
                        break;
                    case ILabeled labeled:
                        labeled.SetLabel(text);
                        break;
                    default:
                        var label = content.Q<Label>(className: "unity-base-field__label");
                        if (label != null) label.text = text;
                        break;
                }
            });
        }

        struct PrefabRule
        {
            PrefabKind? required;
            PrefabKind excluded;

            public bool Active => required.HasValue || excluded != PrefabKind.None;

            public PrefabKind UnknownBits { get; private set; }

            public void Add(PrefabKind mask, bool include)
            {
                UnknownBits |= mask & ~PrefabKind.All;
                if (include) required = (required ?? PrefabKind.All) & mask;
                else excluded |= mask;
            }

            public bool Allows(InspectorTree tree) => !Active || tree.SelectedPrefabs.Allows(required, excluded);
        }

        sealed class PickerGuard
        {
            public Func<bool> Visible;
            public Func<bool> Enabled;
        }

        static readonly ConditionalWeakTable<VisualElement, PickerGuard> PickerGuards = new ConditionalWeakTable<VisualElement, PickerGuard>();

        internal static void GuardPicker(VisualElement container, Func<bool> enabled)
        {
            PickerGuards.GetValue(container, static _ => new PickerGuard()).Enabled = enabled;
        }

        internal static bool AllowsPickerCommit(VisualElement control)
        {
            for (var current = control; current != null; current = current.parent)
            {
                if (!PickerGuards.TryGetValue(current, out var guard)) continue;
                if (guard.Visible?.Invoke() == false || guard.Enabled?.Invoke() == false) return false;
            }
            return true;
        }

        internal static bool IsAvailableForInput(VisualElement control)
        {
            if (control.panel == null || !ChoiceField.CanShowPicker(control)) return false;

            for (var current = control; current != null; current = current.parent)
                if (current.ClassListContains(InspectorSearchBar.HiddenClass)) return false;
            return true;
        }

        internal static bool CanInvokeButton(Button button, MemberContext context)
        {

            return IsAvailableForInput(button) && AllowsPickerCommit(button) &&
                IsAvailableForInput(button) && ReflectedWrites.AllowsWrite(context);
        }

        static void ApplyVisibility(MemberContext context, PrefabRule prefab)
        {
            var layout = context.Layout;
            List<(Resolver Resolver, ConditionAttribute Attribute, bool Show)> conditions = null;
            foreach (var attribute in layout.Attributes)
            {
                var show = attribute is ShowIfAttribute || attribute is VisibleWhenAttribute;
                if (!show && !(attribute is HideIfAttribute)) continue;
                var condition = (ConditionAttribute)attribute;
                var resolver = ResolveOrReport(context, condition.Condition);
                if (resolver == null) continue;
                conditions ??= new List<(Resolver, ConditionAttribute, bool)>(1);
                conditions.Add((resolver, condition, show));
            }

            var tree = context.Tree;
            var hiddenByInlineContext =
                layout.Has<HideInInlineEditorsAttribute>() && tree.IsInInlineEditor ||
                layout.Has<ShowInInlineEditorsAttribute>() && !tree.IsInInlineEditor;
            var hiddenByPrefabContext =
                hiddenByInlineContext ||
                layout.Has<HideInPrefabAssetsAttribute>() && tree.IsPrefabAsset ||
                layout.Has<HideInPrefabInstancesAttribute>() && tree.IsPrefabInstance ||
                layout.Has<HideInPrefabsAttribute>() && (tree.IsPrefabAsset || tree.IsPrefabInstance) ||
                layout.Has<HideInNonPrefabsAttribute>() && !tree.IsPrefabAsset && !tree.IsPrefabInstance;
            if (hiddenByPrefabContext)
            {

                SetVisible(context.Root, false);
                return;
            }

            if (layout.Has<DisableContextMenuAttribute>())
            {
                context.Content.RegisterCallback<ContextClickEvent>(evt => evt.StopPropagation(), TrickleDown.TrickleDown);
            }

            var hideInPlay = layout.Has<HideInPlayModeAttribute>();
            var hideInEdit = layout.Has<HideInEditorModeAttribute>();
            if (!prefab.Active && conditions == null && !hideInPlay && !hideInEdit) return;

            var root = context.Root;
            bool IsVisible(bool committing)
            {
                var visible = prefab.Allows(context.Tree) && !(hideInPlay && EditorApplication.isPlaying) && !(hideInEdit && !EditorApplication.isPlaying);
                if (visible && conditions != null)
                {
                    foreach (var (resolver, attribute, show) in conditions)
                    {
                        if (!context.TryEvaluate(resolver, out var result))
                        {
                            if (committing) return false;
                            continue;
                        }
                        if (Holds(result, attribute) == show) continue;
                        visible = false;
                        break;
                    }
                }

                return visible;
            }

            PickerGuards.GetValue(root, static _ => new PickerGuard()).Visible = () => IsVisible(true);
            context.Tree.AddUpdater(root, () => SetVisible(root, IsVisible(false)));
        }

        static void ApplyPrefabLock(MemberContext context, PrefabKind kinds)
        {
            var tree = context.Tree;
            var property = context.Property?.Copy();
            var overrideKinds = kinds & (PrefabKind.PrefabInstance | PrefabKind.Variant);
            var path = property?.propertyPath;
            InspectorMessageBox message = null;
            if (property == null)
            {
                message = new InspectorMessageBox(
                    $"DisallowModificationsIn cannot check {context.DisplayName} for overrides. Only Unity-serialized properties have override data.",
                    HelpBoxMessageType.Warning);
            }
            else if (overrideKinds != PrefabKind.None)
            {
                message = new InspectorMessageBox(
                    $"{context.DisplayName} has a prefab override. DisallowModificationsIn prevents editing it here.",
                    HelpBoxMessageType.Error);
                message.AddToClassList("ki-disallowed-override");
            }

            if (message != null) context.AddBefore(message, MemberContext.Slot.Message);

            tree.AddUpdater(context.Root, () =>
            {
                var selection = tree.SelectedPrefabs;
                var locked = !selection.Allows(null, kinds);
                if (context.Root.enabledSelf == locked) context.Root.SetEnabled(!locked);
                if (message == null) return;
                SetVisible(message, locked && (property == null ||
                    (tree.Targets.Length == 1
                        ? selection.Matches(0, overrideKinds) && HasLocalOverride(property)
                        : HasMatchingOverride(tree, selection, overrideKinds, path))));
            });
        }

        static bool HasMatchingOverride(InspectorTree tree, PrefabSelection selection, PrefabKind kinds, string path)
        {

            for (var i = 0; i < tree.Targets.Length; i++)
            {
                if (!selection.Matches(i, kinds)) continue;
                using var property = tree.PrefabOverrideView(i)?.FindProperty(path);
                if (property != null && HasLocalOverride(property)) return true;
            }

            return false;
        }

        static bool HasLocalOverride(SerializedProperty property) => property.prefabOverride && !property.isDefaultOverride;

        static void ApplyEnabled(MemberContext context, PrefabRule prefab)
        {
            var layout = context.Layout;
            var matrix = context.Content as TableMatrixElement.View;
            var content = matrix?.Grid ?? context.AccessoryRow ?? context.Content;

            void SetEditable(bool enabled)
            {
                if (content.enabledSelf != enabled) content.SetEnabled(enabled);
                if (matrix?.Accessories != null && matrix.Accessories.enabledSelf != enabled)
                    matrix.Accessories.SetEnabled(enabled);
            }

            if (layout.Has<EnableGUIAttribute>())
            {
                SetEditable(true);
                return;
            }

            var tree = context.Tree;
            var disabledByContext =
                tree.IsInInlineEditor && layout.Has<DisableInInlineEditorsAttribute>() ||
                layout.Has<DisableInPrefabAssetsAttribute>() && tree.IsPrefabAsset ||
                layout.Has<DisableInPrefabInstancesAttribute>() && tree.IsPrefabInstance ||
                layout.Has<DisableInPrefabsAttribute>() && (tree.IsPrefabAsset || tree.IsPrefabInstance) ||
                layout.Has<DisableInNonPrefabsAttribute>() && !tree.IsPrefabAsset && !tree.IsPrefabInstance;
            if (layout.Has<ReadOnlyAttribute>() || disabledByContext)
            {
                SetEditable(false);
                return;
            }

            List<(Resolver Resolver, ConditionAttribute Attribute, bool Enable)> conditions = null;
            foreach (var attribute in layout.Attributes)
            {
                var enable = attribute is EnableIfAttribute || attribute is EditableWhenAttribute;
                if (!enable && !(attribute is DisableIfAttribute)) continue;
                var condition = (ConditionAttribute)attribute;
                var resolver = ResolveOrReport(context, condition.Condition);
                if (resolver == null) continue;
                conditions ??= new List<(Resolver, ConditionAttribute, bool)>(1);
                conditions.Add((resolver, condition, enable));
            }

            var disableInPlay = layout.Has<DisableInPlayModeAttribute>();
            var disableInEdit = layout.Has<DisableInEditorModeAttribute>();
            if (!prefab.Active && conditions == null && !disableInPlay && !disableInEdit) return;
            if (prefab.Active && !content.enabledSelf) return;

            bool IsEnabled(bool committing)
            {
                var enabled = prefab.Allows(context.Tree) && !(disableInPlay && EditorApplication.isPlaying) && !(disableInEdit && !EditorApplication.isPlaying);
                if (enabled && conditions != null)
                {
                    foreach (var (resolver, attribute, enable) in conditions)
                    {
                        if (!context.TryEvaluate(resolver, out var result))
                        {
                            if (committing) return false;
                            continue;
                        }
                        if (Holds(result, attribute) == enable) continue;
                        enabled = false;
                        break;
                    }
                }

                return enabled;
            }

            GuardPicker(content, () => IsEnabled(true));
            context.Tree.AddUpdater(content, () =>
            {
                var enabled = IsEnabled(false);
                SetEditable(enabled);
            });
        }

        static void ApplySpacing(MemberContext context)
        {
            var space = context.Layout.Get<PropertySpaceAttribute>();
            if (space != null)
            {
                context.Root.style.marginTop = space.SpaceBefore;
                context.Root.style.marginBottom = space.SpaceAfter;
            }

            var indent = context.Layout.Get<IndentAttribute>();
            if (indent != null) context.Root.style.marginLeft = indent.IndentLevel * 15f;
        }

        public static bool Holds(object result, ConditionAttribute attribute)
        {
            return Holds(result, attribute.HasValue, attribute.Value);
        }

        public static bool Holds(object result, bool hasValue, object expected)
        {

            return hasValue ? DropdownChoices.SameValue(result, expected) : Resolver.IsTruthy(result);
        }

        public static void SetVisible(VisualElement element, bool visible)
        {
            var display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != display) element.style.display = display;
        }

        public static HelpBoxMessageType ToHelpBoxType(InfoMessageType type)
        {
            switch (type)
            {
                case InfoMessageType.Info: return HelpBoxMessageType.Info;
                case InfoMessageType.Warning: return HelpBoxMessageType.Warning;
                case InfoMessageType.Error: return HelpBoxMessageType.Error;
                default: return HelpBoxMessageType.None;
            }
        }
    }

    internal interface ILabeled
    {
        void SetLabel(string text);
    }

    internal sealed class TitleElement : TextElement
    {
        public string Heading { get; }

        public TitleElement(string title, string subtitle, TitleAlignments alignment, bool horizontalLine, bool bold)
        {
            AddToClassList("ki-title");
            if (horizontalLine) AddToClassList("ki-title--line");
            if (bold) AddToClassList("ki-title--bold");

            Heading = title ?? string.Empty;
            var align = alignment == TitleAlignments.Centered ? TextAnchor.UpperCenter : alignment == TitleAlignments.Right ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            if (align != TextAnchor.UpperLeft) style.unityTextAlign = align;
            if (string.IsNullOrEmpty(subtitle))
            {
                text = Heading;
                return;
            }

            AddToClassList("ki-title--with-subtitle");
            if (alignment == TitleAlignments.Centered) style.justifyContent = Justify.Center;
            else if (alignment == TitleAlignments.Right) style.justifyContent = Justify.FlexEnd;
            else if (alignment == TitleAlignments.Split) style.justifyContent = Justify.SpaceBetween;
            if (!string.IsNullOrEmpty(title))
            {
                var heading = new TextElement { text = title, pickingMode = PickingMode.Ignore };
                heading.AddToClassList("ki-title__text");
                Add(heading);
            }
            var label = new TextElement { text = subtitle, pickingMode = PickingMode.Ignore };
            label.AddToClassList("ki-title__subtitle");
            if (string.IsNullOrEmpty(title)) label.AddToClassList("ki-title__subtitle--alone");
            Add(label);
        }
    }

    internal static class Tint
    {
        public static void Apply(VisualElement element, Color color)
        {
            element.style.unityBackgroundImageTintColor = color;
            if (element is Button || element.ClassListContains("unity-button")) TintBackground(element, color);
            element.Query<VisualElement>().ForEach(child =>
            {
                if (child is Button || child.ClassListContains("unity-base-field__input") || child.ClassListContains("unity-button")) TintBackground(child, color);
            });
            element.style.color = Multiply(EditorGUIUtility.isProSkin ? new Color(0.82f, 0.82f, 0.82f) : new Color(0.04f, 0.04f, 0.04f), Color.Lerp(Color.white, color, 0.5f));
        }

        static void TintBackground(VisualElement element, Color color)
        {
            var isButton = element is Button || element.ClassListContains("unity-button");
            var baseColor = EditorGUIUtility.isProSkin
                ? isButton ? new Color(0.345f, 0.345f, 0.345f) : new Color(0.165f, 0.165f, 0.165f)
                : isButton ? new Color(0.894f, 0.894f, 0.894f) : new Color(0.941f, 0.941f, 0.941f);
            element.style.backgroundColor = Multiply(baseColor, color);
        }

        static Color Multiply(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
    }
}
