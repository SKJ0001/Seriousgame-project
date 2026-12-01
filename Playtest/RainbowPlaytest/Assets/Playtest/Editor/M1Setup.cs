using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Rainbow.Playtest
{
    public static class M1Setup
    {
        const string Root = "Assets/Playtest/";
        const string Eye = "Assets/RainbowArt/RightEye/";
        [Serializable] struct Entry { public string match, alien, earth; }
        [Serializable] struct WordMap { public Entry sea; public Entry[] entries; }

        [MenuItem("Playtest/Build M1 Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before building.");
            // Open the source for reading, then save only to the Playtest destination.
            var scene = EditorSceneManager.OpenScene("Assets/RainbowArt/Scenes/World.unity");
            EditorSceneManager.SaveScene(scene, Root + "Scenes/Playtest.unity");
            foreach (var root in scene.GetRootGameObjects())
                if (PrefabUtility.IsPartOfPrefabInstance(root))
                    PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>())
                    if (PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                        PrefabUtility.UnpackPrefabInstance(t.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var map = JsonUtility.FromJson<WordMap>(File.ReadAllText(Eye + "word_map.json"));
            var chars = File.ReadAllText(Eye + "hangul_atlas_chars.txt").Normalize().Split('|');
            string glyphs = " " + chars[0] + chars[1];
            var table = Table(map, glyphs, false);
            var earthTable = Table(map, glyphs, true);
            if (!AssetDatabase.IsValidFolder(Root + "Materials")) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Materials");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "Shaders/WorldTextSurface.shader");
            var props = GameObject.Find("Props").transform;
            var renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>();
            var copies = new GameObject("Text World").transform;
            int seed = 0;
            foreach (var r in renderers)
            {
                r.gameObject.layer = 30;
                if (r.transform.root.name == "SkyDome") continue;
                bool sea = r.sharedMaterials.Any(m => m && m.shader.name == "Rainbow/OilFlipbook");
                var owner = r.transform;
                while (owner.parent && owner.parent != props && owner.parent.name != "Sea") owner = owner.parent;
                int index = Array.FindIndex(map.entries, e => owner.name.StartsWith(e.match, StringComparison.Ordinal));
                int id = sea ? 1 : index < 0 ? 2 : index + 3;
                var bounds = owner.GetComponentsInChildren<Renderer>().Select(x => x.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                float size = sea ? 0.3f : Mathf.Clamp(0.035f * Mathf.Pow(bounds.extents.magnitude, 1.5f), index < 0 || string.IsNullOrEmpty(map.entries[index].alien) ? 0.07f : 0.035f, 1.4f);
                string path = Root + "Materials/Text_" + (sea ? "Sea" : seed.ToString()) + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                mat.shader = shader;
                mat.SetFloat("_WordId", id); mat.SetFloat("_GlyphSize", size); mat.SetFloat("_Seed", seed++);
                EditorUtility.SetDirty(mat);
                var copy = new GameObject(r.name + "_Text"); copy.layer = 31;
                copy.transform.SetParent(copies);
                copy.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                copy.transform.localScale = r.transform.lossyScale;
                copy.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                var renderer = copy.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            var cam = Camera.main;
            var rig = new GameObject("View Rig");
            rig.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
            cam.transform.SetParent(rig.transform, true); cam.cullingMask = 1 << 30;
            var text = new GameObject("Text Camera").AddComponent<Camera>();
            text.CopyFrom(cam); text.transform.SetParent(rig.transform, false);
            text.transform.localPosition = Vector3.zero; text.transform.localRotation = Quaternion.identity;
            text.cullingMask = 1 << 31;
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            int plain = Array.FindIndex(pipeline.rendererDataList.ToArray(), r => r && r.name == "Default_Renderer");
            if (plain < 0) throw new InvalidOperationException("Default_Renderer missing");
            text.gameObject.AddComponent<UniversalAdditionalCameraData>().SetRenderer(plain);
            var canvas = new GameObject("Split View", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var view = rig.AddComponent<WorldView>();
            view.camReal = cam; view.camText = text;
            view.leftImage = Half(canvas.transform, "Left Real", 0);
            view.rightImage = Half(canvas.transform, "Right Text", 0.5f);
            view.sky = GameObject.Find("SkyDome").transform;
            view.atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Eye + "hangul_atlas.png");
            view.wordTableEarth = earthTable;
            var lens = rig.AddComponent<LensController>();
            lens.world = view;
            lens.blurShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "Shaders/LensBlur.shader");
            view.wordTable = table; view.poolStart = 1 + chars[0].Length; view.poolCount = chars[1].Length;
            rig.AddComponent<WorldPointer>().view = cam;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        static RawImage Half(Transform parent, string name, float x)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(parent, false);
            image.rectTransform.anchorMin = new Vector2(x, 0);
            image.rectTransform.anchorMax = new Vector2(x + 0.5f, 1);
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.uvRect = new Rect(x, 0, 0.5f, 1); image.raycastTarget = false;
            return image;
        }

        static Texture2D Table(WordMap map, string glyphs, bool earth)
        {
            string path = Root + "Data/world_word_table" + (earth ? "_earth" : "") + ".asset";
            var table = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!table)
            {
                // IDs and lengths are numeric bytes: never import these tables as sRGB.
                table = new Texture2D(32, 32, TextureFormat.R8, false, true);
                AssetDatabase.CreateAsset(table, path);
            }
            var bytes = new byte[32 * 32];
            void Row(int id, string word)
            {
                word = (word ?? "").Normalize();
                if (word.Length > 30) throw new InvalidOperationException("Word exceeds atlas row");
                for (int i = 0; i < word.Length; i++)
                {
                    int glyph = glyphs.IndexOf(word[i]);
                    if (glyph < 0) throw new InvalidOperationException("Missing glyph: " + word[i]);
                    bytes[id * 32 + i] = (byte)glyph;
                }
                bytes[id * 32 + 31] = (byte)word.Length;
            }
            Row(1, earth ? map.sea.earth : map.sea.alien);
            for (int i = 0; i < map.entries.Length; i++) Row(i + 3, earth ? map.entries[i].earth : map.entries[i].alien);
            table.LoadRawTextureData(bytes); table.filterMode = FilterMode.Point; table.wrapMode = TextureWrapMode.Clamp; table.Apply();
            EditorUtility.SetDirty(table);
            return table;
        }
    }
}
