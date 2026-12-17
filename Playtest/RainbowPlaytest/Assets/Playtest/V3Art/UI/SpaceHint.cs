// Space 힌트 — 피그마 A9부터: 오른쪽 위에 늘 떠 있음
//   윗눈일 때 "Space {렌즈에 붙인 이름}으로 보기", 아랫눈일 때 "Space 윗눈으로 보기"
// 쓰는 법: Set(아랫눈인가, 렌즈에 붙인 이름) / Show(true·false). 조사(으로/로)는 이름 끝 받침에 맞춰 붙음
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
public class SpaceHint : MonoBehaviour
{
    public Sprite box, keycap;
    public Font font;
    public int fontSize = 26;
    public float margin = 32;
    public string upperName = "윗눈";

    RectTransform root; Text text; CanvasGroup group;

    void Awake() { Build(); UiBits.SetAlpha(group, 0); }

    void Build()
    {
        if (root) return;
        root = UiBits.Rect("SpaceHint", transform);
        root.anchorMin = root.anchorMax = Vector2.one; root.pivot = Vector2.one; root.anchoredPosition = new Vector2(-margin, -margin);
        group = root.gameObject.AddComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
        var bg = UiBits.Img(root, "Box", box, Color.white); bg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; UiBits.Stretch(bg.rectTransform);
        UiBits.Row(root, fontSize * 0.5f, new RectOffset((int)(fontSize * 0.7f), (int)(fontSize * 0.8f), (int)(fontSize * 0.45f), (int)(fontSize * 0.45f)));
        UiBits.Key(root, keycap, font, "Space", fontSize);
        text = UiBits.Txt(root, "Text", font, fontSize, Color.white);
    }

    public void Set(bool lowerEye, string lensName)
    {
        Build();
        var target = lowerEye ? upperName : (string.IsNullOrEmpty(lensName) ? "아랫눈" : lensName);
        text.text = target + UiBits.EuRo(target) + " 보기";
        UiBits.Fit(text); LayoutRebuilder.ForceRebuildLayoutImmediate(root);
    }
    public void SetMonocle(bool worn)
    {
        Build();
        text.text = worn ? "모노클 벗기" : "모노클 끼기";
        UiBits.Fit(text);
        LayoutRebuilder.ForceRebuildLayoutImmediate(root);
    }
    public void Show(bool on) { Build(); UiBits.SetAlpha(group, on ? 1 : 0); group.blocksRaycasts = false; }
}
}
