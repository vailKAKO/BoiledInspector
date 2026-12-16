using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class ScenePickerEdit
    {
        internal readonly struct Scene
        {
            public readonly string Guid;
            public readonly string Path;
            public readonly int BuildIndex;

            public Scene(string guid, string path, int buildIndex)
            {
                Guid = guid;
                Path = path;
                BuildIndex = buildIndex;
            }
        }

        readonly MemberContext context;
        readonly VisualElement anchor;
        readonly string path;
        readonly string collectionPath;
        readonly List<string> arrays = new List<string>();
        readonly SerializedPropertyType type;
        readonly List<(uint Hash, List<long> Ancestors)> snapshot = new List<(uint, List<long>)>();
        readonly HashSet<string> offered = new HashSet<string>(StringComparer.Ordinal);
        bool used;

        ScenePickerEdit(MemberContext context, VisualElement anchor)
        {
            this.context = context;
            this.anchor = anchor;
            path = context.Property.propertyPath;
            type = context.Property.propertyType;
            const string row = ".Array.data[";
            for (var index = path.IndexOf(row, StringComparison.Ordinal); index >= 0;
                 index = path.IndexOf(row, index + row.Length, StringComparison.Ordinal))
                arrays.Add(path.Substring(0, index));
            collectionPath = arrays.Count == 0 ? path : arrays[0];
        }

        internal static ScenePickerEdit Begin(MemberContext context, VisualElement anchor)
        {
            if (anchor.panel == null || !ChoiceField.CanShowPicker(anchor)) return null;
            try
            {
                var edit = new ScenePickerEdit(context, anchor);
                return edit.Matches(true) ? edit : null;
            }
            catch (Exception error) when (StaleProperty(error)) { return null; }
        }

        internal List<DropdownChoice> Collect(IReadOnlyList<Scene> scenes)
        {
            var isIndex = type == SerializedPropertyType.Integer;
            var options = new List<DropdownChoice>();
            if (!isIndex || PropertyValues.CanAssign(context.Layout.ValueType, -1))
            {
                offered.Add(null);
                options.Add(new DropdownChoice(isIndex ? "None (-1)" : "None", null));
            }
            foreach (var scene in scenes)
            {
                if (string.IsNullOrEmpty(scene.Guid) || isIndex &&
                    (scene.BuildIndex < 0 || !PropertyValues.CanAssign(context.Layout.ValueType, scene.BuildIndex))) continue;
                if (!offered.Add(scene.Guid)) continue;
                var name = Path.GetFileNameWithoutExtension(scene.Path);
                options.Add(new DropdownChoice(isIndex ? $"{scene.BuildIndex}: {name}" : $"{name} ({scene.Path})", scene.Guid));
            }
            return options;
        }

        internal bool Apply(string guid, Func<IReadOnlyList<Scene>> currentScenes)
        {
            if (used || !offered.Contains(guid) || !Matches(false)) return false;
            var isIndex = type == SerializedPropertyType.Integer;
            object value = isIndex ? (object)(-1) : string.Empty;
            if (guid != null)
            {
                var found = false;
                foreach (var scene in currentScenes())
                {
                    if (scene.Guid != guid || isIndex && scene.BuildIndex < 0) continue;
                    if (found) return false;

                    value = isIndex ? (object)scene.BuildIndex : scene.Path;
                    found = true;
                }
                if (!found) return false;
            }

            if (!Matches(false)) return false;
            used = true;
            var data = context.Tree.SerializedObject;

            using var edit = new SerializedObject(context.Tree.Targets);
            using var field = edit.FindProperty(path);
            if (field == null || !field.editable || field.propertyType != type ||
                !PropertyValues.TrySet(field, value) || !edit.ApplyModifiedProperties()) return false;
            if (!data.hasModifiedProperties) data.Update();
            return true;
        }

        bool Matches(bool opening)
        {
            if (anchor.panel == null || !ChoiceField.CanShowPicker(anchor) || context.Layout.Has<ReadOnlyAttribute>()) return false;
            try
            {
                var data = context.Tree.SerializedObject;
                if (data.hasModifiedProperties) return false;
                var targets = data.targetObjects;
                if (targets.Length == 0 || targets.Length != context.Tree.Targets.Length || !opening && targets.Length != snapshot.Count) return false;
                var sizes = new int[arrays.Count];
                for (var depth = 0; depth < arrays.Count; depth++)
                {
                    using var shared = data.FindProperty(arrays[depth]);
                    if (shared == null || !shared.isArray) return false;
                    sizes[depth] = shared.arraySize;
                }
                for (var index = 0; index < targets.Length; index++)
                {
                    if (targets[index] == null || targets[index] != context.Tree.Targets[index]) return false;
                    using var view = new SerializedObject(targets[index]);
                    using var field = view.FindProperty(path);
                    using var guard = view.FindProperty(collectionPath);
                    if (field == null || !field.editable || field.propertyType != type || guard == null ||
                        !PropertyPaths.TryResolve(field, out var layout, out var owner, out _, out _) ||
                        !Equals(layout.Member, context.Layout.Member) || owner.GetType() != context.Scope.OwnerType) return false;

                    for (var depth = 0; depth < arrays.Count; depth++)
                    {
                        using var list = view.FindProperty(arrays[depth]);
                        if (list == null || !list.isArray || sizes[depth] != list.arraySize) return false;
                    }
                    var hash = guard.contentHash;
                    if (!opening && hash != snapshot[index].Hash) return false;
                    var ancestors = ManagedAncestors(view);
                    if (opening) snapshot.Add((hash, ancestors));
                    else if (!SameIds(snapshot[index].Ancestors, ancestors)) return false;
                }
                return !data.hasModifiedProperties;
            }
            catch (Exception error) when (StaleProperty(error)) { return false; }
        }

        static bool StaleProperty(Exception error) => error is NullReferenceException || error is ArgumentException ||
            error is InvalidOperationException || error is MissingReferenceException;

        List<long> ManagedAncestors(SerializedObject data)
        {
            List<long> ids = null;
            for (var end = path.IndexOf('.'); end >= 0; end = path.IndexOf('.', end + 1))
            {
                using var parent = data.FindProperty(path.Substring(0, end));
                if (parent != null && parent.propertyType == SerializedPropertyType.ManagedReference)
                    (ids ??= new List<long>()).Add(parent.managedReferenceId);
            }
            return ids;
        }

        static bool SameIds(List<long> before, List<long> after)
        {
            if (before == null || after == null) return before == after;
            if (before.Count != after.Count) return false;
            for (var i = 0; i < before.Count; i++)
                if (before[i] != after[i]) return false;
            return true;
        }

        internal static IReadOnlyList<Scene> CurrentScenes(bool isIndex, bool includeAll)
        {
            var scenes = new List<Scene>();
            if (!isIndex && includeAll)
            {
                foreach (var id in AssetDatabase.FindAssets("t:Scene")) Add(id, -1);
            }
            else
            {
                var index = 0;
                foreach (var scene in EditorBuildSettings.scenes)
                {

                    var buildIndex = scene.enabled ? index++ : -1;
                    if (!isIndex || scene.enabled) Add(scene.guid.ToString(), buildIndex);
                }
            }
            return scenes;

            void Add(string guid, int buildIndex)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(SceneAsset))
                    scenes.Add(new Scene(guid, path, buildIndex));
            }
        }

        internal static string BuildIndexPath(long index, EditorBuildSettingsScene[] scenes)
        {
            if (index < 0) return null;
            foreach (var scene in scenes)
            {
                if (!scene.enabled) continue;
                if (index-- == 0) return scene.path;
            }
            return null;
        }
    }
}
