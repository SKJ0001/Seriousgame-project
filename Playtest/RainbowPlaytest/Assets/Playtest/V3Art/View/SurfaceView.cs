// 수면 확대(W 시야)·시체 내려다보기(S 숙임) — 피그마 A4b + 팀 노션 12/13
//   12/13 바꿈: 세 단계 — S 숙임(뗏목 위 시체를 내려다봄) ↔ 평소 ↔ W 확대(수면). W는 한 단계 위로, S는 한 단계 아래로 (↑ ↓도 같음)
//     평소에서 S = 숙임, 숙임에서 W = 평소, 평소에서 W = 확대, 확대에서 S = 평소
//     숙임: 시체 쪽(downYaw = 앞 0°)으로 고개를 돌리며 숙임(downPitch°) — 피그마 스토리보드: 숙이면 늘 시체가 화면 가운데에 가로로 누워 보임(머리 왼쪽)
//       (12/13 사용자 확정 "시체 쪽으로 돌기"). 옆·뒤를 보다가 S를 눌러도 앞으로 돌며 숙이고, W로 돌아오면 원래 보던 방향으로 돌아옴
//       숙인 동안에는 복귀와 렌즈 교체만 허용한다. FirstPlay에서 입력을 관리한다.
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

namespace Rainbow.Playtest.V3Art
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
    public float downPitch = 46f, downFov = 74f;           // S 숙임: 46° 내려다보고 조금 넓게 → 앞 0.6m에 누운 시체(발 아래 상자~머리맡 액자 2.2m)가 화면 가로에 다 들어옴
    public Vector3 downOffset = Vector3.zero;              // 숙일 때 눈이 옮겨 가는 만큼(보는 방향 기준). 0 = 고개만 숙임
    public GameObject[] hideDown = new GameObject[0];      // 숙임에서 숨길 것(가방)
    public bool faceCorpse = true;                         // 숙일 때 시체 쪽(downYaw)으로 돌림
    public float downYaw = 0;                              // 시체가 있는 방향(앉은 자리 앞 = 0°)
    public float moveTime = 0.35f;                         // 바뀌는 데 걸리는 시간(초)
    public float nearSeeDepth = 7f;                        // W 시야에서 오른눈(윗눈)이 물 아래를 비추는 깊이(m). 0 = 바꾸지 않음
    public GameObject[] hideNear = new GameObject[0];      // W 시야에서 숨길 것(가방 등)
    public bool keys = true;                               // W/S(↑/↓)를 이 스크립트가 직접 읽음

    public bool keepGearHidden;
    public bool Near => level > 0;
    public bool Down => level < 0;
    public int Level => level;                             // -1 = S 숙임, 0 = 평소, 1 = W 확대
    public float Amount => k;                              // -1 = 숙임, 0 = 평소, 1 = W 시야 (바뀌는 중엔 그 사이)
    public bool Leaning => level < 0 || k < 0;             // 숙였거나 숙이는/돌아오는 중 — 돌기·건지기·도감를 막을 때
    public event Action<bool> Changed;                     // W 확대 켜짐/꺼짐 — 튜토리얼 창 A4b("W·S 한 번씩")에 쓰기 좋음
    public event Action<int> LevelChanged;                 // 세 단계 중 어디로 갔는지(-1 / 0 / 1)
    public static SurfaceView I { get; private set; }

    float k, farSee = -1, baseYaw; int level; bool haveBase;

    void OnEnable() { I = this; if (!cam) cam = GetComponent<Camera>(); }
    void OnDisable() { if (I == this) I = null; }

    [NonSerialized] public float observationPan;

    public void ReturnFacingCorpse()
    {
        baseYaw = downYaw;
        SetDown(false);
    }

    public void SetNear(bool on) => SetLevel(on ? 1 : 0);
    public void SetDown(bool on) => SetLevel(on ? -1 : 0);
    public void SetLevel(int to)
    {
        to = Mathf.Clamp(to, -1, 1); if (to == level) return;
        bool wasNear = Near;
        if (to < 0 && !haveBase) { baseYaw = cam ? cam.transform.eulerAngles.y : 0; haveBase = true; }   // 숙이기 전에 보던 방향
        level = to;
        if (Near) foreach (var g in hideNear) if (g) g.SetActive(false);
        if (Down) foreach (var g in hideDown) if (g) g.SetActive(false);
        if (wasNear != Near) Changed?.Invoke(Near);
        LevelChanged?.Invoke(level);
    }

    // 카메라를 좌우 방향 yaw(도), 정도 s(-1 = S 숙임, 0 = 평소, 1 = W 시야)에 맞춤. 에디터 렌더도 이걸 씀
    public void Pose(float yaw, float s)
    {
        if (!cam) cam = GetComponent<Camera>();
        var q = Quaternion.Euler(0, yaw, 0);
        if (s >= 0)
        {
            cam.transform.SetPositionAndRotation(eye + q * nearOffset * s, Quaternion.Euler(Mathf.Lerp(farPitch, nearPitch, s), yaw, 0));
            cam.fieldOfView = Mathf.Lerp(farFov, nearFov, s);
        }
        else
        {
            float d = -s;
            cam.transform.SetPositionAndRotation(eye + q * (downOffset + Vector3.right * observationPan) * d, Quaternion.Euler(Mathf.Lerp(farPitch, downPitch, d), yaw, 0));
            cam.fieldOfView = Mathf.Lerp(farFov, downFov, d);
        }
        foreach (var c in follow) if (c) { c.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation); c.fieldOfView = cam.fieldOfView; }
    }

    void Update()
    {
        if (!keys || NotebookView.AnyOpen || InspectView.AnyOpen || TitleScreen.AnyOpen) return;   // 수첩이 열려 있으면 ↑ ↓는 수첩 칸 고르기
        if (RbInput.Down(KeyCode.W) || RbInput.Down(KeyCode.UpArrow)) SetLevel(level + 1);
        if (RbInput.Down(KeyCode.S) || RbInput.Down(KeyCode.DownArrow)) SetLevel(level - 1);
    }

    public void ReturnToDefault()
    {
        SetLevel(0);
        k = 0;
        LateUpdate(); // 살펴보기 전에 두 카메라와 수면 깊이를 먼저 복원한다.
    }

    void LateUpdate()
    {
        if (!cam) return;
        k = Mathf.MoveTowards(k, level, Time.deltaTime / Mathf.Max(moveTime, 0.01f));
        if (!keepGearHidden && level == 0 && k == 0) foreach (var g in hideNear) if (g && !g.activeSelf) g.SetActive(true);   // 다 돌아온 뒤에 다시 보임
        if (!keepGearHidden && level == 0 && k == 0) foreach (var g in hideDown) if (g && !g.activeSelf) g.SetActive(true);
        float s = Mathf.Sign(k) * Mathf.SmoothStep(0, 1, Mathf.Abs(k));
        float yaw = cam.transform.eulerAngles.y;
        if (haveBase)
        {
            yaw = faceCorpse ? Mathf.LerpAngle(baseYaw, downYaw, Mathf.Max(0, -s)) : baseYaw;
            if (level >= 0 && k >= 0) { yaw = baseYaw; haveBase = false; observationPan = 0; }   // 다 돌아옴 → 원래 방향
        }
        Pose(yaw, s);
        var w = RightEyeWords.I;
        if (w && nearSeeDepth > 0)
        {
            if (k > 0) { if (farSee < 0) farSee = w.seeDepth; w.SetSeeDepth(Mathf.Lerp(farSee, nearSeeDepth, s)); }
            else if (farSee >= 0) { w.SetSeeDepth(farSee); farSee = -1; }   // 다 돌아오면 원래 깊이로
        }
    }
}
}
