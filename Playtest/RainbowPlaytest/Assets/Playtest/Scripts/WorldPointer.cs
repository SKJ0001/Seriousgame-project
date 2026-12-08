using UnityEngine;
using UnityEngine.InputSystem;

namespace Rainbow.Playtest
{
    public class WorldPointer : MonoBehaviour
    {
        public Camera view;
        public BottleJournal journal;
        [SerializeField] float reach = 200f;
        IWorldInteractable hovered;
        Texture2D hoverCursor;
        public static Vector2 Position => ExhibitionSession.PointerPosition;
        public bool Hovered => hovered != null;
        public Texture2D HoverCursor => hoverCursor;
        void Start()
        {
            if (Application.isEditor) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            hoverCursor = new Texture2D(24, 24, TextureFormat.RGBA32, false);
            var pixels = new Color[24 * 24];
            for (int y = 0; y < 24; y++)
            for (int x = 0; x < 24; x++)
                if ((x <= y / 2 && y < 20) || Mathf.Abs(x - 17) + Mathf.Abs(y - 7) < 4)
                    pixels[(23 - y) * 24 + x] = Color.white;
            hoverCursor.SetPixels(pixels); hoverCursor.Apply();
        }
        void Update()
        {
            IWorldInteractable next = null;
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var p = Position;
                if (journal && journal.BlocksPointer(p)) return;
                var ray = view.ViewportPointToRay(new Vector3(p.x / Screen.width, p.y / Screen.height, 0));
                if (Physics.Raycast(ray, out var hit, reach, 1 << 30))
                    next = hit.collider.GetComponentInParent<IWorldInteractable>();
            }
            if (!ReferenceEquals(next, hovered))
            {
                hovered?.SetHovered(false); hovered = next; hovered?.SetHovered(true);
                if (!PaperUI.Active) Cursor.SetCursor(hovered != null ? hoverCursor : null, Vector2.zero, CursorMode.Auto);
            }
            if (hovered != null && mouse.leftButton.wasPressedThisFrame) hovered.Click();
        }
        void OnDisable()
        {
            hovered?.SetHovered(false); hovered = null;
            if (!PaperUI.Active) Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }
        void OnDestroy() { if (hoverCursor) Destroy(hoverCursor); }
    }
}
