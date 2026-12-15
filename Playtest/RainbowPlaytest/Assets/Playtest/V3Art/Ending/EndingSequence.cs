// 결말 연출 — 피그마 E1~E4
//   E1 몰려옴: 뗏목 둘레 사방의 물 아래에서 팔(ReachArm)들이 차례로 올라와 수면을 뚫음(물 튐은 RiseFX가 저절로).
//            오른눈은 윗눈이면 기호 덩어리, 아랫눈이면 "팔" 글자 — 글자 쌍둥이를 붙이는 방식은 다른 물체와 같음(ArmsShown 이벤트)
//   E2 끌려감: 시야가 기울며 물에 빠짐. 화면 둘 사이 경계선도 같이 기울어 무너짐(left·right를 넣어 주면 이 스크립트가 함)
//   E3 암흑: 칠흑 화면(소리만 — 소리는 게임 몫, Phase 이벤트로 시점을 알 수 있음)
//   E4 빈 뗏목: 맨눈 전체 화면. 뗏목을 밖에서 멀리 봄. 갈고리·가방·팔은 모두 숨김 → 원경의 수면 위에 뗏목만
// 쓰는 법: Play(). 진행 중 막을 것(돌기·W 시야·가방·갈고리 스크립트)은 disableDuring에 넣음
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
public class EndingSequence : MonoBehaviour
{
    public Camera cam;
    public Camera[] follow = new Camera[0];               // 오른눈 글자 카메라 등 같이 움직일 카메라
    public GameObject[] arms = new GameObject[0];         // 처음엔 꺼 둔 팔들(세상 장면 Props 아래 ReachArm_00…)
    public GameObject[] hideAtEnd = new GameObject[0];    // E4에서 숨길 것(갈고리·가방 등)
    public Behaviour[] disableDuring = new Behaviour[0];
    public RawImage left, right;                           // 게임 화면의 왼쪽(실제)·오른쪽(글자) 반. 넣으면 경계 기울임·E4 전체 화면을 함
    [Header("E1 몰려옴")]
    public float riseTime = 5.5f, stagger = 2.2f, armStartDepth = 3.2f, armTopY = 0.05f;   // armTopY = 다 올라온 팔 한가운데 높이(손끝은 수면 위 1m쯤)
    [Header("E2 끌려감")]
    public float fallTime = 3f, fallPitch = 72f, fallRoll = 32f, fallDepth = 0.9f, splitTilt = 28f;
    [Header("E3 암흑 / E4 빈 뗏목")]
    public float darkTime = 3f, emptyFade = 2.5f;
    public Vector3 emptyCamPos = new(4.2f, 2.1f, -7.6f), emptyLookAt = new(0, 0.35f, -0.3f);
    public float emptyFov = 40;
    public bool hideFloatingItems = true;                  // E4에서 Props 아래 작은 물건(건질 물건 등)도 숨김 → 수면 위에 뗏목만
    public Color underwater = new(0.05f, 0.04f, 0.12f, 1);

    [Header("F1 플레이어 끌림")]
    public PlayerDragPose playerDragPrefab;
    public Transform seatedPlayer;
    public CorpseDress dressing;

    PlayerDragPose activeDrag;
    bool waterEntry;
    public event Action<GameObject[]> ArmsShown;
    public event Action<string> Phase;                     // "E1" "E2" "E3" "E4" "end"
    public bool Playing { get; private set; }

    Vector3[] armTop; Image veil; RectTransform maskRt; Vector3 rightPos;

    void Awake() { Remember(); }
    public void Remember()
    {
        armTop = new Vector3[arms.Length];
        for (int i = 0; i < arms.Length; i++) if (arms[i]) { var p = arms[i].transform.position; p.y = armTopY; armTop[i] = p; }
    }

    // ---- 한 순간의 모습(에디터 렌더도 씀)
    public float ArmDelay(int i) => (i * 0.618f % 1f) * stagger;          // 고르게 흩어진 출발 시각
    public void PoseArms(float t)
    {
        if (armTop == null || armTop.Length != arms.Length) Remember();
        for (int i = 0; i < arms.Length; i++)
        {
            if (!arms[i]) continue;
            float s = Mathf.Clamp01((t - ArmDelay(i)) / (riseTime - stagger)); s = 1 - (1 - s) * (1 - s);   // 빠르게 올라와 수면 근처에서 느려짐
            arms[i].transform.position = armTop[i] - new Vector3(0, armStartDepth * (1 - s), 0) + new Vector3(0, 0.04f * Mathf.Sin(t * 2.1f + i), 0);
        }
    }
    // u: 0~1. 앞으로 숙이며 옆으로 기울고, 끝으로 갈수록 빨리 물속으로
    public void FallPose(Vector3 eye, float yaw, float u, float pitch0)
    {
        float e = u * u, s = Mathf.SmoothStep(0, 1, u);
        var q = Quaternion.Euler(0, yaw, 0);
        var pos = eye + q * new Vector3(0, 0, 0.9f * s); pos.y = Mathf.Lerp(eye.y, -fallDepth, e);
        cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(Mathf.Lerp(pitch0, fallPitch, s), yaw, Mathf.Lerp(0, fallRoll, s)));
        foreach (var c in follow) if (c) c.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
    }
    public float SplitAngle(float u) => Mathf.SmoothStep(0, 1, u) * splitTilt;
    public float UnderwaterAmount() => Mathf.Clamp01((0.05f - cam.transform.position.y) / 0.7f);
    public void EmptyPose()
    {
        cam.transform.position = emptyCamPos; cam.transform.LookAt(emptyLookAt); cam.fieldOfView = emptyFov;
        foreach (var g in hideAtEnd) if (g) g.SetActive(false);
        foreach (var a in arms) if (a) a.SetActive(false);
        var props = GameObject.Find("Props");
        if (hideFloatingItems && props)
            foreach (Transform c in props.transform)
            {
                if (c.name.StartsWith("Raft")) continue;
                var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.extents.magnitude < 1.5f) c.gameObject.SetActive(false);
            }
    }

    public PlayerDragPose CreatePlayerDrag(bool keepArms = false)
    {
        var pose = Instantiate(playerDragPrefab, seatedPlayer.position, seatedPlayer.rotation, seatedPlayer.parent);
        pose.transform.localScale = seatedPlayer.localScale;
        seatedPlayer.gameObject.SetActive(false);
        foreach (var prop in hideAtEnd) if (prop) prop.SetActive(false);
        if (!keepArms) foreach (var distantArm in arms) if (distantArm) distantArm.SetActive(false);
        waterEntry = false;
        pose.Pose(0);
        return pose;
    }

    public void SamplePlayerDrag(PlayerDragPose pose, float t)
    {
        var previous = pose.Contact;
        pose.Pose(t);
        pose.View(cam,t);
        bool hasSeparateEye = false;
        foreach (var eye in follow)
        {
            if (!eye || eye == cam) continue;
            pose.View(eye,t);
            hasSeparateEye = true;
        }
        if (hasSeparateEye) pose.FirstPersonView(cam,t);
        var fx = RiseFX.I;
        if (fx && !waterEntry && t > .70f && pose.Contact.y <= fx.WaterHeightAt(pose.Contact))
        {
            float above = previous.y - fx.WaterHeightAt(previous);
            float below = pose.Contact.y - fx.WaterHeightAt(pose.Contact);
            var crossing = Vector3.Lerp(previous, pose.Contact, Mathf.InverseLerp(above,below,0));
            fx.EntrySplash(crossing,1.55f,0);
            waterEntry = true;
        }
    }

    // The story controller can also yield this beat directly after E5.
    public IEnumerator PlayerDrag()
    {
        if (activeDrag || !playerDragPrefab || !seatedPlayer) yield break;
        activeDrag = CreatePlayerDrag();
        try
        {
            for (float elapsed = 0; elapsed < PlayerDragPose.Duration; elapsed += Time.deltaTime)
            {
                SamplePlayerDrag(activeDrag,elapsed / PlayerDragPose.Duration);
                yield return null;
            }
            SamplePlayerDrag(activeDrag,1);
        }
        finally
        {
            if (activeDrag) Destroy(activeDrag.gameObject);
            activeDrag = null;
        }
    }

    // ---- 게임에서 재생
    public void Play() { if (!Playing) StartCoroutine(Run()); }
    IEnumerator Run()
    {
        Playing = true; foreach (var b in disableDuring) if (b) b.enabled = false;
        var canvas = right ? right.canvas : left ? left.canvas : null;
        if (canvas) { veil = UiBits.Img(canvas.transform, "EndingVeil", null, new Color(0, 0, 0, 0)); UiBits.Stretch(veil.rectTransform); veil.transform.SetAsLastSibling(); }
        // E1
        Phase?.Invoke("E1");
        foreach (var a in arms) if (a) a.SetActive(true);
        Remember(); PoseArms(0); ArmsShown?.Invoke(arms); if (RiseFX.I) RiseFX.I.Collect();
        for (float t = 0; t < riseTime + 1f; t += Time.deltaTime) { PoseArms(t); yield return null; }
        // E2
        Phase?.Invoke("E2");
        if (dressing && !dressing.AllCorrect && playerDragPrefab && seatedPlayer)
        {
            yield return PlayerDrag();
        }
        else
        {
            var eye = cam.transform.position; float yaw = cam.transform.eulerAngles.y, p0 = cam.transform.eulerAngles.x; if (p0 > 180) p0 -= 360;
            if (left) { left.rectTransform.anchorMin = Vector2.zero; left.rectTransform.anchorMax = Vector2.one; left.rectTransform.offsetMin = left.rectTransform.offsetMax = Vector2.zero; left.uvRect = new Rect(0, 0, 1, 1); }
            for (float t = 0; t < fallTime; t += Time.deltaTime)
            {
                float u = t / fallTime; PoseArms(riseTime + 1 + t); FallPose(eye, yaw, u, p0); TiltSplit(SplitAngle(u));
                if (veil) veil.color = Color.Lerp(new Color(underwater.r, underwater.g, underwater.b, 0), underwater, UnderwaterAmount() * 0.85f + Mathf.Max(0, u - 0.8f) * 0.75f);
                yield return null;
            }
        }
        // E3
        Phase?.Invoke("E3");
        if (veil) veil.color = Color.black;
        if (right) right.enabled = false;
        EmptyPose();
        yield return new WaitForSeconds(darkTime);
        // E4
        Phase?.Invoke("E4");
        for (float t = 0; t < emptyFade; t += Time.deltaTime) { if (veil) veil.color = new Color(0, 0, 0, 1 - Mathf.SmoothStep(0, 1, t / emptyFade)); yield return null; }
        if (veil) veil.color = new Color(0, 0, 0, 0);
        Phase?.Invoke("end"); Playing = false;
    }

    // 경계선 기울이기: 오른쪽 그림을 회전한 가림판(Mask) 안에 넣고, 그림 자체는 화면에 그대로 둠
    void TiltSplit(float angle)
    {
        if (!right) return;
        if (!maskRt)
        {
            maskRt = UiBits.Rect("SplitMask", right.transform.parent); maskRt.SetSiblingIndex(right.transform.GetSiblingIndex());
            var cv = right.canvas.GetComponent<RectTransform>();
            maskRt.anchorMin = maskRt.anchorMax = new Vector2(0.5f, 0.5f); maskRt.pivot = new Vector2(0, 0.5f); maskRt.anchoredPosition = Vector2.zero;
            maskRt.sizeDelta = new Vector2(cv.rect.width * 2, cv.rect.height * 4);
            var mi = maskRt.gameObject.AddComponent<Image>(); mi.raycastTarget = false; maskRt.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            rightPos = right.rectTransform.position; right.transform.SetParent(maskRt, true);
        }
        maskRt.localRotation = Quaternion.Euler(0, 0, -angle);
        right.rectTransform.rotation = Quaternion.identity; right.rectTransform.position = rightPos;
    }
}
}
