// 떠오르는 물건 효과 — 수면을 뚫는 순간 물 튐 (물 위 잔물결 고리는 그리지 않음)
// 쓰는 법: World 장면에 RiseFX 오브젝트가 이미 들어 있음(메뉴 1이 만듦). watch(기본 = 'Props') 바로 아래 물체가
//   위로 움직이면 저절로 나옴 → 게임 쪽은 물건을 올리기만 하면 됨 (물건 원점 = 모델 가운데, 18종 확인됨)
//   · 물 튐: 물체 윗면이 0.15m 넘게 잠겼다가 수면을 넘는 순간 1번. 실제 = 유막 물보라, 오른눈 = 기호 물보라
//     (오른눈 것은 아랫눈에서는 얇은 수면이 있을 때 보임)
//   · 실제 화면(기름 바다)에서는 물 아래 물건이 안 보이므로 떠오르는 동안은 아무 표시 없음 → 물 튐에서 처음 드러남
//     (오른눈 윗눈은 얕은 물 아래가 비쳐서 물건 자체가 보임)
//   · 직접 부르기: RiseFX.I.Splash(수면 위 자리, 크기)
//   · 화면 나누기: 실제용은 realLayer(기본 0), 오른눈용은 textLayer(기본 31 = PlayCheck의 글자 레이어)에 그림 → 두 카메라의 culling mask로 나눔.
//     한 카메라에 재질을 바꿔 끼우는 방식이면 그리기 직전에 RiseFX.ShowOnly(1 실제 / 2 오른눈), 끝나면 ShowOnly(0)
//   · 수면 높이·힌트 깊이는 RightEyeWords가 있으면 그 값(seaLevel, seeDepth)을 씀
//   · 반짝임(튜토리얼): glintTargets에 넣은 물체가 물 위에 떠 있는 동안 실제 화면에 4갈래 별이 반짝임(멀리 있는 작은 물건을 눈에 띄게)
//   · 다른 효과도 같은 판으로: RiseFX.I.Play(그림, 자리, 크기, 눕힘?, 시간, 되풀이?, 실제?, 오른눈?) → 번호. Move(번호, 자리) / Stop(번호)
//   · Rising: 지금 물 아래(hintDepth보다 얕은 곳)에서 떠오르는 중인 물체 목록(수면 위 자리, 가까운 정도 0~1). 그림은 없고, 게임이 다른 알림을 붙이고 싶을 때 쓰는 정보
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rainbow.Playtest.V3Art
{
public class RiseFX : MonoBehaviour
{
    public Material material;                       // M_RiseFX (RainbowV3/FXFlipbook)
    public Texture2D splash, splashText;            // FX/fx_splash_4x2, fx_splash_text_4x2
    public Transform[] watch;                       // 이 바로 아래 물체들을 지켜봄. 비우면 이름이 'Props'인 오브젝트
    public int realLayer = 0, textLayer = 31;
    [Header("RightEyeWords가 없을 때")]
    public float seaLevel = 0;
    public float hintDepth = 2.5f;
    [Header("움직임")]
    public float minRiseSpeed = 0.05f;              // 이보다 빨리 올라올 때만 Rising에 넣음(m/초)
    public float splashTime = 0.6f;
    [Header("바다 물결 (M_OilFlipbook과 같게)")]
    public float waveAmp = 0.07f, waveLen = 5f;
    [Header("수면에 눕힌 그림 (튜토리얼 겨눈 자리 고리)")]
    public float ringThick = 2.5f;              // 선 굵게(텍셀). 비스듬히 보면 납작해져 가는 선이 사라지므로
    [Range(0, 1)] public float ringWhiten = 0.55f;   // 실제 화면 쪽을 밝게 → 유막 무지개 위에서 잘 보임
    [Header("반짝임 (튜토리얼)")]
    public Texture2D glint;                         // Tutorial/fx_glint_4x2
    public Transform[] glintTargets;                // 물 위에 떠 있는 동안 반짝임(실제 화면만). 비우면 없음
    public float glintInterval = 1.4f, glintSize = 0.7f, glintTime = 0.6f;
    [HideInInspector] public bool manualTime;       // 에디터 렌더 도구가 Step(시간)을 직접 부를 때
    public static RiseFX I;

    class Item { public Transform t; public Renderer[] rs; public float lastY, size; public bool armed; }
    class Fx { public GameObject go; public MeshRenderer mr; public MaterialPropertyBlock mpb; public bool text, live, loop; public float t0, dur; public int id; }
    readonly List<Item> items = new();
    readonly List<Fx> pool = new();
    static Mesh quad; static int side;   // 0 둘 다, 1 실제만, 2 오른눈만
    System.Random rng = new(7);
    float now, nextGlint; bool collected; int nextId = 1;
    public readonly List<(Vector3 pos, float strength)> Rising = new();

    public event System.Action Emerged;
    int glintCursor;
    public void WatchItems(List<Transform> targets)
    {
        glintTargets = targets.ToArray();
        glintCursor = 0;
        Collect(glintTargets);
    }

    void OnEnable() { I = this; }
    void Start() { if (!collected) Collect(); }
    void Update() { if (!manualTime) Step(Time.time); }

    // 지켜볼 물체 목록을 다시 모음 (물건을 새로 만들었으면 다시 부를 것)
    public void Collect()
    {
        var targets = new List<Transform>();
        var roots = watch != null && watch.Length > 0 ? watch : new[] { GameObject.Find("Props")?.transform };
        foreach (var root in roots)
        {
            if (!root) continue;
            foreach (Transform c in root) if (!c.GetComponent<ShadowWhale>()) targets.Add(c);
        }
        Collect(targets);
    }
    public void Collect(IEnumerable<Transform> targets)
    {
        I = this; collected = true; items.Clear();
        foreach (var target in targets)
        {
            if (!target) continue;
            var rs = target.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) continue;
            var bounds = rs[0].bounds;
            foreach (var renderer in rs) bounds.Encapsulate(renderer.bounds);
            items.Add(new Item { t = target, rs = rs, size = bounds.extents.magnitude,
                lastY = target.position.y, armed = Top(rs) < SeaY - .15f });
        }
    }

    float SeaY => RightEyeWords.I ? RightEyeWords.I.seaLevel : seaLevel;
    // Same wave phase and amplitude as FXFlipbook and the oil surface.
    public float WaterHeightAt(Vector3 p)
    {
        float t = manualTime ? now : Time.time + Shader.GetGlobalFloat("_OilTime");
        float k = 6.2831f / waveLen;
        return SeaY + waveAmp * (Mathf.Sin((.8f * p.x + .6f * p.z) * k + t * .9f)
            + .6f * Mathf.Sin((-.5f * p.x + .86f * p.z) * k * 1.7f + t * 1.3f));
    }
    float HintD => RightEyeWords.I && RightEyeWords.I.seeDepth > 0 ? RightEyeWords.I.seeDepth : hintDepth;
    static float Top(Renderer[] rs) { float y = float.MinValue; foreach (var r in rs) if (r) y = Mathf.Max(y, r.bounds.max.y); return y; }

    // 시간 t(초)까지 진행
    public void Step(float t)
    {
        float dt = t - now; now = t;
        float sea = SeaY, hint = HintD;
        Rising.Clear();
        foreach (var it in items)
        {
            if (!it.t || !it.t.gameObject.activeInHierarchy) continue;
            var p = it.t.position;
            float v = dt > 1e-4f ? (p.y - it.lastY) / dt : 0; it.lastY = p.y;
            float top = Top(it.rs), depth = sea - p.y;
            // 등록된 물건이 처음 수면을 넘을 때만 물방울을 낸다.
            if (it.armed && top >= WaterHeightAt(p)) { it.armed = false; Splash(new Vector3(p.x, sea, p.z), Mathf.Clamp(it.size * 1.2f, .25f, .85f)); Emerged?.Invoke(); }
            if (v > minRiseSpeed && depth > 0.1f && depth < hint) Rising.Add((new Vector3(p.x, sea, p.z), 1 - depth / hint));
        }
        if (glint && glintTargets != null && t >= nextGlint)
        {
            nextGlint = t + glintInterval;
            for (int n = 0; n < glintTargets.Length; n++)
            {
                var g = glintTargets[glintCursor++ % glintTargets.Length];
                if (!g || !g.gameObject.activeInHierarchy) continue;
                var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0 || Top(rs) < WaterHeightAt(g.position) - 0.02f) continue;   // 물 위에 떠 있을 때만
                var j = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() * 0.6f, (float)rng.NextDouble() - 0.5f) * 0.12f;
                Spawn(false, glint, g.position + Vector3.up * 0.06f + j, glintSize, 0, 1, glintTime, false, false, 0.5f);
                break;
            }
        }
        foreach (var f in pool)
        {
            if (!f.live) continue;
            float u = (t - f.t0) / f.dur;
            if (f.loop) u = Mathf.Repeat(u, 1);
            else if (u >= 1 || u < 0) { f.live = false; f.mr.enabled = false; continue; }
            f.mpb.SetFloat("_Frame", Mathf.Floor(u * 8)); f.mr.SetPropertyBlock(f.mpb);
            f.mr.enabled = Visible(f);
        }
    }

    // 수면을 뚫는 물 튐 (실제 + 오른눈). 물보라만 — 물 위 고리는 그리지 않음
    public void Splash(Vector3 at, float size)
    {
        SpawnSplash(at, size, 0);
    }

    public int EntrySplash(Vector3 at, float size, float elapsed)
    {
        at.y = SeaY; // The billboard shader adds the wave height itself.
        return elapsed < splashTime ? SpawnSplash(at, size, elapsed) : 0;
    }

    int SpawnSplash(Vector3 at, float size, float elapsed)
    {
        int id = nextId++;
        Spawn(false, splash, at, size, 0, 1, splashTime, false, id: id, elapsed: elapsed);
        Spawn(true, splashText, at, size, 0, 1, splashTime, true, id: id, elapsed: elapsed);
        return id;
    }

    // 아무 4×2 그림이나 재생 (튜토리얼의 겨눈 자리 고리·걸림 표시 등). flat = 수면에 눕힘, 아니면 카메라 쪽으로 세움(baseY = 칸 안 수면 높이, 0.5 = 가운데)
    //   real/text = 실제 화면·오른눈에 각각 그릴지 (오른눈 것은 잉크색, 아랫눈에서 바다가 꺼지면 안 보임). 되풀이(loop)는 Stop할 때까지
    public int Play(Texture2D tex, Vector3 at, float size, bool flat, float duration, bool loop, bool real, bool text, float alpha = 1, float baseY = 0.14f)
    {
        int id = nextId++;
        if (real) Spawn(false, tex, at, size, flat ? 1 : 0, alpha, duration, false, loop, baseY, id);
        if (text) Spawn(true, tex, at, size, flat ? 1 : 0, alpha, duration, true, loop, baseY, id);
        return id;
    }
    public void Move(int id, Vector3 at) { foreach (var f in pool) if (f.live && f.id == id) f.go.transform.position = at; }
    public void Stop(int id) { foreach (var f in pool) if (f.id == id) { f.live = false; f.mr.enabled = false; } }

    // 렌더 직전에 한쪽만 보이게 (0 둘 다 = 레이어로 나눔, 1 실제만, 2 오른눈만)
    public static void ShowOnly(int s) { side = s; if (I) foreach (var f in I.pool) f.mr.enabled = f.live && Visible(f); }
    static bool Visible(Fx f) => side == 0 || (side == 1) != f.text;

    void Spawn(bool text, Texture2D tex, Vector3 at, float size, float flat, float alpha, float dur, bool ink, bool loop = false, float baseY = 0.14f, int id = 0, float elapsed = 0)
    {
        if (!tex || !material) return;
        var f = pool.Find(x => !x.live);
        if (f == null)
        {
            if (!quad)
            {
                quad = new Mesh { name = "RiseFXQuad", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                    uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
                quad.bounds = new Bounds(Vector3.zero, Vector3.one * 2.5f);   // 셰이더가 눕히거나 세우므로 넉넉하게
            }
            var go = new GameObject("RiseFX_fx"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            f = new Fx { go = go, mr = mr, mpb = new MaterialPropertyBlock() }; pool.Add(f);
        }
        f.text = text; f.live = true; f.loop = loop; f.id = id; f.t0 = now - elapsed; f.dur = dur;
        f.go.layer = text ? textLayer : realLayer;
        f.go.transform.SetPositionAndRotation(at, Quaternion.identity); f.go.transform.localScale = Vector3.one * size;
        f.mpb.Clear();
        f.mpb.SetTexture("_MainTex", tex); f.mpb.SetFloat("_Frame", elapsed > 0 ? Mathf.Floor(8 * elapsed / dur) : 0); f.mpb.SetFloat("_Alpha", alpha); f.mpb.SetFloat("_Flat", flat);
        f.mpb.SetFloat("_UseInk", ink ? 1 : 0); f.mpb.SetFloat("_SeaOnly", text ? 1 : 0);
        f.mpb.SetFloat("_Thick", flat > 0.5f ? ringThick : 0); f.mpb.SetFloat("_Whiten", flat > 0.5f && !text ? ringWhiten : 0);
        f.mpb.SetFloat("_WaveAmp", waveAmp); f.mpb.SetFloat("_WaveLen", waveLen); f.mpb.SetFloat("_Base", baseY);
        f.mr.SetPropertyBlock(f.mpb); f.mr.enabled = Visible(f);
    }
}
}
