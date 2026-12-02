using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rainbow.Playtest
{
    public static class PolishBudget
    {
        const string Root = "Assets/Playtest/Data/Budget/";
        [MenuItem("Playtest/Polish/P2 Apply Budget")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first");
            Directory.CreateDirectory(Root); AssetDatabase.Refresh();
            var world = UnityEngine.Object.FindAnyObjectByType<WorldView>();
            if (!world.GetComponent<PerformanceBudget>()) world.gameObject.AddComponent<PerformanceBudget>();
            foreach (var inspect in UnityEngine.Object.FindObjectsByType<InspectView>(FindObjectsInactive.Include))
            { inspect.width = 852; inspect.height = 480; EditorUtility.SetDirty(inspect); }
            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            { light.shadows = LightShadows.None; light.enabled = light.name == "Sun"; EditorUtility.SetDirty(light); }
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    var source = mats[i]; Material copy = null;
                    foreach (var property in source.GetTexturePropertyNames())
                    {
                        var tex = source.GetTexture(property); if (!tex || Mathf.Max(tex.width, tex.height) <= 512) continue;
                        var srcPath = AssetDatabase.GetAssetPath(tex);
                        if (string.IsNullOrEmpty(srcPath) || !(AssetImporter.GetAtPath(srcPath) is TextureImporter)) continue;
                        string texPath = Root + Path.GetFileName(srcPath);
                        if (!File.Exists(texPath)) AssetDatabase.CopyAsset(srcPath, texPath);
                        var importer = (TextureImporter)AssetImporter.GetAtPath(texPath); importer.maxTextureSize = 512; importer.SaveAndReimport();
                        if (!copy)
                        {
                            string matPath = Root + source.name + ".mat";
                            copy = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                            if (!copy) { copy = new Material(source); AssetDatabase.CreateAsset(copy, matPath); }
                        }
                        copy.SetTexture(property, AssetDatabase.LoadAssetAtPath<Texture2D>(texPath)); EditorUtility.SetDirty(copy);
                    }
                    if (copy) mats[i] = copy;
                }
                r.sharedMaterials = mats; EditorUtility.SetDirty(r);
            }
            foreach (var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                var mesh = filter.sharedMesh; if (!mesh || mesh.triangles.Length <= 3000) continue;
                string path = Root + mesh.name + "_Low.asset";
                var low = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!low) { low = Simplify(mesh); AssetDatabase.CreateAsset(low, path); }
                filter.sharedMesh = low; EditorUtility.SetDirty(filter);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[]{"Assets/Playtest"}))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as AudioImporter;
                if (!importer) continue;
                var settings = importer.defaultSampleSettings; settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.5f; importer.defaultSampleSettings = settings; importer.SaveAndReimport();
            }
            EditorSceneManager.MarkSceneDirty(world.gameObject.scene); EditorSceneManager.SaveScene(world.gameObject.scene);
            AssetDatabase.SaveAssets();
        }
        static Mesh Simplify(Mesh source)
        {
            // Quantize shared positions together, preserving UV seams and submeshes. Never drop a non-degenerate face.
            var vertices = source.vertices; var b = source.bounds;
            for (int cells = 128; cells >= 4; cells--)
            {
                var snapped = vertices.Select(v => new Vector3(Snap(v.x,b.min.x,b.size.x,cells), Snap(v.y,b.min.y,b.size.y,cells), Snap(v.z,b.min.z,b.size.z,cells))).ToArray();
                var faces = new List<int[]>(); int count = 0;
                for (int sub = 0; sub < source.subMeshCount; sub++)
                {
                    var indices = source.GetTriangles(sub); var result = new List<int>();
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        int a=indices[i], c=indices[i+1], d=indices[i+2];
                        if (Vector3.Cross(snapped[c]-snapped[a],snapped[d]-snapped[a]).sqrMagnitude < 1e-14f) continue;
                        result.Add(a); result.Add(c); result.Add(d);
                    }
                    faces.Add(result.ToArray()); count += result.Count / 3;
                }
                if (count > 1000) continue;
                var mesh = UnityEngine.Object.Instantiate(source); mesh.name = source.name + "_Low"; mesh.vertices = snapped;
                for (int i = 0; i < faces.Count; i++) mesh.SetTriangles(faces[i], i);
                mesh.RecalculateBounds(); return mesh;
            }
            throw new InvalidOperationException("Cannot meet mesh budget: " + source.name);
        }
        static float Snap(float v,float min,float size,int cells) => size < 0.00001f ? v : min + Mathf.Round((v-min)/size*cells)/cells*size;
    }
}
