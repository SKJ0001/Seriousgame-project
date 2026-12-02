using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rainbow.Playtest
{
    public static class PolishSalvage
    {
        const string Data = "Assets/Playtest/Data/Salvage/";
        [MenuItem("Playtest/Polish/P3 Apply Salvage Stages")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first");
            Directory.CreateDirectory(Data); AssetDatabase.Refresh();
            var flow = UnityEngine.Object.FindAnyObjectByType<BottleFlow>();
            var pivot = flow.inspect.pivot;
            var bottleInspect = pivot.Find("P3 Bottle Inspect");
            if (!bottleInspect)
            {
                var children = pivot.Cast<Transform>().ToArray();
                bottleInspect = new GameObject("P3 Bottle Inspect").transform; bottleInspect.SetParent(pivot, false);
                foreach (var child in children) child.SetParent(bottleInspect, false);
            }
            var bottle = flow.GetComponent<SalvageItem>();
            if (!bottle) bottle = flow.gameObject.AddComponent<SalvageItem>();
            Configure(bottle, flow, 0, 9, flow.realBottle, flow.textBottle, bottleInspect.gameObject, flow.SlotIcon);
            var buoy = Existing(flow, "Buoy", 1, 10, new Vector3(-1.35f, 0.28f, -5.7f), 1.25f);
            var crate = Existing(flow, "Crate", 1, 11, new Vector3(1.35f, 0.28f, -5.7f), 1.15f);
            var photo = Placeholder(flow, "FamilyPhoto", 3, new Vector3(-1.35f, 0.22f, -5.4f));
            var arm = Placeholder(flow, "Arm", 4, new Vector3(1.35f, 0.24f, -5.4f));
            flow.items = new[] { bottle, buoy, crate, photo, arm };
            foreach (var bob in UnityEngine.Object.FindObjectsByType<SurfaceBob>(FindObjectsInactive.Include))
            {
                var serialized = new SerializedObject(bob);
                serialized.FindProperty("amplitude").floatValue = 0.09f;
                serialized.FindProperty("tiltDegrees").floatValue = 5f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(flow);
            PolishEyes.Validate();
            EditorSceneManager.MarkSceneDirty(flow.gameObject.scene); EditorSceneManager.SaveScene(flow.gameObject.scene); AssetDatabase.SaveAssets();
        }

        static SalvageItem Existing(BottleFlow flow, string name, int stage, int row, Vector3 position, float scale)
        {
            var item = FindOrCreate(flow, name, position);
            if (!item.realModel)
            {
                var source = GameObject.Find("Props").GetComponentsInChildren<Transform>(true).First(t => t.name == name);
                var real = UnityEngine.Object.Instantiate(source.gameObject, item.transform);
                real.name = "Real"; real.transform.localPosition = Vector3.zero;
                real.transform.localRotation = source.rotation; real.transform.localScale *= scale;
                foreach (var bob in real.GetComponentsInChildren<SurfaceBob>(true)) UnityEngine.Object.DestroyImmediate(bob);
                foreach (var collider in real.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
                item.realModel = real;
                item.textModel = UnityEngine.Object.Instantiate(real, item.transform); item.textModel.name = "Text";
            }
            Configure(item, flow, stage, row, item.realModel, item.textModel, InspectCopy(flow, item, row), Icon(name));
            return item;
        }

        static SalvageItem Placeholder(BottleFlow flow, string name, int index, Vector3 position)
        {
            var item = FindOrCreate(flow, name, position);
            if (!item.realModel)
            {
                var real = new GameObject("Real"); real.transform.SetParent(item.transform, false);
                var pale = Material("Pale", new Color(0.62f, 0.72f, 0.69f));
                var wood = Material("Frame", new Color(0.3f, 0.2f, 0.3f));
                if (name == "FamilyPhoto")
                {
                    Part(real.transform, "Picture", new Vector3(0, 0, 0), new Vector3(0.55f, 0.035f, 0.4f), Material("Picture", new Color(0.16f, 0.18f, 0.24f)));
                    Part(real.transform, "Top", new Vector3(0, 0.035f, 0.23f), new Vector3(0.65f, 0.065f, 0.07f), wood);
                    Part(real.transform, "Bottom", new Vector3(0, 0.035f, -0.23f), new Vector3(0.65f, 0.065f, 0.07f), wood);
                    foreach (float x in new[] { -0.29f, 0.29f }) Part(real.transform, "Side", new Vector3(x, 0.035f, 0), new Vector3(0.07f, 0.065f, 0.4f), wood);
                    // P7 replaces this block-in with the final low-resolution family image.
                    foreach (float x in new[] { -0.16f, 0f, 0.16f })
                    {
                        Part(real.transform, "Figure", new Vector3(x, 0.025f, -0.04f), new Vector3(0.09f, 0.02f, 0.19f), pale);
                        Part(real.transform, "Head", new Vector3(x, 0.025f, 0.09f), new Vector3(0.07f, 0.02f, 0.07f), wood);
                    }
                }
                else
                {
                    Part(real.transform, "Forearm", new Vector3(0, 0, -0.13f), new Vector3(0.14f, 0.13f, 0.52f), pale);
                    Part(real.transform, "Palm", new Vector3(0, 0, 0.2f), new Vector3(0.22f, 0.09f, 0.18f), pale);
                    for (int i = 0; i < 4; i++)
                    {
                        var finger = Part(real.transform, "Finger", new Vector3(-0.082f + 0.055f * i, -0.01f, 0.36f), new Vector3(0.035f, 0.055f, 0.17f - 0.02f * Mathf.Abs(1-i)), pale);
                        finger.localRotation = Quaternion.Euler(0, (i - 1.5f) * 9, (i - 1.5f) * 4);
                    }
                    var thumb = Part(real.transform, "Thumb", new Vector3(-0.15f, 0, 0.22f), new Vector3(0.07f, 0.06f, 0.14f), pale);
                    thumb.localRotation = Quaternion.Euler(0, -35, 0);
                }
                item.realModel = real; item.textModel = UnityEngine.Object.Instantiate(real, item.transform); item.textModel.name = "Text";
            }
            // New word rows remain unknown until P6's approved atlas regeneration.
            Configure(item, flow, 2, index + 10, item.realModel, item.textModel, InspectCopy(flow, item, index + 10), Icon(name));
            return item;
        }

        static SalvageItem FindOrCreate(BottleFlow flow, string name, Vector3 position)
        {
            var parent = flow.transform.parent;
            var root = parent.Find("P3 " + name);
            if (!root) { root = new GameObject("P3 " + name, typeof(SurfaceBob), typeof(SalvageItem)).transform; root.SetParent(parent, false); }
            root.position = position; root.gameObject.layer = 30;
            root.GetComponent<SurfaceBob>().enabled = false;
            return root.GetComponent<SalvageItem>();
        }

        static GameObject InspectCopy(BottleFlow flow, SalvageItem item, int row)
        {
            var group = flow.inspect.pivot.Find(item.name + " Inspect");
            if (group) return group.gameObject;
            group = new GameObject(item.name + " Inspect").transform; group.SetParent(flow.inspect.pivot, false);
            var real = UnityEngine.Object.Instantiate(item.realModel, group); var text = UnityEngine.Object.Instantiate(item.textModel, group);
            var renderers = real.GetComponentsInChildren<Renderer>();
            var bounds = renderers.Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Vector3 center = group.InverseTransformPoint(bounds.center);
            real.transform.localPosition -= center; text.transform.localPosition -= center;
            // Keep every object inside the bottle inspect camera's existing framing.
            group.localScale = Vector3.one * (0.3f / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z));
            return group.gameObject;
        }

        internal static void Configure(SalvageItem item, BottleFlow flow, int stage, int row, GameObject real, GameObject text, GameObject inspect, Texture2D icon)
        {
            item.flow = flow; item.stage = stage; item.realModel = real; item.textModel = text; item.inspectModel = inspect; item.slotIcon = icon;
            var material = TextMaterial("Text_" + row, row, false);
            foreach (var t in real.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 30;
            foreach (var t in text.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;
            foreach (var r in text.GetComponentsInChildren<Renderer>(true).Where(r => r.name != "Choice Outline")) r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();
            foreach (var r in inspect.GetComponentsInChildren<Renderer>(true))
            {
                // The original detailed bottle already has separate real/text/mask layers.
                if (stage > 0) r.gameObject.layer = r.transform.IsChildOf(inspect.transform.GetChild(1)) ? 31 : 30;
                if (r.gameObject.layer == 31) r.sharedMaterials = Enumerable.Repeat(TextMaterial("Inspect_" + row, row, true), r.sharedMaterials.Length).ToArray();
            }
            if (stage > 0)
                foreach (var source in real.GetComponentsInChildren<MeshRenderer>(true).Concat(text.GetComponentsInChildren<MeshRenderer>(true)).Where(r => r.name != "Choice Outline").ToArray())
                {
                    var outline = source.transform.Find("Choice Outline");
                    if (!outline) { outline = new GameObject("Choice Outline", typeof(MeshFilter), typeof(MeshRenderer)).transform; outline.SetParent(source.transform, false); }
                    outline.gameObject.layer = source.gameObject.layer;
                    outline.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                    var r = outline.GetComponent<MeshRenderer>(); r.sharedMaterial = OutlineMaterial(); r.enabled = false;
                }
            var hit = item.GetComponent<BoxCollider>();
            if (!hit) hit = item.gameObject.AddComponent<BoxCollider>();
            var bounds = real.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds).Aggregate((a,b) => { a.Encapsulate(b); return a; });
            hit.center = item.transform.InverseTransformPoint(bounds.center); hit.size = bounds.size + Vector3.one * 0.12f; hit.enabled = false; item.hitBox = hit;
            foreach (var r in item.GetComponentsInChildren<Renderer>(true).Concat(inspect.GetComponentsInChildren<Renderer>(true)))
            { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            inspect.SetActive(false); EditorUtility.SetDirty(item);
        }

        static Material TextMaterial(string name, int row, bool inspect)
        {
            string path = Data + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(Shader.Find("Rainbow/Playtest/WorldTextSurface")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetFloat("_WordId", row); mat.SetFloat("_GlyphSize", inspect ? 0.018f : 0.065f); mat.SetFloat("_NoSnap", inspect ? 1 : 0);
            EditorUtility.SetDirty(mat); return mat;
        }
        static Material OutlineMaterial()
        {
            var mat = TextMaterial("ChoiceOutline", 2, false); mat.SetFloat("_OutlineOnly", 1); mat.SetFloat("_Cull", 1); mat.SetFloat("_ZWrite", 0); mat.SetFloat("_OutlineWidth", 0.05f); mat.renderQueue = 2501; return mat;
        }
        static Material Material(string name, Color color)
        {
            string path = Data + name + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BaseColor", color); EditorUtility.SetDirty(mat); return mat;
        }
        static Transform Part(Transform parent, string name, Vector3 position, Vector3 scale, Material mat)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube); part.name = name; part.layer = 30; part.transform.SetParent(parent, false);
            part.transform.localPosition = position; part.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>()); part.GetComponent<Renderer>().sharedMaterial = mat; return part.transform;
        }
        static Texture2D Icon(string name)
        {
            string path = Data + "Hand" + name + ".asset"; var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (icon) return icon;
            icon = new Texture2D(48, 48, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color[48 * 48];
            for (int y = 4; y < 44; y++) for (int x = 5; x < 43; x++)
            {
                bool fill = name == "Buoy" ? Mathf.Pow((x-24)/15f,2)+Mathf.Pow((y-23)/18f,2)<1 : name == "Arm" ?
                    (x>18&&x<29&&y<30)||(y>=24&&y<34&&x>14&&x<34)||(y>=30&&y<43&&x>14&&x<34&&x%5<3) : y>9&&y<39;
                if (fill) pixels[y*48+x] = name == "Arm" ? new Color(0.62f,0.72f,0.69f) : name == "Buoy" ? new Color(0.8f,0.48f,0.52f) :
                    name == "FamilyPhoto" && x>10&&x<38&&y>14&&y<34 ? new Color(0.16f,0.18f,0.24f) : new Color(0.55f,0.38f,0.3f);
            }
            icon.SetPixels(pixels); icon.Apply(); AssetDatabase.CreateAsset(icon,path); return icon;
        }
    }
}
