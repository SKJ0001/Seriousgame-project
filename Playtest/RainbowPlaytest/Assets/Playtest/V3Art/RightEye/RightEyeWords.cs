// 「무지개 수면 아래」 오른눈 단어표 — 게임 실행 중에 쓰는 관리자 (개발 담당용)
//   · 윗눈(기본눈) = 바닷사람 말(윗말). 이름이 없는 물건은 기호 뭉치로 보임
//   · 아랫눈(바꾼눈) = 우리말(아랫말). 물 아래까지 봄. 수면은 얇은 막(옅은 바다 글자)으로 남아서 잠긴 도시·떠오르는 물건이 그 너머로 보임
//     (바다 렌더러는 끄지 않음. TagSea로 만든 바다 재질의 그리는 순서를 눈에 맞춰 이 스크립트가 바꿈)
//   · 이름 붙이기 = 후보 3개 중 1개 고르기 → Name(match, 고른 말) 하면 윗눈 글자가 바로 바뀜
// 쓰는 법: 빈 오브젝트에 붙이고 wordMap = word_map.json, atlasChars = hangul_atlas_chars.txt, atlas = hangul_atlas.png 연결.
//   글자로 보일 물체: TextSurface 재질을 쓰고 Tag(물체 루트, 재질, 글자크기)로 단어 번호를 붙임.
//   번호: 1 바다, 2 이름 없는 물체, 3~ word_map 항목 순서 (에디터 렌더 도구와 같은 규칙)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rainbow.Playtest.V3Art
{
public class RightEyeWords : MonoBehaviour
{
    public TextAsset wordMap, atlasChars;
    public Texture2D atlas;
    [NonSerialized] public bool funeralMonocle;
    public bool lowerEye;   // true = 아랫눈
    // 색(피그마 와이어프레임 기준): 윗눈 바탕 #F3EEE3 · 글자 #D6477A(분홍) · 모르는 기호도 같은 분홍 / 아랫눈 바탕 #1F2040 · 글자 흰색 · 모르는 기호 민트
    public Color paper = new(0.953f, 0.933f, 0.890f), ink = new(0.839f, 0.278f, 0.478f), accent = new(0.839f, 0.278f, 0.478f);
    public Color paperLow = new(0.122f, 0.125f, 0.251f), inkLow = new(1f, 1f, 1f), accentLow = new(0.56f, 0.93f, 0.83f);
    // 테두리 색(상호작용 하이라이트): 윗눈 #192EB2 파랑 / 아랫눈 #FFB561 연주황 (맨눈 흰색은 Highlight·HighlightLine)
    public Color line = new(0.098f, 0.180f, 0.698f), lineLow = new(1f, 0.710f, 0.380f);
    [Header("윗눈: 물 아래 비침")]
    public float seaLevel = 0;        // 수면 높이(m)
    public float seeDepth = 2.5f;     // 이 깊이까지 흐릿하게 보임(0 = 안 보임). 아랫눈에서는 바다를 끄므로 꺼짐
    [Range(0, 1)] public float riseScale = 0.2f;   // 떠오르는 물건: 물체 중심이 seeDepth 아래일 때의 크기(수면에 닿으면 1). 1 = 끔
    [Header("아랫눈: 수면")]
    [Range(0, 1)] public float lowerSurface = 0.6f;   // 아랫눈 수면 막의 진하기(바다 글자·막). 0 = 수면 없이 물 아래만(예전 방식, 이때는 바다 렌더러를 꺼야 함)
    [Header("테두리 · 모르는 물체 강조")]
    [Range(0, 0.03f)] public float highlightLine = 8f / 1080; // 게임이 켠 물체(Highlight.Set) 테두리 굵기(화면 높이 비율). 피그마 8px(1080줄 기준)
    [Range(0, 1)] public float unknownFill = 0;          // 표면을 강조색으로 칠함 (시안 비교 후 쓰지 않기로 함)
    [Range(0, 0.03f)] public float unknownLine = 8f / 1080; // 모르는 물체에 늘 두르는 테두리 굵기(화면 높이 비율, 1080줄에서 8픽셀). 거리와 상관없이 같은 굵기. 0 = 없음(게임이 켠 것만)
    // 색을 셰이더에 직접 넘김(선형 색 공간이면 미리 변환). SetGlobalColor의 자동 변환이 Unity 6.3과 6.6에서 달라 글자 쪽 색이 바래던 문제 방지
    static Vector4 Lin(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? (Vector4)c.linear : (Vector4)c;
    public static RightEyeWords I;

    [Serializable] public class Pair { public string alien, earth; }
    [Serializable] public class Entry { public string match, alien, earth; public string[] candidates; }
    [Serializable] class Map { public Pair sea; public Entry[] entries; }
    Map map; string all = " ", lowerChars = ""; int poolStart, poolCount, lowerStart; Texture2D tUpper, tLower;
    readonly List<Material> seaMats = new();
    public event Action Changed;   // 이름이 붙거나 눈이 바뀔 때

    void Awake() { I = this; Load(); }

    public void Load()
    {
        map = JsonUtility.FromJson<Map>(wordMap.text);
        var parts = atlasChars.text.Normalize().Split('|');
        all = " " + parts[0] + parts[1]; poolStart = 1 + parts[0].Length; poolCount = parts[1].Length;
        // 셋째 칸(있으면) = 아랫눈 글자(Mona10x12)를 따로 그린 칸들. 윗눈 글자·기호는 앨리스 디지털코딩체
        lowerChars = parts.Length > 2 ? parts[2] : ""; lowerStart = all.Length;
        tUpper = Table(true); tLower = Table(false); Apply();
    }

    int G(char c, bool lower) { int i = lower ? lowerChars.IndexOf(c) : -1; return i >= 0 ? lowerStart + i : Math.Max(0, all.IndexOf(c)); }
    Texture2D Table(bool upper, int previewId = 0, string preview = null)
    {
        var words = new Dictionary<int, string> { [1] = (upper ? map.sea.alien : map.sea.earth) ?? "", [2] = "" };
        for (int i = 0; i < map.entries.Length && i < 61; i++) words[3 + i] = (upper ? map.entries[i].alien : map.entries[i].earth) ?? "";
        if (previewId > 0) words[previewId] = preview;
        var t = new Texture2D(32, 64, TextureFormat.R8, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[32 * 64];   // 단어 64개(1 바다, 2 이름 없음, 3~ word_map 항목 61개)
        foreach (var kv in words)
        {
            var w = kv.Value.Normalize(); if (w.Length > 30) w = w.Substring(0, 30);
            for (int i = 0; i < w.Length; i++) px[kv.Key * 32 + i] = new Color(G(w[i], !upper) / 255f, 0, 0);
            px[kv.Key * 32 + 31] = new Color(w.Length / 255f, 0, 0);
        }
        t.SetPixels(px); t.Apply(); return t;
    }

    void Apply()
    {
        ApplyCameraEye(lowerEye);
        Changed?.Invoke();
    }

    public void ApplyCameraEye(bool lower)
    {
        Shader.SetGlobalTexture("_TxAtlas", atlas);
        Shader.SetGlobalFloat("_TxPoolStart", poolStart); Shader.SetGlobalFloat("_TxPoolCount", poolCount);
        Shader.SetGlobalTexture("_TxWords", lower && !funeralMonocle ? tLower : tUpper);
        Shader.SetGlobalVector("_TxPaper", Lin(lower ? paperLow : paper));
        Shader.SetGlobalVector("_TxInk", Lin(lower ? inkLow : ink));
        Shader.SetGlobalVector("_TxAccent", Lin(lower ? accentLow : accent));
        Shader.SetGlobalVector("_TxLine", Lin(lower ? lineLow : line)); Shader.SetGlobalFloat("_TxLineWidth", highlightLine);
        Shader.SetGlobalFloat("_TxSeaOn", lower || seeDepth <= 0 ? 0 : 1); Shader.SetGlobalFloat("_TxSeaY", seaLevel); Shader.SetGlobalFloat("_TxSeeDepth", seeDepth); Shader.SetGlobalFloat("_TxRiseScale", riseScale);
        // 아랫눈 수면: 윗눈은 바다를 먼저 그리고(1900) 물 아래가 비쳐 올라오게, 아랫눈은 바다를 물체 다음에(3000) 얇은 막으로 덮음
        Shader.SetGlobalFloat("_TxSeaVeil", lower ? lowerSurface : 0);
        foreach (var m in seaMats) if (m) m.renderQueue = under || (lower && lowerSurface > 0) ? 3000 : 1900;
        Shader.SetGlobalFloat("_TxUnknownFill", unknownFill); Shader.SetGlobalFloat("_TxUnknownLine", lower ? unknownLine : 0);
    }

    // ---- 조회
    public Entry Find(string objName) => map.entries.FirstOrDefault(e => objName.StartsWith(e.match));
    public int IdFor(string objName) { int i = Array.FindIndex(map.entries, e => objName.StartsWith(e.match)); return i < 0 ? 2 : 3 + i; }
    public bool HasUpperName(string objName) => !string.IsNullOrEmpty(Find(objName)?.alien);
    public string[] Candidates(string objName) => Find(objName)?.candidates ?? new string[0];
    public string Word(string objName, bool lower) { var e = Find(objName); return e == null ? "" : (lower ? e.earth : e.alien) ?? ""; }

    // ---- 바꾸기
    public void SetEye(bool lower) { lowerEye = lower; Apply(); }
    public void Reapply() => Apply();   // 전역 글자 값을 이 스크립트 값으로 다시 맞춤(살펴보기를 닫은 뒤 등)
    // 물속 시점(Underwater.cs가 부름): 물속에서는 바다(천장)를 물체 다음에 그려 물 위 물체(뗏목 등)를 가림
    bool under;
    public void SetUnder(bool u) { if (under == u) return; under = u; foreach (var m in seaMats) if (m) { m.renderQueue = under || (lowerEye && lowerSurface > 0) ? 3000 : 1900; m.SetFloat("_Cull", under ? 0 : 2); } }   // 물속에서만 뒷면도 그림(평소 화면은 그대로)
    public void SetSeeDepth(float d)   // 물 아래 비추는 깊이만 바꿈(매 프레임 불러도 가벼움) — SurfaceView(W 시야)가 씀
    {
        seeDepth = d;
        Shader.SetGlobalFloat("_TxSeaOn", lowerEye || seeDepth <= 0 ? 0 : 1); Shader.SetGlobalFloat("_TxSeeDepth", seeDepth);
    }
    // 렌즈를 갈아 끼우듯 바꾸기(LensSwap). alsoAtSwitch: 같은 순간에 할 일(예: 아랫눈이면 바다 렌더러 끄기)
    public void SetEye(bool lower, LensSwap lens, Action alsoAtSwitch = null)
    {
        if (lens == null) { SetEye(lower); alsoAtSwitch?.Invoke(); return; }
        lens.Swap(lower, () => { SetEye(lower); alsoAtSwitch?.Invoke(); });
    }
    // 미리보기는 글자판에만 적용하고 단어표는 확정할 때 바꾼다.
    Texture2D previewTable;
    public void Preview(string item, string word)
    {
        if (previewTable) Destroy(previewTable);
        previewTable = Table(true, IdFor(item), word);
        Shader.SetGlobalTexture("_TxWords", previewTable);
    }

    public void Name(string objName, string word)   // 고른 후보로 윗말 이름 붙이기 (아틀라스에 있는 글자만 보임)
    {
        var e = Find(objName); if (e == null) return;
        if (previewTable) Destroy(previewTable);
        e.alien = word; Destroy(tUpper); tUpper = Table(true); Apply();
    }

    // 바다(루트)에 바다 글자 재질을 씌움: 깊이를 안 쓰고 먼저 그려서 물 아래 얕은 곳이 비쳐 보이게 함(아랫눈에서는 나중에 그려 얇은 막으로)
    //   waveFrom = 실제 바다 재질(M_OilFlipbook) → 같은 물결 높이·길이
    public void TagSea(GameObject root, Material textSurface, Material waveFrom = null, float glyphSize = 0.3f)
    {
        var m = new Material(textSurface); m.SetFloat("_WordId", 1); m.SetFloat("_GlyphSize", glyphSize); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", under ? 0 : 2); m.renderQueue = under || (lowerEye && lowerSurface > 0) ? 3000 : 1900;   // _Cull 0 = 물속에서 올려다본 뒷면도 그림(SetUnder가 바꿈)
        seaMats.Add(m);
        if (waveFrom)
        {
            m.SetTexture("_MainTex", waveFrom.mainTexture);
            m.SetTextureScale("_MainTex", waveFrom.mainTextureScale);
            m.SetTextureOffset("_MainTex", waveFrom.mainTextureOffset);
            m.SetVector("_Scroll", waveFrom.GetVector("_Scroll"));
            foreach (var key in new[] { "_Cols", "_Rows", "_Frames", "_FPS", "_MipSharp", "_WaveAmp", "_WaveLen" })
                m.SetFloat(key, waveFrom.GetFloat(key));
        }
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
    }
    // 물체(루트)의 모든 렌더러에 단어 번호를 붙인 TextSurface 재질을 씌움
    public void Tag(GameObject root, Material textSurface, float glyphSize, float seed = 0, bool hideBelowOil = false)
    {
        var m = new Material(textSurface); m.SetFloat("_WordId", IdFor(root.name)); m.SetFloat("_GlyphSize", glyphSize); m.SetFloat("_Seed", seed);
        if (hideBelowOil) m.SetFloat("_HideBelowOil", 1);
        else m.SetFloat("_NoRise", 1);
        if (root.name == "PlayerBody") m.SetFloat("_PlayerFocus", 1);
        if (root.name.StartsWith("WebbedHand")) m.SetFloat("_Cull", 0);
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
    }
}
}
