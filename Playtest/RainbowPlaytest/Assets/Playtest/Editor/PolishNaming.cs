using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Rainbow.Playtest
{
    public static class PolishNaming
    {
        [Serializable] class Entry { public string[] namingCandidates; }
        [Serializable] class Map { public Entry[] entries; }
        [MenuItem("Playtest/Polish/P6 Apply Naming")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first");
            M4AtlasSetup.Build();
            var flow = UnityEngine.Object.FindAnyObjectByType<BottleFlow>();
            var map = JsonUtility.FromJson<Map>(flow.journal.wordMap.text);
            int[] rows = {9,10,11,13,14};
            for (int i = 0; i < flow.items.Length; i++)
            {
                var item = flow.items[i]; item.wordRow = rows[i]; item.namingCandidates = map.entries[rows[i]-3].namingCandidates;
                if (item.namingCandidates == null || item.namingCandidates.Length != 3) throw new InvalidOperationException("Three names required: " + item.name);
                EditorUtility.SetDirty(item);
            }
            EditorSceneManager.MarkSceneDirty(flow.gameObject.scene); EditorSceneManager.SaveScene(flow.gameObject.scene); AssetDatabase.SaveAssets();
        }
    }
}
