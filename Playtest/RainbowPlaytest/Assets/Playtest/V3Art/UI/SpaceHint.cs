// Space 힌트 — 피그마 v2 「눈 바꾸기 힌트」: 오른쪽 위에 늘 떠 있음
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

    // 피그마 v2 「눈 바꾸기 힌트」: 상자 없이 키 + 글자(간격 14)
    //   키 = 파란 바탕(#192EB2) · 흰 테두리 2 · 높이 35 · 여백 14 · 흰 굵은 글자 24, 글자 = 흰 26
    const int KeySize = 24, LabelSize = 26;

    void Build()
    {
        if (root) return;
        root = UiBits.Rect("SpaceHint", transform);
        root.anchorMin = root.anchorMax = Vector2.one; root.pivot = Vector2.one; root.anchoredPosition = new Vector2(-margin, -margin);
        group = root.gameObject.AddComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
        UiBits.Row(root, 14, new RectOffset());
        UiBits.Cap(root, font, "Space", KeySize, UiBits.Blue, Color.white, 2, 14, 4, 35);
        text = UiBits.Txt(root, "Text", font, LabelSize, Color.white);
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
        RightHalfTint.monocleWorn = worn;   // 독백 분홍은 모노클을 꼈을 때만
        Build();
        text.text = worn ? "모노클 벗기" : "모노클 끼기";
        UiBits.Fit(text);
        LayoutRebuilder.ForceRebuildLayoutImmediate(root);
    }
    public void Show(bool on) { Build(); UiBits.SetAlpha(group, on ? 1 : 0); group.blocksRaycasts = false; }
}
}
