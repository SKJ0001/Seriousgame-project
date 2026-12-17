// 독백 첫 줄의 "[물건 이름]"을 튜토리얼 키처럼 흰 바탕 + 파란 굵은 글자로 보여 준다.
//   글자 자리는 그대로 두려고, 원래 글자에서는 첫 줄을 투명하게만 하고(줄 수·줄간격 유지)
//   그 줄 한가운데에 키 모양을 얹는다. 키는 글자의 자식이라 켜짐·꺼짐, 페이드를 그대로 따라간다.
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
    [RequireComponent(typeof(Text))]
    public class NameCap : MonoBehaviour
    {
        Text source;
        RectTransform cap;
        string label;
        readonly TextGenerator gen = new TextGenerator();

        // label이 비어 있으면 키 없이 body만 보인다
        public static void Apply(Text text, string label, string body)
        {
            var c = text.GetComponent<NameCap>();
            if (!c && string.IsNullOrEmpty(label)) { text.text = body; return; }
            if (!c) c = text.gameObject.AddComponent<NameCap>();
            c.Set(label, body);
        }

        void Set(string newLabel, string body)
        {
            source = GetComponent<Text>();
            bool on = !string.IsNullOrEmpty(newLabel);
            source.supportRichText = true;
            source.text = on ? "<color=#00000000>" + newLabel + "</color>\n" + body : body;
            if (newLabel != label)
            {
                if (cap) Destroy(cap.gameObject);
                cap = on ? UiBits.Cap(transform, source.font, newLabel, source.fontSize, Color.white, UiBits.Blue, 0, 14, 2) : null;
                if (cap) cap.anchorMin = cap.anchorMax = cap.pivot = new Vector2(.5f, .5f);
                label = newLabel;
            }
            Place();
        }

        void LateUpdate() => Place();

        // 첫 줄의 가운데(가로는 글자 상자 가운데, 세로는 첫 줄 높이의 가운데)
        void Place()
        {
            if (!cap) return;
            cap.SetAsLastSibling();
            var r = source.rectTransform;
            var settings = source.GetGenerationSettings(r.rect.size);
            gen.Populate(source.text, settings);
            if (gen.lineCount == 0) return;
            var line = gen.lines[0];
            float ppu = source.pixelsPerUnit;
            float y = (line.topY - line.height * .5f) / ppu;
            float x = (.5f - r.pivot.x) * r.rect.width;
            cap.localPosition = new Vector3(x, y, 0);
        }
    }
}
