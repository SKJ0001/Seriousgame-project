// 튜토리얼 창 — 피그마 v2: 화면 위 가운데, 파란 상자(흰 테두리·그림자) 안에 조작 키(흰 바탕 파란 글자) + 설명 한 줄
//   필요한 순간에 뜨고, 플레이어가 한 번 해 보면 Done()으로 사라짐. 사라지고 0.5초 뒤에 다음 창(줄 서 있으면)
// 쓰는 법: Show(Step.A4) 또는 Show("설명", "키1", "키2") → 해냈을 때 Done()
//   단계별 문장은 피그마 A/B 표를 따르되, 우리가 유지하기로 한 조작(← → 와 화면 끝 화살표, 갈고리 누르고 놓으면 자동 회수)에 맞춤
//   12/13 스토리보드 맞춤: W = 수면 쪽으로 확대, S = 고개 숙여 빈사람 보기(사용자 확정). 새 창 B5(빈사람 장식 이름)·B7a(장식 확인)·E2(결말 전 확인)
//   이름 맞춤: 우리 B7_Notebook = 피그마 B8(도감), 우리 B7a_CheckCorpse = 피그마 B7(장식 확인). 문장 확정은 기획 몫 — 여기 문장은 임시
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
public class TutorialWindow : MonoBehaviour
{
    public enum Step { A4_Look, A4b_Surface, A5_Catch, A7_Inspect, A8_Name, A9_Swap, B4_NameNeedsUpper, B5_NameForCorpse, B7a_CheckCorpse, B7_Notebook, E2_CheckCorpse }
    public static readonly Dictionary<Step, (string sentence, string[] keys)> Steps = new()
    {
        [Step.A4_Look] = ("AD 키나 ← →, 또는 화면 끝 클릭으로 양쪽을 둘러보세요", System.Array.Empty<string>()),
        [Step.A4b_Surface] = ("수면을 확대해 보세요.", new[] { "W" }),
        [Step.A5_Catch] = ("길게 눌러 겨누고 놓으면 물건을 건집니다.", new[] { "클릭" }),
        [Step.A7_Inspect] = ("돌려 보세요. 휠로 크기를 조절합니다.", new[] { "드래그" }),
        [Step.A8_Name] = ("숫자 키나 클릭으로 이름을 고른 뒤 명명하세요.", new[] { "1", "2", "3" }),
        [Step.A9_Swap] = ("방금 건진 렌즈로 바꿔 보세요.", new[] { "SPACE" }),
        [Step.B4_NameNeedsUpper] = ("윗눈으로 바꿔야 이름을 지을 수 있습니다.", new[] { "SPACE" }),
        [Step.B5_NameForCorpse] = ("빈사람을 장식할 이름을 고르세요.", new[] { "1", "2", "3" }),
        [Step.B7a_CheckCorpse] = ("고개를 숙여 빈사람을 확인하세요.", new[] { "S" }),
        [Step.B7_Notebook] = ("키를 누르거나 가방을 클릭해 도감을 여세요.", new[] { "Tab" }),
        [Step.E2_CheckCorpse] = ("빈사람이 잘 장식되었는지 확인하세요.", new[] { "S" }),
    };

    public Sprite box, keycap;                                     // v2부터 안 씀(상자·키는 UiBits.Box·Cap이 그림). 씬 연결 유지용
    public Font font;
    public int fontSize = 30;
    public float topMargin = 44, fadeTime = 0.25f, nextDelay = 0.5f;
    public float maxTextWidth = 900;                                // 문장이 이보다 길면 비슷한 길이 두 줄로(오른쪽 위 Space 힌트와 겹치지 않게)
    public event Action<string> Shown, Hidden;

    RectTransform win; Text text; RectTransform keys; CanvasGroup group;
    readonly Queue<(string, string[])> queue = new();
    float a, target, wait; bool showing;
    public bool Showing => showing;

    void Awake() { Build(); UiBits.SetAlpha(group, 0); }

    // 피그마 v2 「튜토리얼 창」: 파란 상자(#192EB2) · 흰 테두리 4 · 그림자 8,8 · 여백 28/16 · 간격 22
    //   키 = 흰 바탕 파란 굵은 글자 28(여백 20/8), 문장 = 흰 글자 32
    const int SentenceSize = 32, KeySize = 28;   // 피그마 36·32에서 한 단계 줄임

    void Build()
    {
        if (win) return;
        win = UiBits.Rect("TutorialWindow", transform);
        win.anchorMin = win.anchorMax = new Vector2(0.5f, 1); win.pivot = new Vector2(0.5f, 1); win.anchoredPosition = new Vector2(0, -topMargin);
        group = win.gameObject.AddComponent<CanvasGroup>(); group.interactable = false;
        UiBits.Box(win, UiBits.Blue, 4, true);
        UiBits.Row(win, 22, new RectOffset(28, 28, 16, 16));
        keys = UiBits.Rect("Keys", win); UiBits.Row(keys, 12, new RectOffset());
        text = UiBits.Txt(win, "Sentence", font, SentenceSize, Color.white);
    }

    public void Show(Step s) { var v = Steps[s]; Show(v.sentence, v.keys); }
    public void Show(string sentence, params string[] keyLabels)
    {
        if (showing || target > 0 || wait > 0) { queue.Enqueue((sentence, keyLabels)); return; }
        Build(); Fill(sentence, keyLabels); target = 1; showing = true; Shown?.Invoke(sentence);
    }
    public void Done() { if (!showing) return; target = 0; }
    public void Clear() { queue.Clear(); target = 0; }

    public void ShowTurnGuide(Texture2D arrows)
    {
        ShowNow("키를 누르거나 화면 끝 화살표를 클릭해 양쪽을 둘러보세요.", "A", "D");
        foreach (bool left in new[] { true, false })
        {
            var icon = new GameObject("Turn arrow", typeof(RectTransform)).AddComponent<RawImage>();
            icon.transform.SetParent(keys, false);
            icon.texture = arrows;
            icon.uvRect = TurnArrows.Cell(1, left);
            icon.raycastTarget = false;
            var size = icon.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = KeySize;
            size.preferredHeight = KeySize * 1.5f;
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(win);
    }

    void Fill(string sentence, string[] keyLabels)
    {
        for (int i = keys.childCount - 1; i >= 0; i--) DestroyNow(keys.GetChild(i).gameObject);
        foreach (var k in keyLabels ?? new string[0]) UiBits.Cap(keys, font, k, KeySize, Color.white, UiBits.Blue, 0, 20, 8);
        keys.gameObject.SetActive(keyLabels != null && keyLabels.Length > 0);
        text.text = sentence;
        text.horizontalOverflow = HorizontalWrapMode.Overflow; text.lineSpacing = 1.2f; text.rectTransform.sizeDelta = new Vector2(10000, text.rectTransform.sizeDelta.y);
        float full = text.preferredWidth, w = Mathf.Min(maxTextWidth, full * 0.5f + SentenceSize * 4);
        if (full > maxTextWidth) { text.horizontalOverflow = HorizontalWrapMode.Wrap; text.rectTransform.sizeDelta = new Vector2(w, text.rectTransform.sizeDelta.y); }
        UiBits.Fit(text, full > maxTextWidth ? w : -1);
        LayoutRebuilder.ForceRebuildLayoutImmediate(keys); LayoutRebuilder.ForceRebuildLayoutImmediate(win);
    }
    static void DestroyNow(UnityEngine.Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    void Update()
    {
        if (wait > 0) { wait -= Time.deltaTime; if (wait <= 0 && queue.Count > 0) { var (s, k) = queue.Dequeue(); Show(s, k); } }
        a = Mathf.MoveTowards(a, target, Time.deltaTime / Mathf.Max(fadeTime, 0.01f)); UiBits.SetAlpha(group, a);
        if (showing && target == 0 && a <= 0) { showing = false; wait = nextDelay; Hidden?.Invoke(text.text); }   // 다음 창은 사라지고 nextDelay초 뒤에
    }

    // 에디터 미리보기용: 바로 보이게
    public void ShowNow(string sentence, params string[] keyLabels) { Build(); Fill(sentence, keyLabels); a = target = 1; showing = true; UiBits.SetAlpha(group, 1); }
    public void HideNow() { a = target = 0; showing = false; UiBits.SetAlpha(group, 0); }
}
}
