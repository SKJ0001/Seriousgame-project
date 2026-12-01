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
        }
        static void Part(string name, Transform parent, Vector3 position, Vector3 scale, Material mat)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube); part.name = name; part.layer = 0;
            part.transform.SetParent(parent, false); part.transform.localPosition = position; part.transform.localScale = scale;
            Object.DestroyImmediate(part.GetComponent<Collider>()); part.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
