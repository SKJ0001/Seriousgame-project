using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rainbow.Playtest
{
    public static class M4Setup
    {
        const string Root = "Assets/Playtest/";
        [MenuItem("Playtest/Build M4 Journal")]
        public static void Build()
        {
            M4AtlasSetup.Build();
            var flow = Object.FindAnyObjectByType<BottleFlow>();
            var bag = GameObject.Find("M4 Journal Bag");
            if (!bag)
            {
                bag = new GameObject("M4 Journal Bag");
                bag.layer = 30;
                bag.transform.position = new Vector3(0.65f, 0.65f, -2.3f);
                var hit = bag.AddComponent<BoxCollider>(); hit.size = new Vector3(0.65f, 0.55f, 0.4f);
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.SetColor("_BaseColor", new Color(0.35f, 0.22f, 0.12f));
                AssetDatabase.CreateAsset(mat, Root + "Materials/JournalBag.mat");
                Part("Temporary Bag", bag.transform, Vector3.zero, new Vector3(0.6f, 0.45f, 0.35f), mat);
                var hinge = new GameObject("Flap Hinge"); hinge.transform.SetParent(bag.transform, false);
                hinge.transform.localPosition = new Vector3(0, 0.225f, 0.175f);
                Part("Temporary Flap", hinge.transform, new Vector3(0, 0, -0.175f), new Vector3(0.62f, 0.04f, 0.37f), mat);
                var journal = bag.AddComponent<BottleJournal>(); journal.flap = hinge.transform;
            }
            var book = bag.GetComponent<BottleJournal>();
            book.flow = flow;
            book.glyphs = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/M4/hangul_atlas_chars.txt");
            book.wordMap = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/M4/word_map.json");
            flow.journal = book; flow.pointer.journal = book;
            EditorUtility.SetDirty(book); EditorUtility.SetDirty(flow); EditorUtility.SetDirty(flow.pointer);
            EditorSceneManager.MarkSceneDirty(flow.gameObject.scene); EditorSceneManager.SaveScene(flow.gameObject.scene);
            AssetDatabase.SaveAssets();
            ApplyFeedback();
            PolishEyes.Apply();
            PolishBudget.Apply();
            PolishSalvage.Apply();
            PolishRise.Apply();
            PolishWaves.Apply();
            PolishNaming.Apply();
            PolishArt.Apply();
            PolishUI.Apply();
            PolishAudio.Apply();
        }
        [MenuItem("Playtest/Apply M4 Feedback")]
        public static void ApplyFeedback()
        {
            const float bagMargin = 0.35f, bagHalfDepth = 0.175f, bagHalfHeight = 0.225f;
            foreach (string name in new[] { "M0_Inspect", "Playtest" })
            {
                var scene = EditorSceneManager.OpenScene(Root + "Scenes/" + name + ".unity");
                foreach (var root in scene.GetRootGameObjects())
                foreach (var inspect in root.GetComponentsInChildren<InspectView>(true))
                {
                    var serialized = new SerializedObject(inspect);
                    serialized.FindProperty("zoomPerScrollUnit").floatValue = 0.00075f;
                    serialized.ApplyModifiedProperties();
                }
                var bag = GameObject.Find("M4 Journal Bag");
                if (bag)
                {
                    foreach (string raftName in new[] { "Raft", "Raft_Text" })
                    {
                        var raft = GameObject.Find(raftName).GetComponent<Renderer>();
                        var bounds = raft.bounds;
                        float rear = Mathf.Min(bounds.min.z, bag.transform.position.z - bagHalfDepth - bagMargin);
                        float length = bounds.max.z - rear;
                        var scale = raft.transform.localScale; scale.z *= length / bounds.size.z;
                        raft.transform.localScale = scale;
                        raft.transform.position += Vector3.forward * ((bounds.max.z + rear) * 0.5f - raft.bounds.center.z);
                        EditorUtility.SetDirty(raft.transform);
                    }
                    var deck = GameObject.Find("Raft").GetComponent<Renderer>().bounds;
                    var position = bag.transform.position; position.y = deck.max.y + bagHalfHeight;
                    bag.transform.position = position; EditorUtility.SetDirty(bag.transform);
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
        }
        static void Part(string name, Transform parent, Vector3 position, Vector3 scale, Material mat)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube); part.name = name; part.layer = 30;
            part.transform.SetParent(parent, false); part.transform.localPosition = position; part.transform.localScale = scale;
            Object.DestroyImmediate(part.GetComponent<Collider>()); part.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
