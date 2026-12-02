using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rainbow.Playtest
{
    public static class PolishWaves
    {
        [MenuItem("Playtest/Polish/P5 Match Sea Waves")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first");
            var world = UnityEngine.Object.FindAnyObjectByType<WorldView>();
            var sync = world.GetComponent<SeaWaveSync>();
            if (!sync) sync = world.gameObject.AddComponent<SeaWaveSync>();
            sync.realSea = AssetDatabase.LoadAssetAtPath<Material>("Assets/Playtest/Data/Budget/M_OilFlipbook.mat");
            sync.textSea = AssetDatabase.LoadAssetAtPath<Material>("Assets/Playtest/Materials/Text_Sea.mat");
            sync.Sync(); EditorUtility.SetDirty(sync); EditorUtility.SetDirty(sync.textSea);
            EditorSceneManager.MarkSceneDirty(world.gameObject.scene); EditorSceneManager.SaveScene(world.gameObject.scene); AssetDatabase.SaveAssets();
        }
    }
}
