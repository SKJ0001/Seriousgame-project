using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Rainbow.Playtest
{
    public static class M3Setup
    {
        const string Root = "Assets/Playtest/";
        [MenuItem("Playtest/Build M3 Bottle Flow")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before building.");
            var scene = EditorSceneManager.OpenScene(Root + "Scenes/Playtest.unity");
            var world = UnityEngine.Object.FindAnyObjectByType<WorldView>();
            var lens = world.GetComponent<LensController>();
            var existing = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "M3 Bottle Flow");
            if (existing) UnityEngine.Object.DestroyImmediate(existing);
            var root = new GameObject("M3 Bottle Flow");
            var overlay = new GameObject("M3 Inspect Overlay"); overlay.transform.SetParent(root.transform);
            var source = EditorSceneManager.OpenScene(Root + "Scenes/M0_Inspect.unity", OpenSceneMode.Additive);
            foreach (var obj in source.GetRootGameObjects())
            {
                SceneManager.MoveGameObjectToScene(obj, scene);
                obj.transform.SetParent(overlay.transform, false);
                foreach (var old in obj.GetComponentsInChildren<LensController>(true)) UnityEngine.Object.DestroyImmediate(old);
                foreach (var audio in obj.GetComponentsInChildren<AudioListener>(true)) audio.enabled = false;
                foreach (var light in obj.GetComponentsInChildren<Light>(true)) light.enabled = false;
                foreach (var volume in obj.GetComponentsInChildren<Volume>(true)) volume.enabled = false;
            }
            EditorSceneManager.CloseScene(source, true);
            SceneManager.SetActiveScene(scene);
            overlay.transform.position = new Vector3(10000, 0, 0);
            var inspect = overlay.GetComponentInChildren<InspectView>(true);
            inspect.overlay = true; inspect.style = InspectView.Style.A;
            inspect.leftImage.canvas.sortingOrder = 10;
            lens.inspect = inspect;
            overlay.SetActive(false);

            // Existing decorative bottles remain decoration; only this copy has an interaction collider.
            var bottleSource = GameObject.Find("Props").GetComponentsInChildren<Transform>(true).First(t => t.name == "Bottle3");
            var textSource = GameObject.Find("Text World").GetComponentsInChildren<Transform>(true).First(t => t.name == "Bottle3_Text");
            var bottle = new GameObject("M3 Bottle"); bottle.transform.SetParent(root.transform);
            bottle.transform.position = new Vector3(-1.4f, 0.3f, -5.2f); bottle.layer = 30;
            var real = UnityEngine.Object.Instantiate(bottleSource.gameObject, bottle.transform);
            var text = UnityEngine.Object.Instantiate(textSource.gameObject, bottle.transform);
            foreach (var copiedBob in real.GetComponentsInChildren<SurfaceBob>(true)) UnityEngine.Object.DestroyImmediate(copiedBob);
            real.name = "Floating Real"; text.name = "Floating Text";
            real.transform.localPosition = text.transform.localPosition = Vector3.zero;
            real.transform.rotation = text.transform.rotation = bottleSource.rotation;
            real.transform.localScale = text.transform.localScale = Vector3.one * 2.5f;
            var collider = bottle.AddComponent<BoxCollider>();
            var bounds = real.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a,b) => { a.Encapsulate(b); return a; });
            collider.center = bottle.transform.InverseTransformPoint(bounds.center);
            collider.size = bounds.size + Vector3.one * 0.18f;

            var hookObject = new GameObject("Temporary Hook"); hookObject.transform.SetParent(root.transform); hookObject.layer = 30;
            var hook = hookObject.AddComponent<LineRenderer>();
            string materialPath = Root + "Materials/Hook.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(material, materialPath); }
            material.SetColor("_BaseColor", new Color(0.7f, 0.75f, 0.8f));
            hook.sharedMaterial = material; hook.startWidth = hook.endWidth = 0.025f; hook.useWorldSpace = true;
            hook.shadowCastingMode = ShadowCastingMode.Off;
            // The temporary metal hook is visible to both eyes.
            hookObject.layer = 0;
            world.camReal.cullingMask |= 1; world.camText.cullingMask |= 1;

            bottle.AddComponent<SurfaceBob>().enabled = false;
            var flow = bottle.AddComponent<BottleFlow>();
            flow.world = world; flow.pointer = world.GetComponent<WorldPointer>(); flow.lens = lens;
            flow.inspect = inspect; flow.inspectRoot = overlay; flow.realBottle = real; flow.textBottle = text;
            flow.hitBox = collider; flow.hook = hook;
            var serialized = new SerializedObject(flow);
            serialized.FindProperty("surfaceSound").objectReferenceValue = Tone("BottleSurface", 0.6f, 440);
            serialized.FindProperty("hookSound").objectReferenceValue = Tone("HookPull", 1.3f, 180);
            serialized.FindProperty("slotIcon").objectReferenceValue = Icon();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var textWorld = GameObject.Find("Text World").transform;
            foreach (var prop in GameObject.Find("Props").GetComponentsInChildren<Transform>(true))
            {
                if (!(prop.name.StartsWith("Bottle") || prop.name.StartsWith("Buoy") || prop.name.StartsWith("Crate"))) continue;
                var twin = textWorld.Find(prop.name + "_Text");
                if (!twin) continue;
                var bob = prop.GetComponent<SurfaceBob>();
                if (!bob) bob = prop.gameObject.AddComponent<SurfaceBob>();
                bob.textTwin = twin;
            }
            EditorUtility.SetDirty(lens);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }

        static AudioClip Tone(string name, float seconds, float hz)
        {
            string path = Root + "Data/" + name + ".wav";
            if (!File.Exists(path))
            {
                const int rate = 44100;
                int count = (int)(rate * seconds);
                using var writer = new BinaryWriter(File.Create(path));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)rate;
                    float envelope = Mathf.Sin(Mathf.PI * i / count) * 0.12f;
                    writer.Write((short)(Mathf.Sin(2 * Mathf.PI * (hz * t + 80 * t * t)) * envelope * short.MaxValue));
                }
            }
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        static Texture2D Icon()
        {
            string path = Root + "Data/HandBottle.asset";
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (icon) return icon;
            icon = new Texture2D(48, 48, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color[48 * 48];
            for (int y = 5; y < 44; y++) for (int x = 0; x < 48; x++)
            {
                int half = y > 34 ? 5 : y > 29 ? 8 : 11;
                if (Mathf.Abs(x - 24) <= half) pixels[y * 48 + x] = y > 38 ? new Color(0.8f,0.6f,0.8f) : y > 14 && y < 27 ? new Color(0.7f,0.7f,0.5f) : new Color(0.4f,0.8f,0.8f);
            }
            icon.SetPixels(pixels); icon.Apply(); AssetDatabase.CreateAsset(icon, path); return icon;
        }
    }
}
