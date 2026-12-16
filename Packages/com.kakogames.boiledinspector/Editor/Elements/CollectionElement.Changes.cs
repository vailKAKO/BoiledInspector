using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;

namespace BoiledInspector.Editor
{
    internal abstract partial class CollectionElement
    {
        MethodInfo beforeChange;
        MethodInfo afterChange;
        uint[] elementHashes;
        bool notifyingChange;
        int rememberedUndoVersion;

        void InitializeChangeCallbacks()
        {
            var attribute = Context.Layout.Get<OnCollectionChangedAttribute>();
            if (attribute == null) return;
            var layout = TypeLayout.Get(Context.Scope.OwnerType);
            beforeChange = layout.CollectionCallback(attribute.Before, typeof(CollectionChangeInfo));
            afterChange = layout.CollectionCallback(attribute.After, typeof(CollectionChangeInfo));
            if (afterChange == null) return;
            RememberElementValues();
            this.TrackPropertyValue(Property.Copy(), _ => NotifyElementEdits());
        }

        void SyncChangeHistory()
        {

            if (afterChange != null && rememberedUndoVersion != Context.Tree.UndoVersion) RememberElementValues();
        }

        void NotifyCustomChange(bool before, CollectionChangeInfo change)
        {

            if ((before ? beforeChange : afterChange) != null) NotifyChange(before, change);
        }

        void CompleteCustomChange(CollectionChangeInfo change)
        {
            Property.serializedObject.Update();
            RememberElementValues();
            RemapSelection(change);
            NotifyCustomChange(false, change);
            Context.Tree.EndDirectChange();
        }

        void RememberElementValues()
        {
            if (afterChange == null) return;
            rememberedUndoVersion = Context.Tree.UndoVersion;
            var size = Property.arraySize;
            if (elementHashes == null || elementHashes.Length != size) elementHashes = new uint[size];
            for (var i = 0; i < size; i++) elementHashes[i] = Property.GetArrayElementAtIndex(i).contentHash;
        }

        void NotifyElementEdits()
        {
            if (notifyingChange) return;
            if (Property.arraySize != elementHashes.Length)
            {
                RememberElementValues();
                return;
            }
            for (var i = 0; i < elementHashes.Length; i++)
            {
                var hash = Property.GetArrayElementAtIndex(i).contentHash;
                if (hash == elementHashes[i]) continue;
                elementHashes[i] = hash;
                NotifyChange(false, new CollectionChangeInfo(CollectionChangeType.Value, i));
            }
        }

        void NotifyChange(bool before, CollectionChangeInfo change)
        {
            var method = before ? beforeChange : afterChange;
            if (method == null)
            {
                if (change.ChangeType != CollectionChangeType.Value) NotifyChanged(before);
                return;
            }
            notifyingChange = true;
            try
            {
                var tree = Context.Tree;
                Undo.RecordObjects(tree.Targets, "Collection Changed");
                for (var target = 0; target < tree.Targets.Length; target++)
                {
                    var values = (IList)Context.Value.Get(target);
                    var index = before && change.ChangeType == CollectionChangeType.Move ? change.PreviousIndex : change.Index;
                    var hasValue = !(before && change.ChangeType == CollectionChangeType.Add) &&
                        !(!before && change.ChangeType == CollectionChangeType.Remove) && index < values.Count;
                    var detail = new CollectionChangeInfo(change.ChangeType, change.Index, change.PreviousIndex,
                        change.Count, hasValue ? values[index] : null);
                    InvokeCallback(method, Context.Scope.Owner.Get(target), detail);
                }
                tree.EndDirectChange();
            }
            finally { notifyingChange = false; }
        }

        static void InvokeCallback(MethodInfo method, object owner, object argument)
        {
            try { method.Invoke(owner, new[] { argument }); }
            catch (TargetInvocationException exception) { Debug.LogException(exception.InnerException ?? exception); }
        }

        bool HasCommonSize(int size)
        {
            var targets = Context.Tree.Targets;
            for (var i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) return false;
                var list = Context.Value.Get(i) as IList;
                if (list == null ? size != 0 : list.Count != size) return false;
            }
            return true;
        }

        bool CanChangeStructure(int size)
        {

            return !IsReadOnly && enabledInHierarchy && !notifyingChange && !Property.serializedObject.hasModifiedProperties &&
                Property.arraySize == size && HasCommonSize(size);
        }

        bool HasCustomRemove => !string.IsNullOrEmpty(CustomRemoveIndexFunction) || !string.IsNullOrEmpty(CustomRemoveElementFunction);

        bool CanDeleteTogether()
        {
            var targets = Context.Tree.Targets;
            if (targets.Length < 2 || HasCustomRemove) return true;

            if (Property.hasMultipleDifferentValues) return false;
            var path = Property.propertyPath;
            using var first = new SerializedObject(targets[0]);
            using var reference = first.FindProperty(path);
            if (reference == null) return false;
            for (var i = 1; i < targets.Length; i++)
            {
                using var other = new SerializedObject(targets[i]);
                using var candidate = other.FindProperty(path);
                if (candidate == null || !SerializedProperty.DataEquals(reference, candidate)) return false;
            }
            return true;
        }

        const int MaxItemsPerGrowth = 10000;

        bool FitsMultiEditLimit(int size) => Context.Tree.Targets.Length <= 1 ||
            size <= Property.serializedObject.maxArraySizeForMultiEditing;

        SerializedObject OpenStructureEdit()
        {
            var edit = new SerializedObject(Context.Tree.Targets);
            if (Context.Tree.Targets.Length > 1)
                edit.maxArraySizeForMultiEditing = Property.serializedObject.maxArraySizeForMultiEditing;
            return edit;
        }

        bool PrepareIndexedChange(CollectionChangeInfo change, int size, bool custom = false)
        {
            if (custom ? beforeChange == null : string.IsNullOrEmpty(Context.Layout.Get<OnCollectionChangedAttribute>()?.Before))
                return true;

            var hashes = ReadCollectionHashes(size);
            if (hashes == null) return false;
            NotifyChange(true, change);
            return CollectionStillMatches(size, hashes);
        }

        uint[] ReadCollectionHashes(int size)
        {
            var targets = Context.Tree.Targets;
            var path = Property.propertyPath;
            var hashes = new uint[targets.Length];
            for (var i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) return null;
                using var view = new SerializedObject(targets[i]);
                using var list = view.FindProperty(path);
                if (list == null || list.arraySize != size) return null;
                hashes[i] = list.contentHash;
            }
            return hashes;
        }

        bool CollectionStillMatches(int size, uint[] hashes)
        {
            if (hashes == null || !CanChangeStructure(size)) return false;
            var targets = Context.Tree.Targets;
            var path = Property.propertyPath;
            if (hashes.Length != targets.Length) return false;
            for (var i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) return false;
                using var view = new SerializedObject(targets[i]);
                using var list = view.FindProperty(path);
                if (list == null || list.arraySize != size || list.contentHash != hashes[i]) return false;
            }
            return true;
        }

        void ResizeCollection(int size)
        {
            size = Mathf.Max(0, size);
            var oldSize = Property.arraySize;

            if (size > oldSize && (size - oldSize > MaxItemsPerGrowth || !FitsMultiEditLimit(size)))
            {
                sizeField.tooltip = !FitsMultiEditLimit(size) ? "The size exceeds Unity's multi-object editing limit." :
                    "Add no more than 10,000 items at once.";
                sizeField.SetValueWithoutNotify(oldSize);
                return;
            }
            sizeField.tooltip = "Number of items";
            if (size == oldSize)
            {
                sizeField.SetValueWithoutNotify(oldSize);
                return;
            }
            if (!CanResize(size > oldSize) || !CanChangeStructure(oldSize))
            {
                sizeField.SetValueWithoutNotify(oldSize);
                return;
            }
            var change = new CollectionChangeInfo(size > oldSize ? CollectionChangeType.Add : CollectionChangeType.Remove,
                Mathf.Min(size, oldSize), count: Math.Abs(size - oldSize));
            if (size < oldSize)
            {
                if (!PrepareIndexedChange(change, oldSize))
                {
                    sizeField.SetValueWithoutNotify(Property.arraySize);
                    return;
                }
            }
            else NotifyChange(true, change);
            if (!CanChangeStructure(oldSize))
            {
                sizeField.SetValueWithoutNotify(Property.arraySize);
                return;
            }
            using var edit = OpenStructureEdit();
            using var list = edit.FindProperty(Property.propertyPath);
            if (list == null || !list.isArray || !list.editable || list.arraySize != oldSize) return;
            list.arraySize = size;
            if (list.arraySize != size) return;
            if (!AddCopiesLastElement)
            {
                for (var i = oldSize; i < size; i++)
                {
                    using var element = list.GetArrayElementAtIndex(i);
                    PropertyValues.Reset(element, ElementType);
                }
            }
            if (Property.serializedObject.hasModifiedProperties || !edit.ApplyModifiedProperties()) return;
            Property.serializedObject.Update();
            RememberElementValues();
            RemapSelection(change);
            NotifyChange(false, change);
            ForceRebuild();
        }

        bool CanResize(bool growing)
        {
            return (growing ? CanAdd : CanRemove) && string.IsNullOrEmpty(CustomAddFunction) &&
                string.IsNullOrEmpty(CustomRemoveIndexFunction) && string.IsNullOrEmpty(CustomRemoveElementFunction) &&
                !Context.Layout.Has<ValueDropdownAttribute>();
        }
    }
}
