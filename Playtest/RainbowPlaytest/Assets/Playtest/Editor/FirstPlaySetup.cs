using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public static class FirstPlaySetup
    {
        const string ArtRoot = "Assets/Playtest/V3Art/";
        [MenuItem("Playtest/V3/Build first play")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ArtRoot + "Scenes/World.unity");
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ArtRoot + "UI/RainbowUI.prefab"));
            var flow = new GameObject("First Play").AddComponent<FirstPlay>();
            ConnectFuneral(flow);
            flow.gameObject.AddComponent<AudioListener>();
            var words = flow.gameObject.AddComponent<Art.RightEyeWords>();
            words.wordMap = Load<TextAsset>("RightEye/word_map.json");
            words.atlasChars = Load<TextAsset>("RightEye/hangul_atlas_chars.txt");
            words.atlas = Load<Texture2D>("RightEye/hangul_atlas.png");
            flow.book = ui.GetComponentInChildren<Art.NotebookView>(true);
            var inspect = Object.FindAnyObjectByType<Art.InspectView>(FindObjectsInactive.Include);
            inspect.fill = 1.30f; // 병이 안내창 아래에 들어오도록 여백 확보
            var panel = ui.GetComponentInChildren<Art.NamePanel>(true);
            panel.storeLabel = "[ 명명하기 ]";
            PrefabUtility.RecordPrefabInstancePropertyModifications(panel);
            flow.book.height = 790;
            flow.book.listenToBag = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(flow.book);
            flow.seaSound = Sound("Sea");
            flow.lensSound = Sound("Lens");
            flow.throwSound = Sound("Throw");
            flow.catchSound = Sound("Catch");
            flow.surfaceSound = Sound("Surface");
            flow.emergenceSound = Sound("SurfacePlop");
            flow.eyeSeatSound = Sound("EyeSeat");
            flow.paperSound = Sound("Paper");
            flow.tutorial = ui.GetComponentInChildren<Art.TutorialWindow>(true);
            flow.hint = ui.GetComponentInChildren<Art.SpaceHint>(true);
            flow.titleMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Playtest/Data/Story/TideTitle.asset");
            flow.titleMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Playtest/Data/PolishArt/LowPoly.mat");
            flow.boxLeakMaterial = flow.titleMaterial;
            flow.eyeArm = Load<GameObject>("Ending/Poses/ReachArmEyeCover.prefab").GetComponent<Art.ReachEyePose>();
            flow.gripPair = Load<GameObject>("Ending/Poses/ReachArmGripPair.prefab").GetComponent<Art.CorpseDragPose>();
            flow.wetTrace = Load<GameObject>("Ending/G2_WetTrace.prefab");
            flow.arrow = Load<Texture2D>("Tutorial/ui_turn_arrow.png");
            EditorSceneManager.SaveScene(scene, "Assets/Playtest/Scenes/FirstPlay.unity");
        }
        public static void ConnectFuneral(FirstPlay flow)
        {
            flow.ResolveFinalArt();
            const string root = "Assets/Playtest/Data/Funeral/";
            flow.funeral.manuscript = AssetDatabase.LoadAssetAtPath<TextAsset>(root + "choices.txt");
            flow.funeral.placements = AssetDatabase.LoadAssetAtPath<FuneralPlacements>(root + "Placements.asset");
            flow.funeral.art = AssetDatabase.LoadAssetAtPath<FuneralArtSlots>(root + "ArtSlots.asset");
            if (!flow.funeral.manuscript || !flow.funeral.placements || !flow.funeral.art)
                throw new FileNotFoundException("장례 원고·배치·아트 참조를 확인하세요.", root);
        }

        [MenuItem("Playtest/V3/Build Web playtest")]
        public static void BuildWeb()
        {
            const string entry = "Assets/Playtest/Scenes/FirstPlay.unity";
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { entry }, locationPathName = "Builds/FirstPlay-V3-Web",
                target = BuildTarget.WebGL, options = BuildOptions.None
            });
            if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("FirstPlay web build failed: " + result.summary.result);
        }
        [PostProcessBuild(100)]
        static void FitWebPlayer(BuildTarget target, string output)
        {
            if (target != BuildTarget.WebGL || Path.GetFileName(output) != "FirstPlay-V3-Web") return;
            // 바깥 페이지에서 전체화면을 처리하면 Unity의 SSAO 패스가 전환 중에도 정상 렌더된다.
            string index = Path.Combine(output, "index.html");
            string player = Path.Combine(output, "player.html");
            string html = File.ReadAllText(index);
            if (html.Contains("createUnityInstance("))
            {
                const string frameStyle = "<style>#unity-footer{display:none}" +
                    "#unity-container,#unity-fullscreen-container{width:100%!important;height:100%!important}</style>";
                File.WriteAllText(player, html.Replace("</head>", frameStyle + "</head>"));
            }
            else if (!File.Exists(player))
                throw new System.InvalidOperationException("FirstPlay WebGL player template missing.");

            File.Copy("Assets/Playtest/Editor/FirstPlayWeb.html.txt", index, true);
        }
        static AudioClip Sound(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Playtest/Data/Audio/" + name + ".wav");
        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(ArtRoot + path);
    }
}
