using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rainbow.Playtest
{
    public static class M0Setup
    {
        const string ScenePath = "Assets/Playtest/Scenes/M0_Inspect.unity";
        const string ScriptPath = "Assets/Playtest/Scripts/InspectView.cs";

        [MenuItem("Playtest/Build M0 Inspect Scene")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Playtest/Scenes"))
                AssetDatabase.CreateFolder("Assets/Playtest", "Scenes");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                AssetDatabase.CopyAsset("Assets/RainbowArt/Scenes/Inspect.unity", ScenePath);

            var scene = EditorSceneManager.OpenScene(ScenePath);
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(ScriptPath);
            foreach (var root in scene.GetRootGameObjects())
            foreach (var original in root.GetComponentsInChildren<global::InspectView>(true))
            {
                // Replacing only the script preserves the scene's serialized art references.
                var serialized = new SerializedObject(original);
                serialized.FindProperty("m_Script").objectReferenceValue = script;
                serialized.ApplyModifiedProperties();
            }
            foreach (var root in scene.GetRootGameObjects())
            foreach (var view in root.GetComponentsInChildren<InspectView>(true))
            {
                view.wordTable = CopyLinearTable("inspect_word_table");
                view.wordTableEarth = CopyLinearTable("inspect_word_table_earth");
                var lens = view.GetComponent<LensController>();
                if (!lens) lens = view.gameObject.AddComponent<LensController>();
                lens.inspect = view;
                lens.blurShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Playtest/Shaders/LensBlur.shader");
                EditorUtility.SetDirty(lens);
                EditorUtility.SetDirty(view);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        static Texture2D CopyLinearTable(string name)
        {
            const string folder = "Assets/Playtest/Data";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/Playtest", "Data");
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RainbowArt/Inspect/" + name + ".asset");
            var path = folder + "/" + name + ".asset";
            var table = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (table == null)
            {
                // Glyph IDs are bytes, not colors: sRGB conversion rounds short word lengths to zero.
                table = new Texture2D(source.width, source.height, TextureFormat.R8, false, true);
                table.name = name;
                AssetDatabase.CreateAsset(table, path);
            }
            table.LoadRawTextureData(source.GetRawTextureData<byte>());
            table.filterMode = FilterMode.Point;
            table.wrapMode = TextureWrapMode.Clamp;
            table.Apply();
            EditorUtility.SetDirty(table);
            return table;
        }
    }
}
