using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Experimental;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoiledInspector.Editor
{

    internal static class HierarchyDecorationBuildDependency
    {
        internal const string Name = "com.kakogames.boiledinspector/HierarchyDecorationHandling";
        internal const string RegistrationArtifact = "boiledinspector-hierarchy-dependency-v1";

        internal static void RegisterSetting()
        {
            var handling = BoiledInspectorSettings.instance.HierarchyDecorationHandling;
            AssetDatabase.RegisterCustomDependency(Name, new Hash128((uint)handling, 0, 0, 1));
        }

        internal static void PrepareScenes(string[] scenePaths)
        {
            RegisterSetting();

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (scenePaths == null || scenePaths.Length == 0)
            {
                for (var i = 0; i < SceneManager.sceneCount; i++)
                {
                    var scene = SceneManager.GetSceneAt(i);
                    if (scene.isLoaded && scene.path.Length != 0) ImportScene(scene.path);
                }
                return;
            }

            for (var i = 0; i < scenePaths.Length; i++) ImportScene(scenePaths[i]);
        }

        static void ImportScene(string path)
        {
            var key = new ArtifactKey(AssetDatabase.GUIDFromAssetPath(path));
            if (HasRegistration(key, produce: true)) return;

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            if (!HasRegistration(key, produce: false))
                throw new BuildFailedException("BoiledInspector could not register the Hierarchy decoration dependency for scene: " + path);
        }

        internal static bool HasRegistration(ArtifactKey key, bool produce)
        {

            var artifact = produce ? AssetDatabaseExperimental.ProduceArtifact(key) : AssetDatabaseExperimental.LookupArtifact(key);
            if (!artifact.isValid || !AssetDatabaseExperimental.GetArtifactPaths(artifact, out var paths)) return false;
            for (var i = 0; i < paths.Length; i++)
                if (paths[i].EndsWith("." + RegistrationArtifact, StringComparison.Ordinal)) return true;
            return false;
        }
    }

    internal sealed class HierarchyDecorationSceneDependency : AssetPostprocessor
    {
        void OnPreprocessAsset()
        {
            if (!assetPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) return;
            context.DependsOnCustomDependency(HierarchyDecorationBuildDependency.Name);
            File.WriteAllText(context.GetOutputArtifactFilePath(HierarchyDecorationBuildDependency.RegistrationArtifact), "1");
        }
    }

    internal sealed class HierarchyDecorationBuildPreparation : BuildPlayerProcessor
    {
        public override int callbackOrder => int.MaxValue;

        public override void PrepareForBuild(BuildPlayerContext buildPlayerContext)
            => HierarchyDecorationBuildDependency.PrepareScenes(buildPlayerContext.BuildPlayerOptions.scenes);
    }
}
