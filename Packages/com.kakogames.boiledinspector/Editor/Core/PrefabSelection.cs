using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BoiledInspector.Editor
{

    internal readonly struct PrefabSelection
    {
        readonly PrefabKind kinds;
        readonly bool hasUnclassified;

        readonly PrefabKind[] byTarget;

        public PrefabSelection(Object[] targets) : this(targets, new PrefabKind[targets.Length]) { }

        internal PrefabSelection(Object[] targets, PrefabKind[] buffer)
        {
            byTarget = buffer;
            kinds = PrefabKind.None;
            hasUnclassified = targets.Length == 0;
            for (var i = 0; i < targets.Length; i++)
            {
                var kind = byTarget[i] = Classify(targets[i]);
                kinds |= kind;
                if (kind == PrefabKind.None) hasUnclassified = true;
            }
        }

        public bool Matches(int index, PrefabKind mask) => (byTarget[index] & mask) != 0;

        public bool Allows(PrefabKind? required, PrefabKind excluded)
        {
            if ((kinds & excluded) != 0) return false;
            return !required.HasValue || !hasUnclassified && (kinds & ~required.Value) == 0;
        }

        internal static PrefabKind Classify(Object target)
        {
            if (target == null) return PrefabKind.None;
            var owner = target is Component component ? component.gameObject : target as GameObject;
            if (owner == null || PrefabUtility.IsPrefabAssetMissing(target)) return PrefabKind.None;

            var stage = PrefabStageUtility.GetPrefabStage(owner);
            if (stage != null)
            {
                if (!stage.IsPartOfPrefabContents(owner)) return PrefabKind.None;
                if (IsNested(owner, stage.prefabContentsRoot)) return PrefabKind.InstanceInPrefab;

                return AssetKind(AssetDatabase.LoadAssetAtPath<GameObject>(stage.assetPath));
            }

            if (PrefabUtility.IsPartOfPrefabAsset(owner))
            {
                var root = owner.transform.root.gameObject;
                return IsNested(owner, root) ? PrefabKind.InstanceInPrefab : AssetKind(root);
            }

            if (!owner.scene.IsValid()) return PrefabKind.None;
            return PrefabUtility.IsPartOfPrefabInstance(target) ? PrefabKind.InstanceInScene : PrefabKind.NonPrefabInstance;
        }

        static bool IsNested(GameObject owner, GameObject root)
        {
            var nearest = PrefabUtility.GetNearestPrefabInstanceRoot(owner);
            return nearest != null && nearest != root;
        }

        static PrefabKind AssetKind(GameObject root)
        {
            if (root == null) return PrefabKind.None;
            return PrefabUtility.GetPrefabAssetType(root) switch
            {
                PrefabAssetType.Regular => PrefabKind.Regular,
                PrefabAssetType.Variant => PrefabKind.Variant,
                _ => PrefabKind.None,
            };
        }
    }
}
