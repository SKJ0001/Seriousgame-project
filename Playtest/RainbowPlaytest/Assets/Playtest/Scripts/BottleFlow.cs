using UnityEngine;
using UnityEngine.InputSystem;

namespace Rainbow.Playtest
{
    public class BottleFlow : MonoBehaviour, IWorldInteractable
    {
        public enum Phase { Waiting, Symbols, Rising, Floating, Hooking, Inspecting, Hand, Ending, End }
        public WorldView world;
        public BottleJournal journal;
        public WorldPointer pointer;
        public LensController lens;
        public InspectView inspect;
        public GameObject inspectRoot, realBottle, textBottle;
        public Collider hitBox;
        public LineRenderer hook;
        public SalvageItem[] items = System.Array.Empty<SalvageItem>();
        public SalvageItem CurrentItem { get; private set; }
        public int Stage { get; private set; }
        public int CollectedCount { get; private set; }
        [SerializeField] float nextStageDelay = 5f;
        [SerializeField] float appearAfter = 10f, riseSeconds = 7f, hookSeconds = 1.3f;
        [SerializeField] int requiredViewChanges = 2;
        [SerializeField] float observeSeconds = 20f, fadeSeconds = 1.5f;
        [SerializeField] Vector3 surfaceDrift = new(1.4f, 0, 0);
        [SerializeField] Vector3 submergedOffset = new(0, -1.2f, 0);
        [SerializeField, InspectorName("Hook.ThrowAction")] AnimationClip throwAction;
        [SerializeField, InspectorName("Hook.Sound")] AudioClip hookSound;
        [SerializeField] AudioClip catchSound;
        bool hookCaught;
        [SerializeField, InspectorName("Bottle.SurfaceSound")] AudioClip surfaceSound;
        [SerializeField, InspectorName("Hand.SlotIcon")] Texture2D slotIcon;
        public Texture2D SlotIcon => slotIcon;
        public const int HandSlots = 4;
        const float SlotSize = 64f;
        public Phase State { get; private set; }
        public bool InHand => items.Length > 0 && items[0].InHand;
        public float ObservationTime { get; private set; }
        public float PhaseTime => elapsed;
        float elapsed, hookDuration;
        bool hovered;
        bool reinspecting;
        Phase resumePhase;
        float resumeElapsed;
        readonly System.Collections.Generic.List<SalvageItem> hand = new();
        Vector3 surface, haulStart;
        Texture2D background;
        AudioSource sound;

        void Start()
        {
            surface = transform.position;
            realBottle.SetActive(false); textBottle.SetActive(false);
            hitBox.enabled = false; if (hook) hook.gameObject.SetActive(false); inspectRoot.SetActive(false);
            sound = gameObject.AddComponent<AudioSource>(); sound.playOnAwake = false; sound.volume = 0.55f;
        }

        void SetPhase(Phase next) { State = next; elapsed = 0; }
        bool VisibleOnRight()
        {
            var p = world.camText.WorldToViewportPoint(surface);
            return !world.Moving && p.z > 0 && p.x > 0.52f && p.x < 0.95f && p.y > 0.05f && p.y < 0.95f;
        }
        void Update()
        {
            foreach (var item in items) item.Tick(Time.deltaTime);
            if (journal && journal.IsOpen) return;
            elapsed += Time.deltaTime;
            if (CollectedCount == 3 && journal && journal.AllCollectedNamed && InHand && !journal.IsOpen &&
                (State == Phase.Hand || State == Phase.Inspecting))
                ObservationTime = Mathf.Min(observeSeconds, ObservationTime + Time.deltaTime);
            if (CanUseHand && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                !(journal && journal.BlocksPointer(new Vector2(-1, -1))))
            {
                float scale = Screen.height / 720f;
                Vector2 mouse = Mouse.current.position.ReadValue();
                var point = new Vector2(mouse.x / scale, (Screen.height - mouse.y) / scale);
                for (int i = 0; i < hand.Count; i++)
                    if (HandRect(i, Screen.width / scale).Contains(point))
                    { CurrentItem = hand[i]; reinspecting = true; resumePhase = State; resumeElapsed = elapsed; OpenInspect(); return; }
            }
            switch (State)
            {
                case Phase.Waiting:
                    if (elapsed >= (Stage == 0 ? appearAfter : nextStageDelay) && world.ViewChanges >= requiredViewChanges)
                    {
                        foreach (var item in items) if (item.stage == Stage) item.Rise(0, submergedOffset, Vector3.zero);
                        if (Stage == 0 && !LensController.EarthEye) lens.ShowUnderwaterHint();
                        SetPhase(Phase.Rising);
                    }
                    break;
                case Phase.Rising:
                    float rise = Mathf.SmoothStep(0, 1, elapsed / riseSeconds);
                    foreach (var item in items) if (item.stage == Stage)
                    { item.Rise(rise, submergedOffset, Stage == 0 ? surfaceDrift : Vector3.zero); if (elapsed >= riseSeconds) item.Float(); }
                    if (elapsed >= riseSeconds) { if (surfaceSound) sound.PlayOneShot(surfaceSound); SetPhase(Phase.Floating); }
                    break;
                case Phase.Hooking:
                    AnimateHook();
                    if (elapsed >= hookDuration) { if (hook) hook.gameObject.SetActive(false); CurrentItem.realModel.SetActive(false); CurrentItem.textModel.SetActive(false); OpenInspect(); }
                    break;
                case Phase.Inspecting:
                    if ((Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ||
                        (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)) CloseInspect();
                    break;
                case Phase.Hand:
                    if (journal && journal.BlocksPointer(new Vector2(-1, -1))) break;
                    if (!journal) ObservationTime += Time.deltaTime;
                    if (ObservationTime >= observeSeconds) FinishDay();
                    break;
                case Phase.Ending:
                    if (elapsed >= fadeSeconds) SetPhase(Phase.End);
                    break;
            }
        }

        public void SetHovered(bool value) => hovered = value;
        public void Click()
        {
            if (items.Length > 0) Retrieve(items[0]);
        }

        public void Retrieve(SalvageItem item)
        {
            if (State != Phase.Floating || item.stage != Stage || item.State != SalvageItem.Phase.Floating ||
                world.Moving || lens.IsChanging || hand.Count >= HandSlots || (journal && journal.BlocksPointer(new Vector2(-1, -1)))) return;
            CurrentItem = item; reinspecting = false;
            item.Haul();
            foreach (var other in items) if (other != item && other.stage == Stage) other.Sink();
            world.enabled = pointer.enabled = false;
            haulStart = item.transform.position;
            hookDuration = throwAction && !throwAction.empty ? throwAction.length : hookSound ? Mathf.Max(hookSeconds, hookSound.length) : hookSeconds;
            if (hook) hook.gameObject.SetActive(true);
            if (hookSound) sound.PlayOneShot(hookSound);
            hookCaught = false; SetPhase(Phase.Hooking); AnimateHook();
        }

        void AnimateHook()
        {
            float t = Mathf.Clamp01(elapsed / hookDuration);
            if (!hookCaught && t >= 0.45f) { hookCaught = true; if (catchSound) sound.PlayOneShot(catchSound); }
            var cam = world.camReal.transform;
            Vector3 hand = cam.position + cam.forward * 0.6f - cam.up * 0.45f - cam.right * 0.25f;
            Vector3 tip;
            if (t < 0.45f) tip = Vector3.Lerp(hand, haulStart, t / 0.45f) + Vector3.up * Mathf.Sin(t / 0.45f * Mathf.PI) * 0.65f;
            else { tip = Vector3.Lerp(haulStart, hand, Mathf.SmoothStep(0, 1, (t - 0.45f) / 0.55f)); CurrentItem.transform.position = tip; }
            if (hook)
            {
                hook.positionCount = 5;
                hook.SetPositions(new[] { hand, tip, tip + Vector3.down * 0.18f, tip + cam.right * 0.12f + Vector3.down * 0.18f, tip + cam.right * 0.15f });
            }
        }

        void OpenInspect()
        {
            CaptureBackground();
            world.enabled = pointer.enabled = false;
            world.camReal.enabled = world.camText.enabled = false;
            foreach (var item in items) item.inspectModel.SetActive(item == CurrentItem);
            // All inspect copies use the world rows, including the bottle's runtime name.
            inspect.wordTable = world.wordTable; inspect.wordTableEarth = world.wordTableEarth;
            inspectRoot.SetActive(true);
            inspect.Init();
            inspect.bgA = inspect.bgAEarth = background; inspect.ApplyBackground(false);
            SetPhase(Phase.Inspecting);
        }
        void CloseInspect()
        {
            inspectRoot.SetActive(false);
            world.camReal.enabled = world.camText.enabled = true;
            world.enabled = pointer.enabled = true;
            if (reinspecting) { SetPhase(resumePhase); elapsed = resumeElapsed; reinspecting = false; return; }
            CurrentItem.Keep(); hand.Add(CurrentItem); CollectedCount++;
            Stage++; SetPhase(CollectedCount == 3 ? Phase.Hand : Phase.Waiting);
            if (journal) journal.NameItem(CurrentItem);
        }

        public SalvageItem HandItem(int index) => index < hand.Count ? hand[index] : null;
        public void FinishDay()
        {
            if (State == Phase.Ending || State == Phase.End) return;
            if (journal) journal.EndSession();
            inspectRoot.SetActive(false); world.camReal.enabled = world.camText.enabled = true;
            if (hook) hook.gameObject.SetActive(false);
            world.enabled = pointer.enabled = lens.enabled = false;
            SetPhase(Phase.Ending);
        }

        void CaptureBackground()
        {
            if (background) Destroy(background);
            // Downsample the two full-eye renders before combining; bilinear upscale softens the frozen view.
            const int w = 256, h = 144;
            var target = RenderTexture.GetTemporary(w, h, 0);
            var previous = RenderTexture.active;
            var read = new Texture2D(w, h, TextureFormat.RGB24, false);
            var pixels = new Color[w * h];
            for (int eye = 0; eye < 2; eye++)
            {
                Graphics.Blit(eye == 0 ? world.leftImage.texture : world.rightImage.texture, target);
                RenderTexture.active = target; read.ReadPixels(new Rect(0, 0, w, h), 0, 0); read.Apply();
                var source = read.GetPixels();
                for (int y = 0; y < h; y++) for (int x = eye * w / 2; x < (eye + 1) * w / 2; x++)
                {
                    Color sum = Color.black;
                    for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                        sum += source[Mathf.Clamp(y + dy, 0, h - 1) * w + Mathf.Clamp(x + dx, eye * w / 2, (eye + 1) * w / 2 - 1)];
                    Color c = sum / 25 * 0.4f; c.a = 1; pixels[y * w + x] = c;
                }
            }
            background = new Texture2D(w, h, TextureFormat.RGB24, false) { filterMode = FilterMode.Bilinear };
            background.SetPixels(pixels); background.Apply();
            RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); Destroy(read);
        }

        public bool IsHandPoint(Vector2 point)
        {
            float scale = Screen.height / 720f;
            for (int i = 0; i < HandSlots; i++)
                if (HandRect(i, Screen.width / scale).Contains(new Vector2(point.x / scale, (Screen.height - point.y) / scale))) return true;
            return false;
        }

        public bool CanUseHand => State == Phase.Waiting || State == Phase.Symbols || State == Phase.Rising || State == Phase.Floating || State == Phase.Hand;

        public static Rect HandRect(int index, float width) => new Rect(width / 2 - HandSlots * (SlotSize + 8) / 2 + index * (SlotSize + 8), 640, SlotSize, SlotSize);

        void OnGUI()
        {
            if (PaperUI.Active) return;
            if (journal && journal.IsOpen) return;
            float scale = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float width = Screen.width / scale;
            if ((State == Phase.Symbols || State == Phase.Rising || State == Phase.Floating) && !VisibleOnRight())
                GUI.Box(new Rect(width / 2 - 150, 40, 300, 45), "Something behind you...  A / D");
            if (State == Phase.Floating && hovered) GUI.Box(new Rect(width / 2 - 90, 560, 180, 36), "Click : retrieve");
            if (State == Phase.Inspecting) GUI.Box(new Rect(width / 2 - 220, 24, 440, 42), "Drag : rotate    Wheel : zoom    Right click / ESC : keep");
            if (CanUseHand)
            {
                for (int i = 0; i < HandSlots; i++)
                {
                    var rect = HandRect(i, width);
                    if (i < hand.Count)
                    {
                        GUI.Box(rect, hand[i].slotIcon ? new GUIContent(hand[i].slotIcon) : new GUIContent(hand[i].name));
                    }
                    else GUI.Box(rect, "");
                }
                GUI.Label(new Rect(width / 2 - 110, 610, 220, 28), "HAND  /  click to inspect");
            }
            if (State == Phase.Ending || State == Phase.End)
            {
                GUI.color = new Color(0, 0, 0, State == Phase.End ? 1 : Mathf.Clamp01(elapsed / fadeSeconds));
                GUI.DrawTexture(new Rect(0, 0, width, 720), Texture2D.whiteTexture); GUI.color = Color.white;
                if (State == Phase.End) GUI.Box(new Rect(width / 2 - 250, 260, 500, 160), "PLAYTEST END\n\nWhat was the right half of the screen?\n\nWhat changed when you switched lenses?");
            }
            GUI.matrix = Matrix4x4.identity;
        }
        void OnDestroy() { if (background) Destroy(background); }
    }
}
