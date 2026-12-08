using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rainbow.Playtest
{
    [DefaultExecutionOrder(-1000)]
    public class ExhibitionSession : MonoBehaviour
    {
        public BottleFlow flow;
        public TextAsset openingText;
        [SerializeField] float endSeconds = 30f, idleSeconds = 120f;
        public bool Started { get; private set; }
        public float IdleTime => Time.realtimeSinceStartup - lastInput;
        static Vector2 pointerPosition;
        public static Vector2 PointerPosition => Application.isEditor
            ? (Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero) : pointerPosition;
        float lastInput;
        bool starting, resetting;
        Font font;
        Texture2D cursor;
        GUIStyle text;

        void Awake()
        {
            pointerPosition = new Vector2(Screen.width, Screen.height) * 0.5f;
            Time.timeScale = 1;
            flow.lens.ResetLens();
            Shader.SetGlobalFloat("_WorldYaw", 0);
            SetGameplay(false);
            flow.realBottle.SetActive(false); flow.textBottle.SetActive(false);
            flow.hitBox.enabled = false; flow.inspectRoot.SetActive(false);
            lastInput = Time.realtimeSinceStartup;
            font = Font.CreateDynamicFontFromOSFont("Apple SD Gothic Neo", 24);
            cursor = new Texture2D(24, 24, TextureFormat.RGBA32, false);
            var pixels = new Color[24 * 24];
            for (int y = 0; y < 22; y++) for (int x = 0; x <= y / 2; x++)
                pixels[(23 - y) * 24 + x] = x == 0 || x == y / 2 || y == 21 ? Color.black : Color.white;
            cursor.SetPixels(pixels); cursor.Apply();
            SetCursorFocus(Application.isFocused);
        }

        void SetGameplay(bool enabled)
        {
            flow.enabled = flow.world.enabled = flow.pointer.enabled = flow.lens.enabled = flow.journal.enabled = enabled;
        }

        void Update()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null && k.ctrlKey.isPressed && k.shiftKey.isPressed && k.rKey.wasPressedThisFrame)
            { ResetSession(); return; }
            if (m != null && Application.isFocused && !Application.isEditor)
                pointerPosition = new Vector2(Mathf.Clamp(pointerPosition.x + m.delta.ReadValue().x, 0, Screen.width - 1),
                    Mathf.Clamp(pointerPosition.y + m.delta.ReadValue().y, 0, Screen.height - 1));
            bool input = k != null && k.anyKey.wasPressedThisFrame;
            if (m != null) input |= m.delta.ReadValue().sqrMagnitude > 0 || m.scroll.ReadValue().sqrMagnitude > 0 ||
                m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || m.middleButton.wasPressedThisFrame;
            if (input) lastInput = Time.realtimeSinceStartup;
            if (!Started)
            {
                if (!starting && m != null && m.leftButton.wasPressedThisFrame) StartCoroutine(Begin());
                return;
            }
            if (flow.State == BottleFlow.Phase.End)
            {
                if (flow.PhaseTime >= endSeconds) ResetSession();
            }
            else if (IdleTime >= idleSeconds) ResetSession();
        }

        IEnumerator Begin()
        {
            starting = true;
            // Do not pass the opening click through to world interactions.
            yield return null;
            Started = true; lastInput = Time.realtimeSinceStartup;
            SetGameplay(true);
        }

        public void ResetSession()
        {
            if (resetting) return;
            resetting = true;
            SetGameplay(false);
            flow.lens.ResetLens();
            Shader.SetGlobalFloat("_WorldYaw", 0);
            Time.timeScale = 1;
            // Unity 6000.6.8f1: avoid repeated LoadSceneAsync hangs.
            SceneManager.LoadScene(gameObject.scene.path, LoadSceneMode.Single);
        }

        void OnApplicationFocus(bool focused) => SetCursorFocus(focused);
        void SetCursorFocus(bool focused)
        {
            if (Application.isEditor) return;
            Cursor.lockState = focused ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !focused;
        }
        void LateUpdate()
        {
            if (!Application.isEditor && Application.isFocused && Cursor.lockState != CursorLockMode.Locked)
                SetCursorFocus(true);
        }
        void OnGUI()
        {
            GUI.depth = -100;
            GUI.matrix = Matrix4x4.identity;
            if (!Started)
            {
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                float scale = Screen.height / 720f, width = Screen.width / scale;
                GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
                text ??= new GUIStyle(GUI.skin.label) { font = font, fontSize = 24, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                GUI.Label(new Rect(width / 2 - 500, 260, 1000, 120), openingText ? openingText.text : "", text);
                GUI.Label(new Rect(width / 2 - 200, 450, 400, 50), "클릭하여 시작", text);
                GUI.matrix = Matrix4x4.identity;
            }
            if (!Application.isEditor && Application.isFocused)
            {
                Texture icon = flow.pointer.Hovered ? flow.pointer.HoverCursor : cursor;
                GUI.DrawTexture(new Rect(pointerPosition.x, Screen.height - pointerPosition.y, 24, 24), icon);
            }
        }
        void OnDestroy()
        {
            if (font) Destroy(font);
            if (cursor) Destroy(cursor);
        }
    }
}
