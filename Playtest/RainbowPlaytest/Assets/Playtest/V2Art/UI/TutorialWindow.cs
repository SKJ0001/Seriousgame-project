// 튜토리얼 창 — 피그마: 화면 위 가운데, 어두운 회색 둥근 상자 안에 조작 키(흰 테두리 둥근 사각) + 설명 한 줄
//   필요한 순간에 뜨고, 플레이어가 한 번 해 보면 Done()으로 사라짐. 사라지고 0.5초 뒤에 다음 창(줄 서 있으면)
// 쓰는 법: Show(Step.A4) 또는 Show("설명", "키1", "키2") → 해냈을 때 Done()
//   단계별 문장은 피그마 A/B 표를 따르되, 우리가 유지하기로 한 조작(← → 와 화면 끝 화살표, 갈고리 누르고-놓고-다시 클릭)에 맞춤
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V2Art
{
public class TutorialWindow : MonoBehaviour
{
    public enum Step { A4_Look, A4b_Surface, A5_Catch, A7_Inspect, A8_Name, A9_Swap, B4_NameNeedsUpper, B7_Notebook }
    public static readonly Dictionary<Step, (string sentence, string[] keys)> Steps = new()
    {
        [Step.A4_Look] = ("키나 화면 끝 화살표를 눌러 주위를 둘러보세요.", new[] { "←", "→" }),
        [Step.A4b_Surface] = ("W로 수면에 다가가고, S로 돌아올 수 있습니다.", new[] { "W", "S" }),
        [Step.A5_Catch] = ("떠오른 물건 쪽으로 눌렀다 놓아 갈고리를 던지고, 다시 클릭해 끌어오세요.", new[] { "클릭" }),
        [Step.A7_Inspect] = ("마우스로 드래그하며 물건을 살펴보세요.", new[] { "드래그" }),
        [Step.A8_Name] = ("숫자 키나 마우스로 이름을 선택하고 가방에 보관하세요.", new[] { "1", "2", "3" }),
        [Step.A9_Swap] = ("키를 눌러 언제든 오른쪽 렌즈를 방금 건진 눈으로 교체할 수 있습니다.", new[] { "SPACE" }),
        [Step.B4_NameNeedsUpper] = ("윗눈을 착용했을 때에만 이름을 지을 수 있습니다.", new[] { "SPACE" }),
        [Step.B7_Notebook] = ("키나 가방을 클릭해 도감을 열어 살펴볼 수 있습니다.", new[] { "Tab" }),
    };

    public Sprite box, keycap;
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

    void Build()
    {
        if (win) return;
        win = UiBits.Rect("TutorialWindow", transform);
        win.anchorMin = win.anchorMax = new Vector2(0.5f, 1); win.pivot = new Vector2(0.5f, 1); win.anchoredPosition = new Vector2(0, -topMargin);
        group = win.gameObject.AddComponent<CanvasGroup>(); group.interactable = false;
        var bg = UiBits.Img(win, "Box", box, Color.white); bg.transform.SetAsFirstSibling();
        var ign = bg.gameObject.AddComponent<LayoutElement>(); ign.ignoreLayout = true; UiBits.Stretch(bg.rectTransform);
        UiBits.Row(win, fontSize * 0.6f, new RectOffset(fontSize, fontSize, (int)(fontSize * 0.6f), (int)(fontSize * 0.6f)));
        keys = UiBits.Rect("Keys", win); UiBits.Row(keys, fontSize * 0.3f, new RectOffset());
        text = UiBits.Txt(win, "Sentence", font, fontSize, Color.white);
    }

    public void Show(Step s) { var v = Steps[s]; Show(v.sentence, v.keys); }
    public void Show(string sentence, params string[] keyLabels)
    {
        if (showing || target > 0 || wait > 0) { queue.Enqueue((sentence, keyLabels)); return; }
        Build(); Fill(sentence, keyLabels); target = 1; showing = true; Shown?.Invoke(sentence);
    }
    public void Done() { if (!showing) return; target = 0; }
    public void Clear() { queue.Clear(); target = 0; }

    void Fill(string sentence, string[] keyLabels)
    {
        for (int i = keys.childCount - 1; i >= 0; i--) DestroyNow(keys.GetChild(i).gameObject);
        foreach (var k in keyLabels ?? new string[0]) UiBits.Key(keys, keycap, font, k, fontSize);
        keys.gameObject.SetActive(keyLabels != null && keyLabels.Length > 0);
        text.text = sentence;
        text.horizontalOverflow = HorizontalWrapMode.Overflow; text.lineSpacing = 1.2f; text.rectTransform.sizeDelta = new Vector2(10000, text.rectTransform.sizeDelta.y);
        float full = text.preferredWidth, w = Mathf.Min(maxTextWidth, full * 0.5f + fontSize * 4);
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
