using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rainbow.Playtest
{
    [InitializeOnLoad]
    public static class PolishEyes
    {
        const string Root = "Assets/Playtest/";
        static PolishEyes()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && UnityEngine.Object.FindAnyObjectByType<WorldView>())
                    Validate();
            };
        }

        [MenuItem("Playtest/Polish/P1 Fix Eye Isolation")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first");
            var world = UnityEngine.Object.FindAnyObjectByType<WorldView>();
            world.camReal.cullingMask = 1 << 30; world.camText.cullingMask = 1 << 31;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/Text_Utility.mat");
            if (!mat)
            {
                mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root + "Shaders/WorldTextSurface.shader"));
                mat.SetFloat("_WordId", 2); mat.SetFloat("_GlyphSize", 0.07f);
                AssetDatabase.CreateAsset(mat, Root + "Materials/Text_Utility.mat");
            }
            var book = UnityEngine.Object.FindAnyObjectByType<BottleJournal>();
            if (book)
                foreach (var real in book.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.name.EndsWith("_Text")).ToArray())
                {
                    real.gameObject.layer = 30;
                    var child = real.transform.Find(real.name + "_Text");
                    if (!child)
                    {
                        child = new GameObject(real.name + "_Text", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                        child.SetParent(real.transform, false);
                    }
                    child.gameObject.layer = 31;
                    child.GetComponent<MeshFilter>().sharedMesh = real.GetComponent<MeshFilter>().sharedMesh;
                    var r = child.GetComponent<MeshRenderer>(); r.sharedMaterial = mat;
                    r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                }
            var flow = UnityEngine.Object.FindAnyObjectByType<BottleFlow>();
            if (flow && flow.hook)
            {
                var hook = flow.hook; hook.gameObject.layer = 30;
                var child = hook.transform.Find("Hook_Text");
                if (!child)
                {
                    child = new GameObject("Hook_Text", typeof(LineRenderer), typeof(TextHook)).transform;
                    child.SetParent(hook.transform, false);
                }
                child.gameObject.layer = 31;
                var line = child.GetComponent<LineRenderer>(); line.sharedMaterial = mat;
                line.startWidth = hook.startWidth; line.endWidth = hook.endWidth;
                line.useWorldSpace = true; line.shadowCastingMode = ShadowCastingMode.Off;
                child.GetComponent<TextHook>().source = hook;
            }
            var display = GameObject.Find("Display Output");
            if (!display) display = new GameObject("Display Output", typeof(Camera));
            var cam = display.GetComponent<Camera>();
            cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.depth = -100; cam.targetTexture = null; cam.allowHDR = false; cam.allowMSAA = false;
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false;
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            data.SetRenderer(Array.FindIndex(pipeline.rendererDataList.ToArray(), r => r && r.name == "Default_Renderer"));
            Validate();
            EditorSceneManager.MarkSceneDirty(world.gameObject.scene);
            EditorSceneManager.SaveScene(world.gameObject.scene); AssetDatabase.SaveAssets();
        }

        public static string[] FindViolations()
        {
            var failures = new List<string>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (r.gameObject.layer == 31 && (r.sharedMaterials.Length == 0 || r.sharedMaterials.Any(m =>
                    !m || (m.shader.name != "Rainbow/TextSurface" && m.shader.name != "Rainbow/Playtest/WorldTextSurface"))))
                    failures.Add(r.name + ": non-TextSurface on layer 31");
            var world = UnityEngine.Object.FindAnyObjectByType<WorldView>();
            if (world && world.camText.cullingMask != (1 << 31)) failures.Add("Text Camera: mask must be layer 31 only");
            return failures.ToArray();
        }
        [MenuItem("Playtest/Polish/Validate Eye Isolation")]
        public static void Validate()
        {
            var failures = FindViolations();
            if (failures.Length > 0) throw new InvalidOperationException(string.Join("\n", failures));
        }
    }
}
