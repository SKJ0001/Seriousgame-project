using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rainbow.Playtest
{
    public static class ExhibitionSetup
    {
        public const string ScenePath = "Assets/Playtest/Scenes/Playtest.unity";
        [MenuItem("Playtest/Build M-OPS Connections")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var session = Object.FindAnyObjectByType<ExhibitionSession>();
            if (!session) session = new GameObject("Exhibition Session").AddComponent<ExhibitionSession>();
            session.flow = Object.FindAnyObjectByType<BottleFlow>();
            session.openingText = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Playtest/Data/OpeningText.txt");
            EditorUtility.SetDirty(session);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = false;
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Playtest/Build Exhibition Mac")]
        public static void BuildMac()
        {
            Build();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath }, locationPathName = "Builds/RainbowPlaytest.app",
                target = BuildTarget.StandaloneOSX, options = BuildOptions.None
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("Mac build failed: " + report.summary.result);
        }
    }
}
