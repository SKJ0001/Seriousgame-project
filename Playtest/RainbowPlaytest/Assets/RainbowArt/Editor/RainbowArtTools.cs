// 「무지개 수면 아래」 아트 에셋 도구 (Unity 에디터 메뉴: Rainbow)
//   0. 프로젝트 설정 (VNTG 연결)      — Graphics/Quality의 렌더 파이프라인을 VNTG_RPAsset으로
//   1. 세상 장면 다시 만들기           — Scenes/World.unity (유막 바다 + 4면 소품 + 하늘 + 빛 + PS1 카메라)
//   2. 살펴보기 장면 다시 만들기       — Scenes/Inspect.unity (페트병 살펴보기, Play로 조작)
//   3. 오른눈 시험 렌더 (4면 × 두 눈 × A/B) — 프로젝트 폴더/Renders/RightEye 에 PNG
//   4. 살펴보기 턴테이블 렌더           — 프로젝트 폴더/Renders/Inspect 에 PNG
// batchmode: -executeMethod RainbowArtTools.<Setup|BuildWorld|BuildInspect|RenderRightEye|RenderInspect>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class RainbowArtTools
{
    public const string ROOT = "Assets/RainbowArt/";
    const string SEA = ROOT + "Sea/", PROPS = ROOT + "Props/", EYE = ROOT + "RightEye/", INSP = ROOT + "Inspect/", SET = ROOT + "Settings/", SCN = ROOT + "Scenes/";
    static readonly Color Paper = new(0.95f, 0.93f, 0.88f), Ink = new(0.13f, 0.20f, 0.38f), Accent = new(0.86f, 0.38f, 0.58f);
    static readonly Color PaperE = new(0.13f, 0.12f, 0.26f), InkE = new(0.93f, 0.91f, 0.98f), AccentE = new(0.56f, 0.93f, 0.83f);

    // ------------------------------------------------------------------ 공통
    static RenderPipelineAsset FindRP()
    {
        var g = AssetDatabase.FindAssets("VNTG_RPAsset t:RenderPipelineAsset").FirstOrDefault();
        if (g == null) throw new Exception("VNTG_RPAsset을 찾을 수 없음 — 에셋 스토어에서 VNTG 1.3.0을 먼저 가져오세요(README 참고).");
        return AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(g));
    }
    static int RendererIndex(string name)
    {
        var urp = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
        return Math.Max(0, Array.IndexOf(urp.rendererDataList.ToArray().Select(r => r ? r.name : "").ToArray(), name));
    }
    public static void RenderTo(Camera cam, RenderTexture rt)
    {
        var req = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
        else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
    }
    static Material PSX(Texture2D t, bool closeUp = false)
    {
        var m = new Material(Shader.Find("VNTG/PSXMaster_URP"));
        m.SetColor("_BaseColor", Color.white); m.SetTexture("_MainTex", t); m.SetVector("_Tiling", new Vector4(1, 1, 0, 0));
        // 세상: PS1식 정점 떨림·텍스처 일그러짐 / 가까이 보는 물건(살펴보기): 끔 (켜면 작은 물건이 뭉개짐)
        m.SetFloat("_EnableAffineTextureMapping", closeUp ? 0 : 1); m.SetFloat("_VertexPrecision", closeUp ? 4000 : 48); m.SetFloat("_LIGHTINGMETHOD", 1);
        foreach (var k in new[] { "UNLIT", "LIT", "TEXEL_LIT", "VERTEX_LIT" }) m.DisableKeyword("_LIGHTINGMETHOD_" + k);
        m.EnableKeyword("_LIGHTINGMETHOD_LIT"); return m;
    }
    static Material SaveMat(Material m, string path) { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(m, path); return m; }
    static void TexImport(string path, FilterMode f, bool mip, TextureWrapMode wrap, bool sRGB = true)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.filterMode = f; imp.mipmapEnabled = mip; imp.wrapMode = wrap; imp.sRGBTexture = sRGB; imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
    }
    static string OutDir(string sub)
    {
        var d = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Renders", sub)); Directory.CreateDirectory(d); return d;
    }

    // batchmode 한 번에: 설정 → 두 장면 만들기 → 확인 렌더 (마지막에 세상 장면을 다시 열어 둠)
    public static void BatchAll() { Setup(); BuildWorld(); BuildInspect(); RenderRightEye(); RenderInspect(); EditorSceneManager.OpenScene(SCN + "World.unity"); }

    // ------------------------------------------------------------------ 0. 설정
    [MenuItem("Rainbow/0. 프로젝트 설정 (VNTG 연결)")]
    public static void Setup()
    {
        var rp = FindRP();
        GraphicsSettings.defaultRenderPipeline = rp;
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = rp; }
        MakeProfile(SET + "World_PSX.asset", new Vector2(426, 240), 64f, 0.08f);     // 세상: PS1 저해상도
        MakeProfile(SET + "Inspect_PSX.asset", new Vector2(852, 480), 96f, 0.04f);   // 살펴보기: 2배 촘촘(디테일), 체크무늬 약하게
        AssetDatabase.SaveAssets();
        Debug.Log("[Rainbow] 렌더 파이프라인 = " + AssetDatabase.GetAssetPath(rp));
    }

    // PS1 화면 설정(VNTG PSXEffectSettings)을 '파일에 저장되게' 만듦.
    // 주의: VolumeProfile.Add만 하면 설정이 메모리에만 있고 파일엔 빈 목록으로 저장됨 → AddObjectToAsset 필수
    static void MakeProfile(string path, Vector2 res, float colorPrecision, float dither)
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new Type[0]; } }).FirstOrDefault(t => t.Name == "PSXEffectSettings");
        if (type == null) throw new Exception("PSXEffectSettings(VNTG)를 찾을 수 없음 — VNTG를 먼저 가져오세요.");
        AssetDatabase.DeleteAsset(path);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, path);
        var comp = prof.Add(type, true); comp.name = type.Name; comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(comp, prof);
        void S(string f, object v) { var prm = type.GetField(f).GetValue(comp) as VolumeParameter; prm.overrideState = true; prm.GetType().GetProperty("value").SetValue(prm, v); }
        S("Enabled", true); S("AmbientColor", new Color(0.62f, 0.58f, 0.66f));
        S("EnablePixelation", true); S("PixelResolution", res);
        S("EnableColorPrecision", true); S("ColorPrecision", colorPrecision);
        S("EnableDither", true); S("DitherScale", dither);
        S("EnableFog", false); S("IgnoreSkybox", true);
        EditorUtility.SetDirty(comp); EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ 1. 세상 장면
    public static Camera WorldCam; public static int PsxIndex;
    [MenuItem("Rainbow/1. 세상 장면 다시 만들기")]
    public static void BuildWorld() => BuildWorldScene(true);

    public static void BuildWorldScene(bool save)
    {
        Setup();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // 유막 바다: 48m 타일 7×7 (플레이어 중심 ±168m — 4면 어디를 봐도 바다 끝이 안 보임)
        foreach (var t in new[] { "oil_sea_flipbook_4x4_2048.png", "oil_sea_still_512.png" }) TexImport(SEA + "tex/" + t, FilterMode.Point, true, TextureWrapMode.Repeat);
        var fb = AssetDatabase.LoadAssetAtPath<Material>(SEA + "M_OilFlipbook.mat");
        fb.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SEA + "tex/oil_sea_flipbook_4x4_2048.png"));
        var seaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SEA + "oil_sea_tile.fbx");
        var seaRoot = new GameObject("Sea").transform;
        for (int x = -3; x <= 3; x++) for (int z = -3; z <= 3; z++)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(seaPrefab, seaRoot);
            g.transform.position = new Vector3(x * 48, 0, z * 48);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = fb;
        }
        // 소품 재질 (Blender 재질 이름 → PS1 재질 에셋)
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { PROPS + "Textures" }))
            TexImport(AssetDatabase.GUIDToAssetPath(g), FilterMode.Point, false, TextureWrapMode.Repeat);
        Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(PROPS + "Textures/" + n + ".png");
        var texOf = new Dictionary<string, string> {
            ["M_Concrete0"] = "concrete_0_64", ["M_Concrete1"] = "concrete_1_64", ["M_Concrete2"] = "concrete_2_64", ["M_Roof"] = "roof_32",
            ["M_Wood"] = "wood_64", ["M_Rope"] = "rope_32", ["M_Bottle"] = "bottle_64", ["M_Buoy"] = "buoy_64", ["M_Crate"] = "crate_64",
            ["M_Metal"] = "metal_32", ["M_Tin"] = "tin_32", ["M_TarpB"] = "tarpB_32", ["M_TarpP"] = "tarpP_32", ["M_Cloth"] = "cloth_32",
            ["M_Lamp"] = "lamp_16", ["M_Hull"] = "hull_64", ["M_Drum"] = "drum_32", ["M_Boom"] = "boom_16", ["M_Tanker"] = "tanker_64" };
        var map = texOf.ToDictionary(kv => kv.Key, kv => SaveMat(PSX(T(kv.Value)), PROPS + "Materials/" + kv.Key + ".mat"));
        var sky = new Material(Shader.Find("Rainbow/SkyDomeTex")); sky.SetTexture("_MainTex", T("sky_512x256")); map["M_Sky"] = SaveMat(sky, PROPS + "Materials/M_Sky.mat");
        var props = new GameObject("Props").transform;
        GameObject Put(string file, Vector3 pos, Vector3 euler, Vector3 scale, string name = null)
        {
            string p = PROPS + "Models/" + file + ".fbx";
            var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription) { mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; mi.SaveAndReimport(); }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p));
            if (name != null) g.name = name;
            g.transform.position = pos; g.transform.eulerAngles = euler + new Vector3(0, 180, 0); g.transform.localScale = scale;   // FBX 루트는 Y 180° 돌려야 Blender와 같은 방향
            foreach (var r in g.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => m && map.TryGetValue(System.Text.RegularExpressions.Regex.Replace(m.name.Replace(" (Instance)", ""), @"\.\d+$", ""), out var mm) ? mm : m).ToArray();   // Blender가 붙인 .001 같은 꼬리 무시
            if (file != "SkyDome") g.transform.SetParent(props, true);
            return g;
        }
        Put("Raft", new Vector3(0, 0, 0.6f), Vector3.zero, Vector3.one);
        // 떠다니는 물건 — 앞(+z) · 오른쪽(+x) · 뒤(-z, 물건만) · 왼쪽(-x)
        Put("Bottle", new Vector3(0.9f, 0.05f, 3.6f), new Vector3(0, 30, 82), Vector3.one);
        Put("Crate", new Vector3(3.2f, 0.05f, 11), new Vector3(8, 25, 5), Vector3.one);
        Put("Buoy", new Vector3(6.5f, 0.0f, 1.8f), new Vector3(6, 0, -8), Vector3.one);
        Put("Crate", new Vector3(-7.5f, 0.05f, 0.2f), new Vector3(-6, 70, 4), Vector3.one, "Crate2");
        Put("Bottle", new Vector3(-5.2f, 0.05f, -2.4f), new Vector3(0, -40, 84), Vector3.one, "Bottle2");
        Put("Buoy", new Vector3(-1.2f, 0.0f, -7.5f), new Vector3(-5, 0, 9), Vector3.one, "Buoy2");
        Put("Bottle", new Vector3(1.4f, 0.05f, -4.2f), new Vector3(0, 110, 80), Vector3.one, "Bottle3");
        Put("Crate", new Vector3(2.6f, 0.05f, -13f), new Vector3(4, -20, -6), Vector3.one, "Crate3");
        // 앞: 잠긴 건물·가로등
        Put("Building0", new Vector3(-14, 0, 42), Vector3.zero, Vector3.one);
        Put("Building1", new Vector3(-4, 0, 58), new Vector3(0, 10, 0), Vector3.one);
        Put("Building2", new Vector3(12, 0, 46), new Vector3(0, -6, 0), Vector3.one);
        Put("Building1", new Vector3(22, 0, 70), new Vector3(0, 30, 0), new Vector3(0.85f, 1.3f, 0.85f), "Building1b");
        Put("LampPost", new Vector3(6, 0, 24), new Vector3(0, 0, 12), Vector3.one);
        // 왼쪽 = 마을(배경), 오른쪽 = 일터(배경)
        Put("Village", new Vector3(-30, 0, -7), new Vector3(0, 90, 0), Vector3.one);
        Put("OilBarge", new Vector3(24, 0, -4), new Vector3(0, 70, 0), Vector3.one);
        Put("OilBoom", new Vector3(42, 0, 2), new Vector3(0, 90, 0), Vector3.one);
        Put("Tanker", new Vector3(150, 0, 12), new Vector3(0, 60, 0), Vector3.one);
        var dome = Put("SkyDome", Vector3.zero, new Vector3(0, -180, 0), Vector3.one * 150, "SkyDome");
        foreach (var r in dome.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
        // 빛·카메라·화면 설정
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional;
        sun.intensity = 1.1f; sun.color = new Color(1f, 0.86f, 0.82f); sun.transform.eulerAngles = new Vector3(22, 10, 0);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.62f, 0.58f, 0.66f); RenderSettings.skybox = null; RenderSettings.fog = false;
        var cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1f, 0.76f, 0.58f); cam.nearClipPlane = 0.05f; cam.farClipPlane = 200; cam.fieldOfView = 62;
        cam.transform.position = new Vector3(0, 1.7f, -0.6f); cam.transform.LookAt(new Vector3(0, 0.2f, 14));
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        PsxIndex = RendererIndex("PSX_Renderer"); data.SetRenderer(PsxIndex); data.requiresDepthTexture = true;
        var vol = new GameObject("Global Volume").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SET + "World_PSX.asset");
        WorldCam = cam;
        if (save) { EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SCN + "World.unity"); AssetDatabase.SaveAssets(); Debug.Log("[Rainbow] World.unity saved"); }
    }

    // ------------------------------------------------------------------ 오른눈 공통: 단어표·글자판
    [Serializable] class Pair { public string alien, earth; }
    [Serializable] class Entry { public string match, alien, earth; }
    [Serializable] class WordMap { public Pair sea; public Entry[] entries; }
    class Eye { public string name; public Dictionary<int, string> words; public Texture2D table; public Color paper, ink, accent; }
    class Glyphs { public string all, symbols; public int poolStart; public Texture2D atlas; public int G(char c) => Math.Max(0, all.IndexOf(c)); }
    static Glyphs LoadGlyphs()
    {
        TexImport(EYE + "hangul_atlas.png", FilterMode.Trilinear, true, TextureWrapMode.Clamp, false);
        var parts = File.ReadAllText(EYE + "hangul_atlas_chars.txt").Normalize().Split('|');
        return new Glyphs { all = " " + parts[0] + parts[1], symbols = parts[1], poolStart = 1 + parts[0].Length, atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(EYE + "hangul_atlas.png") };
    }
    static WordMap LoadMap() => JsonUtility.FromJson<WordMap>(File.ReadAllText(EYE + "word_map.json"));
    // 단어 번호: 1 바다, 2 이름 없는 물체, 3~ word_map 항목 순서
    static int IdFor(WordMap map, string objName) { int i = Array.FindIndex(map.entries, x => objName.StartsWith(x.match)); return i < 0 ? 2 : 3 + i; }
    static Texture2D WordTable(Glyphs gl, Dictionary<int, string> words, string name)
    {
        var t = new Texture2D(32, 32, TextureFormat.R8, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
        var px = new Color[32 * 32];
        foreach (var kv in words)
        {
            var w = kv.Value.Length > 30 ? kv.Value.Substring(0, 30) : kv.Value;
            for (int i = 0; i < w.Length; i++) px[kv.Key * 32 + i] = new Color(gl.G(w[i]) / 255f, 0, 0);
            px[kv.Key * 32 + 31] = new Color(w.Length / 255f, 0, 0);
        }
        t.SetPixels(px); t.Apply(); return t;
    }
    static Eye[] MakeEyes(Glyphs gl, WordMap map)
    {
        Eye Make(string name, Func<Pair, string> sw, Func<Entry, string> ew, Color pa, Color ik, Color ac)
        {
            var words = new Dictionary<int, string> { [1] = (sw(map.sea) ?? "").Normalize(), [2] = "" };
            for (int i = 0; i < map.entries.Length; i++) words[3 + i] = (ew(map.entries[i]) ?? "").Normalize();
            return new Eye { name = name, words = words, table = WordTable(gl, words, name), paper = pa, ink = ik, accent = ac };
        }
        return new[] { Make("기본눈", p => p.alien, e => e.alien, Paper, Ink, Accent), Make("바꾼눈", p => p.earth, e => e.earth, PaperE, InkE, AccentE) };
    }
    static void UseGlyphs(Glyphs gl)
    {
        Shader.SetGlobalTexture("_TxAtlas", gl.atlas);
        Shader.SetGlobalFloat("_TxPoolStart", gl.poolStart); Shader.SetGlobalFloat("_TxPoolCount", gl.symbols.Length);
    }
    static void UseEye(Eye e)
    {
        Shader.SetGlobalTexture("_TxWords", e.table);
        Shader.SetGlobalColor("_TxPaper", e.paper); Shader.SetGlobalColor("_TxInk", e.ink); Shader.SetGlobalColor("_TxAccent", e.accent);
    }

    // ------------------------------------------------------------------ 3. 오른눈 시험 렌더 (4면 × 두 눈 × A 표면 / B 2D)
    [MenuItem("Rainbow/3. 오른눈 시험 렌더 (4면)")]
    public static void RenderRightEye()
    {
        const int W = 1280, H = 720, CELL = 14;
        BuildWorldScene(false);
        var cam = WorldCam; var data = cam.GetComponent<UniversalAdditionalCameraData>(); int plain = RendererIndex("Default_Renderer");
        string outDir = OutDir("RightEye");
        var gl = LoadGlyphs(); var map = LoadMap(); var eyes = MakeEyes(gl, map); UseGlyphs(gl); UseEye(eyes[0]);
        var all = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        var orig = all.ToDictionary(r => r, r => r.sharedMaterials);
        var dome = all.FirstOrDefault(r => r.transform.root.name == "SkyDome");
        var shader = Shader.Find("Rainbow/TextSurface"); var dnShader = Shader.Find("Rainbow/ViewDepthNormal");
        var textMat = new Dictionary<Renderer, Material>(); var idOf = new Dictionary<Renderer, int>(); var size = new Dictionary<Transform, float>();
        Material seaMat = null; int seed = 0;
        Transform Root(Renderer r) { var t = r.transform; while (t.parent && t.parent.name != "Props" && t.parent.name != "Sea") t = t.parent; return t; }
        foreach (var r in all)
        {
            if (r == dome) continue;
            if (r.sharedMaterials.Any(x => x && x.shader.name == "Rainbow/OilFlipbook"))
            { seaMat ??= new Material(shader); seaMat.SetFloat("_WordId", 1); seaMat.SetFloat("_GlyphSize", 0.3f); textMat[r] = seaMat; idOf[r] = 1; continue; }
            var root = Root(r); int id = IdFor(map, root.name);
            if (!size.ContainsKey(root))
            {
                var b = root.GetComponentsInChildren<Renderer>().Select(x => x.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
                size[root] = Mathf.Clamp(0.035f * Mathf.Pow(b.extents.magnitude, 1.5f), eyes[0].words[id] == "" ? 0.07f : 0.035f, 1.4f);
            }
            var m = new Material(shader); m.SetFloat("_WordId", id); m.SetFloat("_GlyphSize", size[root]); m.SetFloat("_Seed", seed++);
            textMat[r] = m; idOf[r] = id;
        }
        var dn = new Dictionary<int, Material>();
        Material DN(int id) { if (!dn.TryGetValue(id, out var m)) { m = new Material(dnShader); m.SetFloat("_WordId", id); dn[id] = m; } return m; }
        var glyphMat = new Material(Shader.Find("Rainbow/GlyphCells"));
        int cols = Mathf.CeilToInt(W / (float)CELL), rows = Mathf.CeilToInt(H / (float)CELL);
        var cellTex = new Texture2D(cols, rows, TextureFormat.RG16, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        glyphMat.SetTexture("_Cells", cellTex); glyphMat.SetVector("_Grid", new Vector4(cols, rows, 0, 0));
        float Hash(float a, float b) { float v = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }
        RenderTexture RT(RenderTextureFormat f = RenderTextureFormat.ARGB32) { var t = new RenderTexture(W, H, 24, f) { antiAliasing = 1, filterMode = FilterMode.Point }; t.Create(); return t; }
        var rtL = RT(); var rtR = RT(); var rtB = RT(); var rtDC = RT(RenderTextureFormat.ARGBHalf);
        void Render(RenderTexture rt, int renderer) { data.SetRenderer(renderer); cam.aspect = (float)W / H; for (int k = 0; k < 3; k++) RenderTo(cam, rt); }
        Color[] Read(RenderTexture rt, TextureFormat f = TextureFormat.RGB24)
        {
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(W, H, f, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
            RenderTexture.active = prev; var c = t.GetPixels(); UnityEngine.Object.DestroyImmediate(t); return c;
        }
        void Swap(Func<Renderer, Material> pick, Color bg)
        {
            foreach (var kv in textMat) kv.Key.sharedMaterials = Enumerable.Repeat(pick(kv.Key), kv.Key.sharedMaterials.Length).ToArray();
            if (dome) dome.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = bg;
        }
        var bg0 = cam.backgroundColor;
        void Restore() { cam.backgroundColor = bg0; foreach (var kv in orig) kv.Key.sharedMaterials = kv.Value; if (dome) dome.enabled = true; }
        Vector3 ToPx(Vector3 w) { var v = cam.WorldToViewportPoint(w); return new Vector3(v.x * W, v.y * H, v.z); }
        var roots = size.Keys.ToArray();
        // B: 칸마다 글자 — 윤곽 점선 + 물체 이름표 + 바다 이름표 (오른쪽 반에만)
        void Cells(Eye eye)
        {
            var px = Read(rtDC, TextureFormat.RGBAHalf);
            var cid = new int[cols * rows]; var cdp = new float[cols * rows];
            for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++)
            {
                var votes = new List<(int id, float d)>();
                foreach (var o in new[] { (0.5f, 0.5f), (0.2f, 0.2f), (0.8f, 0.2f), (0.2f, 0.8f), (0.8f, 0.8f) })
                {
                    int sx = Mathf.Min(W - 1, (int)((x + o.Item1) * CELL)), sy = Mathf.Min(H - 1, (int)((y + o.Item2) * CELL));
                    var c = px[sy * W + sx]; votes.Add((Mathf.RoundToInt(c.g * 31), c.r));
                }
                var best = votes.GroupBy(v => v.id).OrderByDescending(g => g.Count()).First();
                cid[y * cols + x] = best.Key; cdp[y * cols + x] = best.Min(v => v.d);
            }
            var ch = new int[cols * rows]; var st = new float[cols * rows];
            int Id(int x, int y) => x < 0 || y < 0 || x >= cols || y >= rows ? -1 : cid[y * cols + x];
            char Sym(float a, float b) => Hash(a, b) < 0.35f ? '?' : gl.symbols[1 + (int)(Hash(b + 0.7f, a) * (gl.symbols.Length - 1))];
            for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++)
            {
                int id = cid[y * cols + x]; float d = cdp[y * cols + x];
                bool Diff(int nx, int ny) { int n = Id(nx, ny); if (n < 0) return false; if (n != id) return n <= 1 || cdp[ny * cols + nx] > d * 1.1f; return cdp[ny * cols + nx] > d * 1.3f; }
                if (id >= 2)
                {
                    bool v = Diff(x, y + 1) || Diff(x, y - 1), h = Diff(x + 1, y) || Diff(x - 1, y);
                    if (!v && !h) continue;
                    bool unk = eye.words[id] == "";
                    ch[y * cols + x] = gl.G(unk ? Sym(x, y) : v ? '-' : '.'); st[y * cols + x] = unk ? 1 : (d > 0.3f ? 0.5f : 0);
                }
                else if (id == 1 && Id(x, y + 1) == 0) { ch[y * cols + x] = gl.G('_'); st[y * cols + x] = 0.5f; }
            }
            var taken = new bool[cols * rows];
            bool Free(int x0, int y, int len, int pad, int vpad, Func<int, bool> ok)
            {
                for (int yy = y - vpad; yy <= y + vpad; yy++) for (int x = x0 - pad; x < x0 + len + pad; x++)
                    if (x < 0 || yy < 0 || x >= cols || yy >= rows || taken[yy * cols + x]) return false;
                for (int x = x0; x < x0 + len; x++) if (!ok(cid[y * cols + x])) return false;
                return true;
            }
            void Put(int x0, int y, string w, float style)
            {
                for (int i = 0; i < w.Length; i++) { ch[y * cols + x0 + i] = w[i] == ' ' ? 0 : gl.G(w[i]); st[y * cols + x0 + i] = style; }
                for (int yy = y - 1; yy <= y + 1; yy++) for (int x = x0 - 1; x <= x0 + w.Length; x++) if (x >= 0 && yy >= 0 && x < cols && yy < rows) taken[yy * cols + x] = true;
            }
            foreach (var root in roots.OrderBy(r => (r.position - cam.transform.position).sqrMagnitude))
            {
                int id = IdFor(map, root.name); string w = eye.words[id];
                if (w == "") { float hs = Math.Abs(root.name.GetHashCode() % 1000); w = new string(Enumerable.Range(0, 3).Select(k => Sym(hs, k)).ToArray()); }
                var b = root.GetComponentsInChildren<Renderer>().Select(x => x.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
                var sp = ToPx(b.center); if (sp.z <= 0) continue;
                int cx = Mathf.FloorToInt(sp.x / CELL) - w.Length / 2, cy = Mathf.FloorToInt(sp.y / CELL);
                int bx = -1, by = -1; float bd = float.MaxValue;
                for (int y = 0; y < rows; y++) for (int x0 = cols / 2; x0 + w.Length <= cols; x0++)
                {
                    float dd = (x0 - cx) * (x0 - cx) + (y - cy) * (y - cy) * 2.5f;
                    if (dd < bd && Free(x0, y, w.Length, 0, 0, n => n == id)) { bd = dd; bx = x0; by = y; }
                }
                if (bx >= 0) Put(bx, by, w, eye.words[id] == "" ? 1 : 0);
            }
            string seaW = eye.words[1].Length > 0 ? eye.words[1] : "~"; var cpos = cam.transform.position;
            foreach (var (near, far, step) in new[] { (0f, 6f, 1.6f), (6f, 14f, 3.2f), (14f, 32f, 6.4f), (32f, 80f, 12.8f) })
            {
                int n0 = Mathf.FloorToInt((cpos.x - far) / step), n1 = Mathf.CeilToInt((cpos.x + far) / step);
                int m0 = Mathf.FloorToInt((cpos.z - far) / step), m1 = Mathf.CeilToInt((cpos.z + far) / step);
                for (int iz = m0; iz <= m1; iz++) for (int ix = n0; ix <= n1; ix++)
                {
                    var wp = new Vector3((ix + (iz & 1) * 0.5f + (Hash(ix, iz + step) - 0.5f) * 0.6f) * step, 0, (iz + (Hash(iz, ix - step) - 0.5f) * 0.6f) * step);
                    float dist = Vector2.Distance(new Vector2(wp.x, wp.z), new Vector2(cpos.x, cpos.z));
                    if (dist < near || dist >= far) continue;
                    var sp = ToPx(wp); if (sp.z <= 0) continue;
                    string w = Hash(ix + 0.3f, iz + step) < 0.35f ? seaW + " - -" : seaW;
                    int x0 = Mathf.FloorToInt(sp.x / CELL) - seaW.Length / 2, y = Mathf.FloorToInt(sp.y / CELL);
                    if (x0 < cols / 2 || y < 0 || x0 + w.Length > cols || y >= rows) continue;
                    if (Free(x0, y, w.Length, 1, 1, n => n == 1)) Put(x0, y, w, sp.z > 30 ? 0.5f : 0);
                }
            }
            var cp = new Color[cols * rows];
            for (int i = 0; i < cp.Length; i++) cp[i] = new Color(ch[i] / 255f, st[i], 0);
            cellTex.SetPixels(cp); cellTex.Apply();
        }
        Shader.SetGlobalFloat("_OilTime", 0);
        var eyePos = new Vector3(0, 1.7f, -0.6f); var fwd = new Vector3(0, 0.2f, 14) - eyePos;
        foreach (var (n, yaw) in new[] { ("1앞", 0f), ("2오른쪽", 90f), ("3뒤", 180f), ("4왼쪽", 270f) })
        {
            cam.transform.position = eyePos; cam.transform.LookAt(eyePos + Quaternion.Euler(0, yaw, 0) * fwd);
            if (dome) dome.transform.root.position = eyePos;
            Render(rtL, PsxIndex);
            Swap(r => DN(idOf[r]), new Color(1, 0, 0.5f, 1)); Shader.SetGlobalFloat("_Out", 1); Render(rtDC, plain); Restore();
            var l = Read(rtL);
            foreach (var e in eyes)
            {
                UseEye(e);
                Swap(r => textMat[r], e.paper); Render(rtR, plain); Restore();
                Cells(e); Graphics.Blit(rtL, rtB, glyphMat);
                foreach (var (rt, s) in new[] { (rtR, "A"), (rtB, "B") })
                {
                    var rr = Read(rt); var o = (Color[])l.Clone();
                    for (int y = 0; y < H; y++) for (int x = W / 2; x < W; x++) o[y * W + x] = rr[y * W + x];
                    var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.SetPixels(o); t.Apply();
                    File.WriteAllBytes(Path.Combine(outDir, $"{n}_{e.name}_{s}.png"), t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
                }
            }
        }
        UseEye(eyes[0]);
        Debug.Log("[Rainbow] right eye renders -> " + outDir);
    }

    // ------------------------------------------------------------------ 2. 살펴보기 장면
    const int L_MASK = 28, L_BG = 29, L_REAL = 30, L_TEXT = 31;   // 살펴보기 전용 레이어 (이름 없이 번호만 씀)
    [MenuItem("Rainbow/2. 살펴보기 장면 다시 만들기")]
    public static void BuildInspect() => BuildInspectScene(true);

    static InspectView BuildInspectScene(bool save)
    {
        Setup();
        int psx = RendererIndex("PSX_Renderer"), plain = RendererIndex("Default_Renderer");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        TexImport(INSP + "inspect_bottle_128.png", FilterMode.Point, false, TextureWrapMode.Clamp);
        TexImport(INSP + "inspect_cap_64.png", FilterMode.Point, false, TextureWrapMode.Clamp);
        foreach (var b in new[] { "A", "A_earth", "B" }) TexImport(INSP + $"inspect_bg_{b}.png", FilterMode.Bilinear, false, TextureWrapMode.Clamp);
        Texture2D L(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(INSP + n + ".png");
        var gl = LoadGlyphs(); var map = LoadMap();
        int bi = Array.FindIndex(map.entries, e => e.match == "Bottle");
        Texture2D Table(string name, string word)
        {
            var t = WordTable(gl, new Dictionary<int, string> { [3] = (word ?? "").Normalize() }, name);   // 병 = 단어 번호 3
            AssetDatabase.DeleteAsset(INSP + name + ".asset"); AssetDatabase.CreateAsset(t, INSP + name + ".asset"); return t;
        }
        var table = Table("inspect_word_table", bi < 0 ? "" : map.entries[bi].alien);
        var tableE = Table("inspect_word_table_earth", bi < 0 ? "" : map.entries[bi].earth);

        var mBody = SaveMat(PSX(L("inspect_bottle_128"), true), INSP + "M_InspBottle_Real.mat");
        var mCap = SaveMat(PSX(L("inspect_cap_64"), true), INSP + "M_InspCap_Real.mat");
        var mText = new Material(Shader.Find("Rainbow/TextSurface")); mText.SetFloat("_WordId", 3); mText.SetFloat("_GlyphSize", 0.011f); mText.SetFloat("_NoSnap", 1);
        SaveMat(mText, INSP + "M_InspBottle_Text.mat");
        var mMask = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mMask.SetColor("_BaseColor", Color.white); SaveMat(mMask, INSP + "M_InspMask.mat");
        var mBG = new Material(Shader.Find("Rainbow/SkyDomeTex")); mBG.SetTexture("_MainTex", L("inspect_bg_A")); SaveMat(mBG, INSP + "M_InspBG.mat");
        var mOut = new Material(Shader.Find("Rainbow/InspectOutline")); mOut.SetVector("_G", new Vector4(gl.G('?'), gl.G('-'), gl.G('.'), 0)); SaveMat(mOut, INSP + "M_InspOutline.mat");

        var pivot = new GameObject("InspectPivot").transform;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(INSP + "BottleInspect.fbx");
        void SetLayer(GameObject g, int layer) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }
        void Copy(string n, int layer, Func<string, Material> pick)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab); g.name = n;
            g.transform.SetParent(pivot, false); g.transform.localPosition = new Vector3(0, -0.108f, 0);   // 병 가운데가 회전 중심
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => pick(m ? m.name : "")).ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; }
            SetLayer(g, layer);
        }
        Copy("Bottle_Real", L_REAL, n => n.Contains("Cap") ? mCap : mBody);
        Copy("Bottle_Text", L_TEXT, n => mText);
        Copy("Bottle_Mask", L_MASK, n => mMask);
        Camera Cam(string n, int renderer, int mask)
        {
            var c = new GameObject(n).AddComponent<Camera>(); c.fieldOfView = 40; c.nearClipPlane = 0.05f; c.farClipPlane = 20;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.cullingMask = mask;
            c.gameObject.AddComponent<UniversalAdditionalCameraData>().SetRenderer(renderer); return c;
        }
        var camReal = Cam("Cam_Real", psx, (1 << L_REAL) | (1 << L_BG)); camReal.tag = "MainCamera";
        var camText = Cam("Cam_Text", plain, (1 << L_TEXT) | (1 << L_BG));
        var camMask = Cam("Cam_Mask", plain, 1 << L_MASK);
        var bg = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.Object.DestroyImmediate(bg.GetComponent<Collider>());
        bg.name = "Background"; float bz = 4, bh = 2 * bz * Mathf.Tan(20 * Mathf.Deg2Rad);
        bg.transform.position = new Vector3(0, 0, bz); bg.transform.localScale = new Vector3(bh * 16f / 9f, bh, 1);
        bg.GetComponent<Renderer>().sharedMaterial = mBG; SetLayer(bg, L_BG);
        var key = new GameObject("KeyLight").AddComponent<Light>(); key.type = LightType.Directional;
        key.intensity = 1.25f; key.color = new Color(1f, 0.93f, 0.88f); key.transform.eulerAngles = new Vector3(30, 35, 0);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.42f, 0.40f, 0.48f); RenderSettings.skybox = null;
        var vol = new GameObject("Global Volume").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SET + "Inspect_PSX.asset");
        var canvas = new GameObject("InspectCanvas", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        RawImage Half(string n, float x0)
        {
            var ri = new GameObject(n, typeof(RawImage)).GetComponent<RawImage>(); ri.transform.SetParent(canvas.transform, false);
            var rt = ri.rectTransform; rt.anchorMin = new Vector2(x0, 0); rt.anchorMax = new Vector2(x0 + 0.5f, 1); rt.offsetMin = rt.offsetMax = Vector2.zero;
            ri.uvRect = new Rect(x0, 0, 0.5f, 1); return ri;
        }
        var view = new GameObject("InspectView").AddComponent<InspectView>();
        view.pivot = pivot; view.camReal = camReal; view.camText = camText; view.camMask = camMask;
        view.leftImage = Half("Left_Real", 0); view.rightImage = Half("Right_Text", 0.5f);
        view.bgQuad = bg.GetComponent<Renderer>(); view.bgA = L("inspect_bg_A"); view.bgAEarth = L("inspect_bg_A_earth"); view.bgB = L("inspect_bg_B");
        view.outlineMat = mOut; view.atlas = gl.atlas; view.wordTable = table; view.wordTableEarth = tableE;
        view.poolStart = gl.poolStart; view.poolCount = gl.symbols.Length;
        if (save) { EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SCN + "Inspect.unity"); AssetDatabase.SaveAssets(); Debug.Log("[Rainbow] Inspect.unity saved"); }
        return view;
    }

    // ------------------------------------------------------------------ 4. 살펴보기 턴테이블 렌더
    [MenuItem("Rainbow/4. 살펴보기 턴테이블 렌더")]
    public static void RenderInspect()
    {
        var view = BuildInspectScene(true); string outDir = OutDir("Inspect");
        view.Init(); int W = view.width, H = view.height;
        Color[] Read(RenderTexture rt)
        {
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
            RenderTexture.active = prev; var c = t.GetPixels(); UnityEngine.Object.DestroyImmediate(t); return c;
        }
        void Shot(string file)
        {
            for (int k = 0; k < 3; k++) RenderTo(view.camReal, view.RealRT);
            if (view.style == InspectView.Style.A) for (int k = 0; k < 2; k++) RenderTo(view.camText, view.TextRT);
            else { for (int k = 0; k < 2; k++) RenderTo(view.camMask, view.MaskRT); view.UpdateOutline(); }
            var l = Read(view.RealRT); var r = Read(view.RightRT);
            for (int y = 0; y < H; y++) for (int x = W / 2; x < W; x++) l[y * W + x] = r[y * W + x];
            var o = new Texture2D(W, H, TextureFormat.RGB24, false); o.SetPixels(l); o.Apply();
            File.WriteAllBytes(Path.Combine(outDir, file), o.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(o);
        }
        var rest = Quaternion.Euler(view.restEuler);
        foreach (var earth in new[] { false, true })
        {
            view.style = InspectView.Style.A; view.earthEye = earth; view.ApplyStyle(); string tag = earth ? "바꾼눈" : "기본눈";
            view.SetPose(rest, view.distance); Shot($"{tag}_처음자세.png");
            view.SetPose(Quaternion.Euler(0, 180, 0) * rest, view.distance); Shot($"{tag}_뒤쪽.png");
            view.SetPose(Quaternion.Euler(70, 0, 0) * rest, view.minDistance + 0.04f); Shot($"{tag}_바닥가까이.png");
        }
        view.earthEye = false; view.ApplyStyle();
        Debug.Log("[Rainbow] inspect renders -> " + outDir);
    }
}
