// 화면 UI 공용 조각: 상자·글자·키 모양. 튜토리얼 창 / 명명 패널 / Space 힌트 / 도감 수첩이 같이 씀
//   기준 화면 1920x1080 (Canvas Scaler: Scale With Screen Size). 글꼴 = 앨리스 디지털코딩체 (Fonts/)
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V2Art
{
public static class UiBits
{
    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;   // UI 레이어
        var rt = (RectTransform)go.transform; rt.SetParent(parent, false); return rt;
    }
    public static void Stretch(RectTransform rt, float pad = 0) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad); }
    public static Image Img(Transform parent, string name, Sprite s, Color c)
    {
        var img = Rect(name, parent).gameObject.AddComponent<Image>(); img.sprite = s; img.color = c; img.raycastTarget = false;
        if (s && s.border != Vector4.zero) img.type = Image.Type.Sliced;
        return img;
    }
    public static Text Txt(Transform parent, string name, Font f, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft)
    {
        var t = Rect(name, parent).gameObject.AddComponent<Text>(); t.font = f; t.fontSize = size; t.color = c; t.alignment = a; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.supportRichText = false;
        return t;
    }
    // 키 모양(흰 테두리 둥근 사각 + 글자). 가로 길이는 글자에 맞춤
    public static RectTransform Key(Transform parent, Sprite cap, Font f, string label, int size)
    {
        var img = Img(parent, "Key_" + label, cap, Color.white);
        var t = Txt(img.transform, "Label", f, size, Color.white, TextAnchor.MiddleCenter); Stretch(t.rectTransform);
        t.text = label;
        float w = Mathf.Max(size * 1.7f, t.preferredWidth + size * 0.9f);
        var le = img.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = size * 1.7f;
        img.rectTransform.sizeDelta = new Vector2(w, size * 1.7f);
        return img.rectTransform;
    }
    public static HorizontalLayoutGroup Row(RectTransform rt, float spacing, RectOffset pad)
    {
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = spacing; h.padding = pad; h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
        var fit = rt.gameObject.AddComponent<ContentSizeFitter>(); fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return h;
    }
    // 글자 크기에 맞춤. 있던 LayoutElement를 다시 씀(Play 중 Destroy는 프레임 끝에야 지워져서, 새로 붙이면 옛것과 둘이 겹쳐 폭이 틀어지던 문제 — 12/7 Play 확인)
    public static LayoutElement Fit(Text t, float width = -1)
    {
        var le = t.GetComponent<LayoutElement>(); if (!le) le = t.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = width >= 0 ? width : t.preferredWidth; le.preferredHeight = t.preferredHeight; return le;
    }
    // 한국어 조사: 받침이 있으면(ㄹ 받침 빼고) '으로', 없으면 '로'
    public static string EuRo(string word)
    {
        if (string.IsNullOrEmpty(word)) return "로";
        char c = word[word.Length - 1]; if (c < 0xAC00 || c > 0xD7A3) return "로";
        int jong = (c - 0xAC00) % 28; return jong == 0 || jong == 8 ? "로" : "으로";
    }
    public static void SetAlpha(CanvasGroup g, float a) { if (g) { g.alpha = a; g.blocksRaycasts = a > 0.5f; } }
}

}
