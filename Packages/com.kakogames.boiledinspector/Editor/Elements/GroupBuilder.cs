using System;
using System.Collections.Generic;
using BoiledInspector.Editor.Expressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{
    internal sealed class InspectorTabGroup : VisualElement
    {
        internal VisualElement Pages { get; } = new VisualElement();
        internal VisualElement ActivePage { get; set; }
        internal object SearchNavigationToken { get; set; }
    }

    internal static class GroupBuilder
    {
        public static VisualElement Build(GroupNode group, in BuildScope scope)
        {
            switch (group.Definition)
            {
                case HorizontalGroupAttribute horizontal: return BuildHorizontal(group, horizontal, scope);
                case BoxGroupAttribute box: return BuildBox(group, box, scope);
                case FoldoutGroupAttribute foldout: return BuildFoldout(group, foldout, scope);
                case TitleGroupAttribute title: return BuildTitle(group, title, scope);
                case TabGroupAttribute _ when group.TabName == null: return BuildTabs(group, scope);
                case ButtonGroupAttribute buttons: return BuildButtons(group, buttons, scope);
                case ToggleGroupAttribute toggle: return BuildToggle(group, toggle, scope);
                case ResponsiveButtonGroupAttribute responsive: return BuildResponsiveButtons(group, responsive, scope);
                case ShowIfGroupAttribute showIf: return BuildConditional(group, showIf.Condition, showIf.HasValue, showIf.Value, true, scope);
                case HideIfGroupAttribute hideIf: return BuildConditional(group, hideIf.Condition, hideIf.HasValue, hideIf.Value, false, scope);
                case VerticalGroupAttribute vertical:
                    var column = BuildVertical(group, scope);
                    column.style.paddingTop = vertical.PaddingTop;
                    column.style.paddingBottom = vertical.PaddingBottom;
                    return column;
                case PropertyGroupAttribute custom when ExtensionRegistry.CreateGroupDrawer(custom) is { } drawer: return BuildCustom(group, drawer, scope);
                default: return BuildVertical(group, scope);
            }
        }

        static VisualElement BuildCustom(GroupNode group, AttributeGroupDrawer drawer, in BuildScope scope)
        {
            VisualElement element;
            VisualElement content;
            try
            {
                element = drawer.CreateElement(new InspectorGroup(group, scope), out content);
                if (element == null || content == null)
                    throw new InvalidOperationException("A group drawer must return both a group element and its content container.");
            }
            catch (Exception exception) when (ExtensionRegistry.CanIsolate(exception))
            {
                ExtensionRegistry.ReportFailure(drawer.GetType(), "group drawing", exception);
                return BuildVertical(group, scope);
            }

            InspectorBuilder.BuildNodes(content, group.Children, scope, false);
            return element;
        }

        static void Fill(VisualElement container, GroupNode group, in BuildScope scope)
        {
            InspectorBuilder.BuildNodes(container, group.Children, scope);
        }

        static VisualElement BuildVertical(GroupNode group, in BuildScope scope)
        {
            var container = new VisualElement();
            container.AddToClassList("ki-vgroup");
            Fill(container, group, scope);
            return container;
        }

        static VisualElement BuildHorizontal(GroupNode group, HorizontalGroupAttribute definition, in BuildScope scope)
        {
            var row = new VisualElement();
            BuildHorizontalInto(row, group, definition, scope);
            if (string.IsNullOrEmpty(definition.Title)) return row;

            var titled = new VisualElement();
            titled.Add(new TitleElement(definition.Title, null, TitleAlignments.Left, true, true));
            titled.Add(row);
            return titled;
        }

        public static void BuildHorizontalInto(VisualElement row, GroupNode group, HorizontalGroupAttribute definition, in BuildScope scope)
        {
            row.AddToClassList("ki-hgroup");

            var isFirst = true;
            foreach (var child in group.Children)
            {
                group.ChildSettings.TryGetValue(child, out var settingsAttribute);
                var settings = settingsAttribute as HorizontalGroupAttribute ?? definition;

                var childScope = scope;
                ColumnLabels columnLabels = null;
                if (settings.LabelWidth > 0f)
                {
                    childScope.LabelMode = LabelMode.Fixed;
                    childScope.LabelWidth = settings.LabelWidth;
                }
                else
                {
                    columnLabels = new ColumnLabels();
                    childScope.LabelMode = LabelMode.Column;
                    childScope.Column = columnLabels;
                }

                var column = InspectorBuilder.BuildNode(child, childScope);
                if (column == null) continue;

                column.AddToClassList("ki-hgroup__column");

                var hasOwnSettings = settingsAttribute is HorizontalGroupAttribute;
                var width = hasOwnSettings ? settings.Width : 0f;
                if (width > 1f)
                {
                    column.style.width = width;
                    column.style.flexGrow = 0f;
                    column.style.flexShrink = 0f;
                }
                else if (width > 0f)
                {
                    column.style.width = Length.Percent(width * 100f);
                    column.style.flexGrow = 0f;
                    column.style.flexShrink = 1f;
                }
                else
                {
                    column.style.flexGrow = 1f;
                    column.style.flexShrink = 1f;
                    column.style.flexBasis = 0f;
                }

                if (hasOwnSettings && settings.MinWidth > 0f) column.style.minWidth = settings.MinWidth > 1f ? settings.MinWidth : Length.Percent(settings.MinWidth * 100f);
                if (hasOwnSettings && settings.MaxWidth > 0f) column.style.maxWidth = settings.MaxWidth > 1f ? settings.MaxWidth : Length.Percent(settings.MaxWidth * 100f);
                column.style.marginLeft = settings.MarginLeft + (isFirst ? 0f : settings.Gap);
                column.style.marginRight = settings.MarginRight;
                if (settings.PaddingLeft > 0f) column.style.paddingLeft = settings.PaddingLeft;
                if (settings.PaddingRight > 0f) column.style.paddingRight = settings.PaddingRight;

                if (columnLabels != null && columnLabels.HasLabels) columnLabels.Attach(column);
                row.Add(column);
                isFirst = false;
            }
        }

        static VisualElement BuildBox(GroupNode group, BoxGroupAttribute definition, in BuildScope scope)
        {
            var box = new VisualElement();
            box.AddToClassList("ki-box");

            if (definition.ShowLabel)
            {
                var header = new Label(definition.LabelText ?? group.Name);
                header.AddToClassList("ki-box__header");
                if (definition.CenterLabel) header.style.unityTextAlign = TextAnchor.MiddleCenter;
                box.Add(header);
            }

            var content = new VisualElement();
            content.AddToClassList("ki-box__content");
            box.Add(content);
            Fill(content, group, scope);
            return box;
        }

        static VisualElement BuildFoldout(GroupNode group, FoldoutGroupAttribute definition, in BuildScope scope)
        {
            var box = new VisualElement();
            box.AddToClassList("ki-box");
            box.AddToClassList("ki-foldout-group");

            var stateKey = scope.StateKey("foldout:" + group.Path);
            var expanded = BoiledInspectorState.instance.GetBool(stateKey, definition.HasExpanded && definition.Expanded);

            var header = new Foldout { text = group.Name, value = expanded };
            header.AddToClassList("ki-foldout-group__foldout");
            box.Add(header);

            var content = header.contentContainer;
            content.AddToClassList("ki-box__content");

            var built = false;
            var capturedScope = scope;

            void BuildContent()
            {
                if (built) return;
                built = true;
                Fill(content, group, capturedScope);
            }

            if (expanded) BuildContent();
            header.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != header) return;
                BoiledInspectorState.instance.SetBool(stateKey, evt.newValue);
                if (evt.newValue) BuildContent();
            });
            return box;
        }

        static VisualElement BuildTitle(GroupNode group, TitleGroupAttribute definition, in BuildScope scope)
        {
            var container = new VisualElement();
            container.AddToClassList("ki-title-group");
            container.Add(new TitleElement(group.Name, definition.Subtitle, definition.Alignment, definition.HorizontalLine, definition.BoldTitle));
            var content = new VisualElement();
            if (definition.Indent) content.style.marginLeft = 15f;
            container.Add(content);
            Fill(content, group, scope);
            return container;
        }

        static VisualElement BuildTabs(GroupNode group, in BuildScope scope)
        {
            var box = new InspectorTabGroup();
            box.AddToClassList("ki-box");
            box.AddToClassList("ki-tabs");

            var bar = new VisualElement();
            bar.AddToClassList("ki-tabs__bar");
            box.Add(bar);

            var body = box.Pages;
            body.AddToClassList("ki-box__content");
            box.Add(body);

            var pages = new List<GroupNode>();
            foreach (var child in group.Children)
            {
                if (child is GroupNode page && page.TabName != null) pages.Add(page);
            }

            var stateKey = scope.StateKey("tab:" + group.Path);
            var selected = Mathf.Clamp(BoiledInspectorState.instance.GetInt(stateKey, 0), 0, Mathf.Max(0, pages.Count - 1));
            var buttons = new List<Button>(pages.Count);
            var contents = new VisualElement[pages.Count];
            var capturedScope = scope;

            void Select(int index, bool userSelected)
            {
                if (userSelected && selected == index && box.ActivePage != null) return;
                selected = index;
                BoiledInspectorState.instance.SetInt(stateKey, index);
                for (var i = 0; i < pages.Count; i++)
                {
                    buttons[i].EnableInClassList("ki-tabs__tab--selected", i == index);
                    if (contents[i] != null) contents[i].style.display = i == index ? DisplayStyle.Flex : DisplayStyle.None;
                }

                var search = userSelected && capturedScope.Tree.IsSearchFiltered ? capturedScope.Tree.SearchBar : null;
                search?.RememberTabSelection(box);
                if (contents[index] == null)
                {

                    var content = new VisualElement();
                    contents[index] = content;
                    box.ActivePage = content;
                    body.Add(content);
                    Fill(content, pages[index], capturedScope);
                }
                else box.ActivePage = contents[index];
                search?.RefilterQueuedTabs();
            }

            for (var i = 0; i < pages.Count; i++)
            {
                var index = i;
                var button = new Button(() => Select(index, true)) { text = pages[i].TabName };
                button.AddToClassList("ki-tabs__tab");
                buttons.Add(button);
                bar.Add(button);
            }

            foreach (var child in group.Children)
            {
                if (child is GroupNode page && page.TabName != null) continue;
                var element = InspectorBuilder.BuildNode(child, scope);
                if (element != null) box.Add(element);
            }

            if (pages.Count > 0) Select(selected, false);
            return box;
        }

        static VisualElement BuildToggle(GroupNode group, ToggleGroupAttribute definition, in BuildScope scope)
        {
            var box = new VisualElement();
            box.AddToClassList("ki-box");
            box.AddToClassList("ki-toggle-group");

            var property = scope.Find(definition.ToggleMemberName);
            var content = new VisualElement();
            content.AddToClassList("ki-box__content");
            if (property == null || property.propertyType != SerializedPropertyType.Boolean)
            {
                box.Add(new InspectorMessageBox($"BoiledInspector: ToggleGroup needs a serialized bool named '{definition.ToggleMemberName}'", HelpBoxMessageType.Error));
            }
            else
            {
                var header = new Toggle { text = definition.GroupTitle ?? property.displayName, bindingPath = property.propertyPath };
                header.AddToClassList("ki-box__header");
                header.AddToClassList("ki-toggle-group__header");
                box.Add(header);

                var toggleProperty = property.Copy();
                var targets = scope.Tree.Targets;
                var switchPath = property.propertyPath;
                Decorators.GuardPicker(content, () =>
                {

                    foreach (var target in targets)
                    {
                        if (target == null) return false;
                        using var source = new SerializedObject(target);
                        using var flag = source.FindProperty(switchPath);
                        if (flag == null || flag.propertyType != SerializedPropertyType.Boolean || !flag.boolValue) return false;
                    }
                    return true;
                });
                scope.Tree.AddUpdater(content, () =>
                {
                    var enabled = toggleProperty.boolValue && !toggleProperty.hasMultipleDifferentValues;
                    if (content.enabledSelf != enabled) content.SetEnabled(enabled);
                });
            }

            box.Add(content);
            foreach (var child in group.Children)
            {

                if (child is MemberNode member && member.Member.Name == definition.ToggleMemberName) continue;
                var element = InspectorBuilder.BuildNode(child, scope);
                if (element != null) content.Add(element);
            }

            return box;
        }

        static VisualElement BuildResponsiveButtons(GroupNode group, ResponsiveButtonGroupAttribute definition, in BuildScope scope)
        {
            var row = new VisualElement();
            row.AddToClassList("ki-button-group");
            row.style.flexWrap = Wrap.Wrap;
            foreach (var node in group.Children)
            {
                var element = InspectorBuilder.BuildNode(node, scope);
                if (element == null) continue;
                element.style.flexGrow = 1f;
                element.style.flexBasis = definition.MinButtonWidth;
                element.style.minWidth = definition.MinButtonWidth;
                row.Add(element);
            }

            return row;
        }

        static VisualElement BuildButtons(GroupNode group, ButtonGroupAttribute definition, in BuildScope scope)
        {
            var row = new VisualElement();
            row.AddToClassList("ki-button-group");

            foreach (var node in group.Children)
            {
                var element = InspectorBuilder.BuildNode(node, scope);
                if (element != null) row.Add(element);
            }

            foreach (var child in row.Children())
            {
                child.style.flexGrow = 1f;
                child.style.flexBasis = 0f;
                if (definition.ButtonHeight <= 0) continue;

                var button = child as Button;
                if (child.ClassListContains("ki-button-box")) button = child.Q<Button>(className: "ki-button-box__invoke");
                if (button != null && button.style.height.keyword == StyleKeyword.Null) button.style.height = definition.ButtonHeight;
            }

            return row;
        }

        static VisualElement BuildConditional(GroupNode group, string condition, bool hasValue, object value, bool showWhenTrue, in BuildScope scope)
        {
            var container = BuildVertical(group, scope);
            var source = string.IsNullOrEmpty(condition) ? group.Name : condition;
            var resolver = Resolver.Get(source, scope.OwnerType, null);
            if (!resolver.IsValid)
            {
                container.Insert(0, new InspectorMessageBox("BoiledInspector: " + resolver.Error, HelpBoxMessageType.Error));
                return container;
            }

            var capturedScope = scope;
            bool? Visible(bool committing)
            {
                try
                {
                    var result = resolver.Invoke(capturedScope.Owner.Get(0), null, capturedScope.Tree.Targets[0], capturedScope.ListIndex);
                    return Decorators.Holds(result, hasValue, value) == showWhenTrue;
                }
                catch (Exception e) when (e is NullReferenceException || committing && ExtensionRegistry.CanIsolate(e))
                {

                    return null;
                }
            }

            Decorators.GuardPicker(container, () => Visible(true) == true);
            scope.Tree.AddUpdater(container, () =>
            {
                if (Visible(false) is bool visible) Decorators.SetVisible(container, visible);
            });
            return container;
        }
    }
}
