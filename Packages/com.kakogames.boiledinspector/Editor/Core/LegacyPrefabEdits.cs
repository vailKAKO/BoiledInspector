using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BoiledInspector.Editor
{

    internal static class LegacyPrefabEdits
    {
        public const string Message = "This legacy field is read-only in BoiledInspector. Editing it can change references in prefab variants or instances. No saved data was converted.";

        internal static string WriteBlock(MemberLayout member, in BuildScope scope, bool checkCurrentTarget = false)
        {
            if (member.IsStatic) return null;
            if (!member.IsKSerialized) return null;
            return Blocks(scope, checkCurrentTarget) ? Message : scope.Tree.PrefabFieldWriteBlock ??
                PrefabStorageBlock(scope, member.Member as FieldInfo, checkCurrentTarget);
        }

        internal static bool AllowsWrite(MemberContext context)
        {
            if (context.Value != null && !context.Value.WritesToTargets) return true;
            var scope = context.Scope;
            if (scope.PrefabWriteOwner == null) return true;

            scope.Owner = scope.PrefabWriteOwner;
            scope.OwnerType = scope.PrefabWriteOwnerType;
            scope.IsReflected = false;
            var block = Blocks(scope, true) ? Message : PrefabStorageBlock(scope, scope.PrefabWriteField, true);
            if (block == null) return true;
            if (context.Content != null)
            {
                context.Content.tooltip = block;
                context.Content.SetEnabled(false);
            }
            return false;
        }

        static string PrefabStorageBlock(in BuildScope scope, FieldInfo member, bool checkCurrentTarget)
        {
            if (member == null || !typeof(MonoBehaviour).IsAssignableFrom(scope.OwnerType)) return null;
            var storage = TypeLayout.Get(scope.OwnerType).SerializedDataField;
            if (storage == null) return null;
            for (var i = 0; i < scope.Tree.Targets.Length; i++)
            {
                var owner = scope.Owner.Get(i);
                if (!(owner is MonoBehaviour component) || component == null || !(storage.GetValue(owner) is KSerializedData data)) continue;
                var block = checkCurrentTarget ? KSerialization.PrefabFieldWriteBlock(owner, in data) : null;
                block ??= KSerialization.PrefabMemberWriteBlock(owner, in data, member);
                if (block != null) return block;
            }

            return null;
        }

        internal static bool IsPrefabContext(Component component)
        {
            var gameObject = component.gameObject;
            if (PrefabUtility.IsPartOfAnyPrefab(gameObject) || PrefabUtility.IsPrefabAssetMissing(gameObject)) return true;
            var stage = PrefabStageUtility.GetPrefabStage(gameObject);
            if (stage != null && stage.IsPartOfPrefabContents(gameObject)) return true;

            var scene = gameObject.scene;
            return scene.IsValid() && EditorSceneManager.IsPreviewScene(scene) &&
                   (scene.path?.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ?? false);
        }

        static bool Blocks(in BuildScope scope, bool checkCurrentTarget)
        {
            if (scope.IsReflected && !(scope.Owner is RootValueNode)) return false;
            if (!checkCurrentTarget && !scope.Tree.HasPrefabStorageTargets) return false;

            var field = TypeLayout.Get(scope.OwnerType).SerializedDataField;
            if (field == null) return false;
            for (var i = 0; i < scope.Tree.Targets.Length; i++)
            {
                var target = scope.Tree.Targets[i];
                var prefab = checkCurrentTarget ? target is Component component && component != null && IsPrefabContext(component) :
                    scope.Tree.IsPrefabStorageTarget(i);
                if (!prefab) continue;
                var owner = scope.Owner.Get(i);
                if (owner != null && field.GetValue(owner) is KSerializedData data && !data.UsesPrefabFields) return true;
            }
            return false;
        }
    }
}
