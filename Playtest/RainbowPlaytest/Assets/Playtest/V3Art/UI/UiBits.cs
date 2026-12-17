// 화면 UI 공용 조각: 상자·글자·키 모양. 튜토리얼 창 / 명명 패널 / Space 힌트 / 도감 수첩이 같이 씀
//   기준 화면 1920x1080 (Canvas Scaler: Scale With Screen Size). 글꼴 = 앨리스 디지털코딩체 (Fonts/)
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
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

    // ── 피그마 v2 UI 요소(튜토리얼 창·명명 패널·Space 힌트) ──
    public static readonly Color Blue = new Color32(0x19, 0x2E, 0xB2, 0xFF);   // #192EB2

    // 흰 테두리만 있는 9분할 스프라이트(가운데 투명). 두께 px = 기준 화면 1920x1080에서의 px
    static readonly System.Collections.Generic.Dictionary<int, Sprite> frames = new();
    public static Sprite Frame(int px)
    {
        if (frames.TryGetValue(px, out var cached) && cached) return cached;
        int size = px * 2 + 2;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = x < px || y < px || x >= size - px || y >= size - px ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        tex.SetPixels32(pixels); tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(px, px, px, px));
        sprite.hideFlags = HideFlags.DontSave;
        return frames[px] = sprite;
    }

    // 채운 상자 + 흰 테두리(+ 피그마 drop-shadow 8,8 검정 35%). 레이아웃에서는 빠짐
    public static (Image fill, Image frame) Box(RectTransform parent, Color fill, int border, bool shadow)
    {
        var bg = Img(parent, "Fill", null, fill); bg.transform.SetAsFirstSibling();
        bg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; Stretch(bg.rectTransform);
        if (shadow) { var s = bg.gameObject.AddComponent<Shadow>(); s.effectDistance = new Vector2(8, -8); s.effectColor = new Color(0, 0, 0, 0.35f); }
        Image frame = null;
        if (border > 0)
        {
            frame = Img(parent, "Frame", Frame(border), Color.white); frame.transform.SetSiblingIndex(1);
            frame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; Stretch(frame.rectTransform);
        }
        return (bg, frame);
    }

    // 피그마 keycap: 채운 사각 + (선택) 흰 테두리 + 굵은 글자. 크기는 글자 + 여백
    public static RectTransform Cap(Transform parent, Font f, string label, int size, Color fill, Color ink, int border, float padX, float padY, float height = -1)
    {
        var root = Rect("Key_" + label, parent);
        Box(root, fill, border, false);
        var t = Txt(root, "Label", f, size, ink, TextAnchor.MiddleCenter); t.fontStyle = FontStyle.Bold; Stretch(t.rectTransform); t.text = label;
        float w = t.preferredWidth + padX * 2, h = height > 0 ? height : t.preferredHeight + padY * 2;
        var le = root.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = h;
        root.sizeDelta = new Vector2(w, h);
        return root;
    }
}
}
