// 물속 시점 (피그마 결말 F1 물에 빠짐 · F2 물속 · G1 가라앉는 눈 · G3 눈이 떠오름) — 12/13 밤
//   카메라가 수면 아래로 내려가면 저절로 물속 모습이 됨. 카메라를 움직이는 건 결말 스크립트(개발) 몫이고, 이 스크립트는 '깊이 → 모습'만 맞춤
//   · 맨눈(왼쪽): VNTG 화면 안개(World_PSX 설정의 Fog)를 켜서 멀수록 물빛으로 덮음. 물빛은 깊을수록 어두워짐(얕은 물빛 → 깊은 물빛, deepAt m에서 끝)
//                 (PS1 재질은 Unity 기본 안개를 받지 않아 화면 안개를 씀. 게임에서는 설정 복사본만 바꿔 에셋은 그대로)
//                 올려다보면 수면 뒷면(OilFlipbook Underside)이 보임: 바로 위는 유막 빛이 비쳐 밝음 → 떠오를수록 가까워져 밝아짐
//                 하늘 돔(hideUnder)은 숨기고 카메라 배경도 물빛으로
//   · 오른눈(글자): TextSurface 전역 _UwOn·_UwDark·_UwDensity·_UwLight. 물 아래 비침 규칙(깊으면 숨김)은 끄고 거리 안개로 바꿈
//                 물빛 = 지금 눈의 바탕색 × 어둡기(얕음 textShallow → 깊음 textDeep). 아랫눈이면 남색이 검게 가라앉음
//                 바다 재질은 뒷면도 그림(_Cull 0): 올려다보면 바탕보다 밝은 천장 + 바다 글자
//   쓰는 법: 빈 오브젝트에 붙이고 cam(맨눈 카메라)·textCam(오른눈 글자 카메라가 따로 있으면)·hideUnder(하늘 돔 렌더러) 연결. 세상 장면(메뉴 1)에는 들어 있음
//   멈추면(끄면) 원래 값으로 돌려 놓음
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rainbow.Playtest.V3Art
{
[DefaultExecutionOrder(1000)]   // 카메라를 움직이는 스크립트들 다음에
public class Underwater : MonoBehaviour
{
    public Camera cam;
    public Camera textCam;
    public Renderer[] hideUnder = new Renderer[0];
    public float seaLevel = 0;
    [Tooltip("물결 마루 높이(m). 카메라가 수면 위라도 이만큼 아래면 물속으로 침(수면을 뚫는 순간 반쯤 물 위·반쯤 물속으로 보이는 것 방지). 바다 물결 높이 0.07 × 1.6")] public float waveMargin = 0.12f;
    [Header("맨눈 물빛")]
    public Color shallow = new(0.16f, 0.22f, 0.27f);   // 수면 바로 아래
    public Color deep = new(0.012f, 0.016f, 0.035f);   // deepAt 이하
    public float deepAt = 8;
    [Tooltip("VNTG 안개 진하기(0~1). 0.3이면 4m에서 56%, 9m에서 85%가 물빛")] public float density = 0.3f;
    [Header("오른눈(글자) 물빛 = 바탕색 × 어둡기")]
    [Range(0, 1)] public float textShallow = 0.7f;
    [Range(0, 1)] public float textDeep = 0.14f;
    public float textDensity = 0.3f;
    [Range(0, 1)] public float ceilingLight = 0.3f;    // 올려다본 수면이 바탕색보다 밝은 정도

    public static bool Active { get; private set; }     // 지금 물속인지
    public static float Depth { get; private set; }     // 카메라 깊이(m, 물 위면 0 이하)
    public static Underwater I;

    Color camBg0, textBg0; bool saved, textSubmerged;
    VolumeComponent psx; Type psxType; object fog0, ign0, col0, den0;

    void Awake() { I = this; }
    void LateUpdate() => Apply();
    void OnDisable() { Restore(); }

    static Vector4 Lin(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? (Vector4)c.linear : (Vector4)c;
    // 오른눈 배경색: 물속이면 바탕색을 물빛으로. 물 위면 바탕색 그대로
    public static Color TextBackground(Color paper) => Active && I ? paper * I.TextDark() : paper;
    float T() => Mathf.Clamp01(Mathf.Max(Depth, 0) / Mathf.Max(deepAt, 0.01f));
    float TextDark() => Mathf.Lerp(textShallow, textDeep, T());
    public Color RealColor() => Color.Lerp(shallow, deep, T());

    public void Apply()
    {
        if (!cam) return;
        I = this;   // 에디터 렌더(Awake 없음)에서도
        Depth = seaLevel - cam.transform.position.y;
        bool under = Depth > -waveMargin;
        if (under)
        {
            if (!saved) Save();
            var c = RealColor();
            var sea = Lin(Color.Lerp(shallow, deep, T() * 0.65f)); sea.w = 1;
            Shader.SetGlobalVector("_UwSea", sea);
            if (psx) { Set("EnableFog", true); Set("IgnoreSkybox", false); Set("FogColor", c); Set("FogDensity", Mathf.Clamp01(density)); }
            cam.backgroundColor = c;
            foreach (var r in hideUnder) if (r) r.enabled = false;
        }
        else RestoreReal();
        Active = under;

        // 뽑힌 눈이 먼저 수면을 통과해도 왼쪽 안개와 하늘은 그대로 둔다.
        float eyeDepth = textCam ? seaLevel - textCam.transform.position.y : Depth;
        bool eyeUnder = eyeDepth > -waveMargin;
        Shader.SetGlobalFloat("_UwOn", eyeUnder ? 1 : 0);
        if (RightEyeWords.I) RightEyeWords.I.SetUnder(eyeUnder);
        if (eyeUnder)
        {
            float dark = Mathf.Lerp(textShallow, textDeep, Mathf.Clamp01(eyeDepth / Mathf.Max(deepAt, .01f)));
            Shader.SetGlobalFloat("_UwDark", dark);
            Shader.SetGlobalFloat("_UwDensity", textDensity);
            Shader.SetGlobalFloat("_UwLight", ceilingLight);
            if (textCam && textCam != cam)
            {
                if (!textSubmerged) textBg0 = textCam.backgroundColor;
                Color paper = Shader.GetGlobalVector("_TxPaper");
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) paper = paper.gamma;
                textCam.backgroundColor = paper * dark;
            }
        }
        else if (textSubmerged && textCam && textCam != cam) textCam.backgroundColor = textBg0;
        textSubmerged = eyeUnder;
    }

    void Save()
    {
        saved = true;
        camBg0 = cam.backgroundColor;
        var vol = FindObjectsByType<Volume>().FirstOrDefault(v => v.isGlobal && v.sharedProfile);
        psxType = typeof(ColbyO.VNTG.PSX.PSXEffectSettings);
        psx = null;
        if (vol && psxType != null)
        {
            var prof = Application.isPlaying ? vol.profile : vol.sharedProfile;   // 게임: 복사본 / 에디터 렌더: 원본(Restore로 되돌림)
            psx = prof.components.FirstOrDefault(x => x && psxType.IsInstanceOfType(x));
        }
        if (psx) { fog0 = Get("EnableFog"); ign0 = Get("IgnoreSkybox"); col0 = Get("FogColor"); den0 = Get("FogDensity"); }
    }
    public void Restore()
    {
        Shader.SetGlobalFloat("_UwOn", 0); Active = false;
        if (RightEyeWords.I) RightEyeWords.I.SetUnder(false);
        if (textSubmerged && textCam && textCam != cam) textCam.backgroundColor = textBg0;
        textSubmerged = false;
        RestoreReal();
    }
    void RestoreReal()
    {
        if (!saved) return; saved = false;
        if (cam) cam.backgroundColor = camBg0;
        if (psx) { Set("EnableFog", fog0); Set("IgnoreSkybox", ign0); Set("FogColor", col0); Set("FogDensity", den0); }
        foreach (var r in hideUnder) if (r) r.enabled = true;
    }
    VolumeParameter P(string f) { var p = psxType.GetField(f)?.GetValue(psx) as VolumeParameter; if (p != null) p.overrideState = true; return p; }
    object Get(string f) { var p = P(f); return p?.GetType().GetProperty("value").GetValue(p); }
    void Set(string f, object v) { var p = P(f); if (p != null && v != null) p.GetType().GetProperty("value").SetValue(p, v); }
}
}
