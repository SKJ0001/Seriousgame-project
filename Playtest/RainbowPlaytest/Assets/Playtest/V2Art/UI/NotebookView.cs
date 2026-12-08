// 도감 수첩 — 피그마 B7: 가방을 클릭하거나 Tab → 왼쪽(맨눈 반)에 스프링 수첩(낡은 종이, 4x4 칸 손그림 물건)
//   고른 칸 = 분홍 사각. 고른 칸의 물건을 가운데에 놓고(살펴보기처럼) 오른쪽 눈엔 붙인 이름을 보이는 것은 게임 몫 → Selected 이벤트
//   건진 물건을 클릭하면 고름. 방향키는 가운데 물건 회전. Tab·Esc로 닫음
// 쓰는 법: Collect("Clock")처럼 건진 물건을 알려 주면 그 칸에 손그림이 보임(안 건진 칸은 비어 있음). Open()/Close()
//   칸 순서·손그림 = UI/ui_item_sketches(4x4), 이름 목록 = order (ui_item_sketches_order.txt와 같음)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V2Art
{
public class NotebookView : MonoBehaviour
{
    public Texture2D notebook, sketches;
    public Sprite selectPink;
    public string[] order = new string[0];
    public int[] sketchCells;
    public Texture2D[] extraIcons;
    public float height = 1010;                                     // 수첩 그림 높이(기준 화면 1080)
    public Color dim = new(0, 0, 0, 0.45f);                          // 왼쪽 반을 살짝 어둡게
    public bool keys = true;
    public bool listenToBag = true;                                  // 가방 클릭·Tab(BagView.Open)으로 열고 닫음
    // 수첩 그림(880x1040) 안에서 4x4 칸 자리(픽셀, 위에서부터) — make_ui_art.py의 GX0..GY1과 같음
    public static readonly Rect Grid = new(104, 190, 672, 760);
    const float TexW = 880, TexH = 1040;

    public event Action<string> Selected;
    public event Action Closed;
    public bool IsOpen { get; private set; }
    public static bool AnyOpen { get; private set; }               // 수첩이 열려 있으면 ← → ↑ ↓는 칸 고르기 → 돌기(TurnArrows)·W 시야(SurfaceView)가 키를 안 읽음
    public int Cursor => cur;

    RectTransform root, book; CanvasGroup group; RawImage[] cells = new RawImage[16]; Image pink;
    readonly HashSet<string> got = new(); int cur = -1;

    void Awake() { Build(); UiBits.SetAlpha(group, 0); }
    void Start() { if (listenToBag && BagView.I) BagView.I.Open += Toggle; }
    void OnDisable() { if (IsOpen) IsOpen = AnyOpen = false; }
    void OnDestroy() { if (BagView.I) BagView.I.Open -= Toggle; }

    void Build()
    {
        if (root) return;
        root = UiBits.Rect("Notebook", transform);
        root.anchorMin = new Vector2(.60f, 0); root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;   // 왼쪽 반
        group = root.gameObject.AddComponent<CanvasGroup>();
        var d = UiBits.Img(root, "Dim", null, dim); UiBits.Stretch(d.rectTransform);
        book = UiBits.Rect("Book", root); book.anchorMin = book.anchorMax = book.pivot = new Vector2(0.5f, 0.5f);
        book.sizeDelta = new Vector2(height * TexW / TexH, height);
        var bi = book.gameObject.AddComponent<RawImage>(); bi.texture = notebook; bi.raycastTarget = false;
        float s = height / TexH;
        for (int i = 0; i < 16; i++)
        {
            var c = UiBits.Rect("Cell" + i, book); c.anchorMin = c.anchorMax = new Vector2(0, 1); c.pivot = new Vector2(0, 1);
            float cw = Grid.width / 4, ch = Grid.height / 4;
            c.anchoredPosition = new Vector2((Grid.x + (i % 4) * cw + cw * 0.06f) * s, -(Grid.y + (i / 4) * ch + ch * 0.06f) * s);
            c.sizeDelta = new Vector2(cw * 0.88f * s, ch * 0.88f * s);
            var r = c.gameObject.AddComponent<RawImage>(); r.texture = sketches; r.raycastTarget = false;
            int tile = sketchCells != null && i < sketchCells.Length ? sketchCells[i] : i;
            if (extraIcons != null && i < extraIcons.Length && extraIcons[i]) r.texture = extraIcons[i];
            else r.uvRect = new Rect((tile % 4) / 4f, 1 - (tile / 4 + 1) / 4f, .25f, .25f);
            r.enabled = false; cells[i] = r;
        }
        pink = UiBits.Img(book, "Select", selectPink, Color.white); pink.rectTransform.anchorMin = pink.rectTransform.anchorMax = new Vector2(0, 1); pink.rectTransform.pivot = new Vector2(0, 1);
        pink.enabled = false;
    }

    RectTransform CellRect(int i) => (RectTransform)cells[i].transform;
    public void Collect(string item) { Build(); got.Add(item); int i = Array.IndexOf(order, item); if (i >= 0 && i < 16) cells[i].enabled = true; }
    public bool Has(string item) => got.Contains(item);

    public void StainArmCell()
    {
        int i = Array.IndexOf(order, "Arm");
        if (i < 0 || !got.Contains("Arm") || CellRect(i).Find("Dried edge")) return;
        var edge = UiBits.Img(CellRect(i), "Dried edge", selectPink, new Color(.40f,.065f,.06f,.36f));
        UiBits.Stretch(edge.rectTransform);
        edge.raycastTarget = false;
    }

    public void Open() { Build(); IsOpen = AnyOpen = true; UiBits.SetAlpha(group, 1); if (cur >= 0) Pick(cur); else for (int i = 0; i < order.Length && i < 16; i++) if (got.Contains(order[i])) { Pick(i); break; } }
    public void Close() { if (!IsOpen) return; IsOpen = AnyOpen = false; UiBits.SetAlpha(group, 0); Closed?.Invoke(); }
    public void Toggle() { if (IsOpen) Close(); else Open(); }

    public void Pick(int i)
    {
        if (i < 0 || i >= 16) return;
        cur = i; float s = height / TexH, cw = Grid.width / 4, ch = Grid.height / 4;
        pink.enabled = true;
        pink.rectTransform.anchoredPosition = new Vector2((Grid.x + (i % 4) * cw - cw * 0.03f) * s, -(Grid.y + (i / 4) * ch - ch * 0.03f) * s);
        pink.rectTransform.sizeDelta = new Vector2(cw * 1.06f * s, ch * 1.06f * s);
        Selected?.Invoke(i < order.Length && got.Contains(order[i]) ? order[i] : null);   // 빈 칸이면 null
    }

    void Update()
    {
        if (!IsOpen) return;
        if (keys && (RbInput.Down(KeyCode.Escape))) { Close(); return; }
        if (!RbInput.Click) return;
        var canvas = GetComponentInParent<Canvas>(); var cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        for (int i = 0; i < 16; i++)
            if (i != cur && i < order.Length && got.Contains(order[i]) && RectTransformUtility.RectangleContainsScreenPoint(CellRect(i), RbInput.Mouse, cam)) { Pick(i); break; }
    }
}

}
