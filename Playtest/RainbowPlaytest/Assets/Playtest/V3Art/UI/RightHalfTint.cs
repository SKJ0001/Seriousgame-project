// 글자 중 화면 오른쪽 절반(모노클 쪽)에 걸친 부분만 다른 색으로 보이게 한다.
//   같은 글자를 하나 더 겹쳐 그리고, 그 복사본을 화면 정중앙 기준 오른쪽 절반으로 잘라 낸다(RectMask2D).
//   모노클을 꼈을 때만 보인다(SpaceHint.SetMonocle이 알려 준다).
//   복사본은 원래 글자의 자식이라 켜짐·꺼짐, 사라짐, CanvasGroup 페이드를 그대로 따라간다.
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
    [RequireComponent(typeof(Text))]
    public class RightHalfTint : MonoBehaviour
    {
        // 가방 끈(TwistedRibbon) 분홍 #FF6FA8
        public static readonly Color CordPink = new Color(1f, .435f, .659f, 1f);

        // 모노클 착용 여부. 모노클 안내(SpaceHint)가 바뀔 때마다 갱신된다
        public static bool monocleWorn;

        public Color tint = CordPink;
        Text source, copy;
        RectTransform clip, canvasRect;

        public static RightHalfTint Add(Text text)
        {
            var t = text.GetComponent<RightHalfTint>();
            return t ? t : text.gameObject.AddComponent<RightHalfTint>();
        }

        void Awake()
        {
            source = GetComponent<Text>();
            clip = UiBits.Rect("Right half tint", transform);
            clip.gameObject.AddComponent<RectMask2D>();
            clip.anchorMin = clip.anchorMax = clip.pivot = new Vector2(.5f, .5f);
            copy = UiBits.Txt(clip, "Tinted text", source.font, source.fontSize, tint);
            copy.raycastTarget = false;
            copy.rectTransform.anchorMin = copy.rectTransform.anchorMax = new Vector2(.5f, .5f);
        }

        void LateUpdate()
        {
            if (clip.gameObject.activeSelf != monocleWorn) clip.gameObject.SetActive(monocleWorn);
            if (!monocleWorn) return;
            if (!canvasRect)
            {
                var canvas = source.canvas ? source.canvas.rootCanvas : null;
                if (!canvas) return;
                canvasRect = (RectTransform)canvas.transform;
            }

            // 화면(캔버스) 정중앙에서 오른쪽 끝까지
            var c = new Vector3[4];
            canvasRect.GetWorldCorners(c);   // 0 왼아래 1 왼위 2 오위 3 오아래
            Vector3 lo = Vector3.Lerp(c[0], c[3], .5f), hi = c[2];
            var self = (RectTransform)transform;
            Vector3 a = self.InverseTransformPoint(lo), b = self.InverseTransformPoint(hi);
            clip.localPosition = (a + b) * .5f;
            clip.sizeDelta = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
            clip.localRotation = Quaternion.identity; clip.localScale = Vector3.one;

            // 원래 글자와 같은 자리, 같은 모양
            var r = copy.rectTransform;
            r.pivot = self.pivot;
            r.sizeDelta = self.rect.size;
            r.position = self.position;
            r.localRotation = Quaternion.identity; r.localScale = Vector3.one;
            copy.text = source.text;
            copy.font = source.font;
            copy.fontSize = source.fontSize;
            copy.fontStyle = source.fontStyle;
            copy.lineSpacing = source.lineSpacing;
            copy.alignment = source.alignment;
            copy.horizontalOverflow = source.horizontalOverflow;
            copy.verticalOverflow = source.verticalOverflow;
            copy.resizeTextForBestFit = source.resizeTextForBestFit;
            copy.resizeTextMinSize = source.resizeTextMinSize;
            copy.resizeTextMaxSize = source.resizeTextMaxSize;
            copy.supportRichText = source.supportRichText;
            var col = tint; col.a *= source.color.a; copy.color = col;
        }
    }
}
