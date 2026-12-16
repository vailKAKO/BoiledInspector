using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class ReflectedCollections
    {

        const int MaxRows = 50;

        static BuildScope ReflectedScope(MemberContext context, ValueNode owner, Type ownerType)
        {
            var scope = context.Scope;
            scope.Owner = owner;
            scope.OwnerType = ownerType;
            scope.Parent = null;
            scope.IsReflected = true;
            scope.HideLabels = false;
            scope.LabelMode = LabelMode.Aligned;
            return scope;
        }

        static Foldout MakeFoldout(MemberContext context)
        {
            var foldout = new Foldout { text = context.Label ?? context.DisplayName, tooltip = context.Tooltip, value = false };
            foldout.AddToClassList("ki-nested");
            return foldout;
        }

        public static VisualElement CreateObject(MemberContext context, bool expanded = false)
        {
            var type = context.Layout.ValueType;
            var toggle = context.Layout.Get<ToggleAttribute>();
            if (toggle != null) return new ToggleObject(context, toggle, ReflectedScope(context, context.Value, type), expanded);
            var foldout = MakeFoldout(context);
            var title = foldout.text;
            var built = false;

            void BuildContents()
            {
                if (built) return;
                built = true;
                InspectorBuilder.BuildMembers(foldout.contentContainer, type, ReflectedScope(context, context.Value, type));
            }

            foldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.target == foldout && evt.newValue) BuildContents();
            });

            if (!type.IsValueType)
            {
                VisualElement creation = null;
                if (context.Scope.IsButtonArgument && TypeLayout.GetArgumentType(type).HasParameterlessConstructor)
                {
                    creation = new VisualElement();
                    var message = new InspectorMessageBox("Value is null. Create an instance to edit its members.", HelpBoxMessageType.Info);
                    creation.Add(message);
                    var create = new Button(() =>
                    {
                        var value = TypeLayout.GetArgumentType(type).CreateValue(out var error);
                        if (error != null) message.text = error;
                        else
                        {
                            context.Value.Set(0, value);
                            context.Tree.Refresh();
                        }
                    }) { text = "Create" };
                    create.SetEnabled(context.Value.CanWrite);
                    creation.Add(create);
                    foldout.hierarchy.Add(creation);
                }

                context.Tree.AddUpdater(foldout, () =>
                {
                    var isNull = context.Value.Get(0) == null;
                    var text = isNull ? title + " (null)" : title;
                    if (foldout.text != text) foldout.text = text;
                    foldout.contentContainer.style.display = isNull ? DisplayStyle.None : DisplayStyle.Flex;
                    if (context.Value.WritesToTargets && context.Tree.Targets.Length > 1)
                    {
                        var available = !isNull;
                        for (var i = 1; available && i < context.Tree.Targets.Length; i++)
                            available = context.Value.Get(i) != null;
                        if (foldout.contentContainer.enabledSelf != available)
                        {
                            foldout.contentContainer.SetEnabled(available);
                            foldout.contentContainer.tooltip = available ? null : "Select objects that all have this value.";
                        }
                    }
                    if (creation != null) creation.style.display = isNull ? DisplayStyle.Flex : DisplayStyle.None;
                });
            }

            if (expanded)
            {
                foldout.SetValueWithoutNotify(true);
                BuildContents();
            }

            return foldout;
        }

        internal sealed class ReferenceKeys
        {
            readonly MemberContext context;
            readonly List<object>[] snapshots;
            public bool Incomplete { get; private set; }

            ReferenceKeys(MemberContext context)
            {
                this.context = context;
                snapshots = new List<object>[DestinationCount(context)];
                for (var i = 0; i < snapshots.Length; i++) snapshots[i] = new List<object>();
            }

            public static ReferenceKeys For(MemberContext context, Type type) =>
                type.IsValueType || type == typeof(string) ? null : new ReferenceKeys(context);

            IEnumerable Items(int index)
            {
                var value = context.Value.Get(index);
                return value is IDictionary dictionary ? dictionary.Keys : value as IEnumerable;
            }

            public void Capture() => Read(true);
            public bool Changed() => !Read(false);

            bool Read(bool record)
            {
                var incomplete = false;
                for (var i = 0; i < snapshots.Length; i++)
                {
                    var items = Items(i);
                    var keys = snapshots[i];
                    if (record) keys.Clear();
                    var count = 0;
                    if (items != null)
                    {
                        foreach (var item in items)
                        {
                            if (count == MaxRows)
                            {

                                if (i != 0) incomplete = true;
                                break;
                            }
                            if (record) keys.Add(item);
                            else if (count >= keys.Count || !RowGuard.SameRow(item, keys[count])) return false;
                            count++;
                        }
                    }
                    if (count != keys.Count) return false;
                }
                if (record) Incomplete = incomplete;
                return Incomplete == incomplete;
            }
        }

        internal sealed class RowGuard
        {
            readonly MemberContext parent;
            readonly int index;
            readonly object key;
            readonly ReferenceKeys keys;
            readonly object[] displayed;
            VisualElement row;
            bool ready;

            internal RowGuard(MemberContext parent, int index, object key = null, ReferenceKeys keys = null)
            {
                this.parent = parent;
                this.index = index;
                this.key = key;
                this.keys = keys;
                displayed = new object[DestinationCount(parent)];
            }

            internal void Watch(VisualElement container)
            {
                row = container;
                parent.Tree.AddUpdater(row, () =>
                {

                    if (row.focusController?.focusedElement is VisualElement focused && row.Contains(focused)) return;
                    Capture();
                });
            }

            internal void Capture()
            {
                ready = keys?.Incomplete != true && Read(true);
                if (row.enabledSelf == ready) return;
                row.SetEnabled(ready);
                row.tooltip = ready ? null : keys?.Incomplete == true
                    ? "Select one object to edit reference keys beyond the visible range."
                    : "Select objects that all contain this editable row.";
            }

            internal bool IsCurrent()
            {
                if (row.panel != null && ready && Read(false) && keys?.Changed() != true && Current(parent)) return true;
                parent.Tree.Refresh();
                return false;
            }

            internal static bool Current(MemberContext context)
            {
                if (context.Scope.ReflectedRow != null && !context.Scope.ReflectedRow.IsCurrent()) return false;
                for (var owner = context.Scope.NullableParent; owner != null; owner = owner.Scope.NullableParent)
                {
                    for (var i = 0; i < DestinationCount(owner); i++)
                    {
                        if (owner.Value.Get(i) != null) continue;
                        context.Tree.Refresh();
                        return false;
                    }
                }

                if (context.Scope.IsReflected && context.Value?.WritesToTargets != false && !context.Layout.IsStatic &&
                    !(context.Scope.Owner is RootValueNode))
                    for (var i = 0; i < context.Tree.Targets.Length; i++)
                        if (context.Scope.Owner.Get(i) == null) return false;
                return true;
            }

            bool Read(bool record)
            {
                for (var i = 0; i < displayed.Length; i++)
                {
                    if (parent.Value.WritesToTargets && parent.Tree.Targets.Length != 0 && parent.Tree.Targets[i] == null)
                        return false;
                    var collection = parent.Value.Get(i);
                    object current;
                    if (index >= 0)
                    {
                        if (!(collection is IList list) || list.IsReadOnly || index >= list.Count) return false;
                        current = list[index];
                    }
                    else
                    {
                        if (!(collection is IDictionary dictionary) || dictionary.IsReadOnly || !dictionary.Contains(key)) return false;
                        current = dictionary[key];
                    }
                    if (record) displayed[i] = current;
                    else if (!SameRow(current, displayed[i])) return false;
                }
                return true;
            }

            internal static bool SameRow(object current, object displayed) =>
                ReferenceEquals(current, displayed) || current != null &&
                (current is string || current.GetType().IsValueType) && current.Equals(displayed);
        }

        static VisualElement GuardedEntry(MemberContext parent, ValueNode node, Type type, string label,
            RowGuard guard, Action remove, bool resizable = true)
        {
            var entry = BuildEntry(parent, node, type, label, guard);
            var container = remove != null ? WithRemoveButton(entry, () =>
            {
                if (guard.IsCurrent()) remove();
            }, resizable) : new VisualElement();
            if (remove == null) container.Add(entry);
            guard.Watch(container);
            return container;
        }

        public static VisualElement CreateList(MemberContext context)
        {
            var listType = context.Layout.ValueType;
            var elementType = ElementTypeOf(listType, typeof(IList<>), 0);
            EditRights(context, out var canAdd, out var canRemove);

            if (TypeLayout.GetElementType(listType) == null) canAdd = canRemove = false;

            void FillEntries(VisualElement rows, object value, int firstIndex)
            {
                var list = (IList)value;
                var resizable = CanResize(context, list) && MultiListProblem(context) == null;
                for (var i = firstIndex; i < list.Count && i < MaxRows; i++)
                {
                    var index = i;
                    rows.Add(GuardedEntry(context, new ElementValueNode(context.Value, elementType, i), elementType,
                        i.ToString(), new RowGuard(context, index), canRemove ? () => ResizeList(context, elementType, index) : null, resizable));
                }
            }

            return CreateCollection(context,
                value => value is IList list ? list.Count : -1,
                (rows, value) => FillEntries(rows, value, 0),
                null,
                canAdd
                    ? () => CreateAddRow(context, null, null,
                        () => MultiListProblem(context) ??
                            (CanResize(context, context.Value.Get(0) as IList) ? null : "This collection cannot change its length."),
                        () => ResizeList(context, elementType, -1))
                    : null,
                FillEntries);
        }

        static bool CanResize(MemberContext context, IList list)
        {
            return list is Array || list == null ? context.Value.CanWrite : !list.IsFixedSize && !list.IsReadOnly;
        }

        static int DestinationCount(MemberContext context) =>
            context.Value.WritesToTargets ? Math.Max(1, context.Tree.Targets.Length) : 1;

        static string MultiListProblem(MemberContext context)
        {
            if (DestinationCount(context) < 2) return null;
            var lists = new List<IList>(context.Tree.Targets.Length);
            var count = -1;
            for (var i = 0; i < context.Tree.Targets.Length; i++)
            {
                if (!(context.Value.Get(i) is IList list) || !CanResize(context, list))
                    return "Select one object to change the length of this list.";
                if (count >= 0 && count != list.Count)
                    return "Select one object when list lengths differ.";

                foreach (var other in lists)
                    if (ReferenceEquals(other, list)) return "Select one object to resize a shared list.";
                lists.Add(list);
                count = list.Count;
            }
            return null;
        }

        static string ResizeList(MemberContext context, Type elementType, int removeIndex)
        {
            var problem = MultiListProblem(context);
            if (problem != null) return problem;

            object[] additions = null;
            if (removeIndex < 0)
            {
                additions = new object[DestinationCount(context)];
                for (var i = 0; i < additions.Length; i++)
                {
                    string elementError;
                    additions[i] = context.Scope.IsButtonArgument
                        ? TypeLayout.GetArgumentType(elementType).CreateValue(out elementError)
                        : NewValue(elementType, out elementError);
                    if (elementError != null) return elementError;
                }
            }

            string error = null;
            ReflectedWrites.ForEachTarget(context, (removeIndex < 0 ? "Add to " : "Remove from ") + context.DisplayName, targetIndex =>
            {
                var list = (IList)context.Value.Get(targetIndex);
                var previous = list;
                if (list == null)
                {
                    if (removeIndex >= 0 || !context.Value.CanWrite) return;
                    list = (IList)NewValue(context.Layout.ValueType, out var creationError);
                    if (list == null)
                    {
                        error = creationError;
                        return;
                    }
                }

                if (list is Array array)
                {

                    if (removeIndex >= array.Length) return;
                    var resized = Array.CreateInstance(elementType, array.Length + (removeIndex < 0 ? 1 : -1));
                    if (removeIndex < 0) Array.Copy(array, resized, array.Length);
                    else
                    {
                        Array.Copy(array, 0, resized, 0, removeIndex);
                        Array.Copy(array, removeIndex + 1, resized, removeIndex, array.Length - removeIndex - 1);
                    }

                    list = resized;
                }
                else if (list.IsFixedSize || list.IsReadOnly) return;
                else if (removeIndex >= 0)
                {
                    if (removeIndex >= list.Count) return;
                    list.RemoveAt(removeIndex);
                }

                if (removeIndex < 0)
                {
                    var value = additions[targetIndex];
                    if (list is Array) list[list.Count - 1] = value;
                    else list.Add(value);
                }

                if (!ReferenceEquals(previous, list)) context.Value.Set(targetIndex, list);
            });
            return error;
        }

        public static bool IsSet(Type type)
        {
            if (type == null) return false;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ISet<>)) return true;
            foreach (var iface in type.GetInterfaces())
                if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(ISet<>)) return true;
            return false;
        }

        public static VisualElement CreateSet(MemberContext context)
        {
            var elementType = ElementTypeOf(context.Layout.ValueType, typeof(ISet<>), 0);
            EditRights(context, out var canAdd, out var canRemove);
            var membership = ReferenceKeys.For(context, elementType);
            var shown = membership == null ? new List<object>() : null;
            var pending = canAdd ? new PendingValueNode(elementType) : null;
            return CreateCollection(context,
                value =>
                {
                    if (value == null) return -1;
                    var countProp = value.GetType().GetProperty("Count");
                    return countProp != null ? (int)countProp.GetValue(value) : 0;
                },
                (rows, value) =>
                {
                    membership?.Capture();
                    shown?.Clear();
                    var index = 0;
                    foreach (var item in (IEnumerable)value)
                    {
                        if (index >= MaxRows) break;
                        shown?.Add(item);
                        var entry = BuildEntry(context, new ReadOnlySnapshotValueNode(elementType, item), elementType, index.ToString());

                        if (entry is Foldout foldout) foldout.contentContainer.SetEnabled(false);
                        else entry.SetEnabled(false);
                        rows.Add(canRemove ? WithRemoveButton(entry, () => RemoveFromSet(context, elementType, item, shown, membership),
                            membership?.Incomplete != true) : entry);
                        index++;
                    }
                },
                value => membership?.Changed() ?? !SameItems((IEnumerable)value, shown),
                canAdd
                    ? () => CreateAddRow(context, pending, "New Item",
                        () => AddProblem(context, pending.Value, SetMethods.Of(elementType)),
                        () => AddToSet(context, elementType, pending))
                    : null);
        }

        sealed class ReadOnlySnapshotValueNode : ValueNode
        {
            readonly object value;

            public ReadOnlySnapshotValueNode(Type type, object value)
            {
                Type = type;
                this.value = value;
            }

            public override Type Type { get; }
            public override bool AllowsChildWrites => false;
            public override object Get(int targetIndex) => value;
            public override void Set(int targetIndex, object newValue) { }
        }

        public static VisualElement CreateDictionary(MemberContext context)
        {
            var keyType = ElementTypeOf(context.Layout.ValueType, typeof(IDictionary<,>), 0);
            var valueType = ElementTypeOf(context.Layout.ValueType, typeof(IDictionary<,>), 1);
            EditRights(context, out var canAdd, out var canRemove);
            var membership = ReferenceKeys.For(context, keyType);
            var shown = membership == null ? new List<object>() : null;
            var pending = canAdd ? new PendingValueNode(keyType) : null;
            var keyLabel = context.Layout.Get<DictionaryDrawerSettingsAttribute>()?.KeyLabel ?? "Key";
            return CreateCollection(context,
                value => value is IDictionary dictionary ? dictionary.Count : -1,
                (rows, value) =>
                {
                    var count = 0;

                    var keys = new List<object>();
                    foreach (var key in ((IDictionary)value).Keys)
                    {
                        if (count++ >= MaxRows) break;
                        keys.Add(key);
                    }

                    shown?.Clear();
                    shown?.AddRange(keys);
                    membership?.Capture();
                    foreach (var key in keys)
                    {
                        rows.Add(GuardedEntry(context, new DictionaryValueNode(context.Value, valueType, key), valueType,
                            DropdownChoices.Describe(key), new RowGuard(context, -1, key, membership), canRemove ? () => RemoveKey(context, key) : null));
                    }
                },
                value => membership?.Changed() ?? !SameItems(((IDictionary)value).Keys, shown),
                canAdd
                    ? () => CreateAddRow(context, pending, "New " + keyLabel,
                        () => AddProblem(context, pending.Value, null),
                        () => AddKey(context, valueType, pending))
                    : null);
        }

        static VisualElement CreateCollection(MemberContext context, Func<object, int> count, Action<VisualElement, object> fill,
            Func<object, bool> changedSinceFill = null, Func<VisualElement> createFooter = null, Action<VisualElement, object, int> append = null)
        {
            var foldout = MakeFoldout(context);
            var title = foldout.text;
            var rows = foldout.contentContainer;
            var builtCount = -2;
            Label more = null;
            VisualElement footer = null;

            void Sync()
            {
                var value = context.Value.Get(0);
                var current = count(value);
                var text = current < 0 ? title + " (null)" : title + " (" + current + ")";
                if (foldout.text != text) foldout.text = text;
                if (!foldout.value || current == builtCount && (current <= 0 || changedSinceFill == null || !changedSinceFill(value))) return;

                var previous = builtCount;
                builtCount = current;
                more?.RemoveFromHierarchy();
                footer?.RemoveFromHierarchy();
                if (append != null && previous >= 0 && current > previous) append(rows, value, previous);
                else
                {
                    rows.Clear();

                    footer = createFooter?.Invoke();
                    if (current > 0) fill(rows, value);
                }

                if (current > MaxRows)
                {
                    more = new Label($"… and {current - MaxRows} more");
                    more.AddToClassList("ki-collection__count");
                    rows.Add(more);
                }

                if (footer != null) rows.Add(footer);
            }

            foldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.target == foldout) Sync();
            });
            context.Tree.AddUpdater(foldout, Sync);
            return foldout;
        }

        static VisualElement BuildEntry(MemberContext parent, ValueNode node, Type type, string label, RowGuard guard = null)
        {
            var layout = new MemberLayout(parent.Layout.Member, parent.Layout.Kind, type, Array.Empty<Attribute>());
            var scope = ReflectedScope(parent, parent.Scope.Owner, parent.Scope.OwnerType);
            scope.ReflectedRow = guard ?? scope.ReflectedRow;
            var context = new MemberContext(layout, scope, null, node) { Label = label };
            context.Content = ReflectedField.Create(context);
            return context.Root;
        }

        static void EditRights(MemberContext context, out bool canAdd, out bool canRemove)
        {
            canAdd = false;
            canRemove = false;
            if (!context.Value.AllowsChildWrites) return;
            var list = context.Layout.Get<ListDrawerSettingsAttribute>();
            var dictionary = context.Layout.Get<DictionaryDrawerSettingsAttribute>();
            if (list != null && list.IsReadOnly || dictionary != null && dictionary.IsReadOnly) return;
            canAdd = list == null || !list.HideAddButton;
            canRemove = list == null || !list.HideRemoveButton;
        }

        static VisualElement WithRemoveButton(VisualElement entry, Action remove, bool enabled = true)
        {
            var row = new VisualElement();
            row.AddToClassList("ki-reflected-entry");
            entry.AddToClassList("ki-reflected-entry__content");
            row.Add(entry);
            var button = new Button(() =>
            {
                if (row.panel != null && row.enabledInHierarchy) remove();
            }) { text = "×", tooltip = "Remove" };
            button.AddToClassList("ki-icon-button");
            button.AddToClassList("ki-reflected-remove");
            button.SetEnabled(enabled);
            row.Add(button);
            return row;
        }

        static VisualElement CreateAddRow(MemberContext context, PendingValueNode pending, string label, Func<string> problem, Func<string> add)
        {
            var container = new VisualElement();
            var row = new VisualElement();
            row.AddToClassList("ki-reflected-add-row");
            container.Add(row);
            if (pending != null)
            {
                var layout = new MemberLayout(context.Layout.Member, context.Layout.Kind, pending.Type, Array.Empty<Attribute>());
                var field = new MemberContext(layout, ReflectedScope(context, context.Scope.Owner, context.Scope.OwnerType), null, pending) { Label = label };
                field.Content = ReflectedField.Create(field);
                field.Root.AddToClassList("ki-reflected-add-row__field");
                row.Add(field.Root);
            }

            var message = new InspectorMessageBox(string.Empty, HelpBoxMessageType.Warning);
            message.AddToClassList("ki-reflected-add-row__message");
            string failure = null;
            var button = new Button(() =>
            {
                if (problem() != null || !ReflectedWrites.AllowsWrite(context))
                {
                    failure = null;
                    context.Tree.Refresh();
                    return;
                }
                failure = null;
                failure = add();
                if (failure != null) context.Tree.Refresh();
            }) { text = "+", tooltip = "Add" };
            button.AddToClassList("ki-icon-button");
            button.AddToClassList("ki-reflected-add");
            row.Add(button);
            container.Add(message);

            context.Tree.AddUpdater(button, () =>
            {
                var reason = problem();
                var enabled = reason == null;
                if (button.enabledSelf != enabled) button.SetEnabled(enabled);
                var tooltip = reason ?? "Add";
                if (button.tooltip != tooltip) button.tooltip = tooltip;

                var text = failure ?? (pending != null && pending.IsEdited ? reason : null);
                Decorators.SetVisible(message, text != null);
                if (text != null && message.text != text) message.text = text;
            });
            return container;
        }

        static bool SameItems(IEnumerable items, List<object> shown)
        {
            var index = 0;
            foreach (var item in items)
            {
                if (index >= shown.Count) return index >= MaxRows;
                if (!RowGuard.SameRow(item, shown[index])) return false;
                index++;
            }

            return index == shown.Count;
        }

        static string AddProblem(MemberContext context, object item, SetMethods methods)
        {
            if (methods == null && item == null) return "Choose a key first.";
            for (var i = 0; i < DestinationCount(context); i++)
            {
                var collection = context.Value.Get(i);
                if (collection == null)
                {
                    if (!context.Value.CanWrite) return "Cannot initialize this collection.";
                    continue;
                }

                var reason = EntryProblem(collection, item, methods);
                if (reason != null) return reason;
            }

            return null;
        }

        static string EntryProblem(object collection, object item, SetMethods methods)
        {
            if (methods != null)
            {
                if (methods.IsReadOnly(collection)) return "This set is read-only.";
                return methods.Contains(collection, item) ? $"'{DropdownChoices.Describe(item)}' is already in the set." : null;
            }

            var dictionary = (IDictionary)collection;
            if (dictionary.IsReadOnly || dictionary.IsFixedSize) return "This dictionary cannot change its length.";
            return dictionary.Contains(item) ? $"The key '{DropdownChoices.Describe(item)}' is already in the dictionary." : null;
        }

        static string AddKey(MemberContext context, Type valueType, PendingValueNode pending) =>
            AddEntry(context, valueType, pending, null);

        static string AddToSet(MemberContext context, Type elementType, PendingValueNode pending) =>
            AddEntry(context, null, pending, SetMethods.Of(elementType));

        static string AddEntry(MemberContext context, Type valueType, PendingValueNode pending, SetMethods methods)
        {
            var item = pending.Value;
            var count = DestinationCount(context);
            var collections = new object[count];
            var created = new bool[count];
            var values = methods == null ? new object[count] : null;
            for (var i = 0; i < count; i++)
            {
                var collection = context.Value.Get(i);
                if (collection == null)
                {
                    collection = NewValue(context.Layout.ValueType, out var error);
                    if (collection == null) return error ?? "Cannot initialize this collection.";
                    created[i] = true;
                }

                var problem = EntryProblem(collection, item, methods);
                if (problem != null) return problem;
                collections[i] = collection;
                if (methods == null)
                {
                    values[i] = NewValue(valueType, out var error);
                    if (error != null) return error;
                }
            }

            ReflectedWrites.ForEachTarget(context, "Add to " + context.DisplayName, i =>
            {
                var collection = collections[i];

                for (var j = 0; j < i; j++)
                    if (ReferenceEquals(collections[j], collection)) return;
                if (methods != null) methods.Add(collection, item);
                else ((IDictionary)collection).Add(item, values[i]);
                if (created[i]) context.Value.Set(i, collection);
                if (i == 0) pending.Reset();
            });
            return null;
        }

        static void RemoveKey(MemberContext context, object key)
        {
            for (var i = 0; i < DestinationCount(context); i++)
                if (!(context.Value.Get(i) is IDictionary dictionary) || dictionary.IsReadOnly || dictionary.IsFixedSize ||
                    !dictionary.Contains(key)) return;
            ReflectedWrites.ForEachTarget(context, "Remove from " + context.DisplayName, targetIndex =>
            {
                if (context.Value.Get(targetIndex) is IDictionary entries && !entries.IsReadOnly && entries.Contains(key)) entries.Remove(key);
            });
        }

        static void RemoveFromSet(MemberContext context, Type elementType, object item, List<object> shown, ReferenceKeys membership)
        {

            if (membership?.Incomplete == true || !(context.Value.Get(0) is IEnumerable current) ||
                (membership?.Changed() ?? !SameItems(current, shown)))
            {
                context.Tree.Refresh();
                return;
            }

            var methods = SetMethods.Of(elementType);
            for (var i = 0; i < DestinationCount(context); i++)
            {
                var set = context.Value.Get(i);
                if (set == null || methods.IsReadOnly(set) || !methods.Contains(set, item)) return;
            }
            ReflectedWrites.ForEachTarget(context, "Remove from " + context.DisplayName, targetIndex =>
            {
                var set = context.Value.Get(targetIndex);
                if (set != null) methods.Remove(set, item);
            });
        }

        static readonly Dictionary<Type, ConstructorInfo> Constructors = new Dictionary<Type, ConstructorInfo>();

        static object NewValue(Type type, out string error)
        {
            var value = TypeLayout.GetArgumentType(type).CreateValue(out error);
            if (value != null || error != null || type.IsValueType) return value;

            if (type == typeof(object) || type.IsAbstract || type.IsInterface || typeof(UnityEngine.Object).IsAssignableFrom(type)) return null;
            if (!Constructors.TryGetValue(type, out var constructor))
            {
                constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                Constructors[type] = constructor;
            }

            if (constructor == null) return null;
            try
            {
                return constructor.Invoke(null);
            }
            catch (TargetInvocationException exception)
            {
                if (exception.InnerException is ExitGUIException) throw;
                error = $"Cannot create {type.Name}: {exception.InnerException?.Message ?? exception.Message}";
                return null;
            }
        }

        sealed class PendingValueNode : ValueNode
        {
            public PendingValueNode(Type type)
            {
                Type = type;
                Value = NewValue(type, out _);
            }

            public override Type Type { get; }
            public object Value { get; private set; }

            public bool IsEdited { get; private set; }

            public override bool CanWrite => true;
            public override bool WritesToTargets => false;
            public override object Get(int targetIndex) => Value;

            public override void Set(int targetIndex, object value)
            {
                Value = value;
                IsEdited = true;
            }

            public void Reset()
            {
                Value = NewValue(Type, out _);
                IsEdited = false;
            }
        }

        sealed class SetMethods
        {
            static readonly Dictionary<Type, SetMethods> Cache = new Dictionary<Type, SetMethods>();

            readonly MethodInfo add;
            readonly MethodInfo remove;
            readonly MethodInfo contains;
            readonly PropertyInfo isReadOnly;
            readonly object[] argument = new object[1];

            SetMethods(Type elementType)
            {
                var collection = typeof(ICollection<>).MakeGenericType(elementType);
                add = collection.GetMethod("Add");
                remove = collection.GetMethod("Remove");
                contains = collection.GetMethod("Contains");
                isReadOnly = collection.GetProperty("IsReadOnly");
            }

            public static SetMethods Of(Type elementType)
            {
                if (Cache.TryGetValue(elementType, out var methods)) return methods;
                methods = new SetMethods(elementType);
                Cache[elementType] = methods;
                return methods;
            }

            public bool IsReadOnly(object set) => (bool)isReadOnly.GetValue(set);
            public void Add(object set, object item) => Call(add, set, item);
            public void Remove(object set, object item) => Call(remove, set, item);
            public bool Contains(object set, object item) => (bool)Call(contains, set, item);

            object Call(MethodInfo method, object set, object item)
            {
                argument[0] = item;
                try { return method.Invoke(set, argument); }
                finally { argument[0] = null; }
            }
        }

        static readonly Dictionary<(Type, Type, int), Type> ElementTypes = new Dictionary<(Type, Type, int), Type>();

        static Type ElementTypeOf(Type collectionType, Type genericInterface, int argument)
        {
            var key = (collectionType, genericInterface, argument);
            if (ElementTypes.TryGetValue(key, out var elementType)) return elementType;
            elementType = FindElementType(collectionType, genericInterface, argument);
            ElementTypes[key] = elementType;
            return elementType;
        }

        static Type FindElementType(Type collectionType, Type genericInterface, int argument)
        {
            if (collectionType.IsArray) return collectionType.GetElementType();
            if (collectionType.IsGenericType && collectionType.GetGenericTypeDefinition() == genericInterface) return collectionType.GetGenericArguments()[argument];
            foreach (var implemented in collectionType.GetInterfaces())
            {
                if (implemented.IsGenericType && implemented.GetGenericTypeDefinition() == genericInterface) return implemented.GetGenericArguments()[argument];
            }

            return typeof(object);
        }
    }
}
