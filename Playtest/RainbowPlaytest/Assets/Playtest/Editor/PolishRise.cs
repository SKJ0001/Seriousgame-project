using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rainbow.Playtest
{
    public static class PolishRise
    {
        const string Data = "Assets/Playtest/Data/Salvage/";
        [MenuItem("Playtest/Polish/P4 Apply Underwater Rise")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first");
            var flow = UnityEngine.Object.FindAnyObjectByType<BottleFlow>();
            var settings = new SerializedObject(flow);
            settings.FindProperty("riseSeconds").floatValue = 7;
            settings.FindProperty("submergedOffset").vector3Value = new Vector3(0, -1.2f, 0);
            settings.FindProperty("surfaceSound").objectReferenceValue = Splash();
            settings.ApplyModifiedPropertiesWithoutUndo();
            string path = Data + "SurfaceRipple.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(Shader.Find("Rainbow/Playtest/WorldTextSurface")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetFloat("_WordId", 2); mat.SetFloat("_GlyphSize", 0.04f);
            mat.SetFloat("_Cull", 0); mat.SetFloat("_ZWrite", 0); mat.renderQueue = 3001; EditorUtility.SetDirty(mat);
            foreach (var item in flow.items)
            {
                item.surfaceRings = new LineRenderer[2];
                for (int eye = 0; eye < 2; eye++)
                {
                    string name = eye == 0 ? "Surface Ripple Real" : "Surface Ripple Text";
                    var child = item.transform.Find(name);
                    if (!child) { child = new GameObject(name, typeof(LineRenderer)).transform; child.SetParent(item.transform, false); }
                    child.gameObject.layer = eye == 0 ? 30 : 31;
                    var ring = child.GetComponent<LineRenderer>(); ring.sharedMaterial = mat;
                    ring.positionCount = 32; ring.loop = true; ring.useWorldSpace = true;
                    ring.startWidth = ring.endWidth = 0.018f; ring.enabled = false;
                    ring.shadowCastingMode = ShadowCastingMode.Off; ring.receiveShadows = false;
                    item.surfaceRings[eye] = ring;
                }
                EditorUtility.SetDirty(item);
            }
            PolishEyes.Validate();
            EditorSceneManager.MarkSceneDirty(flow.gameObject.scene); EditorSceneManager.SaveScene(flow.gameObject.scene); AssetDatabase.SaveAssets();
        }
        static AudioClip Splash()
        {
            string path = Data + "SurfaceSplash.wav";
            if (!File.Exists(path))
            {
                const int rate = 22050, count = 9922;
                using var writer = new BinaryWriter(File.Create(path));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                var random = new System.Random(4); float filtered = 0;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)rate;
                    filtered = Mathf.Lerp(filtered, (float)random.NextDouble() * 2 - 1, 0.18f);
                    float noise = filtered * Mathf.Exp(-8 * t) * 0.24f;
                    float bubble = Mathf.Sin(2 * Mathf.PI * (620 * t - 380 * t * t)) * Mathf.Exp(-18 * t) * 0.04f;
                    writer.Write((short)((noise + bubble) * Mathf.Clamp01(t / 0.008f) * short.MaxValue));
                }
            }
            AssetDatabase.ImportAsset(path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path); var settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = 0.5f; importer.defaultSampleSettings = settings; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
