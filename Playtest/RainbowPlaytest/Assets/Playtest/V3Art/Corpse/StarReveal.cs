// 별 완성 컷 (12/13 밤, 사용자 요청) — 시체 꾸미기 12자리가 다 맞아 별(✦)이 닫히는 순간, 시야가 천천히 떠올라
//   시체 바로 위에서 내려다봄(별 전체가 한 화면에) → 잠시 머묾 → 원래 보던 자리로 돌아옴. 효과 없이 내려다보기만(사용자 선택)
//   S 숙임 화면은 시체의 머리 쪽 반만 보여서, 다 꾸며도 별 모양이 한눈에 안 보이므로 만든 컷
//   위에서 볼 때도 숙임 화면처럼 머리 = 화면 왼쪽, 시체가 가로로 누움 → 왼쪽 반(맨눈)에 머리 쪽, 오른쪽 반(오른눈 글자)에 발 쪽
// 쓰는 법: 세상 장면의 StarReveal(메뉴 1이 만듦)이 CorpseDress.Dressed를 듣고 있다가 AllCorrect가 처음 되는 순간 저절로 Play()
//   직접 부르려면 StarReveal.I.Play() / 저절로 틀지 않으려면 auto = false
//   도는 동안 돌기·W/S·가방·갈고리 스크립트를 잠깐 끄고(끝나면 원래대로), 가방·손은 숨김. 끝나면 Finished 이벤트
//   오른눈 글자 카메라는 follow에 넣음(SurfaceView.follow와 같은 것)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rainbow.Playtest.V3Art
{
public class StarReveal : MonoBehaviour
{
    public CorpseDress dress;                              // 시체(꾸미기)
    public Camera cam;                                     // 세상 카메라
    public Camera[] follow = new Camera[0];                // 같이 움직일 카메라(오른눈 글자 카메라)
    public GameObject[] hide = new GameObject[0];          // 도는 동안 숨길 것(가방 등)
    public bool auto = true;                               // 다 맞는 순간 저절로 틂
    public float delay = 0.6f;                             // 마지막 물건이 놓이고 떠오르기 시작할 때까지(초)
    public float riseTime = 2.2f, holdTime = 3.0f, backTime = 1.6f;
    public float topFov = 50f;                             // 위에서 볼 때 세로 화각
    public float margin = 1.12f;                           // 별 길이(머리맡 액자 ~ 발 아래 상자)에 더할 여유
    public event Action Started, Top, Finished;            // 떠오르기 시작 / 다 떠오름 / 돌아옴
    public bool Playing { get; private set; }
    public static StarReveal I { get; private set; }

    bool played;
    void OnEnable() { I = this; if (dress) dress.Dressed += OnDressed; }
    void OnDisable() { if (I == this) I = null; if (dress) dress.Dressed -= OnDressed; }
    void OnDressed(string item, bool ok) { if (auto && ok && !played && dress.AllCorrect) Play(); }

    // 위에서 내려다보는 자리: 별 한가운데 위, 머리→발 방향이 화면 왼쪽→오른쪽
    public void TopPose(out Vector3 pos, out Quaternion rot, float aspect)
    {
        Transform d = dress ? dress.transform.Find("Dressing") : null;
        Vector3 head = Spot(d, "FamilyPhoto", dress ? dress.transform.position : Vector3.zero), feet = Spot(d, "TinBox", head);
        var axis = feet - head; axis.y = 0; if (axis.sqrMagnitude < 1e-4f) axis = Vector3.right;
        var mid = (head + feet) * 0.5f;
        var rs = dress ? dress.GetComponentsInChildren<Renderer>() : new Renderer[0];
        if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); mid.y = b.max.y; }   // 가로 = 별 한가운데(액자~상자), 높이 = 시체·물건 맨 위
        float half = axis.magnitude * 0.5f * margin;
        float hFov = 2 * Mathf.Atan(Mathf.Tan(topFov * 0.5f * Mathf.Deg2Rad) * aspect);
        float h = half / Mathf.Tan(hFov * 0.5f);
        pos = mid + Vector3.up * h;
        var right = axis.normalized;                                  // 화면 오른쪽 = 발 쪽
        rot = Quaternion.LookRotation(Vector3.down, Vector3.Cross(Vector3.down, right));
    }
    public static Vector3 Spot(Transform dressing, string n, Vector3 fallback)
    {
        var t = dressing ? dressing.Find(n) : null; if (!t) return fallback;
        foreach (Transform c in t) if (c.name.EndsWith("_Place")) { t = c; break; }   // 물건 모델만(같이 붙은 별 끈은 가운데로 뻗어 있어 빼고 잼)
        var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return t.position;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b.center;
    }

    // u: 0 = 처음 자리, 1 = 위. 에디터 렌더도 이걸 씀
    public void PoseAt(Vector3 p0, Quaternion r0, float fov0, float u)
    {
        if (!cam) return;
        TopPose(out var p1, out var r1, cam.aspect);
        float s = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u));
        var lift = Vector3.up * Mathf.Sin(s * Mathf.PI) * 0.15f;     // 곧장 가지 않고 살짝 떠올랐다 내려옴
        cam.transform.SetPositionAndRotation(Vector3.Lerp(p0, p1, s) + lift, Quaternion.Slerp(r0, r1, s));
        cam.fieldOfView = Mathf.Lerp(fov0, topFov, s);
        foreach (var c in follow) if (c) { c.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation); c.fieldOfView = cam.fieldOfView; }
    }

    public void Play() { if (!Playing && isActiveAndEnabled) StartCoroutine(Run()); }
    IEnumerator Run()
    {
        Playing = true; played = true;
        if (!cam) cam = Camera.main;
        // 도는 동안 끌 것: 카메라를 움직이거나 키를 읽는 스크립트
        var off = new List<Behaviour>();
        foreach (var b in FindObjectsByType<SurfaceView>().Cast<Behaviour>()
                 .Concat(FindObjectsByType<TurnArrows>()).Concat(FindObjectsByType<BagView>())
                 .Concat(FindObjectsByType<HookThrow>()).Concat(FindObjectsByType<HandCover>()))
            if (b.enabled) { b.enabled = false; off.Add(b); }
        var hid = hide.Where(g => g && g.activeSelf).ToList(); foreach (var g in hid) g.SetActive(false);
        Vector3 p0 = cam.transform.position; Quaternion r0 = cam.transform.rotation; float f0 = cam.fieldOfView;
        yield return new WaitForSeconds(delay);
        Started?.Invoke();
        for (float t = 0; t < riseTime; t += Time.deltaTime) { PoseAt(p0, r0, f0, t / riseTime); yield return null; }
        PoseAt(p0, r0, f0, 1); Top?.Invoke();
        yield return new WaitForSeconds(holdTime);
        for (float t = 0; t < backTime; t += Time.deltaTime) { PoseAt(p0, r0, f0, 1 - t / backTime); yield return null; }
        PoseAt(p0, r0, f0, 0);
        foreach (var g in hid) if (g) g.SetActive(true);
        foreach (var b in off) if (b) b.enabled = true;
        Playing = false; Finished?.Invoke();
    }
}
}
