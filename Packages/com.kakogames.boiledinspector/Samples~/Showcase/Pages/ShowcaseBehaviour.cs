using UnityEngine;

namespace BoiledInspector.Samples
{

    public sealed class ShowcaseBehaviour : MonoBehaviour
    {
        [Title("Hidden by context", "HideInPrefabAssets, HideInPrefabInstances, HideInPrefabs, HideInNonPrefabs")]
        [HideInPrefabAssets] public string notInThePrefabAsset = "HideInPrefabAssets";
        [HideInPrefabInstances] public string notOnInstances = "HideInPrefabInstances";
        [HideInPrefabs] public string onlyOnPlainObjects = "HideInPrefabs";
        [HideInNonPrefabs] public string onlyOnPrefabs = "HideInNonPrefabs";

        [Title("Locked by context", "DisableInPrefabAssets, DisableInPrefabInstances, DisableInPrefabs, DisableInNonPrefabs")]
        [DisableInPrefabAssets] public int lockedInThePrefabAsset = 1;
        [DisableInPrefabInstances] public int lockedOnInstances = 2;
        [DisableInPrefabs] public int lockedOnAnyPrefab = 3;
        [DisableInNonPrefabs] public int lockedOnPlainObjects = 4;

        [Title("Prefab filters", "ShowIn, HideIn, EnableIn, DisableIn")]
        [DisableIn(PrefabKind.Variant | PrefabKind.InstanceInPrefab)] public int baseCost = 8;
        [EnableIn(PrefabKind.PrefabAsset)] public int defaultStock = 5;
        [ShowIn(PrefabKind.InstanceInScene | PrefabKind.NonPrefabInstance)] public string shelf = "A";
        [HideIn(PrefabKind.PrefabInstance)] public bool canRestock = true;

        [Title("Prefab validation", "Assign the target on a scene instance; change the stock limit on the source asset.")]
        [RequiredIn(PrefabKind.InstanceInScene, ErrorMessage = "Assign a delivery target for this instance.")]
        public Transform deliveryTarget;
        [DisallowModificationsIn(PrefabKind.PrefabInstance)]
        public int stockLimit = 12;

        [Title("Objects by place", "ChildGameObjectsOnly, SceneObjectsOnly, AssetsOnly")]
        [ChildGameObjectsOnly] public Transform muzzle;
        [ChildGameObjectsOnly(IncludeSelf = true)] public Transform selfOrChild;
        [SceneObjectsOnly] public GameObject targetInTheScene;
        [AssetsOnly] public GameObject projectilePrefab;
    }
}
