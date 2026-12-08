// 화면 끝 돌기 화살표 — 마우스를 화면 왼쪽/오른쪽 끝(띠)에 가져가면 그쪽 화살표가 옅게 나타나고, 누르면 45° 돌기
//   키보드 ← → 도 그대로 같은 돌기를 부름(키보드 조작을 없애지 않고 마우스를 더한 것)
// 쓰는 법: 화면 Canvas 아래에 RawImage 두 개(왼쪽 끝·오른쪽 끝)를 만들어 left·right에 넣고, sheet = Tutorial/ui_turn_arrow
//   돌기는 onTurn(-1 왼쪽 / +1 오른쪽)으로 알려 줌 → 게임의 시야 돌리기 코드에 연결.
//   간단히 쓰려면 view(카메라를 든 물체)를 넣으면 이 스크립트가 직접 45°씩 부드럽게 돌림
//   화면은 반반이라 왼쪽 화살표 = 실제 화면 위(realTint 밝은색), 오른쪽 화살표 = 오른눈 글자 화면 위(윗눈 textTint 분홍 / 아랫눈 textTintLow 흰색 — RightEyeWords를 따라 저절로)
//   살펴보기 화면처럼 돌면 안 될 때는 active = false (화살표도 숨김)
//   갈고리 겨누기 등 다른 마우스 조작은 TurnArrows.PointerInBand가 true일 때 무시할 것 (끝 띠를 누른 건 돌기)
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Rainbow.Playtest.V2Art
{
public class TurnArrows : MonoBehaviour
{
    public RawImage left, right;
    public Texture2D sheet;                       // ui_turn_arrow (가로 3칸: 보통 · 마우스 올림 · 누름, 오른쪽을 가리킴. 왼쪽은 뒤집어 씀)
    public bool active = true;
    [Range(0.02f, 0.15f)] public float edgeBand = 0.06f;      // 끝 띠 너비(화면 너비 비율)
    [Range(0, 0.4f)] public float bandMarginY = 0.12f;        // 띠의 위·아래 여백(화면 높이 비율) — 구석은 비워 둠
    [Range(0.05f, 0.4f)] public float arrowHeight = 0.16f;    // 화살표 높이(화면 높이 비율)
    public float fadeTime = 0.18f, pressShow = 0.15f;
    public Color realTint = new(1, 1, 1, 0.9f), textTint = new(0.839f, 0.278f, 0.478f, 0.95f), textTintLow = new(1f, 1f, 1f, 0.95f);   // 윗눈 글자 분홍 / 아랫눈 흰색
    public float step = 45, turnTime = 0.25f;
    public Transform view;                        // 넣으면 직접 돌림(비워 두면 onTurn만 부름)
    [Serializable] public class TurnEvent : UnityEvent<int> { }
    public TurnEvent onTurn = new();
    public event Action<int> Turned;

    public static bool PointerInBand { get; private set; }
    public static TurnArrows I { get; private set; }

    float aL, aR, pressL, pressR, yawFrom, yawTo, turnT = 1;

    // 마우스 위치 → -1 왼쪽 끝 / 1 오른쪽 끝 / 0 아님
    public static int Band(Vector2 mouse, Vector2 screen, float band, float marginY)
    {
        if (screen.x <= 0 || screen.y <= 0) return 0;
        float x = mouse.x / screen.x, y = mouse.y / screen.y;
        if (y < marginY || y > 1 - marginY || x < 0 || x > 1) return 0;
        return x < band ? -1 : x > 1 - band ? 1 : 0;
    }
    // 화살표 그림 칸: state 0 보통 · 1 마우스 올림 · 2 누름. flip = 왼쪽 끝용
    public static Rect Cell(int state, bool flip)
    {
        var r = new Rect(Mathf.Clamp(state, 0, 2) / 3f, 0, 1 / 3f, 1);
        if (flip) { r.x += r.width; r.width = -r.width; }
        return r;
    }

#if ENABLE_INPUT_SYSTEM
    static Vector2 MousePos => Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(-1, -1);
    static bool Click => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    static bool KeyLeft => Keyboard.current != null && Keyboard.current.leftArrowKey.wasPressedThisFrame;
    static bool KeyRight => Keyboard.current != null && Keyboard.current.rightArrowKey.wasPressedThisFrame;
#else
    static Vector2 MousePos => Input.mousePosition;
    static bool Click => Input.GetMouseButtonDown(0);
    static bool KeyLeft => Input.GetKeyDown(KeyCode.LeftArrow);
    static bool KeyRight => Input.GetKeyDown(KeyCode.RightArrow);
#endif

    void OnEnable() { I = this; }
    void OnDisable() { if (I == this) I = null; PointerInBand = false; }
    void Start() { if (view) yawFrom = yawTo = view.eulerAngles.y; }

    void Update()
    {
        bool on = active && !NotebookView.AnyOpen && !InspectView.AnyOpen;   // 도감 수첩이 열려 있으면 화살표·← → 모두 쉼(← →는 수첩 칸 고르기)
        int hover = on ? Band(MousePos, new Vector2(Screen.width, Screen.height), edgeBand, bandMarginY) : 0;
        PointerInBand = hover != 0;
        if (on)
        {
            if (hover != 0 && Click) Turn(hover);
            if (KeyLeft) Turn(-1);
            if (KeyRight) Turn(1);
        }
        float k = Time.deltaTime / Mathf.Max(0.01f, fadeTime);
        aL = Mathf.MoveTowards(aL, hover == -1 ? 1 : 0, k); aR = Mathf.MoveTowards(aR, hover == 1 ? 1 : 0, k);
        pressL -= Time.deltaTime; pressR -= Time.deltaTime;
        Draw(left, aL, pressL > 0 ? 2 : 1, true, realTint);
        Draw(right, aR, pressR > 0 ? 2 : 1, false, RightEyeWords.I && RightEyeWords.I.lowerEye ? textTintLow : textTint);   // 아랫눈은 바탕이 어두워 밝은 글자색으로
        if (view && turnT < 1)
        {
            turnT = Mathf.Min(1, turnT + Time.deltaTime / Mathf.Max(0.01f, turnTime));
            var e = view.eulerAngles; e.y = Mathf.LerpAngle(yawFrom, yawTo, Mathf.SmoothStep(0, 1, turnT)); view.eulerAngles = e;
        }
    }

    // 한 칸(45°) 돌기 — 키보드·화살표 누르기 모두 여기로. 시야 각도는 시계 방향(+z에서 오른쪽으로)이 +
    public void Turn(int dir)
    {
        if (!active || dir == 0) return;
        dir = dir < 0 ? -1 : 1;
        if (dir < 0) pressL = pressShow; else pressR = pressShow;
        if (view) { yawFrom = view.eulerAngles.y; yawTo = Mathf.Round((yawTo + dir * step) / step) * step; turnT = 0; }
        onTurn?.Invoke(dir); Turned?.Invoke(dir);
    }

    void Draw(RawImage img, float a, int state, bool flip, Color tint)
    {
        if (!img) return;
        img.enabled = a > 0.01f; if (!img.enabled) return;
        img.texture = sheet; img.uvRect = Cell(state, flip);
        var c = tint; c.a *= a; img.color = c;
        var rt = img.rectTransform; float px = flip ? 0 : 1;
        rt.anchorMin = rt.anchorMax = new Vector2(px, 0.5f); rt.pivot = new Vector2(px, 0.5f);
        var parent = rt.parent as RectTransform; float ph = parent ? parent.rect.height : Screen.height;
        float h = ph * arrowHeight; rt.sizeDelta = new Vector2(h * (64f / 96f), h);
        rt.anchoredPosition = new Vector2(flip ? h * 0.12f : -h * 0.12f, 0);
    }
}

}
