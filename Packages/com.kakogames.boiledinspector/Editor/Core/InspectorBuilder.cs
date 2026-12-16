using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class InspectorBuilder
    {
        static readonly Dictionary<MemberLayout, MemberLayout> ElementLayouts = new Dictionary<MemberLayout, MemberLayout>();

        public static void BuildMembers(VisualElement container, Type type, in BuildScope scope)
        {
            BuildNodes(container, TypeLayout.Get(type).Root, scope);
        }

        public static void BuildNodes(VisualElement container, List<LayoutNode> nodes, in BuildScope scope, bool vertical = true)
        {
            scope.Tree.Run(new NodeSequence(container, nodes, scope, vertical));
        }

        sealed class NodeSequence : BuildSequence
        {
            readonly List<LayoutNode> nodes;
            readonly BuildScope scope;

            public NodeSequence(VisualElement container, List<LayoutNode> nodes, in BuildScope scope, bool vertical) : base(container, nodes.Count, vertical)
            {
                this.nodes = nodes;
                this.scope = scope;
            }

            protected override int AtomicUnits(int index) => RowUnits(nodes[index]);

            static int RowUnits(LayoutNode node)
            {
                if (node is not GroupNode group ||
                    group.Definition is not (HorizontalGroupAttribute or ButtonGroupAttribute or ResponsiveButtonGroupAttribute)) return 1;

                var units = 0;
                foreach (var child in group.Children) units += RowUnits(child);
                return units;
            }

            protected override VisualElement Create(int index)
            {
                var element = BuildNode(nodes[index], scope);
                if (element != null && scope.Tree.IsSearchFiltered) scope.Tree.SearchBar?.QueueTabMember(Container);
                return element;
            }
        }

        public static VisualElement BuildNode(LayoutNode node, in BuildScope scope)
        {
            return node is GroupNode group ? GroupBuilder.Build(group, scope) : BuildMember(((MemberNode)node).Member, scope);
        }

        public static VisualElement BuildMember(MemberLayout member, in BuildScope scope)
        {
            scope.Tree.SpendUnit();
            MemberContext context;
            if (member.Kind == MemberKind.Method)
            {
                context = new MemberContext(member, scope, null, null);
                context.Content = MethodElements.Create(context);
                if (context.Content == null) return null;
            }
            else
            {
                SerializedProperty property = null;

                if (member.Kind == MemberKind.Field && !member.IsStatic && !member.IsKSerialized) property = scope.Find(member.Name);

                if (property == null && !member.IsKSerialized && !scope.IsReflected && !member.Has<ShowInInspectorAttribute>() && !member.Has<ToggleAttribute>()) return null;
                if (property != null && member.Has<HideInInspector>()) return null;
                if (LegacyPrefabEdits.WriteBlock(member, scope) is string block)
                {

                    var warning = new InspectorMessageBox(ObjectNames.NicifyVariableName(member.Name) + ": " + block, HelpBoxMessageType.Warning);
                    warning.AddToClassList(block == LegacyPrefabEdits.Message ? "ki-legacy-prefab-storage-warning" : "ki-prefab-field-storage-warning");
                    return warning;
                }

                if (member.DrawWithUnity && !member.IsKSerialized) return property != null ? new PropertyField(property) : null;

                var memberScope = scope;
                if (member.IsKSerialized && !member.IsStatic && memberScope.PrefabWriteOwner == null)
                {
                    memberScope.PrefabWriteOwner = scope.Owner;
                    memberScope.PrefabWriteOwnerType = scope.OwnerType;
                    memberScope.PrefabWriteField = member.Member as System.Reflection.FieldInfo;
                }
                context = new MemberContext(member, memberScope, property, new MemberValueNode(scope.Owner, member.Member));
                context.Content = CreateContent(context, true);

                if (member.IsLostWithoutSavingCode && !scope.IsReflected && !TypeLayout.Get(scope.OwnerType).SavesKSerializedFields) context.ReportError(NotSavedMessage(scope.OwnerType, member));
            }

            Decorators.Apply(context);
            if (member.IsKSerialized && member.Member is System.Reflection.FieldInfo field && field.IsInitOnly)
                context.LockWithError($"[KSerializeField] cannot save readonly field {member.Name}. Remove readonly to make this field editable and persistent.", false);
            return context.Root;
        }

        static string NotSavedMessage(Type owner, MemberLayout member)
        {
            return $"{owner.Name}.{member.Member.Name} is marked [KSerializeField], but nothing saves it: Unity serializes {owner.Name}, and {owner.Name} has no " +
                   "KSerializedData. " + TypeLayout.Get(owner).KSerializationAdvice;
        }

        public static VisualElement BuildElement(MemberContext list, SerializedProperty elementProperty, Type elementType, int index, string label)
        {
            var scope = list.Scope;
            scope.Tree.SpendUnit();
            scope.ListIndex = index;
            scope.HideLabels = false;
            var layout = ElementLayoutOf(list.Layout, elementType);
            var context = new MemberContext(layout, scope, elementProperty, new ElementValueNode(list.Value, elementType, index)) { Label = label };
            context.Content = CreateContent(context, true);
            Decorators.ApplyValueRules(context);
            Decorators.ApplyObjectRules(context);
            return context.Root;
        }

        static MemberLayout ElementLayoutOf(MemberLayout list, Type elementType)
        {
            if (ElementLayouts.TryGetValue(list, out var layout)) return layout;

            var attributes = new List<Attribute>();
            foreach (var attribute in list.Attributes)
                if (AppliesToElements(attribute)) attributes.Add(attribute);
            if (TypeLayout.IsNestedCandidate(elementType)) TypeLayout.AddValueAttributes(attributes, elementType);

            layout = new MemberLayout(list.Member, list.Kind, elementType, attributes.ToArray());
            ElementLayouts[list] = layout;
            return layout;
        }

        static bool AppliesToElements(Attribute attribute)
        {
            if (attribute is ValueDropdownAttribute dropdown) return dropdown.DrawDropdownForListElements;
            return attribute is MinValueAttribute || attribute is MaxValueAttribute ||
                   attribute is InlinePropertyAttribute || attribute is DisplayAsStringAttribute || attribute is PropertyRangeAttribute ||
                   attribute is ProgressBarAttribute || attribute is MinMaxSliderAttribute || attribute is EnumToggleButtonsAttribute ||
                   attribute is ToggleAttribute || attribute is ToggleLeftAttribute || attribute is MultiLinePropertyAttribute || attribute is FilePathAttribute ||
                   attribute is FolderPathAttribute || attribute is PreviewFieldAttribute || attribute is InlineEditorAttribute ||
                   attribute is AssetsOnlyAttribute || attribute is SceneObjectsOnlyAttribute || attribute is ChildGameObjectsOnlyAttribute || attribute is TypeFilterAttribute ||
                   attribute is UnitAttribute || attribute is TagAttribute || attribute is LayerAttribute || attribute is SceneAttribute ||
                   attribute is PropertyAttribute && !(attribute is BoiledInspectorAttribute) && !(attribute is HeaderAttribute) && !(attribute is SpaceAttribute) && !(attribute is TooltipAttribute);
        }

        public static VisualElement CreateContent(MemberContext context, bool allowCustomDrawers)
        {
            if (context.Layout.DrawWithUnity && context.Property != null) return new PropertyField(context.Property);
            if (allowCustomDrawers && context.Layout.DrawerBindings.Length > 0)
            {
                foreach (var binding in context.Layout.DrawerBindings)
                {
                    var phase = "drawer construction";
                    try
                    {
                        var drawer = binding.CreateDrawer();
                        var member = new InspectorMember(context);
                        phase = "CanDraw";
                        if (!drawer.CanDraw(member)) continue;
                        phase = "CreateElement";
                        var element = drawer.CreateElement(member);
                        if (element != null) return element;
                    }
                    catch (Exception exception) when (ExtensionRegistry.CanIsolate(exception))
                    {
                        ExtensionRegistry.ReportFailure(binding.Type, phase, exception);
                    }
                }
            }

            return context.Property != null ? CreateSerializedContent(context) : ReflectedField.Create(context);
        }

        static VisualElement CreateSerializedContent(MemberContext context)
        {
            var property = context.Property;
            var member = context.Layout;

            if (property.isArray && property.propertyType != SerializedPropertyType.String)
            {
                var elementType = TypeLayout.GetElementType(member.ValueType);
                if (elementType != null && !DrawerRegistry.HasDrawer(member.ValueType))
                {
                    var assetList = member.Get<AssetListAttribute>();
                    if (assetList != null && typeof(UnityEngine.Object).IsAssignableFrom(elementType)) return AssetDrawers.CreateAssetChecklist(context, assetList);
                    if (member.Has<TableListAttribute>() && TypeLayout.IsNestedCandidate(elementType)) return new TableElement(context, elementType);
                    return new ListElement(context, elementType);
                }
            }

            var dropdown = member.Get<ValueDropdownAttribute>();
            if (dropdown != null && !dropdown.AppendNextDrawer) return new ChoiceField(context);

            if (property.propertyType == SerializedPropertyType.ManagedReference && !DrawerRegistry.HasDrawer(member)) return new ReferenceField(context);

            if (DictionaryElement.IsDictionary(member.ValueType)) return DictionaryElement.Create(context);
            if (HashSetElement.IsHashSet(member.ValueType)) return HashSetElement.Create(context);
            if (NullableElement.IsNullable(member.ValueType)) return NullableElement.Create(context);
            if (member.TupleArity != 0) return TupleElement.Create(context);

            var custom = ValueDrawers.TryCreate(context);
            if (custom != null) return custom;

            if (property.propertyType == SerializedPropertyType.Generic && TypeLayout.IsNestedCandidate(member.ValueType) && !DrawerRegistry.HasDrawer(member))
            {
                var toggle = member.Get<ToggleAttribute>();
                var nested = toggle != null ? new ToggleObject(context, toggle, ChildScope(context), property.isExpanded)
                    : member.Has<InlinePropertyAttribute>() || context.Label == null ? BuildInline(context) : BuildFoldout(context);

                var preset = dropdown != null && context.Tree.Targets.Length == 1 && CanAppendStructPreset(property, member.ValueType)
                    ? dropdown : null;
                return WithAppendedChoice(context, nested, preset, alignWithHeader: true);
            }

            if (dropdown == null && context.Scope.GuardDelayedIntegers && context.Scope.HideLabels && context.Scope.Parent != null &&
                context.Scope.Parent.propertyType == SerializedPropertyType.Generic &&
                context.Scope.Parent.propertyPath.EndsWith("]", StringComparison.Ordinal) &&
                property.depth == context.Scope.Parent.depth + 1 &&
                member.ValueType == typeof(int) && property.propertyType == SerializedPropertyType.Integer &&
                member.Has<DelayedPropertyAttribute>() && context.Tree.Targets.Length == 1 &&
                context.Tree.Targets[0] is ScriptableObject && !DrawerRegistry.HasDrawer(member))
            {
                var delayed = PositionalTableIntegerControl.Create(context);
                if (delayed != null) return delayed;
            }

            if (dropdown == null && (member.Has<DelayedPropertyAttribute>() || member.Has<DelayedAttribute>()) &&
                !DrawerRegistry.HasDrawer(member) && Array.TrueForAll(context.Tree.Targets, target => target is ScriptableObject))
            {
                var delayed = PositionalTableIntegerControl.CreateInline(context);
                if (delayed != null) return delayed;
            }

            if (dropdown == null && LightField.Supports(context)) return new LightField(context);

            VisualElement field = RestrictedObjectFields.Applies(context) && !DrawerRegistry.HasDrawer(member)
                ? RestrictedObjectFields.Create(context)
                : BuildPropertyField(context);
            return WithAppendedChoice(context, field, dropdown);
        }

        static bool CanAppendStructPreset(SerializedProperty property, Type valueType)
        {
            if (!valueType.IsValueType || typeof(ISerializationCallbackReceiver).IsAssignableFrom(valueType)) return false;

            var assemblyName = valueType.Assembly.GetName().Name;
            if (assemblyName == "UnityEngine" || assemblyName.StartsWith("UnityEngine.", StringComparison.Ordinal)) return false;

            var depth = property.depth + 1;
            using var child = property.Copy();
            if (!child.Next(true) || child.depth != depth) return false;
            do
            {

                if (child.isFixedBuffer || child.isArray && child.propertyType != SerializedPropertyType.String) return false;
                switch (child.propertyType)
                {
                    case SerializedPropertyType.Integer:
                    case SerializedPropertyType.Boolean:
                    case SerializedPropertyType.Float:
                    case SerializedPropertyType.String:
                    case SerializedPropertyType.Color:
                    case SerializedPropertyType.LayerMask:
                    case SerializedPropertyType.Enum:
                    case SerializedPropertyType.Vector2:
                    case SerializedPropertyType.Vector3:
                    case SerializedPropertyType.Vector4:
                    case SerializedPropertyType.Rect:
                    case SerializedPropertyType.Character:
                    case SerializedPropertyType.Bounds:
                    case SerializedPropertyType.Quaternion:
                    case SerializedPropertyType.Vector2Int:
                    case SerializedPropertyType.Vector3Int:
                    case SerializedPropertyType.RectInt:
                    case SerializedPropertyType.BoundsInt:
                    case SerializedPropertyType.Hash128:
                        break;
                    default:
                        return false;
                }
            } while (child.Next(false) && child.depth == depth);
            return true;
        }

        static VisualElement WithAppendedChoice(MemberContext context, VisualElement field, ValueDropdownAttribute dropdown, bool alignWithHeader = false)
        {
            if (dropdown == null) return field;

            var row = new VisualElement();
            row.AddToClassList("ki-suffix-row");
            field.style.flexGrow = 1f;
            field.style.flexShrink = 1f;
            if (dropdown.DisableGUIInAppendedDrawer) field.SetEnabled(false);
            row.Add(field);
            var picker = new AppendedChoiceButton(context, dropdown);

            if (alignWithHeader) row.style.alignItems = Align.FlexStart;
            row.Add(picker);
            return row;
        }

        public static BuildScope ChildScope(MemberContext context)
        {
            var scope = context.Scope;
            scope.Owner = context.Value;
            scope.OwnerType = context.Layout.ValueType;
            scope.Parent = context.Property;
            scope.HideLabels = false;
            return scope;
        }

        static VisualElement BuildInline(MemberContext context)
        {
            var scope = ChildScope(context);
            var inline = context.Layout.Get<InlinePropertyAttribute>();
            var nestedLayout = TypeLayout.Get(context.Layout.ValueType);

            if (context.Label == null)
            {
                var plain = new VisualElement();
                plain.AddToClassList("ki-inline");
                if (inline != null && inline.LabelWidth > 0)
                {
                    scope.LabelMode = LabelMode.Fixed;
                    scope.LabelWidth = inline.LabelWidth;
                }

                BuildInlineContent(plain, nestedLayout, scope);
                return plain;
            }

            var useLight = context.Tree.UseLightFields && (inline != null && inline.LabelWidth > 0 || !HasLabelledChild(nestedLayout.Root));
            if (useLight)
            {
                var lightRow = new LightInlineRow(context);
                PropertyChrome.Attach(context, lightRow, true);
                if (inline != null && inline.LabelWidth > 0)
                {
                    scope.LabelMode = LabelMode.Fixed;
                    scope.LabelWidth = inline.LabelWidth;
                }
                else if (context.ExplicitLabelWidth > 0f)
                {
                    scope.LabelMode = LabelMode.Fixed;
                    scope.LabelWidth = context.ExplicitLabelWidth;
                }

                BuildInlineContent(lightRow.Body, nestedLayout, scope);
                return lightRow;
            }

            var row = new InlineRow(context.Label) { tooltip = context.Tooltip };
            FieldLabels.Apply(row, context.Scope, false, context.ExplicitLabelWidth);
            PropertyChrome.Attach(context, row, true);

            if (inline != null && inline.LabelWidth > 0)
            {
                scope.LabelMode = LabelMode.Fixed;
                scope.LabelWidth = inline.LabelWidth;
            }
            else
            {

                scope.LabelMode = LabelMode.Follow;
                scope.LabelReference = row.labelElement;
            }

            BuildInlineContent(row.Body, nestedLayout, scope);
            return row;
        }

        static void BuildInlineContent(VisualElement container, TypeLayout nestedLayout, in BuildScope scope)
        {
            if (nestedLayout.Root.Count == 1 && nestedLayout.Root[0] is GroupNode group &&
                group.Definition is HorizontalGroupAttribute horizontal && string.IsNullOrEmpty(horizontal.Title))
            {
                GroupBuilder.BuildHorizontalInto(container, group, horizontal, scope);
                return;
            }

            BuildNodes(container, nestedLayout.Root, scope, false);
        }

        static bool HasLabelledChild(List<LayoutNode> nodes)
        {
            foreach (var node in nodes)
            {
                if (node is GroupNode group)
                {
                    if (HasLabelledChild(group.Children)) return true;
                    continue;
                }

                var member = ((MemberNode)node).Member;
                if (member.Kind == MemberKind.Method) continue;
                if (member.Has<HideLabelAttribute>()) continue;
                var labelText = member.Get<LabelTextAttribute>();
                if (labelText != null && string.IsNullOrEmpty(labelText.Text)) continue;
                return true;
            }

            return false;
        }

        static VisualElement BuildFoldout(MemberContext context)
        {
            var property = context.Property.Copy();
            var foldout = new Foldout { text = context.Label, tooltip = context.Tooltip, value = property.isExpanded };
            foldout.AddToClassList("ki-nested");
            var built = false;

            void BuildContent()
            {
                if (built) return;
                built = true;
                BuildMembers(foldout.contentContainer, context.Layout.ValueType, ChildScope(context));
            }

            if (foldout.value) BuildContent();
            foldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != foldout) return;
                property.isExpanded = evt.newValue;
                if (evt.newValue) BuildContent();
            });
            return foldout;
        }

        public static PropertyField BuildPropertyField(MemberContext context)
        {

            var field = new PropertyField(context.Property.Copy(), context.Label ?? string.Empty);
            var hideLabel = context.Label == null;
            var explicitWidth = context.ExplicitLabelWidth;
            var needsPatch = hideLabel || explicitWidth > 0f || context.Scope.LabelMode != LabelMode.Aligned;
            if (needsPatch)
            {
                var scope = context.Scope;
                FieldLabels.WhenBuilt(field, built => FieldLabels.Apply(built, scope, hideLabel, explicitWidth));
            }

            return field;
        }
    }

    internal sealed class InlineRow : BaseField<int>
    {
        public VisualElement Body { get; }

        public InlineRow(string label) : this(label, new VisualElement())
        {
        }

        InlineRow(string label, VisualElement body) : base(label, body)
        {
            Body = body;
            AddToClassList("ki-inline-row");
            AddToClassList(alignedFieldUssClassName);
            body.AddToClassList("ki-inline-row__body");
        }
    }

    internal sealed class LightInlineRow : TextElement, ILabeled, IAlignedRow
    {
        static readonly Dictionary<MemberLayout, float> LastLabelWidths = new Dictionary<MemberLayout, float>();

        readonly MemberLayout memberLayout;
        LightLabel fittedLabelText;
        float labelWidth = -1f;

        public VisualElement Body { get; }
        public bool IsAlive => true;
        public VisualElement Element => this;

        static readonly EventCallback<GeometryChangedEvent> LabelGeometryChanged = evt => ((LightInlineRow)evt.target).FitLabel();

        public LightInlineRow(MemberContext context)
        {
            memberLayout = context.Layout;
            AddToClassList("ki-inline-light");
            text = context.Label ?? string.Empty;
            tooltip = context.Tooltip;
            fittedLabelText = new LightLabel(context.Label, context.Tooltip);
            RegisterCallback(LabelGeometryChanged);

            Body = new VisualElement();
            Body.AddToClassList("ki-inline-row__body");
            Body.AddToClassList("ki-inline-light__body");
            Add(Body);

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
                    if (LastLabelWidths.TryGetValue(memberLayout, out var last)) SetLabelWidth(last);
                    context.Tree.Aligner.Add(this);
                    break;
            }
        }

        public void SetLabel(string newLabel) => fittedLabelText.SetName(this, newLabel, labelWidth);

        void FitLabel() => fittedLabelText.Fit(this, labelWidth);

        public void SetLabelWidth(float width)
        {
            if (Mathf.Abs(width - labelWidth) >= 0.5f)
            {
                labelWidth = width;
                Body.style.marginLeft = width + LightField.ValueOffset;
            }
            FitLabel();
        }

        public void SetAlignedLabelWidth(float width)
        {
            LastLabelWidths[memberLayout] = width;
            SetLabelWidth(width);
        }
    }
}
