// 그림자 고래 — 물 아래를 지나가는 큰 생물. 오래 잠겨 기름 얼룩·따개비·찢긴 그물이 붙은 고래(건질 물건 3단계와 같은 결)
//   맨눈(왼쪽 반, 기름 바다)에서는 안 보임. 오른눈에서만 보임: 윗눈 = 얕은 물 아래로 어렴풋한 기호 덩어리(모르는 물체 테두리),
//   아랫눈 = '고래' 글자. 수면 위로는 올라오지 않음(물 튐 없음)
//   · A3 한 번: PassA3() — 시작 시야(왼쪽 270°)의 오른쪽 반(글자 화면)을 뗏목 6m 옆에서 오른쪽→왼쪽으로 가로지름(13초, 약 4초 뒤 오른쪽 반 가운데)
//   · 그 뒤 가끔: wander = true면 60~120초마다 먼 곳(9~13m)을 더 깊이 지나가고 사라짐. 어느 방향에서 올지는 무작위
//   · 쉴 때는 렌더러를 끄고 깊이 내려 둠. 꼬리는 위아래로 천천히 침(메시 꼭짓점을 CPU로 휨 — 루트 아래 글자 쌍둥이도 같이 휨)
//   · 오른눈 글자 재질: 떠오르는 물건처럼 작아지지 않게 _NoRise, 휘는 몸에 글자가 붙어 가게 _NoSnap을 이 스크립트가 켬
//     (루트 아래 TextSurface 렌더러에 MaterialPropertyBlock으로. 쌍둥이를 나중에 붙였으면 Refresh() 한 번)
// 쓰는 법: 세상 장면 Props 아래 ShadowWhale에 이미 붙어 있음. 튜토리얼 A3에서 PassA3(), 이후 wander = true.
//   결말(EndingSequence.disableDuring)에 넣어 두면 꺼지는 순간 숨음. Passing(true/false) = 지나가기 시작·끝(소리용)
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rainbow.Playtest.V3Art
{
public class ShadowWhale : MonoBehaviour
{
    [Serializable] public struct Path { public Vector3 from, to; public float lift, duration; }   // from·to의 y = 몸 한가운데 깊이(음수). lift = 가운데에서 얕아지는 만큼

    [Header("A3 한 번 (시작 시야 270°의 오른쪽 반)")]
    public Path a3 = new() { from = new(-5.5f, -2.5f, 7f), to = new(-6.2f, -2.7f, -8f), lift = 0.8f, duration = 13 };   // 화면 오른쪽 끝 바로 밖에서 들어와 약 4초 뒤 오른쪽 반 가운데
    [Header("가끔 먼 곳을 지나감")]
    public bool wander;                         // 켜면 아래 간격마다 저절로 지나감(A3 뒤에 켤 것)
    public Vector2 interval = new(60, 120);     // 다음 지나감까지(초)
    public Vector2 distance = new(9, 13);       // 뗏목에서 가장 가까울 때 거리(m)
    public Vector2 depth = new(-1.7f, -1.35f);   // 가장 얕을 때 몸 한가운데 깊이(m). 멀리서는 비스듬히 보여 물속 길이가 길어지므로 A3보다 얕게 — 윗눈에 등만 흐릿하게
    public float wanderLength = 44, wanderDuration = 26, wanderEndDepth = -6;   // 양 끝은 깊어서 윗눈에선 물속에서 떠올랐다 가라앉듯 보임
    public Vector3 center = new(0, 0, -0.6f);   // 뗏목(플레이어) 자리
    [Header("헤엄")]
    public float tailPeriod = 3.4f, tailAmp = 0.45f, sway = 3f;   // 꼬리 한 번 치는 시간(초)·꼬리 끝 높이(m)·몸 좌우 흔들림(도)
    public Vector3 parkAt = new(0, -60, 0);     // 쉴 때 숨겨 두는 곳

    public event Action<bool> Passing;
    public bool Busy { get; private set; }

    Quaternion baseRot; bool ready; float nextAt;
    class Part { public MeshFilter mf; public Mesh orig, live; public Vector3[] v0, v; public float[] w; public Vector3 up; public float a0, a1; public Vector3 head; }
    readonly List<Part> parts = new(); readonly Dictionary<Mesh, Part> byMesh = new();
    static readonly int NoRise = Shader.PropertyToID("_NoRise"), NoSnap = Shader.PropertyToID("_NoSnap");

    void Awake() { Init(); Hide(); nextAt = Time.time + UnityEngine.Random.Range(interval.x, interval.y); }
    void OnDisable() { StopAllCoroutines(); if (Busy) { Busy = false; Passing?.Invoke(false); } Hide(); }

    // 처음 놓인 방향(머리 = 세상 +Z, 세상 장면 메뉴 1이 이렇게 놓음)을 기준으로 삼고 메시마다 머리 방향·위 방향을 잼
    public void Init()
    {
        if (ready) return; ready = true; baseRot = transform.rotation;
        foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
        {
            var m = mf.sharedMesh; if (!m || byMesh.ContainsKey(m)) continue;
            if (!m.isReadable) { Debug.LogWarning($"[ShadowWhale] '{m.name}' 메시를 읽을 수 없어 꼬리를 휘지 않음 — ShadowWhale.fbx 가져오기 설정에서 Read/Write를 켜 주세요(메뉴 1이 켬)"); continue; }
            var p = new Part { mf = mf, orig = m, v0 = m.vertices };
            var t = mf.transform; var headW = baseRot * Quaternion.Inverse(transform.rotation) * Vector3.forward;   // = +Z
            p.head = t.InverseTransformDirection(headW).normalized;
            p.up = t.InverseTransformVector(Vector3.up) * 1f;                                                      // 메시 단위로 1m 위
            float a0 = float.MaxValue, a1 = float.MinValue; foreach (var x in p.v0) { float a = Vector3.Dot(x, p.head); a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, a); }
            p.a0 = a0; p.a1 = a1; p.w = new float[p.v0.Length]; p.v = new Vector3[p.v0.Length];
            for (int i = 0; i < p.v0.Length; i++) { float s = Mathf.InverseLerp(a1, a0, Vector3.Dot(p.v0[i], p.head)); p.w[i] = s; }   // 0 = 머리 끝, 1 = 꼬리 끝
            p.live = Instantiate(m); p.live.name = m.name + "_swim"; p.live.MarkDynamic();
            parts.Add(p); byMesh[m] = p; byMesh[p.live] = p;
        }
        Refresh();
    }
    // 루트 아래 메시·글자 재질 다시 맞춤(글자 쌍둥이를 붙인 뒤 한 번)
    Renderer[] swimRenderers;
    MaterialPropertyBlock swimProperties;
    static readonly int Visibility = Shader.PropertyToID("_WhaleVisibility");

    public void Refresh()
    {
        if (!ready) { Init(); return; }
        foreach (var mf in GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && byMesh.TryGetValue(mf.sharedMesh, out var p)) mf.sharedMesh = p.live;
        swimProperties ??= new MaterialPropertyBlock();
        swimRenderers = GetComponentsInChildren<Renderer>(true);
        foreach (var r in swimRenderers)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // 수면에 그림자가 지지 않게(맨눈엔 안 보여야 함)
            var b = new MaterialPropertyBlock(); r.GetPropertyBlock(b); b.SetFloat(NoRise, 1); b.SetFloat(NoSnap, 1); b.SetFloat("_WhaleVisibility", 1); r.SetPropertyBlock(b);
        }
    }

    // ---- 한 순간의 모습(에디터 렌더도 씀). u: 0~1 지나가는 동안, time: 꼬리 박자용 시간(초)
    public void PoseAt(Path p, float u, float time)
    {
        Init(); Show(true);
        Vector3 Pos(float x) { var q = Vector3.Lerp(p.from, p.to, x); q.y += p.lift * Mathf.Sin(Mathf.Clamp01(x) * Mathf.PI); return q; }
        var pos = Pos(u); var d = Pos(u + 0.01f) - Pos(u - 0.01f);
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + sway * Mathf.Sin(time * Mathf.PI * 2 / tailPeriod + 1.3f);
        float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, 0) * baseRot);
        Tail(time);
        float opacity = Mathf.SmoothStep(0, 1, Mathf.Min(u, 1-u) / .18f);
        foreach (var r in swimRenderers)
        {
            r.GetPropertyBlock(swimProperties);
            swimProperties.SetFloat(Visibility, opacity);
            r.SetPropertyBlock(swimProperties);
        }
    }
    // 꼬리 치기: 머리 쪽은 거의 안 움직이고 꼬리로 갈수록 크게, 물결이 머리→꼬리로 흐름
    public void Tail(float time)
    {
        float ph = time * Mathf.PI * 2 / tailPeriod;
        foreach (var p in parts)
        {
            for (int i = 0; i < p.v0.Length; i++) { float s = p.w[i], k = s * s; p.v[i] = p.v0[i] + p.up * (tailAmp * k * Mathf.Sin(ph - s * 2.6f)); }
            p.live.vertices = p.v; p.live.RecalculateBounds();
        }
    }
    public void Show(bool on) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }
    public void Hide() { Show(false); transform.position = parkAt; }

    // ---- 게임에서 재생
    public void PassA3() => Pass(a3);
    public void Pass(Path p) { if (!Busy && isActiveAndEnabled) StartCoroutine(Run(p)); }
    // 무작위로 먼 곳 지나가기 한 번(seed를 주면 같은 길)
    public Path WanderPath(int seed = -1)
    {
        var rnd = seed < 0 ? new System.Random() : new System.Random(seed);
        float R(Vector2 r) => Mathf.Lerp(r.x, r.y, (float)rnd.NextDouble());
        float a = (float)rnd.NextDouble() * Mathf.PI * 2, dist = R(distance);
        var n = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var side = new Vector3(n.z, 0, -n.x) * (rnd.Next(2) == 0 ? 1 : -1);
        var mid = center + n * dist; float top = R(depth);
        var from = mid - side * wanderLength / 2; var to = mid + side * wanderLength / 2; from.y = to.y = wanderEndDepth;
        return new Path { from = from, to = to, lift = top - wanderEndDepth, duration = wanderDuration };
    }
    IEnumerator Run(Path p)
    {
        Busy = true; Refresh(); Passing?.Invoke(true);
        for (float t = 0; t < p.duration; t += Time.deltaTime) { PoseAt(p, t / p.duration, Time.time); yield return null; }
        Hide(); Busy = false; Passing?.Invoke(false);
        nextAt = Time.time + UnityEngine.Random.Range(interval.x, interval.y);
    }
    void Update() { if (wander && !Busy && Time.time >= nextAt) Pass(WanderPath()); }
}
}
