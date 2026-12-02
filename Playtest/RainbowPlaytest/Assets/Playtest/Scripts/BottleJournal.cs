using UnityEngine;
using UnityEngine.InputSystem;

namespace Rainbow.Playtest
{
    public class BottleJournal : MonoBehaviour, IWorldInteractable
    {
        public BottleFlow flow;
        public Transform flap;
        public TextAsset glyphs, wordMap;
        [SerializeField] float reminderSeconds = 25f;
        [SerializeField, InspectorName("Bag.OpenAction")] AnimationClip openAction;
        [SerializeField, InspectorName("Bag.OpenSound")] AudioClip openSound;
        [SerializeField] float openSeconds = 0.3f;
        [System.Serializable] class NamingWords { public string[] namingCandidates = System.Array.Empty<string>(); }
        public bool Discovered { get; private set; }
        public bool EarthSeen { get; private set; }
        public bool IsOpen { get; private set; }
        public string ChosenName { get; private set; }
        public bool Named => !string.IsNullOrEmpty(ChosenName);
        public bool ReminderShown { get; private set; }
        public int InputBlockedThroughFrame { get; private set; }
        public string[] Candidates { get; private set; }
        float namedTime, opening, duration;
        int openedFrame;
        bool hovered, resumePending;
        Texture2D worldTable, inspectTable, originalWorld, originalInspect;
        Font font;
        GUIStyle label, box;
        AudioSource audioSource;
        const float PanelWidth = 660, PanelHeight = 350;

        void Start()
        {
            Candidates = JsonUtility.FromJson<NamingWords>(wordMap.text).namingCandidates;
            originalWorld = flow.world.wordTable; originalInspect = flow.inspect.wordTable;
            worldTable = Instantiate(originalWorld); inspectTable = Instantiate(originalInspect);
            flow.world.wordTable = worldTable; flow.inspect.wordTable = inspectTable;
            font = Font.CreateDynamicFontFromOSFont("Apple SD Gothic Neo", 22);
            audioSource = gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake = false;
        }
        void Update()
        {
            if (flow.State == BottleFlow.Phase.Inspecting && flow.CurrentItem == flow.items[0] && !flow.lens.IsChanging)
            {
                if (LensController.EarthEye) EarthSeen = true;
                else Discovered = true;
            }
            if (Named && !EarthSeen && !ReminderShown && Time.time - namedTime >= reminderSeconds && !IsOpen)
            { flow.lens.ShowSpaceHint(); ReminderShown = true; }
            if (!IsOpen) return;
            opening = Mathf.Min(duration, opening + Time.deltaTime);
            if (flap) flap.localRotation = Quaternion.Euler(-110 * Mathf.SmoothStep(0, 1, opening / duration), 0, 0);
            if (Time.frameCount <= openedFrame) return;
            if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)) { Close(); return; }
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            Vector2 p = Mouse.current.position.ReadValue();
            float scale = Screen.height / 720f;
            p = new Vector2(p.x / scale, (Screen.height - p.y) / scale);
            if (CloseRect.Contains(p)) { Close(); return; }
            if (Discovered && !Named)
                for (int i = 0; i < Candidates.Length; i++) if (OptionRect(i).Contains(p)) { Choose(i); break; }
        }
        void LateUpdate()
        {
            if (resumePending && Time.frameCount > InputBlockedThroughFrame)
            {
                resumePending = false;
                flow.world.enabled = flow.pointer.enabled = true;
                flow.lens.InputBlocked = false;
            }
        }
        public void SetHovered(bool value) => hovered = value;
        public void Click()
        {
            if (IsOpen || resumePending || flow.world.Moving || flow.lens.IsChanging ||
                flow.State == BottleFlow.Phase.Hooking || flow.State == BottleFlow.Phase.Inspecting ||
                flow.State == BottleFlow.Phase.Ending || flow.State == BottleFlow.Phase.End) return;
            IsOpen = true; opening = 0; openedFrame = Time.frameCount;
            duration = openAction && !openAction.empty ? Mathf.Max(0.01f, openAction.length) : openSeconds;
            flow.world.enabled = flow.pointer.enabled = false; flow.lens.InputBlocked = true;
            if (openSound) audioSource.PlayOneShot(openSound);
        }
        void Close()
        {
            IsOpen = false; resumePending = true; InputBlockedThroughFrame = Time.frameCount + 1;
            if (flap) flap.localRotation = Quaternion.identity;
        }
        void Choose(int index)
        {
            ChosenName = Candidates[index]; namedTime = Time.time;
            flow.lens.HideSpaceHint();
            WriteName(worldTable, 9); WriteName(inspectTable, 3);
        }
        void WriteName(Texture2D table, int row)
        {
            string chars = " " + glyphs.text.Normalize().Split('|')[0];
            var bytes = table.GetRawTextureData<byte>();
            for (int i = 0; i < 31; i++) bytes[row * 32 + i] = i < ChosenName.Length ? (byte)chars.IndexOf(ChosenName[i]) : (byte)0;
            bytes[row * 32 + 31] = (byte)ChosenName.Length; table.Apply();
        }
        public bool BlocksPointer(Vector2 screenPoint)
        {
            if (IsOpen || resumePending || Time.frameCount <= InputBlockedThroughFrame) return true;
            return flow.CanUseHand && flow.IsHandPoint(screenPoint);
        }
        Rect Panel => new(Screen.width / (Screen.height / 720f) / 2 - PanelWidth / 2, 160, PanelWidth, PanelHeight);
        Rect CloseRect => new(Panel.x + PanelWidth - 115, Panel.y + 18, 95, 40);
        Rect OptionRect(int i) => new(Panel.x + 30 + i * 205, Panel.y + 215, 190, 60);
        void Styles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            box = new GUIStyle(GUI.skin.box) { font = font, fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        }
        void OnGUI()
        {
            Styles();
            float scale = Screen.height / 720f, width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            if (IsOpen)
            {
                GUI.Box(Panel, "");
                GUI.Label(new Rect(Panel.x + 20, Panel.y + 20, 420, 40), "가방 속 도감", label);
                GUI.Box(CloseRect, "닫기", box);
                string entry = !Discovered ? "아직 기록이 없습니다.\n기본눈으로 이름 없는 물건을 살펴보세요." : Named ? "기록 01\n" + ChosenName : "기록 01\n이름: __________";
                if (Discovered && flow.SlotIcon)
                    GUI.DrawTexture(new Rect(Panel.x + 65, Panel.y + 85, 96, 96), flow.SlotIcon, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(Panel.x + (Discovered ? 185 : 30), Panel.y + 80, Discovered ? 445 : 600, 110), entry, label);
                if (Discovered && !Named) for (int i = 0; i < Candidates.Length; i++) GUI.Box(OptionRect(i), Candidates[i], box);
                if (Named) GUI.Label(new Rect(Panel.x + 30, Panel.y + 210, 600, 80), "이름을 붙였습니다.\n손 칸의 물건을 다시 살펴보세요.", label);
                GUI.Label(new Rect(Panel.x + 30, Panel.y + 300, 600, 30), "우클릭 / ESC : 닫기", label);
            }
            else if (flow.CanUseHand && flow.InHand && !Named)
                GUI.Box(new Rect(width / 2 - 280, 90, 560, 65), Discovered ? "뒤쪽 가방을 열어 이름을 붙이세요." : "손 칸을 눌러 기본눈으로 살펴보세요.", box);
            else if (flow.State == BottleFlow.Phase.Inspecting && flow.CurrentItem == flow.items[0] && Discovered && !Named)
                GUI.Box(new Rect(width / 2 - 240, 90, 480, 40), "도감에 빈 항목이 생겼습니다.", box);
            if (!IsOpen && hovered) GUI.Box(new Rect(width / 2 - 150, 545, 300, 40), "클릭 : 가방 열기", box);
            GUI.matrix = Matrix4x4.identity;
        }
        void OnDestroy()
        {
            if (flow && flow.world) flow.world.wordTable = originalWorld;
            if (flow && flow.inspect) flow.inspect.wordTable = originalInspect;
            if (worldTable) Destroy(worldTable); if (inspectTable) Destroy(inspectTable); if (font) Destroy(font);
        }
    }
}
