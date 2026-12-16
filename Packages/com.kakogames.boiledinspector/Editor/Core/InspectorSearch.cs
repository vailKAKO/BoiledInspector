using System;
using System.Collections.Generic;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class InspectorSearchBar : VisualElement
    {
        internal const string HiddenClass = "ki-search-hidden";

        readonly InspectorTree tree;
        readonly VisualElement body;
        readonly ToolbarSearchField searchField;
        readonly Label countLabel;
        string currentQuery = string.Empty;

        readonly Dictionary<InspectorTabGroup, (int Matched, int Total, bool ShowAll)> countsByTab = new();
        readonly HashSet<InspectorTabGroup> queuedTabs = new();
        object navigationToken;
        int matched;
        int total;

        public InspectorSearchBar(InspectorTree tree, VisualElement body)
        {
            this.tree = tree;
            this.body = body;
            tree.SearchBar = this;
            AddToClassList("ki-inspector-search");

            searchField = new ToolbarSearchField();
            searchField.AddToClassList("ki-inspector-search__field");
            searchField.RegisterValueChangedCallback(evt => UpdateFilter(evt.newValue));
            Add(searchField);

            countLabel = new Label();
            countLabel.AddToClassList("ki-inspector-search__count");
            countLabel.style.display = DisplayStyle.None;
            Add(countLabel);
        }

        public void ApplyFilter(string rawQuery)
        {
            searchField.SetValueWithoutNotify(rawQuery ?? string.Empty);
            UpdateFilter(rawQuery);
        }

        void UpdateFilter(string rawQuery)
        {

            var query = rawQuery?.Trim() ?? string.Empty;
            if (query == currentQuery) return;
            currentQuery = query;
            foreach (var tab in countsByTab.Keys) tab.UnregisterCallback<DetachFromPanelEvent>(UntrackTab);
            countsByTab.Clear();
            queuedTabs.Clear();
            navigationToken = query.Length == 0 ? null : new object();
            tree.IsSearchFiltered = query.Length != 0;

            if (query.Length == 0)
            {
                ClearFilteredChildren(body);
                countLabel.style.display = DisplayStyle.None;
                return;
            }

            if (tree.HasPendingBuild) tree.CompleteBuild();

            matched = 0;
            total = 0;
            FilterContainer(body, query, ref matched, ref total, true);

            countLabel.text = $"{matched} / {total}";
            countLabel.style.display = DisplayStyle.Flex;
        }

        InspectorTabGroup TrackedTabFor(VisualElement element)
        {
            if (countsByTab.Count == 0) return null;
            InspectorTabGroup outermost = null;
            for (var node = element; node != null && node != body; node = node.parent)
            {

                if (node is CollectionElement || node.ClassListContains("ki-inline-editor")) return null;
                if (node is not InspectorTabGroup tab) continue;
                if (node != element && tab.ActivePage != element &&
                    (tab.ActivePage == null || !tab.ActivePage.Contains(element))) return null;
                if (countsByTab.ContainsKey(tab)) outermost = tab;
            }

            return outermost;
        }

        internal void RememberTabSelection(InspectorTabGroup tab)
        {
            var outermost = TrackedTabFor(tab);
            if (outermost == null) return;

            tab.SearchNavigationToken = navigationToken;
            queuedTabs.Add(outermost);
        }

        internal void QueueTabMember(VisualElement container)
        {
            var tab = TrackedTabFor(container);
            if (tab != null) queuedTabs.Add(tab);
        }

        void UntrackTab(DetachFromPanelEvent evt)
        {
            if (evt.target is not InspectorTabGroup tab || !countsByTab.TryGetValue(tab, out var state)) return;
            countsByTab.Remove(tab);
            queuedTabs.Remove(tab);
            tab.UnregisterCallback<DetachFromPanelEvent>(UntrackTab);
            matched -= state.Matched;
            total -= state.Total;
            countLabel.text = $"{matched} / {total}";
        }

        internal void RefilterQueuedTabs()
        {
            if (queuedTabs.Count == 0) return;
            foreach (var tab in queuedTabs)
            {
                if (tab.panel == null || !countsByTab.TryGetValue(tab, out var old)) continue;
                var nextMatched = 0;
                var nextTotal = 0;
                FilterTab(tab, currentQuery, ref nextMatched, ref nextTotal, old.ShowAll, false);
                countsByTab[tab] = (nextMatched, nextTotal, old.ShowAll);
                matched += nextMatched - old.Matched;
                total += nextTotal - old.Total;
            }
            queuedTabs.Clear();
            countLabel.text = $"{matched} / {total}";
        }

        static void ClearFilteredChildren(VisualElement container)
        {
            for (var i = 0; i < container.childCount; i++)
            {
                var child = container[i];
                if (child.ClassListContains(BuildSequence.BlockClass))
                {
                    for (var j = 0; j < child.childCount; j++) ClearFilteredItem(child[j]);
                }
                else ClearFilteredItem(child);
            }
        }

        static void ClearFilteredItem(VisualElement item)
        {
            item.RemoveFromClassList(HiddenClass);

            if (item is InspectorTabGroup tabs)
            {
                foreach (var page in tabs.Pages.Children()) ClearFilteredChildren(page);
            }
            else if (IsGroupContainer(item)) ClearFilteredChildren(GroupContent(item));
        }

        bool FilterContainer(VisualElement container, string query, ref int matched, ref int total,
            bool trackTabs, bool usePendingLabels = false)
        {
            var anyVisible = false;
            var children = new List<VisualElement>();
            BuildSequence.CollectItems(container, children);
            foreach (var child in children)
            {
                if (IsScaffold(child)) continue;

                if (child is InspectorTabGroup tabs)
                {
                    var visible = FilterTab(tabs, query, ref matched, ref total, false, trackTabs);
                    visible |= navigationToken != null && ReferenceEquals(tabs.SearchNavigationToken, navigationToken);
                    child.EnableInClassList(HiddenClass, !visible);
                    anyVisible |= visible;
                    continue;
                }

                if (IsGroupContainer(child))
                {
                    var groupMatch = HasMatchingHeader(child, query);
                    if (groupMatch)
                    {
                        ClearFilteredItem(child);
                        CountItems(GroupContent(child), ref matched, ref total, trackTabs);
                        anyVisible = true;
                    }
                    else
                    {
                        var childMatched = FilterContainer(GroupContent(child), query, ref matched, ref total, trackTabs, usePendingLabels);
                        child.EnableInClassList(HiddenClass, !childMatched);
                        anyVisible |= childMatched;
                    }

                    continue;
                }

                total++;
                var hit = ElementContainsText(child, query, usePendingLabels);
                child.EnableInClassList(HiddenClass, !hit);
                if (hit)
                {
                    matched++;
                    anyVisible = true;
                }
            }

            return anyVisible;
        }

        static bool IsGroupContainer(VisualElement element)
        {
            return element.ClassListContains("ki-box") || element.ClassListContains("ki-hgroup") ||
                   element.ClassListContains("ki-vgroup") || element.ClassListContains("ki-title-group") ||
                   element.ClassListContains("ki-button-group");
        }

        static bool HasMatchingHeader(VisualElement group, string query)
        {

            foreach (var child in group.Children())
            {
                var text = child switch
                {
                    TitleElement title => title.Heading,
                    Label label when label.ClassListContains("ki-box__header") => label.text,
                    Toggle toggle when toggle.ClassListContains("ki-toggle-group__header") => toggle.text,
                    Foldout foldout when foldout.ClassListContains("ki-foldout-group__foldout") => foldout.text,
                    _ => null
                };
                if (!string.IsNullOrEmpty(text) && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }

            return false;
        }

        static VisualElement GroupContent(VisualElement group)
        {
            if (group.ClassListContains("ki-title-group") && group.childCount == 2 && group[0] is TitleElement) return group[1];
            foreach (var child in group.Children())
            {
                if (child.ClassListContains("ki-box__content")) return child;
                if (child is Foldout foldout && foldout.ClassListContains("ki-foldout-group__foldout")) return foldout.contentContainer;
            }

            return group;
        }

        static bool IsScaffold(VisualElement element) => element.ClassListContains("ki-probe") ||
            element.ClassListContains("ki-inspector-search") || element.ClassListContains("ki-pending");

        bool FilterTab(InspectorTabGroup tabs, string query, ref int matched, ref int total, bool showAll, bool trackTabs)
        {
            var beforeMatched = matched;
            var beforeTotal = total;
            var visible = showAll;
            if (tabs.ActivePage is { } page)
            {
                if (showAll)
                {
                    ClearFilteredChildren(page);
                    CountItems(page, ref matched, ref total, false);
                }
                else visible = FilterContainer(page, query, ref matched, ref total, false, true);
            }
            if (trackTabs)
            {
                if (!countsByTab.ContainsKey(tabs)) tabs.RegisterCallback<DetachFromPanelEvent>(UntrackTab);
                countsByTab[tabs] = (matched - beforeMatched, total - beforeTotal, showAll);
            }
            return visible;
        }

        void CountItems(VisualElement content, ref int matched, ref int total, bool trackTabs)
        {
            var children = new List<VisualElement>();
            BuildSequence.CollectItems(content, children);
            foreach (var child in children)
            {
                if (IsScaffold(child)) continue;
                if (child is InspectorTabGroup tabs) FilterTab(tabs, currentQuery, ref matched, ref total, true, trackTabs);
                else if (IsGroupContainer(child)) CountItems(GroupContent(child), ref matched, ref total, trackTabs);
                else
                {
                    total++;
                    matched++;
                }
            }
        }

        static bool ElementContainsText(VisualElement element, string query, bool usePendingLabels)
        {

            if (usePendingLabels && element is PropertyField property && !string.IsNullOrEmpty(property.label) &&
                property.label.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (element is TextElement textEl && !string.IsNullOrEmpty(textEl.text) && textEl.text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (!string.IsNullOrEmpty(element.name) && element.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            for (var i = 0; i < element.childCount; i++)
                if (ElementContainsText(element[i], query, usePendingLabels)) return true;
            return false;
        }
    }
}
