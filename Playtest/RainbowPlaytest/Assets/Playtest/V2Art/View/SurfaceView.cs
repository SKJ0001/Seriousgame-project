// 수면 확대(W 시야) — 피그마 A4b: W = 확대, S = 원래 화면 (↑ ↓도 같음)
//   12/7 바꿈(사용자: 수면으로 너무 다가가 떠오르는 물건을 볼 수 없음 → 뗏목과 배경만 안 보이게 경계를 딱 잡고 바다는 다 보이게):
//   앉은 자리 그대로 확대만 함. 화면 아래 끝 = 뗏목 바로 바깥(대각선 모서리 1.8m도 안 보이는 24.5° 아래),
//   위 끝 = 수평선 바로 아래(물 위 13m — 가장 가까운 배경 바지선 18.5m보다 앞, 갈고리 거리 10m는 다 들어옴) → 14.4° 숙이고 세로 화각 20.2°
//   가방은 숨김. 오른눈은 물 아래를 더 깊이(seeDepth 2.5 → 7m) 비춤
//   화각이 좁아 W 시야 한 화면의 가로는 약 35°(평소 약 96°) — 45°씩 돌면 화면 사이에 조금씩 빈 곳이 생김
//   W 시야에서도 돌기(TurnArrows·← →)와 갈고리 던지기는 그대로 됨: 이 스크립트는 카메라의 좌우 방향(y 각도)은 건드리지 않음
// 쓰는 법: 세상 카메라(Main Camera)에 붙이고, 오른눈 글자 카메라를 follow에 넣음. 가방처럼 W 시야에서 숨길 것은 hideNear에 넣음
//   게임에서 직접 부르려면 SetNear(true/false) — keys를 끄면 W/S를 이 스크립트가 읽지 않음
//   카메라 위치·숙임은 LateUpdate에서 정함(다른 스크립트가 Update에서 좌우만 돌리면 같이 맞음)
using System;
using UnityEngine;

namespace Rainbow.Playtest.V2Art
{
[DefaultExecutionOrder(100)]
public class SurfaceView : MonoBehaviour
{
    public Camera cam;                                    // 비우면 이 물체의 카메라
    public Camera[] follow = new Camera[0];               // 위치·방향·화각을 그대로 따라올 카메라(오른눈 글자 카메라)
    public Vector3 eye = new(0, 0.95f, -0.3f);            // 평소 눈 자리(뗏목 한가운데에 앉은 자리, 세상 장면과 같은 값)
    public float farPitch = 10, farFov = 64;              // 평소: 10° 내려다봄 → 화면 아래에 뗏목 가장자리가 띠로 보임
    public Vector3 nearOffset = Vector3.zero;             // W 시야에서 눈이 옮겨 가는 만큼(보는 방향 기준). 0 = 같은 자리에서 확대만
    public float nearPitch = 14.4f, nearFov = 20.2f;
    public float moveTime = 0.35f;                         // 바뀌는 데 걸리는 시간(초)
    public float nearSeeDepth = 7f;                        // W 시야에서 오른눈(윗눈)이 물 아래를 비추는 깊이(m). 0 = 바꾸지 않음
    public GameObject[] hideNear = new GameObject[0];      // W 시야에서 숨길 것(가방 등)
    public bool keys = true;                               // W/S(↑/↓)를 이 스크립트가 직접 읽음

    public bool Near { get; private set; }
    public float Amount => k;                              // 0 = 평소, 1 = W 시야 (바뀌는 중엔 그 사이)
    public event Action<bool> Changed;                     // 튜토리얼 창 A4b("W·S 한 번씩")에 쓰기 좋음
    public static SurfaceView I { get; private set; }

    float k, farSee = -1;

    void OnEnable() { I = this; if (!cam) cam = GetComponent<Camera>(); }
    void OnDisable() { if (I == this) I = null; }

    public void SetNear(bool on)
    {
        if (on == Near) return;
        Near = on;
        if (on) foreach (var g in hideNear) if (g) g.SetActive(false);
        Changed?.Invoke(on);
    }

    public void ReturnToDefault()
    {
        SetNear(false);
        k = 0;
        ApplyView();  // 살펴보기가 글자 셰이더를 설정하기 전에 수면 시야 복원을 끝낸다.
    }

    // 카메라를 좌우 방향 yaw(도), 숙임 정도 s(0 = 평소, 1 = W 시야)에 맞춤. 에디터 렌더도 이걸 씀
    public void Pose(float yaw, float s)
    {
        if (!cam) cam = GetComponent<Camera>();
        var q = Quaternion.Euler(0, yaw, 0);
        cam.transform.SetPositionAndRotation(eye + q * nearOffset * s, Quaternion.Euler(Mathf.Lerp(farPitch, nearPitch, s), yaw, 0));
        cam.fieldOfView = Mathf.Lerp(farFov, nearFov, s);
        foreach (var c in follow) if (c) { c.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation); c.fieldOfView = cam.fieldOfView; }
    }

    void Update()
    {
        if (!keys || NotebookView.AnyOpen || InspectView.AnyOpen) return;   // 수첩이 열려 있으면 ↑ ↓는 수첩 칸 고르기
        if (RbInput.Down(KeyCode.W) || RbInput.Down(KeyCode.UpArrow)) SetNear(true);
        if (RbInput.Down(KeyCode.S) || RbInput.Down(KeyCode.DownArrow)) SetNear(false);
    }

    void LateUpdate()
    {
        if (!cam) return;
        k = Mathf.MoveTowards(k, Near ? 1 : 0, Time.deltaTime / Mathf.Max(moveTime, 0.01f));
        ApplyView();
    }

    void ApplyView()
    {
        if (!Near && k <= 0) foreach (var g in hideNear) if (g && !g.activeSelf) g.SetActive(true);   // 다 돌아온 뒤에 다시 보임
        float s = Mathf.SmoothStep(0, 1, k);
        Pose(cam.transform.eulerAngles.y, s);
        var w = RightEyeWords.I;
        if (w && nearSeeDepth > 0)
        {
            if (k > 0) { if (farSee < 0) farSee = w.seeDepth; w.SetSeeDepth(Mathf.Lerp(farSee, nearSeeDepth, s)); }
            else if (farSee >= 0) { w.SetSeeDepth(farSee); farSee = -1; }   // 다 돌아오면 원래 깊이로
        }
    }
}

}
