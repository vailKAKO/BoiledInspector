using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace BoiledInspector.Editor
{

    public sealed class SerializedEditPreview : IDisposable
    {

        public readonly struct Change
        {
            public string PropertyPath { get; }
            public object Before { get; }
            public object After { get; }
            internal bool Reference { get; }
            internal bool Float => Before is float;

            public Change(string propertyPath, int before, int after)
            {
                PropertyPath = propertyPath;
                Before = before;
                After = after;
                Reference = false;
            }

            public static Change ForFloat(string propertyPath, float before, float after) =>
                new Change(propertyPath, before, after, false);

            Change(string propertyPath, object before, object after, bool reference)
            {
                PropertyPath = propertyPath;
                Before = before;
                After = after;
                Reference = reference;
            }

            public Change(string propertyPath, ScriptableObject before, ScriptableObject after)
            {
                PropertyPath = propertyPath;
                Before = before;
                After = after;
                Reference = true;
            }
        }

        readonly ScriptableObject owner;
        readonly string[] guards;
        SerializedObject baseline;
        public IReadOnlyList<Change> Changes { get; }

        SerializedEditPreview(ScriptableObject owner, SerializedObject baseline, Change[] changes, string[] guards)
        {
            this.owner = owner;
            this.baseline = baseline;
            this.guards = guards;
            Changes = Array.AsReadOnly(changes);
        }

        public static bool TryCreate(SerializedObject source, IReadOnlyList<Change> changes, out SerializedEditPreview preview,
            params string[] additionalGuards)
        {
            preview = null;
            if (changes == null || changes.Count == 0 || !TryGetOwner(source, out var owner)) return false;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
            var snapshot = new SerializedObject(owner);
            try
            {
                var planned = new Change[changes.Count];
                var paths = new HashSet<string>(StringComparer.Ordinal);
                var guarded = new HashSet<string>(StringComparer.Ordinal);
                var anyChange = false;
                for (var i = 0; i < planned.Length; i++)
                {
                    var change = planned[i] = changes[i];
                    var path = change.PropertyPath;
                    if (string.IsNullOrWhiteSpace(path) || !paths.Add(path)) return false;
                    using var field = snapshot.FindProperty(path);
                    if (!CanStage(owner, field, change)) return false;
                    anyChange |= !Unchanged(change);
                    var separator = path.IndexOf('.');
                    guarded.Add(separator < 0 ? path : path.Substring(0, separator));
                }

                if (!anyChange) return false;
                if (additionalGuards != null)
                    foreach (var path in additionalGuards)
                    {
                        if (string.IsNullOrWhiteSpace(path) || path.IndexOf('.') >= 0 ||
                            FieldTypeAt(owner.GetType(), path) == null) return false;
                        guarded.Add(path);
                    }

                foreach (var path in guarded)
                {
                    using var property = snapshot.FindProperty(path);
                    using var reviewed = source.FindProperty(path);
                    if (property == null || reviewed == null || !SerializedProperty.DataEquals(reviewed, property)) return false;
                }

                if (!TryGetOwner(source, out var current) || !ReferenceEquals(current, owner)) return false;
                var guardPaths = new string[guarded.Count];
                guarded.CopyTo(guardPaths);
                preview = new SerializedEditPreview(owner, snapshot, planned, guardPaths);
                return true;
            }
            finally
            {
                if (preview == null) snapshot.Dispose();
            }
        }

        public bool TryApply(SerializedObject source, string undoName)
        {
            if (baseline == null || EditorApplication.isPlayingOrWillChangePlaymode ||
                !TryGetOwner(source, out var current) || !ReferenceEquals(owner, current)) return false;
            using var edit = new SerializedObject(owner);
            foreach (var path in guards)
            {
                using var old = baseline.FindProperty(path);
                using var live = edit.FindProperty(path);
                if (old == null || live == null || !SerializedProperty.DataEquals(old, live)) return false;
            }

            foreach (var change in Changes)
            {
                using var field = edit.FindProperty(change.PropertyPath);
                if (!CanStage(owner, field, change)) return false;
                if (Unchanged(change)) continue;
                if (change.Reference) field.objectReferenceValue = (ScriptableObject)change.After;
                else if (change.Float) field.floatValue = (float)change.After;
                else field.intValue = (int)change.After;
                if (!Matches(field, change, change.After)) return false;
            }

            if (!edit.hasModifiedProperties || !TryGetOwner(source, out current) || !ReferenceEquals(owner, current)) return false;
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(string.IsNullOrWhiteSpace(undoName) ? "Apply Inspector Edits" : undoName);
            try
            {
                if (!edit.ApplyModifiedProperties()) return false;
                Dispose();

                if (TryGetOwner(source, out current) && ReferenceEquals(owner, current)) source.Update();
                return true;
            }
            finally
            {
                Undo.IncrementCurrentGroup();
            }
        }

        public void Dispose()
        {
            baseline?.Dispose();
            baseline = null;
        }

        static bool TryGetOwner(SerializedObject source, out ScriptableObject owner)
        {
            owner = null;
            if (source == null) return false;
            try
            {
                if (source.isEditingMultipleObjects || source.hasModifiedProperties) return false;
                owner = source.targetObject as ScriptableObject;
                return owner != null;
            }
            catch (Exception e) when (e is NullReferenceException || e is ArgumentNullException || e is ObjectDisposedException)
            {
                return false;
            }
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        static bool SameFloat(float left, float right) =>
            BitConverter.SingleToInt32Bits(left) == BitConverter.SingleToInt32Bits(right);

        static bool Unchanged(Change change) => change.Float
            ? SameFloat((float)change.Before, (float)change.After)
            : Equals(change.Before, change.After);

        static bool Matches(SerializedProperty field, Change change, object expected)
        {
            if (change.Float) return field.propertyType == SerializedPropertyType.Float &&
                field.numericType == SerializedPropertyNumericType.Float && SameFloat(field.floatValue, (float)expected);
            if (!change.Reference) return field.propertyType == SerializedPropertyType.Integer &&
                field.numericType == SerializedPropertyNumericType.Int32 && field.intValue == (int)expected;
            if (field.propertyType != SerializedPropertyType.ObjectReference) return false;
            var target = (ScriptableObject)expected;
            if (ReferenceEquals(target, null)) return SerializedReferenceIdentity.Get(field) == default;
            return target != null && SerializedReferenceIdentity.Get(field) == SerializedReferenceIdentity.Get(target);
        }

        static bool CanStage(ScriptableObject owner, SerializedProperty field, Change change)
        {
            if (field == null || !field.editable || !Matches(field, change, change.Before)) return false;
            var type = FieldTypeAt(owner.GetType(), field.propertyPath);
            if (change.Float)
            {
                var before = (float)change.Before;
                var floatingAfter = (float)change.After;

                return type == typeof(float) && Finite(before) && Finite(floatingAfter) &&
                    (before != 0f || floatingAfter != 0f || SameFloat(before, floatingAfter));
            }
            if (!change.Reference) return type == typeof(int);
            if (type == null || !typeof(ScriptableObject).IsAssignableFrom(type)) return false;
            var after = (ScriptableObject)change.After;
            return ReferenceEquals(after, null) || after != null && type.IsInstanceOfType(after) &&
                (!EditorUtility.IsPersistent(owner) || EditorUtility.IsPersistent(after));
        }

        static Type FieldTypeAt(Type current, string path)
        {
            var parts = path.Split('.');
            for (var i = 0; i < parts.Length; i++)
            {
                var element = TypeLayout.GetElementType(current);
                if (element != null)
                {
                    if (parts[i] != "Array" || ++i == parts.Length ||
                        !parts[i].StartsWith("data[", StringComparison.Ordinal) || !parts[i].EndsWith("]", StringComparison.Ordinal)) return null;
                    current = element;
                    continue;
                }

                FieldInfo field = null;
                for (var type = current; type != null && type != typeof(ScriptableObject) && type != typeof(UnityEngine.Object); type = type.BaseType)
                {
                    var next = type.GetField(parts[i], BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (next == null) continue;
                    if (field != null || next.IsInitOnly || next.IsDefined(typeof(SerializeReference), false) ||
                        next.IsDefined(typeof(KSerializeFieldAttribute), false)) return null;
                    field = next;
                }
                if (field == null) return null;
                current = field.FieldType;
            }
            return current;
        }
    }
}
