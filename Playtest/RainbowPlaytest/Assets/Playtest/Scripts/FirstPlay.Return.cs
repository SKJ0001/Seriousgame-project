using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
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

        const float IdleSeconds = 60;
        float lastActivity;
        static bool ActiveInput()
        {
            var mouse = Mouse.current;
            return Keyboard.current?.anyKey.isPressed == true || (mouse != null &&
                (mouse.delta.ReadValue().sqrMagnitude > 0 || mouse.scroll.ReadValue().sqrMagnitude > 0 ||
                 mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed));
        }

        bool HandleReturnPrompt()
        {
            if (returning) return true;
            bool escape = Keyboard.current?.escapeKey.wasPressedThisFrame == true;
            if (returnPrompt)
            {
                if (escape) CloseReturnPrompt();
                return true;
            }
            if (stage == Stage.Title || ActiveInput()) lastActivity = Time.unscaledTime;
            bool idle = stage != Stage.Title && Time.unscaledTime - lastActivity >= IdleSeconds;
            bool manual = escape && stage >= Stage.Turn && stage < Stage.Ending && !inspect.IsOpen &&
                !book.IsOpen && Time.frameCount != bookClosedFrame && !Art.StarReveal.I.Playing;
            if (!idle && !manual) return Art.RbInput.Modal;
            Art.RbInput.SetModal(true);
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
            Art.RbInput.SetModal(false);
            lastActivity = Time.unscaledTime;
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
            var panel = new Rect(w*.28f,h*.32f,w*.44f,h*.34f);
            void Fill(Rect rect, Color color)
            {
                GUI.color = color;
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = defaultColor;
            }
            Fill(panel, Color.white);
            Fill(new Rect(panel.x+3,panel.y+3,panel.width-6,panel.height-6), Art.UiBits.Blue);
            var style = new GUIStyle(GUI.skin.label) { font=tutorial.font, alignment=TextAnchor.MiddleCenter, fontSize=Mathf.RoundToInt(h*.038f) };
            GUI.Label(new Rect(0,h*.36f,w,h*.10f),"처음으로 돌아가시겠습니까?",style);
            style.fontSize = Mathf.RoundToInt(h*.026f);
            GUI.Label(new Rect(0,h*.46f,w,h*.07f),"진행 상황은 저장되지 않습니다.",style);
            bool Choice(float x, string label)
            {
                var rect = new Rect(w*x,h*.56f,w*.13f,h*.07f);
                bool hover = rect.Contains(Event.current.mousePosition);
                Fill(rect, Color.white);
                if (!hover) Fill(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4), Art.UiBits.Blue);
                style.normal.textColor = hover ? Art.UiBits.Blue : Color.white;
                GUI.Label(rect,label,style);
                return GUI.Button(rect,GUIContent.none,GUIStyle.none);
            }
            if (Choice(.36f,"예")) StartCoroutine(ReturnToTitle());
            if (Choice(.51f,"아니오")) CloseReturnPrompt();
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
