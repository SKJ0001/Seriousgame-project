using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        bool returnPrompt, returning, resumeTurns, resumeBag;
        bool endingClickReady, endingTip;
        static bool fadeInTitle;
        int bookClosedFrame = -1;
        float returnFade, savedSpeed;

        bool HandleReturnPrompt()
        {
            if (returning) return true;
            bool escape = Art.RbInput.Down(KeyCode.Escape);
            if (returnPrompt)
            {
                if (escape) CloseReturnPrompt();
                return true;
            }
            if (!escape || stage < Stage.Turn || stage >= Stage.Ending || inspect.IsOpen ||
                book.IsOpen || Time.frameCount == bookClosedFrame || Art.StarReveal.I.Playing) return false;
            returnPrompt = true;
            resumeTurns = turns.active;
            resumeBag = bag.enabled;
            turns.active = false;
            bag.enabled = false;
            savedSpeed = Time.timeScale;
            Time.timeScale = 0;
            return true;
        }

        void CloseReturnPrompt()
        {
            returnPrompt = false;
            Time.timeScale = savedSpeed;
            turns.active = resumeTurns;
            bag.enabled = resumeBag;
        }

        void DrawReturnPrompt()
        {
            if (!returnPrompt && !returning) return;
            var defaultColor = GUI.color;
            GUI.color = new Color(0,0,0, returning ? returnFade : .67f);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height), Texture2D.whiteTexture);
            GUI.color = defaultColor;
            if (returning)
            {
                if (endingTip)
                {
                    var tip = new GUIStyle(GUI.skin.label) { font = tutorial.font, alignment = TextAnchor.MiddleCenter,
                        fontSize = Mathf.RoundToInt(Screen.height * .03f) };
                    GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "Tip: Shift + 1~3로 장면별 이어하기가 가능합니다.", tip);
                }
                return;
            }
            float h = Screen.height, w = Screen.width;
            var style = new GUIStyle(GUI.skin.label) { font=tutorial.font, alignment=TextAnchor.MiddleCenter, fontSize=Mathf.RoundToInt(h*.038f) };
            GUI.Label(new Rect(0,h*.36f,w,h*.10f),"처음으로 돌아가시겠습니까?",style);
            style.fontSize = Mathf.RoundToInt(h*.026f);
            GUI.Label(new Rect(0,h*.46f,w,h*.07f),"진행 상황은 저장되지 않습니다.",style);
            var button = new GUIStyle(GUI.skin.button) {font=tutorial.font,fontSize=style.fontSize};
            if (GUI.Button(new Rect(w*.36f,h*.56f,w*.13f,h*.07f),"예",button)) StartCoroutine(ReturnToTitle());
            if (GUI.Button(new Rect(w*.51f,h*.56f,w*.13f,h*.07f),"아니오",button)) CloseReturnPrompt();
        }

        IEnumerator ReturnAfterEnding()
        {
            returning = true;
            yield return Animate(.65f, t => returnFade = t);
            endingTip = true;
            yield return new WaitForSeconds(3.5f);
            fadeInTitle = true;
            SceneManager.LoadScene(gameObject.scene.path);
        }

        IEnumerator RevealTitle()
        {
            fadeInTitle = false;
            returning = true;
            yield return Animate(.65f, t => returnFade = 1 - t);
            returning = false;
        }

        IEnumerator ReturnToTitle()
        {
            returning = true;
            for (returnFade = .67f; returnFade < 1; returnFade += Time.unscaledDeltaTime/.6f) yield return null;
            Time.timeScale = savedSpeed;
            SceneManager.LoadScene(gameObject.scene.path);
        }
    }
}
