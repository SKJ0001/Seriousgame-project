using System.Collections;
using UnityEngine;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        Texture2D captionGradient;
        string captionText;
        float captionOpacity;

        IEnumerator FinalItemBeat(string id)
        {
            bool head = id == "DrownedHead";
            yield return new WaitForSeconds(head ? .65f : .4f);
            yield return Caption(head ? "..?!" : "....", head ? .52f : 1.05f, head ? 1.1f : .8f);
            inspect.FinishReaction();
        }

        void ShowReturnGuide() => tutorial.Show("고개를 들어 원래 시야로 돌아오세요.", "W");

        IEnumerator CorpseCaption(bool final)
        {
            corpseSpeaking = true;
            if (final)
                yield return Caption("이제 좋은 곳에서 편히 쉬기를", 1.25f, .65f, 5);
            else
            {
                funeralLineShown = true;
                yield return Caption("잊힌 자에게는 잊힌 물건으로 장례를 치러 주자.", .9f, 1.8f);
            }
            corpseSpeaking = false;
            funeralPrompt = final;
            if (surface.Down) ShowReturnGuide();
        }

        IEnumerator Caption(string line, float typing, float hold, int dots = 0)
        {
            captionText = "";
            yield return Animate(.25f, t => captionOpacity = t);
            yield return Animate(typing, t => captionText = line.Substring(0, Mathf.FloorToInt(line.Length * t)));
            for (int i = 1; i <= dots; i++)
            {
                yield return new WaitForSeconds(.29f);
                captionText = line + new string('.', i);
            }
            yield return new WaitForSeconds(hold);
            yield return Animate(.3f, t => captionOpacity = 1 - t);
            captionText = null;
        }

        void DrawCaption()
        {
            if (captionText == null) return;
            if (!captionGradient)
            {
                captionGradient = new Texture2D(1, 64, TextureFormat.RGBA32, false);
                captionGradient.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < 64; y++)
                    captionGradient.SetPixel(0, y, new Color(.055f,.05f,.065f,.84f * Mathf.SmoothStep(0,1,y / 36f)));
                captionGradient.Apply();
            }
            var strip = new Rect(0, 0, Screen.width, Screen.height / 3f);
            var oldColor = GUI.color;
            GUI.color = new Color(1, 1, 1, captionOpacity);
            GUI.DrawTexture(strip, captionGradient);
            var textStyle = new GUIStyle(GUI.skin.label) {
                font = tutorial.font, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true,
                fontSize = Mathf.Max(12, Mathf.RoundToInt(Mathf.Min(Screen.height * .032f, Screen.width * .042f)))
            };
            textStyle.normal.textColor = new Color(.97f, .94f, .87f);
            GUI.Label(new Rect(Screen.width * .045f, 0, Screen.width * .91f, strip.height * .76f), captionText.Replace("장례를 치러 주자", "<b>장례를 치러 주자</b>"), textStyle);
            GUI.color = oldColor;
        }
    }
}
