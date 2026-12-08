using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Art = Rainbow.Playtest.V2Art;

namespace Rainbow.Playtest
{
    public static class FirstPlaySetup
    {
        const string ArtRoot = "Assets/Playtest/V2Art/";
        [MenuItem("Playtest/V2/Build first play")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ArtRoot + "Scenes/World.unity");
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ArtRoot + "UI/RainbowUI.prefab"));
            var flow = new GameObject("First Play").AddComponent<FirstPlay>();
            flow.gameObject.AddComponent<AudioListener>();
            var words = flow.gameObject.AddComponent<Art.RightEyeWords>();
            words.wordMap = Load<TextAsset>("RightEye/word_map.json");
            words.atlasChars = Load<TextAsset>("RightEye/hangul_atlas_chars.txt");
            words.atlas = Load<Texture2D>("RightEye/hangul_atlas.png");
            flow.book = ui.GetComponentInChildren<Art.NotebookView>(true);
            StoryAssets.Configure(Object.FindAnyObjectByType<Art.InspectView>(FindObjectsInactive.Include),flow.book);
            flow.book.height = 790;
            flow.book.listenToBag = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(flow.book);
            flow.seaSound = Sound("Sea");
            flow.lensSound = Sound("Lens");
            flow.throwSound = Sound("Throw");
            flow.catchSound = Sound("Catch");
            flow.surfaceSound = Sound("Surface");
            flow.paperSound = Sound("Paper");
            flow.tutorial = ui.GetComponentInChildren<Art.TutorialWindow>(true);
            flow.hint = ui.GetComponentInChildren<Art.SpaceHint>(true);
            flow.titleMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Playtest/Data/Story/TideTitle.asset");
            flow.titleMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Playtest/Data/PolishArt/LowPoly.mat");
            flow.arrow = Load<Texture2D>("Tutorial/ui_turn_arrow.png");
            EditorSceneManager.SaveScene(scene, "Assets/Playtest/Scenes/FirstPlay.unity");
        }
        static AudioClip Sound(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Playtest/Data/Audio/" + name + ".wav");
        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(ArtRoot + path);
    }
}
