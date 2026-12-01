using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rainbow.Playtest
{
    public static class M4AtlasSetup
    {
        const string Root = "Assets/Playtest/";
        const string Data = Root + "Data/M4/";
        [Serializable] class Entry { public string alien = "", earth = ""; }
        [Serializable] class WordMap { public Entry sea = new(); public Entry[] entries = Array.Empty<Entry>(); }

        [MenuItem("Playtest/Build M4 Atlas Connections")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var importer = (TextureImporter)AssetImporter.GetAtPath(Data + "hangul_atlas.png");
            var source = (TextureImporter)AssetImporter.GetAtPath("Assets/RainbowArt/RightEye/hangul_atlas.png");
            var settings = new TextureImporterSettings(); source.ReadTextureSettings(settings);
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Data + "hangul_atlas.png");
            var parts = File.ReadAllText(Data + "hangul_atlas_chars.txt").Normalize().Split('|');
            string glyphs = " " + parts[0];
            var map = JsonUtility.FromJson<WordMap>(File.ReadAllText(Data + "word_map.json"));
            Texture2D World(bool earth) {
                var bytes = new byte[1024];
                Row(bytes, 1, earth ? map.sea.earth : map.sea.alien, glyphs);
                for (int i = 0; i < map.entries.Length; i++) Row(bytes, i + 3, earth ? map.entries[i].earth : map.entries[i].alien, glyphs);
                return Save("world_word_table" + (earth ? "_earth" : ""), bytes);
            }
            Texture2D Inspect(bool earth) {
                var bytes = new byte[1024]; Row(bytes, 3, earth ? "병" : "", glyphs);
                return Save("inspect_word_table" + (earth ? "_earth" : ""), bytes);
            }
            var worldDefault = World(false); var worldEarth = World(true);
            var inspectDefault = Inspect(false); var inspectEarth = Inspect(true);
            foreach (string sceneName in new[] { "M0_Inspect", "Playtest" }) {
                var scene = EditorSceneManager.OpenScene(Root + "Scenes/" + sceneName + ".unity");
                foreach (var root in scene.GetRootGameObjects()) {
                    foreach (var world in root.GetComponentsInChildren<WorldView>(true)) {
                        world.atlas = atlas; world.wordTable = worldDefault; world.wordTableEarth = worldEarth;
                        world.poolStart = glyphs.Length; world.poolCount = parts[1].Length; EditorUtility.SetDirty(world);
                    }
                    foreach (var inspect in root.GetComponentsInChildren<InspectView>(true)) {
                        inspect.atlas = atlas; inspect.wordTable = inspectDefault; inspect.wordTableEarth = inspectEarth;
                        inspect.poolStart = glyphs.Length; inspect.poolCount = parts[1].Length; EditorUtility.SetDirty(inspect);
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }
        static void Row(byte[] bytes, int row, string word, string glyphs) {
            word = (word ?? "").Normalize();
            for (int i = 0; i < word.Length; i++) {
                int id = glyphs.IndexOf(word[i]);
                if (id < 1 || id > 255) throw new InvalidOperationException("Missing glyph: " + word[i]);
                bytes[row * 32 + i] = (byte)id;
            }
            bytes[row * 32 + 31] = (byte)word.Length;
        }
        static Texture2D Save(string name, byte[] bytes) {
            string path = Data + name + ".asset";
            var table = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!table) { table = new Texture2D(32, 32, TextureFormat.R8, false, true); AssetDatabase.CreateAsset(table, path); }
            table.LoadRawTextureData(bytes); table.filterMode = FilterMode.Point; table.wrapMode = TextureWrapMode.Clamp;
            table.Apply(); EditorUtility.SetDirty(table); return table;
        }
    }
}
