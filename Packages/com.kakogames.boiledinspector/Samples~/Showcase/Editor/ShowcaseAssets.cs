using System.IO;
using UnityEditor;
using UnityEngine;

namespace BoiledInspector.Samples.Editor
{

    public static class ShowcaseAssets
    {
        const string DataFolderName = "Data";

        [MenuItem("Tools/BoiledInspector/Samples/Create Showcase Assets")]
        public static void Create()
        {
            var folder = DataFolder();
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), DataFolderName);

            foreach (var (type, title) in ShowcaseCatalog.Pages) Ensure(type, folder, title);
            var note = (ShowcaseNote)Ensure(typeof(ShowcaseNote), folder, "Note");
            Ensure(typeof(BoiledInspectorShowcase), folder, "Example - Game Config");
            EnsurePrefab(folder + "/Showcase Behaviour.prefab");

            var references = AssetDatabase.LoadAssetAtPath<ReferencesPage>(PathOf(folder, ShowcaseCatalog.Pages[9].Title));
            if (references.note == null) references.note = note;
            if (references.oneNote == null) references.oneNote = note;
            if (references.anyPage == null) references.anyPage = AssetDatabase.LoadAssetAtPath<ShowcasePage>(PathOf(folder, ShowcaseCatalog.Pages[0].Title));
            EditorUtility.SetDirty(references);
            var serialization = AssetDatabase.LoadAssetAtPath<SerializationPage>(PathOf(folder, ShowcaseCatalog.Pages[11].Title));
            if (serialization.notesByTopic.Count == 0)
            {
                serialization.notesByTopic.Add("intro", note);
                EditorUtility.SetDirty(serialization);
            }

            AssetDatabase.SaveAssets();
            foreach (var (_, title) in ShowcaseCatalog.Pages) ExpandEverything(AssetDatabase.LoadMainAssetAtPath(PathOf(folder, title)));
            EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(PathOf(folder, ShowcaseCatalog.Pages[0].Title)));
        }

        public static string DataFolder()
        {
            foreach (var guid in AssetDatabase.FindAssets(nameof(ShowcaseAssets) + " t:MonoScript"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != nameof(ShowcaseAssets)) continue;
                var sampleRoot = Path.GetDirectoryName(Path.GetDirectoryName(path)).Replace('\\', '/');
                return sampleRoot + "/" + DataFolderName;
            }

            return "Assets/" + DataFolderName;
        }

        public static void ExpandEverything(Object target)
        {
            if (target == null) return;
            using var serializedObject = new SerializedObject(target);
            var iterator = serializedObject.GetIterator();
            while (iterator.Next(true))
            {
                if (iterator.propertyType == SerializedPropertyType.String) continue;
                if (iterator.isArray || iterator.propertyType == SerializedPropertyType.Generic) iterator.isExpanded = true;
            }
        }

        static string PathOf(string folder, string title) => folder + "/" + title + ".asset";

        static ScriptableObject Ensure(System.Type type, string folder, string title)
        {
            var path = PathOf(folder, title);
            var existing = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (existing != null) return existing;

            var created = ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        static void EnsurePrefab(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;

            var root = new GameObject("Showcase Behaviour");
            var behaviour = root.AddComponent<ShowcaseBehaviour>();
            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            behaviour.muzzle = muzzle.transform;
            behaviour.selfOrChild = root.transform;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
