// 시작 화면 — 피그마 S0: 시작 장면(앞을 바라본 뗏목) 위에 제목 "무지개 수면 아래" + "클릭하여 시작"(천천히 깜빡임)
//   클릭하거나 아무 키(Space·Enter)를 누르면 서서히 사라지고 Started 이벤트 → 게임은 그때 첫 튜토리얼 창(A4)을 띄우면 됨
//   떠 있는 동안 AnyOpen = true → 돌기(TurnArrows)·W/S 시야·갈고리는 이걸 보고 막으면 됨
// 제목 그림 = UI/ui_title_logo.png (화면UI/make_title_fx.py — 글자 위쪽은 유막 무지개, 물결선 아래는 잠겨 흔들림)
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
public class TitleScreen : MonoBehaviour
{
    public Texture2D logo;
    public Font font;
    public string startText = "클릭하여 시작";
    public int fontSize = 34;
    public float logoWidth = 1400, logoY = 110;                    // 제목 너비·위에서 떨어진 거리(기준 화면 1920x1080)
    public float startY = 150;                                     // "클릭하여 시작"이 아래에서 떨어진 거리
    public float blinkTime = 1.6f, fadeTime = 0.8f;
    public Color dim = new(0.04f, 0.02f, 0.10f, 0.25f);            // 세상 그림을 살짝 가라앉힘
    public bool showOnAwake = false;   // 시작 제목은 개발 쪽 인트로에서 표시한다.
    public static bool AnyOpen { get; private set; }
    public event Action Started;

    RectTransform root; CanvasGroup group; Text start; float a = 1, target = 1, t;

    void Awake() { Build(); if (showOnAwake) ShowNow(); else HideNow(); }

    void Build()
    {
        if (root) return;
        root = UiBits.Rect("Title", transform); UiBits.Stretch(root);
        group = root.gameObject.AddComponent<CanvasGroup>(); group.interactable = false;
        var d = UiBits.Img(root, "Dim", null, dim); UiBits.Stretch(d.rectTransform);
        var lg = UiBits.Rect("Logo", root); lg.anchorMin = lg.anchorMax = lg.pivot = new Vector2(0.5f, 1);
        lg.anchoredPosition = new Vector2(0, -logoY);
        lg.sizeDelta = new Vector2(logoWidth, logo ? logoWidth * logo.height / logo.width : logoWidth * 0.24f);
        var ri = lg.gameObject.AddComponent<RawImage>(); ri.texture = logo; ri.raycastTarget = false;
        start = UiBits.Txt(root, "Start", font, fontSize, Color.white, TextAnchor.MiddleCenter);
        var rt = start.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0); rt.anchoredPosition = new Vector2(0, startY); rt.sizeDelta = new Vector2(900, fontSize * 2);
        start.text = startText;
        var sh = start.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.05f, 0.06f, 0.14f, 0.9f); sh.effectDistance = new Vector2(3, -3);
    }

    public void ShowNow() { Build(); a = target = 1; t = 0; AnyOpen = true; UiBits.SetAlpha(group, 1); }
    public void HideNow() { Build(); a = target = 0; AnyOpen = false; UiBits.SetAlpha(group, 0); }

    void Update()
    {
        if (target > 0 && a >= 1 && (RbInput.Click || RbInput.Down(KeyCode.Space) || RbInput.Down(KeyCode.Return))) { target = 0; }
        t += Time.deltaTime;
        if (start) { var c = start.color; c.a = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Cos(t * Mathf.PI * 2 / Mathf.Max(blinkTime, 0.1f))); start.color = c; }
        if (a != target)
        {
            a = Mathf.MoveTowards(a, target, Time.deltaTime / Mathf.Max(fadeTime, 0.01f)); UiBits.SetAlpha(group, a);
            if (a <= 0 && AnyOpen) { AnyOpen = false; Started?.Invoke(); }
        }
    }
}
}
