// 명명 패널 — 피그마 A8·B5: 윗눈으로 살펴보기를 마치면 오른쪽 화면 오른편, 세로 가운데에 뜸
//   파란 사각(흰 테두리) · 맨 위 "-- 이름을 고르시오. --" · "1. 후보" "2. 후보" "3. 후보" · 아래 "[ 보관하기 ]"
//   상태: 고르기 전(보관하기 회색) → 고름(그 줄 흰 바탕 파란 글자) → 보관하기 누름(버튼 흰 바탕 파란 글자) → Stored
//   1·2·3 키나 마우스로 고르고, 마우스로 보관하기(Enter도 됨). 고른 이름이 기호 자리를 바로 채우게 하려면 Picked에서 RightEyeWords.Name을 부름
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
public class NamePanel : MonoBehaviour
{
    public Sprite panel, buttonFrame;
    public Font font;
    public int fontSize = 34;
    public float width = 560, rightMargin = 70, pressShow = 0.25f;
    public string header = "-- 이름을 고르시오. --", storeLabel = "[ 보관하기 ]";
    public Color blue = new(0.098f, 0.180f, 0.698f), disabled = new(1, 1, 1, 0.35f);
    [SerializeField] Color finalChoiceColor = new Color32(255, 151, 144, 255);
    [SerializeField] Color finalSelectedColor = new Color32(109, 24, 42, 255);
    public event Action RenameRequested;
    public event Action<string> Previewed;
    bool funeral, inside, overButton;
    int hover = -1;
    public event Action<int, string> Picked;
    public event Action<string> Stored;

    RectTransform root; CanvasGroup group; Image[] rowBg = new Image[3], rowFrame = new Image[3]; Text[] rowText = new Text[3], rowNumber = new Text[3]; Image btnBg, btnFrame, btnFrameHover; Text btnText; CanvasGroup btnGroup;
    RectTransform rename;
    string[] cands = new string[0]; int sel = -1; float pressT = -1;
    bool finalChoices, reviewStore;
    public bool IsOpen { get; private set; }
    public int Selected => sel;
    public bool Confirming => IsOpen && pressT >= 0;

    void Awake() { Build(); UiBits.SetAlpha(group, 0); }

    void Build()
    {
        if (root) return;
        var label = UiBits.Txt(transform, "Rename", font, fontSize - 4, blue, TextAnchor.MiddleCenter);
        label.text = "[ 이름 바꾸기 ]";
        rename = label.rectTransform;
        rename.anchorMin = rename.anchorMax = rename.pivot = new Vector2(1, 0.5f);
        rename.anchoredPosition = new Vector2(-rightMargin, 0);
        rename.sizeDelta = new Vector2(fontSize * 8, fontSize * 1.8f);
        ShowRename(false);
        // 오른쪽 반(오른눈 화면)의 오른편, 세로 가운데
        // 피그마 v2 「명명 패널」: 폭 400 · 파란 상자(#192EB2) · 흰 테두리 4 · 그림자 8,8 · 여백 28/24 · 간격 10
        //   머리글 굵은 28 · 선택지(여백 14/8, 간격 18) 번호 굵은 32 + 이름 34 · 버튼 흰 테두리 3, 위아래 12, 굵은 32
        root = UiBits.Rect("NamePanel", transform);
        root.anchorMin = root.anchorMax = new Vector2(1, 0.5f); root.pivot = new Vector2(1, 0.5f); root.anchoredPosition = new Vector2(-rightMargin, 0);
        group = root.gameObject.AddComponent<CanvasGroup>();
        UiBits.Box(root, blue, 4, true);
        var v = root.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(28, 28, 24, 24); v.spacing = 10; v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        var fit = root.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        root.sizeDelta = new Vector2(PanelWidth, 0);
        var head = Line(UiBits.Txt(root, "Header", font, HeaderSize, Color.white, TextAnchor.MiddleCenter)); head.fontStyle = FontStyle.Bold; head.text = header;
        // 이 글꼴은 피그마(Noto Sans KR)보다 넓어 28이면 줄이 넘어간다. 한 줄에 들어가는 크기로 고정하고 줄바꿈하지 않는다
        head.horizontalOverflow = HorizontalWrapMode.Overflow;
        for (int i = 0; i < 3; i++)
        {
            var row = UiBits.Rect("Row" + (i + 1), root); row.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;
            rowBg[i] = UiBits.Img(row, "Bg", null, Color.white); UiBits.Stretch(rowBg[i].rectTransform); rowBg[i].raycastTarget = true;
            rowFrame[i] = UiBits.Img(row, "Hover", UiBits.Frame(2), Color.white); UiBits.Stretch(rowFrame[i].rectTransform);
            rowNumber[i] = UiBits.Txt(row, "Number", font, 32, Color.white); rowNumber[i].fontStyle = FontStyle.Bold;
            UiBits.Stretch(rowNumber[i].rectTransform); rowNumber[i].rectTransform.offsetMin = new Vector2(14, 0);
            rowText[i] = UiBits.Txt(row, "Text", font, 34, Color.white);
            UiBits.Stretch(rowText[i].rectTransform); rowText[i].rectTransform.offsetMin = new Vector2(14 + NumberWidth + 18, 0);
        }
        var btn = UiBits.Rect("StoreButton", root); btn.gameObject.AddComponent<LayoutElement>().preferredHeight = ButtonHeight;
        btnGroup = btn.gameObject.AddComponent<CanvasGroup>(); btnGroup.interactable = false; btnGroup.blocksRaycasts = false;
        btnBg = UiBits.Img(btn, "Bg", null, Color.white); UiBits.Stretch(btnBg.rectTransform); btnBg.raycastTarget = true;
        btnFrame = UiBits.Img(btn, "Frame", UiBits.Frame(3), Color.white); UiBits.Stretch(btnFrame.rectTransform);
        btnFrameHover = UiBits.Img(btn, "FrameHover", UiBits.Frame(5), Color.white); UiBits.Stretch(btnFrameHover.rectTransform);
        btnText = UiBits.Txt(btn, "Text", font, 32, Color.white, TextAnchor.MiddleCenter); btnText.fontStyle = FontStyle.Bold; UiBits.Stretch(btnText.rectTransform); btnText.text = storeLabel;
    }
    const float PanelWidth = 400, NumberWidth = 30, RowHeight = 34 * 1.32f + 16, ButtonHeight = 32 * 1.32f + 24;
    const int HeaderSize = 24;
    static Text Line(Text t) { t.gameObject.AddComponent<LayoutElement>().preferredHeight = t.fontSize * 1.4f; return t; }

    public void Open(string[] candidates, bool finalChoices = false, bool review = false, bool funeral = false, int selectedIndex = -1)
    {
        this.finalChoices = finalChoices;
        this.funeral = funeral;
        inside = overButton = false;
        hover = -1;
        Build();
        reviewStore = review;
        btnText.text = review ? "[ 수정하기 ]" : storeLabel;
        cands = candidates ?? new string[0]; sel = selectedIndex; pressT = -1; IsOpen = true;
        for (int i = 0; i < 3; i++) { rowText[i].text = i < cands.Length ? cands[i] : ""; rowBg[i].transform.parent.gameObject.SetActive(i < cands.Length); }
        Refresh(); UiBits.SetAlpha(group, 1);
    }
    public void ShowRename(bool show) { if (rename) rename.gameObject.SetActive(show); }
    public void Close() { IsOpen = false; UiBits.SetAlpha(group, 0); }
    // 이름 바꾸기와 후보 패널 위에서 시작한 드래그는 물건을 돌리지 않는다.
    public bool Contains(Vector2 screen)
    {
        var control = IsOpen ? root : rename;
        if (!control || !control.gameObject.activeInHierarchy) return false;
        var cv = GetComponentInParent<Canvas>(); var cam = cv && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint(control, screen, cam);
    }
    public void Select(int i)
    {
        if (!IsOpen || i < 0 || i >= cands.Length || pressT >= 0) return;
        sel = i; Refresh(); Picked?.Invoke(i, cands[i]);
    }

    public void Store()
    {
        if (!IsOpen || sel < 0 || pressT >= 0) return;
        if (reviewStore)
        {
            var word = cands[sel];
            Close();
            Stored?.Invoke(word);
        }
        else { pressT = 0; Refresh(); }
    }

    // 피그마 상태: 고르기 전(버튼 35%) · 고름(그 줄 흰 바탕 파란 글자) · 선택지 호버(흰 테두리 2 + ▶) · 버튼 호버(흰 20% + 테두리 5) · 명명하기 누름(흰 바탕 파란 글자)
    void Refresh()
    {
        Color normal = finalChoices ? finalChoiceColor : Color.white;
        Color selected = finalChoices ? finalSelectedColor : blue;
        for (int i = 0; i < rowText.Length; i++)
        {
            bool on = i == sel, over = !on && i == hover;
            rowBg[i].color = on ? Color.white : new Color(1, 1, 1, 0);
            rowFrame[i].enabled = over;
            rowText[i].color = rowNumber[i].color = on ? selected : normal;
            rowNumber[i].text = over ? "▶" : $"{i + 1}.";
        }
        bool can = sel >= 0, pressed = pressT >= 0, over2 = can && !pressed && overButton;
        btnGroup.alpha = can ? 1 : 0.35f;
        btnBg.color = pressed ? Color.white : over2 ? new Color(1, 1, 1, 0.2f) : new Color(1, 1, 1, 0);
        btnFrame.enabled = !over2; btnFrameHover.enabled = over2;
        btnText.color = pressed ? blue : Color.white;
    }

    void Update()
    {
        if (!IsOpen)
        {
            if (RbInput.Click && Contains(RbInput.Mouse))
                RenameRequested?.Invoke();
            return;
        }
        if (pressT >= 0)
        {
            pressT += Time.deltaTime;
            if (pressT >= pressShow) { var w = cands[sel]; Close(); Stored?.Invoke(w); }
            return;
        }
        var canvas = GetComponentInParent<Canvas>();
        var cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var pointer = RbInput.Mouse;
        int row = -1;
        for (int i = 0; i < cands.Length && i < rowBg.Length; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(rowBg[i].rectTransform, pointer, cam)) row = i;
        bool button = RectTransformUtility.RectangleContainsScreenPoint(btnBg.rectTransform, pointer, cam);
        if (funeral)
        {
            bool nowInside = Contains(pointer);
            if (inside && !nowInside) Previewed?.Invoke("");
            else if (row >= 0 && row != hover) Previewed?.Invoke(cands[row]);
            inside = nowInside;
        }
        if (row != hover || button != overButton)
        {
            hover = row;
            overButton = button;
            Refresh();
        }
        for (int i = 0; i < 3; i++)
            if (RbInput.Down(KeyCode.Alpha1 + i) || RbInput.Down(KeyCode.Keypad1 + i)) Select(i);
        if (RbInput.Click && row >= 0) Select(row);
        if ((RbInput.Click && button) || RbInput.Down(KeyCode.Return) || RbInput.Down(KeyCode.KeypadEnter)) Store();
    }

    // 에디터 미리보기용: 상태 바로 보이기 (sel -1 = 고르기 전, pressed = 보관하기 누름)
    public void PreviewState(string[] candidates, int selected, bool pressed)
    {
        Open(candidates); sel = selected; pressT = pressed ? 0 : -1; Refresh();
    }
}
}
