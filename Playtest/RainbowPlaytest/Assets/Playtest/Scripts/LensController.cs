using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Rainbow.Playtest
{
    public class LensController : MonoBehaviour
    {
        public Shader blurShader;
        public WorldView world;
        public InspectView inspect;
        [SerializeField, Range(0.6f, 1f)] float swapSeconds = 0.8f;
        [SerializeField, InspectorName("Lens.FrameGraphic")] Texture2D frameGraphic;
        [SerializeField, InspectorName("Lens.SwapHandAction")] AnimationClip swapHandAction;
        [SerializeField] AudioClip clickSound; // Temporary empty slot for the lens seating click.
        [SerializeField] Color paper = new(0.95f, 0.93f, 0.88f), ink = new(0.13f, 0.20f, 0.38f), accent = new(0.86f, 0.38f, 0.58f);
        [SerializeField] Color paperEarth = new(0.13f, 0.12f, 0.26f), inkEarth = new(0.93f, 0.91f, 0.98f), accentEarth = new(0.56f, 0.93f, 0.83f);
        const float SeatTime = 0.55f;
        public static bool EarthEye { get; private set; }
        public bool IsChanging { get; private set; }
        public float Progress => IsChanging ? Mathf.Clamp01(elapsed / activeSwapSeconds) : 0;
        public bool HintVisible { get; private set; }
        public bool InputBlocked { get; set; }
        float elapsed, activeSwapSeconds;
        bool seated;
        Material blur;
        Texture2D ring;
        AudioSource audioSource;
        Font hintFont;
        GUIStyle underwaterStyle;
        public bool UnderwaterHint { get; private set; }
        public const string UnderwaterHintText = "기계눈을 바꿔 끼면 물 속을 볼 수도 있을 것 같다...\n(space바를 눌러 눈 바꾸기)";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartSession() => EarthEye = false;

        void OnEnable() => RenderPipelineManager.beginCameraRendering += BeforeCamera;
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            IsChanging = false;
            if (blur) blur.SetFloat("_Blur", 0);
        }
        void Start()
        {
            blur = new Material(blurShader);
            if (world) world.rightImage.material = blur;
            if (inspect) inspect.rightImage.material = blur;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            ApplyGlobals();
            ring = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            var pixels = new Color[256 * 256];
            for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f));
                float edge = Mathf.Clamp01(1 - Mathf.Abs(r - 120) / 3);
                pixels[y * 256 + x] = new Color(0.7f, 0.74f, 0.78f, edge);
            }
            ring.SetPixels(pixels); ring.Apply();
        }

        public bool TrySwap()
        {
            if (IsChanging || InputBlocked) return false;
            // The hand clip is an asset slot; bind its visual rig when the final art arrives.
            activeSwapSeconds = swapHandAction && !swapHandAction.empty && swapHandAction.length > 0 ? swapHandAction.length : swapSeconds;
            elapsed = 0; seated = false; IsChanging = true; HintVisible = false;
            return true;
        }

        public void ShowSpaceHint() { HintVisible = true; UnderwaterHint = false; }
        public void ShowUnderwaterHint() { HintVisible = true; UnderwaterHint = true; }
        public void HideSpaceHint() => HintVisible = false;

        public void ResetLens()
        {
            EarthEye = false; IsChanging = false; elapsed = 0; seated = false; HintVisible = false;
            if (blur) blur.SetFloat("_Blur", 0);
            ApplyGlobals();
        }

        void Update()
        {
            // Read before advancing: presses on the final animation frame are ignored too.
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) TrySwap();
            if (!IsChanging) return;
            elapsed += Time.deltaTime;
            float t = Progress;
            if (!seated && t >= SeatTime)
            {
                seated = true; EarthEye = !EarthEye; ApplyGlobals();
                if (clickSound) audioSource.PlayOneShot(clickSound);
            }
            float focus = t < SeatTime ? Mathf.Sin(t / SeatTime * Mathf.PI) * 0.35f : 1 - Mathf.SmoothStep(0, 1, (t - SeatTime) / (1 - SeatTime));
            blur.SetFloat("_Blur", focus * 5);
            if (t >= 1) { IsChanging = false; blur.SetFloat("_Blur", 0); }
        }

        void ApplyGlobals() => ApplyView(world ? world.atlas : inspect.atlas,
            world ? world.wordTable : inspect.wordTable, world ? world.wordTableEarth : inspect.wordTableEarth,
            world ? world.poolStart : inspect.poolStart, world ? world.poolCount : inspect.poolCount);

        void ApplyView(Texture2D atlas, Texture2D alien, Texture2D earth, float poolStart, float poolCount)
        {
            Shader.SetGlobalTexture("_TxAtlas", atlas);
            Shader.SetGlobalTexture("_TxWords", EarthEye ? earth : alien);
            Shader.SetGlobalFloat("_TxPoolStart", poolStart); Shader.SetGlobalFloat("_TxPoolCount", poolCount);
            Shader.SetGlobalColor("_TxPaper", EarthEye ? paperEarth : paper);
            Shader.SetGlobalColor("_TxInk", EarthEye ? inkEarth : ink);
            Shader.SetGlobalColor("_TxAccent", EarthEye ? accentEarth : accent);
            if (world) world.camText.backgroundColor = EarthEye ? paperEarth : paper;
        }

        void BeforeCamera(ScriptableRenderContext context, Camera camera)
        {
            if (world && camera == world.camText)
                ApplyView(world.atlas, world.wordTable, world.wordTableEarth, world.poolStart, world.poolCount);
            if (inspect && (camera == inspect.camReal || camera == inspect.camText || camera == inspect.camMask))
            {
                ApplyView(inspect.atlas, inspect.wordTable, inspect.wordTableEarth, inspect.poolStart, inspect.poolCount);
                inspect.ApplyBackground(camera != inspect.camReal);
            }
        }

        void OnGUI()
        {
            var half = new Rect(Screen.width * 0.5f, 0, Screen.width * 0.5f, Screen.height);
            GUI.BeginGroup(half);
            Texture frame = frameGraphic ? frameGraphic : ring;
            if (IsChanging && frame)
            {
                float t = Progress;
                float size = Mathf.Min(half.width * 0.92f, half.height * 0.8f);
                float alpha = Mathf.Min(t / 0.12f, (1 - t) / 0.2f);
                GUI.color = new Color(1, 1, 1, alpha * 0.6f);
                var seat = new Rect((half.width - size) / 2, (half.height - size) / 2, size, size);
                GUI.DrawTexture(seat, frame);
                float slide = t < 0.3f ? -Mathf.SmoothStep(0, 1, t / 0.3f) : t < SeatTime ? 1 - Mathf.SmoothStep(0, 1, (t - 0.3f) / (SeatTime - 0.3f)) : 0;
                seat.x += slide * half.width;
                GUI.color = new Color(1, 1, 1, alpha);
                GUI.DrawTexture(seat, frame);
                GUI.color = Color.white;
            }
            if (HintVisible && !InputBlocked && !UnderwaterHint) GUI.Box(new Rect(half.width - 220, half.height - 64, 204, 40), "Space : change lens");
            GUI.EndGroup();
            if (HintVisible && !InputBlocked && UnderwaterHint)
            {
                if (!hintFont) hintFont = Font.CreateDynamicFontFromOSFont("Apple SD Gothic Neo", 22);
                underwaterStyle ??= new GUIStyle(GUI.skin.box) { font = hintFont, fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                underwaterStyle.normal.textColor = new Color(0.13f, 0.20f, 0.38f);
                float scale = Screen.height / 720f;
                GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
                GUI.Box(new Rect(Screen.width / scale / 2 - 330, 510, 660, 84), UnderwaterHintText, underwaterStyle);
                GUI.matrix = Matrix4x4.identity;
            }
        }

        void OnDestroy()
        {
            if (world && world.rightImage) world.rightImage.material = null;
            if (inspect && inspect.rightImage) inspect.rightImage.material = null;
            if (blur) Destroy(blur);
            if (ring) Destroy(ring);
            if (hintFont) Destroy(hintFont);
        }
    }
}
