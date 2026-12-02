using UnityEngine;
using UnityEngine.InputSystem;

namespace Rainbow.Playtest
{
    public class BottleJournal : MonoBehaviour, IWorldInteractable
    {
        public BottleFlow flow;
        public Transform flap;
        public TextAsset glyphs, wordMap;
        [SerializeField, InspectorName("Bag.OpenAction")] AnimationClip openAction;
        [SerializeField, InspectorName("Bag.OpenSound")] AudioClip openSound;
        [SerializeField] float openSeconds = 0.3f;
        public bool IsOpen { get; private set; }
        public SalvageItem PendingItem { get; private set; }
        public int InputBlockedThroughFrame { get; private set; }
        public bool AllCollectedNamed => flow.CollectedCount == 3 && System.Array.TrueForAll(flow.items, item => !item.InHand || item.Named);
        float opening, duration;
        int openedFrame;
        bool hovered, resumePending;
        public bool Hovered => hovered;
        Texture2D worldTable, originalWorld, originalInspect;
        Font font;
        GUIStyle label, box;
        AudioSource audioSource;
        const float PanelWidth = 660, PanelHeight = 350;

        void Start()
        {
            originalWorld = flow.world.wordTable; originalInspect = flow.inspect.wordTable;
            worldTable = Instantiate(originalWorld);
            flow.world.wordTable = worldTable; flow.inspect.wordTable = worldTable;
            font = Font.CreateDynamicFontFromOSFont("Apple SD Gothic Neo", 22);
            audioSource = gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake = false; audioSource.volume = 0.45f;
        }
        void Update()
        {
            if (!IsOpen) return;
            opening = Mathf.Min(duration, opening + Time.deltaTime);
            if (!PendingItem && flap) flap.localRotation = Quaternion.Euler(-110 * Mathf.SmoothStep(0, 1, opening / duration), 0, 0);
            if (Time.frameCount <= openedFrame) return;
            if (!PendingItem && ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame))) { Close(); return; }
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            Vector2 p = Mouse.current.position.ReadValue();
            float scale = Screen.height / 720f;
            p = new Vector2(p.x / scale, (Screen.height - p.y) / scale);
            if (!PendingItem && CloseRect.Contains(p)) { Close(); return; }
            if (PendingItem)
                for (int i = 0; i < PendingItem.namingCandidates.Length; i++) if (OptionRect(i).Contains(p)) { Choose(i); break; }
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
        public void NameItem(SalvageItem item)
        {
            if (item.Named) return;
            PendingItem = item; Open();
        }
        public void SetHovered(bool value) => hovered = value;
        public void Click()
        {
            if (IsOpen || resumePending || flow.world.Moving || flow.lens.IsChanging ||
                flow.State == BottleFlow.Phase.Hooking || flow.State == BottleFlow.Phase.Inspecting ||
                flow.State == BottleFlow.Phase.Ending || flow.State == BottleFlow.Phase.End) return;
            PendingItem = null; Open();
        }
        void Open()
        {
            IsOpen = true; opening = 0; openedFrame = Time.frameCount;
            duration = openAction && !openAction.empty ? Mathf.Max(0.01f, openAction.length) : openSeconds;
            flow.world.enabled = flow.pointer.enabled = false; flow.lens.InputBlocked = true;
            if (openSound) audioSource.PlayOneShot(openSound);
        }
        public void EndSession() { IsOpen = false; PendingItem = null; resumePending = false; if (flap) flap.localRotation = Quaternion.identity; }
        void Close()
        {
            if (openSound) audioSource.PlayOneShot(openSound);
            IsOpen = false; PendingItem = null; resumePending = true; InputBlockedThroughFrame = Time.frameCount + 1;
            if (flap) flap.localRotation = Quaternion.identity;
        }
        void Choose(int index)
        {
            string name = PendingItem.namingCandidates[index];
            string chars = " " + glyphs.text.Normalize().Split('|')[0];
            var bytes = worldTable.GetRawTextureData<byte>();
            for (int i = 0; i < name.Length; i++)
                if (chars.IndexOf(name[i]) < 1) throw new System.InvalidOperationException("Missing glyph: " + name[i]);
            int row = PendingItem.wordRow;
            for (int i = 0; i < 31; i++) bytes[row * 32 + i] = i < name.Length ? (byte)chars.IndexOf(name[i]) : (byte)0;
            bytes[row * 32 + 31] = (byte)name.Length; worldTable.Apply();
            PendingItem.ChosenName = name;
            flow.lens.HideSpaceHint(); Close();
        }
        public bool BlocksPointer(Vector2 screenPoint)
        {
            if (IsOpen || resumePending || Time.frameCount <= InputBlockedThroughFrame) return true;
            return flow.CanUseHand && flow.IsHandPoint(screenPoint);
        }
        public Rect Panel => new(Screen.width / (Screen.height / 720f) / 2 - PanelWidth / 2, 160, PanelWidth, PanelHeight);
        public Rect CloseRect => new(Panel.x + PanelWidth - 115, Panel.y + 18, 95, 40);
        public Rect OptionRect(int i) => new(Panel.x + 30 + i * 205, Panel.y + 215, 190, 60);
        void Styles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            box = new GUIStyle(GUI.skin.box) { font = font, fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        }
        void OnGUI()
        {
            if (PaperUI.Active) return;
            Styles();
            float scale = Screen.height / 720f, width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            if (IsOpen)
            {
                GUI.Box(Panel, "");
                GUI.Label(new Rect(Panel.x + 20, Panel.y + 20, 420, 40), PendingItem ? "이것을 뭐라고 부를까?" : "가방 속 도감", label);
                if (PendingItem)
                {
                    if (PendingItem.slotIcon) GUI.DrawTexture(new Rect(Panel.x + 280, Panel.y + 80, 96, 96), PendingItem.slotIcon, ScaleMode.ScaleToFit);
                    for (int i = 0; i < PendingItem.namingCandidates.Length; i++) GUI.Box(OptionRect(i), PendingItem.namingCandidates[i], box);
                    GUI.Label(new Rect(Panel.x + 30, Panel.y + 300, 600, 30), "이름 하나를 골라 주세요.", label);
                }
                else
                {
                    GUI.Box(CloseRect, "닫기", box);
                    int row = 0;
                    foreach (var item in flow.items)
                    {
                        if (!item.InHand) continue;
                        float y = Panel.y + 78 + row++ * 70;
                        if (item.slotIcon) GUI.DrawTexture(new Rect(Panel.x + 70, y, 56, 56), item.slotIcon, ScaleMode.ScaleToFit);
                        GUI.Label(new Rect(Panel.x + 150, y, 410, 56), item.ChosenName, label);
                    }
                    if (row == 0) GUI.Label(new Rect(Panel.x + 30, Panel.y + 100, 600, 90), "아직 기록이 없습니다.", label);
                    GUI.Label(new Rect(Panel.x + 30, Panel.y + 300, 600, 30), "우클릭 / ESC : 닫기", label);
                }
            }
            if (!IsOpen && hovered) GUI.Box(new Rect(width / 2 - 150, 545, 300, 40), "클릭 : 가방 열기", box);
            GUI.matrix = Matrix4x4.identity;
        }
        void OnDestroy()
        {
            if (flow && flow.world) flow.world.wordTable = originalWorld;
            if (flow && flow.inspect) flow.inspect.wordTable = originalInspect;
            if (worldTable) Destroy(worldTable); if (font) Destroy(font);
        }
    }
}
