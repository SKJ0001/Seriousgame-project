using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rainbow.Playtest
{
    public static class M2Setup
    {
        [MenuItem("Playtest/Build M2 Lens Connections")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play before building.");
            foreach (var name in new[] { "M0_Inspect", "Playtest" })
            {
                var scene = EditorSceneManager.OpenScene("Assets/Playtest/Scenes/" + name + ".unity");
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var view in root.GetComponentsInChildren<WorldView>(true))
                    {
                        var lens = Connect(view.gameObject);
                        lens.world = view;
                        view.wordTableEarth = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Playtest/Data/world_word_table_earth.asset");
                    }
                    foreach (var view in root.GetComponentsInChildren<InspectView>(true))
                    {
                        var world = UnityEngine.Object.FindAnyObjectByType<WorldView>();
                        if (view.overlay && world) Connect(world.gameObject).inspect = view;
                        else Connect(view.gameObject).inspect = view;
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        static LensController Connect(GameObject owner)
        {
            var lens = owner.GetComponent<LensController>();
            if (!lens) lens = owner.AddComponent<LensController>();
            lens.blurShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Playtest/Shaders/LensBlur.shader");
            return lens;
        }
    }
}
