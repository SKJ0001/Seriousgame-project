// 갈고리 던지고 당기기 (모습만 — 입력·맞았는지 판정은 게임 쪽). 튜토리얼의 '건지기'를 글 없이 보여 줌
//   겨누기: 물 위 떨어질 자리에 고리(fx_aim) + 손에서 그 자리까지 날아갈 길을 점선 곡선으로
//   던지기: 갈고리가 곡선을 따라 날아가고 밧줄이 손에서 풀려 나감 → 떨어질 때 작은 물 튐(RiseFX)
//   걸림: 물건이 떨어진 자리 가까이 있으면 그 물건에 걸림 표시(fx_catch)가 터지고 갈고리에 매달림
//   당기기: 갈고리(+물건)가 물 위를 끌려옴 → 발 앞에서 손으로 들어 올림 → onPulledIn(물건)
// 오른쪽 반(오른눈): 밧줄 = '줄' 글자가 줄줄이 이어진 잉크색 줄, 점선·고리도 잉크색. 갈고리 자체는 이름이 HookPlayer로 시작하므로 '갈고리' 글자로 보임
// 쓰는 법: hook = 세상의 HookPlayer, cam = 세상 카메라. 게임에서
//   누르고 있는 동안 Aim(물 위 자리) → 놓으면 Throw(자리, 걸릴 물건 또는 null) → 다시 누르면 Pull()
//   상태는 state, 끝나면 onPulledIn. 화면 나누기는 RiseFX와 같음(실제 = realLayer, 오른눈 = textLayer, 한 카메라면 ShowOnly)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rainbow.Playtest.V3Art
{
public class HookThrow : MonoBehaviour
{
    public Camera cam;
    public Transform hook;                                  // HookPlayer (원점 = 가운데, 긴 쪽 = 모델의 위(y), 갈고리 끝 = +y)
    [Header("손에 든 자세 (카메라 기준)")]
    public Vector3 handPos = new(0.36f, -0.9f, 0.7f);    // 오른손에 쥐고 앞으로 기울임 → 화면 오른쪽 아래(오른눈 반)에 자루 끝만 살짝
    public Vector3 handEuler = new(50, -6, 12);
    [Header("그림")]
    public Material lineMat;                                // RainbowV3/GuideLine (복사해서 씀)
    public Texture2D dotTex, ropeTex, ropeTextTex, aimTex, catchTex;
    public Color aimColor = new(1f, 0.92f, 0.96f, 0.95f);
    public float ropeWidth = 0.03f, ropeTextWidth = 0.08f, dotSpacing = 0.16f, glyphSpacing = 0.11f;
    public int realLayer = 0, textLayer = 31;
    [Header("움직임")]
    public float seaLevel = 0, flyTime = 0.65f, arcHeight = 0.7f, pullSpeed = 1.5f, liftTime = 0.5f, catchRadius = 0.7f;
    public float maxDistance = 10f;                          // 던지는 거리 한도(m, 발에서 수평). 수평선 근처를 겨누면 너무 멀리 가서 당기는 데 오래 걸리던 것(Play 확인 12/5) → 이 안으로 줄임
    public float pullStopDistance = 2.4f;                    // 발 앞 이 거리(m)까지 끌려오면 들어 올림 (시야 카메라는 발밑 약 2.3m 안쪽이 안 보임)
    public Action<Transform> onPulledIn;
    public Action onContact;
    public Renderer deckEdge;
    [Min(.1f)] public float handLiftSeconds = 1.2f;
    const float EmptyReturnSeconds = .55f;
    Vector3 waterDirection;
    [HideInInspector] public bool manualTime;
    public static HookThrow I;

    public enum State { Hold, Aim, Fly, Float, Pull, Lift, EmptyReturn }
    public State state { get; private set; }

    LineRenderer arcR, arcT, ropeR, ropeT;
    float now, t0, halfLen = 0.5f; int aimFx = -1;
    Vector3 from, to, liftFrom; Quaternion liftRot; Transform caught; Vector3 caughtOffset;
    static int side;   // 0 둘 다, 1 실제만, 2 오른눈만 (에디터 렌더용)

    void OnEnable() { I = this; }
    void Awake() { Init(); }
    void Update() { if (!manualTime) Step(Time.time); }

    public void Init()
    {
        I = this;
        if (arcR) return;
        LineRenderer L(string n, Texture2D tex, bool ink, int layer, float w, Color c)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false); go.layer = layer;
            var lr = go.AddComponent<LineRenderer>(); var m = new Material(lineMat); m.SetTexture("_MainTex", tex); m.SetColor("_Color", c); m.SetFloat("_UseInk", ink ? 1 : 0);
            lr.sharedMaterial = m; lr.widthMultiplier = w; lr.textureMode = LineTextureMode.Tile; lr.alignment = LineAlignment.View;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false; lr.useWorldSpace = true; lr.positionCount = 0; lr.numCapVertices = 0;
            return lr;
        }
        arcR = L("AimArc_Real", dotTex, false, realLayer, 0.05f, aimColor); arcR.textureScale = new Vector2(1 / dotSpacing, 1);
        arcT = L("AimArc_Text", dotTex, true, textLayer, 0.06f, Color.white); arcT.textureScale = new Vector2(1 / dotSpacing, 1);
        var taper = new AnimationCurve(new Keyframe(0, 0.25f), new Keyframe(0.35f, 0.8f), new Keyframe(1, 1));   // 손 가까이는 가늘게(가까워서 크게 보이므로)
        arcR.widthCurve = taper; arcT.widthCurve = taper;
        ropeR = L("Rope_Real", ropeTex, false, realLayer, ropeWidth, Color.white); ropeR.textureScale = new Vector2(1 / 0.08f, 1);
        ropeT = L("Rope_Text", ropeTextTex, true, textLayer, ropeTextWidth, Color.white); ropeT.textureScale = new Vector2(1 / glyphSpacing, 1);
        if (hook)
        {
            var mfs = hook.GetComponentsInChildren<MeshFilter>(); float lo = 0, hi = 0;
            foreach (var mf in mfs) foreach (var v in mf.sharedMesh.vertices) { float y = hook.InverseTransformPoint(mf.transform.TransformPoint(v)).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
            halfLen = Mathf.Max(0.1f, (hi - lo) * 0.5f);
        }
        state = State.Hold;
    }

    Vector3 Hand => cam.transform.TransformPoint(handPos);
    Quaternion HandRot => cam.transform.rotation * Quaternion.Euler(handEuler);
    Vector3 Tie => hook.TransformPoint(0, -halfLen * 0.9f, 0);      // 밧줄 묶은 곳 = 자루 끝
    Vector3 Tip => hook.TransformPoint(-halfLen * .06f, halfLen * .90f, 0);      // 갈고리 끝
    Vector3 RopeStart => cam.transform.TransformPoint(handPos + new Vector3(-0.02f, -0.05f, 0));
    static Vector3 Arc(Vector3 a, Vector3 b, float h, float s) => Vector3.Lerp(a, b, s) + Vector3.up * (h * 4 * s * (1 - s));

    // ---- 게임이 부르는 것
    float chargeStart;
    public void Aim(Vector3 target)
    {
        if (state != State.Hold && state != State.Aim) return;
        if (state == State.Hold) chargeStart = now;
        state = State.Aim; target = Clamp(target); to = new Vector3(target.x, seaLevel, target.z);
        if (RiseFX.I)
        {
            if (aimFx < 0) aimFx = RiseFX.I.Play(aimTex, to, 0.9f, true, 1.0f, true, true, true, 0.95f);
            else RiseFX.I.Move(aimFx, to);
        }
    }
    Vector3 Clamp(Vector3 p)
    {
        if (!cam) return p; var c = cam.transform.position; var d = new Vector3(p.x - c.x, 0, p.z - c.z);
        return d.magnitude <= maxDistance ? p : new Vector3(c.x, p.y, c.z) + d.normalized * maxDistance;
    }
    public bool IsHauling(Transform item) => caught == item && state >= State.Float;
    public void CancelAim() { if (state == State.Aim) { state = State.Hold; StopAim(); } }
    bool contactOnMesh;
    public void Throw(Vector3 target, Transform item = null, bool directContact = false)
    {
        if (state != State.Hold && state != State.Aim) return;
        StopAim();
        to = Clamp(target);
        contactOnMesh = directContact && (to - target).sqrMagnitude < .0001f;
        if (!contactOnMesh) to.y = seaLevel + .03f;
        from = Tip;
        t0 = now;
        state = State.Fly;
        manualReel = false;
        reelDistance = 0;
        waterDirection = Vector3.ProjectOnPlane(to - cam.transform.position, Vector3.up).normalized;
        if (waterDirection.sqrMagnitude < .001f) waterDirection = Vector3.forward;
        caught = item;
    }
    float reelDistance;
    bool manualReel;
    public void Reel(float distance)
    {
        if (distance <= 0 || (state != State.Float && state != State.Pull)) return;
        manualReel = true;
        reelDistance += distance;
        Pull();
    }

    public void Pull() { if (state == State.Float) state = State.Pull; }

    void StopAim() { if (aimFx >= 0 && RiseFX.I) RiseFX.I.Stop(aimFx); aimFx = -1; arcR.positionCount = arcT.positionCount = 0; }

    // ---- 시간 t(초)까지 진행
    public void Step(float t)
    {
        float dt = Mathf.Max(0, t - now); now = t;
        if (!hook || !cam) return;
        var flatFwd = cam.transform.forward; flatFwd.y = 0; flatFwd.Normalize();
        switch (state)
        {
            case State.Hold:
            case State.Aim:
                float charge = state == State.Aim ? Mathf.SmoothStep(0, 1, (now-chargeStart)/0.32f) : 0;
                hook.SetPositionAndRotation(Hand - cam.transform.forward * (0.16f * charge), HandRot * Quaternion.Euler(-22 * charge,0,0));
                if (state == State.Aim) DrawArc(arcR, arcT, Tip, to, arcHeight); else arcR.positionCount = arcT.positionCount = 0;
                ropeR.positionCount = ropeT.positionCount = 0;
                break;
            case State.Fly:
            {
                float s = Mathf.Clamp01((t - t0) / flyTime);
                var p = Arc(from, to, arcHeight, s); var v = Arc(from, to, arcHeight, Mathf.Min(1, s + 0.02f)) - Arc(from, to, arcHeight, Mathf.Max(0, s - 0.02f));
                hook.SetPositionAndRotation(p, Quaternion.FromToRotation(Vector3.up, v.sqrMagnitude > 1e-6f ? v.normalized : flatFwd));   // 갈고리 끝이 앞서 날아감
                hook.position += p - Tip;
                DrawRope(1 - s);
                if (s >= 1)
                {
                    state = State.Float; t0 = t;
                    if (RiseFX.I) RiseFX.I.Splash(new Vector3(to.x, seaLevel, to.z), 0.9f);
                    if (caught && !contactOnMesh && Vector3.Distance(new Vector3(caught.position.x, 0, caught.position.z), new Vector3(to.x, 0, to.z)) > catchRadius) caught = null;
                    if (caught)
                    {
                        if (RiseFX.I) RiseFX.I.Play(catchTex, caught.position + Vector3.up * 0.1f, 0.8f, false, 0.6f, false, true, true, 1, 0.5f);
                        caughtOffset = caught.position - Tip;
                        onContact?.Invoke();
                    }
                    else
                    {
                        state = State.EmptyReturn;
                        liftFrom = hook.position;
                        liftRot = hook.rotation;
                    }
                }
                break;
            }
            case State.Float:
                LieOnWater(t);
                DrawRope(0.15f);
                break;
            case State.Pull:
            {
                // Stop when the rope end reaches the near edge of the raft.
                float tipDistance = pullStopDistance;
                if (deckEdge)
                {
                    var bounds = deckEdge.bounds;
                    var eye = cam.transform.position;
                    eye.y = bounds.center.y;
                    var outside = eye + waterDirection * (bounds.size.magnitude + Vector3.Distance(eye, bounds.center));
                    if (bounds.IntersectRay(new Ray(outside, -waterDirection), out float enter))
                        tipDistance = Vector3.Distance(eye, outside - waterDirection * enter)
                            + Vector3.Dot(Tip - Tie, waterDirection);
                }
                var home = cam.transform.position + waterDirection * tipDistance;
                home.y = to.y;
                if (Vector3.Dot(to - home, waterDirection) < 0) home = to;
                var p = Vector3.MoveTowards(to, home, manualReel ? reelDistance : pullSpeed * dt);
                reelDistance = Mathf.Max(0, reelDistance - Vector3.Distance(to, p));
                to = p;   // to = 물 위 갈고리 자리
                LieOnWater(t);
                DrawRope(0);
                if ((p - home).sqrMagnitude < 0.0004f) { state = State.Lift; t0 = t; liftFrom = hook.position; liftRot = hook.rotation; }
                break;
            }
            case State.EmptyReturn:
            case State.Lift:
            {
                bool empty = state == State.EmptyReturn;
                float duration = empty ? EmptyReturnSeconds : manualReel ? handLiftSeconds : liftTime;
                float s = Mathf.SmoothStep(0, 1, (t - t0) / duration);
                var rotation = Quaternion.Slerp(liftRot, HandRot, s);
                // Rotate about the grip as the hand takes the weight.
                var tieOffset = Vector3.Scale(new Vector3(0, -halfLen * .9f, 0), hook.lossyScale);
                var grip = Vector3.Lerp(liftFrom + liftRot * tieOffset, Hand + HandRot * tieOffset, s);
                hook.SetPositionAndRotation(grip - rotation * tieOffset + Vector3.up * (.12f * Mathf.Sin(s * Mathf.PI)), rotation);
                if (caught) caught.position = Tip + caughtOffset;
                DrawRope(0);
                if (s >= 1) { state = State.Hold; ropeR.positionCount = ropeT.positionCount = 0; var c = caught; caught = null; onPulledIn?.Invoke(c); }
                break;
            }
        }
        ApplySide();
    }

    // 물 위에 비스듬히 누운 갈고리(끝이 바깥쪽), 걸린 물건은 끝에 매달려 같이 움직임
    void LieOnWater(float t)
    {
        hook.rotation = Quaternion.FromToRotation(Vector3.up, (waterDirection + Vector3.up * .12f).normalized);
        var point = to + Vector3.up * (.02f * Mathf.Sin((t - t0) * 2.3f));
        hook.position += point - Tip;
        if (caught) caught.position = Tip + caughtOffset;
    }

    // 점선 곡선 (손 → 떨어질 자리)
    void DrawArc(LineRenderer r, LineRenderer tx, Vector3 a, Vector3 b, float h)
    {
        const int N = 28; var pts = new Vector3[N];
        for (int i = 0; i < N; i++) pts[i] = Arc(a, b, h, Mathf.Lerp(0.12f, 1, i / (N - 1f)));   // 손 바로 앞은 비움
        foreach (var lr in new[] { r, tx }) { lr.positionCount = N; lr.SetPositions(pts); }
    }
    // 밧줄: 손 → 자루 끝. slack 1 = 많이 늘어짐(풀려 나가는 중), 0 = 팽팽(당기는 중). 물 아래로는 안 내려감
    void DrawRope(float slack)
    {
        const int N = 24; var pts = new Vector3[N]; var a = RopeStart; var b = Tie; float sag = 0.15f + 0.6f * slack;
        for (int i = 0; i < N; i++)
        {
            float s = i / (N - 1f); var p = Vector3.Lerp(a, b, s); p.y -= sag * 4 * s * (1 - s) * Vector3.Distance(a, b) * 0.25f;
            p.y = Mathf.Max(p.y, seaLevel + 0.015f); pts[i] = p;
        }
        foreach (var lr in new[] { ropeR, ropeT }) { lr.positionCount = N; lr.SetPositions(pts); }
    }

    // 에디터 렌더용: 한쪽만 그리기 (0 둘 다 = 레이어로 나눔)
    public static void ShowOnly(int s) { side = s; if (I) I.ApplySide(); }
    void ApplySide()
    {
        bool real = side != 2, text = side != 1;
        if (arcR) { arcR.enabled = ropeR.enabled = real; arcT.enabled = ropeT.enabled = text; }
    }
}

}
