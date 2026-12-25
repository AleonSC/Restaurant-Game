using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ManagerOnDuty.EditorTools
{
    /// <summary>Opens the restaurant when the project opens, and adds a one-click build.</summary>
    static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Restaurant.unity";

        [InitializeOnLoadMethod]
        static void OpenSceneOnce()
        {
            if (Application.isBatchMode || SessionState.GetBool("ManagerOnDuty.Opened", false)) return;
            SessionState.SetBool("ManagerOnDuty.Opened", true);
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path) && File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            };
        }

        [MenuItem("Manager on Duty/Edit names and looks", priority = 0)]
        static void EditConfig() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Resources/GameConfig.asset");

        [MenuItem("Manager on Duty/Clear saved progress", priority = 1)]
        static void ClearSave() => PlayerPrefs.DeleteAll();

        /// <summary>For testing: the next Play starts on the day of the surprise, from the top.</summary>
        [MenuItem("Manager on Duty/Skip to the surprise", priority = 2)]
        static void SkipToSurprise() { PlayerPrefs.SetInt("day", Forest.PortalDay); PlayerPrefs.SetInt("forest", 0); PlayerPrefs.Save(); }

        [MenuItem("Manager on Duty/Build the game", priority = 20)]
        static void Build()
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            string ext = target == BuildTarget.StandaloneWindows64 ? ".exe" : target == BuildTarget.StandaloneOSX ? ".app" : "";
            string path = $"Builds/{target}/Manager on Duty{ext}";
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, target, BuildOptions.None);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
        }
    }

    /// <summary>Import settings for the Blender models and icons, so re-exporting from Blender just works.</summary>
    class ModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/Models/")) return;
            var m = (ModelImporter)assetImporter; bool person = assetPath.EndsWith("Person.fbx") || assetPath.EndsWith("Elf.fbx");
            m.importCameras = m.importLights = false;
            m.animationType = person ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None; m.importAnimation = person;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Icons/")) return;
            var t = (TextureImporter)assetImporter; t.alphaIsTransparency = true; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
