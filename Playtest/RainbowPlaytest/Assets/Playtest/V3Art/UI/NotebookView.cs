// 도감 수첩 — 피그마 B7: 가방을 클릭하거나 Tab → 왼쪽(맨눈 반)에 스프링 수첩(낡은 종이, 4x4 칸 손그림 물건)
//   고른 칸 = 분홍 사각. 고른 칸의 물건을 가운데에 놓고(살펴보기처럼) 오른쪽 눈엔 붙인 이름을 보이는 것은 게임 몫 → Selected 이벤트
//   클릭으로 선택하고, 방향키로 물건을 돌림. Tab·Esc로 닫음
// 쓰는 법: Collect("Clock")처럼 건진 물건을 알려 주면 그 칸에 손그림이 보임(안 건진 칸은 비어 있음). Open()/Close()
//   칸 순서·손그림 = UI/ui_item_sketches(4x4), 이름 목록 = order (ui_item_sketches_order.txt와 같음)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace Rainbow.Playtest.V3Art
{
public class NotebookView : MonoBehaviour
{
    public Texture2D notebook, sketches;
    public Sprite selectPink;
    public string[] order = new string[0];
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
    void OnDisable() { IsOpen = AnyOpen = false; }
    void OnDestroy() { ReleaseTexture(); if (BagView.I) BagView.I.Open -= Toggle; }

    Camera reviewEye, modelCamera;
    RenderTexture modelTexture;
    RawImage modelImage;

    public void SetupReview(Camera eye)
    {
        Build();
        reviewEye = eye;
        var paper = new GameObject("Notebook overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var overlay = paper.GetComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = -3;
        var original = GetComponentInParent<CanvasScaler>();
        var scaler = paper.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = original.uiScaleMode;
        scaler.referenceResolution = original.referenceResolution;
        scaler.matchWidthOrHeight = original.matchWidthOrHeight;
        root.SetParent(paper.transform, false);
        var item = UiBits.Rect("Held item", root);
        UiBits.Stretch(item);
        modelImage = item.gameObject.AddComponent<RawImage>();
        modelImage.uvRect = new Rect(0, 0, .5f, 1);
        modelImage.raycastTarget = false;
        modelCamera = new GameObject("Notebook item camera").AddComponent<Camera>();
        modelCamera.CopyFrom(eye);
        modelCamera.cullingMask = 1 << 30;
        modelCamera.clearFlags = CameraClearFlags.SolidColor;
        modelCamera.backgroundColor = Color.clear;
        modelCamera.GetUniversalAdditionalCameraData().SetRenderer(3);
        modelCamera.enabled = false;
    }

    void LateUpdate()
    {
        if (!modelCamera) return;
        modelCamera.enabled = IsOpen;
        if (!IsOpen) return;
        int width = Mathf.Min(Screen.width, 1280);
        int height = Mathf.Max(1, Mathf.RoundToInt(width / reviewEye.aspect));
        if (!modelTexture || modelTexture.width != width || modelTexture.height != height)
        {
            ReleaseTexture();
            modelTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            modelCamera.targetTexture = modelTexture;
            modelImage.texture = modelTexture;
        }
        modelCamera.transform.SetPositionAndRotation(reviewEye.transform.position, reviewEye.transform.rotation);
        modelCamera.projectionMatrix = reviewEye.projectionMatrix;
    }

    void ReleaseTexture()
    {
        if (!modelTexture) return;
        if (modelCamera) modelCamera.targetTexture = null;
        modelTexture.Release();
        Destroy(modelTexture);
    }

    void Build()
    {
        if (root) return;
        root = UiBits.Rect("Notebook", transform);
        root.anchorMin = new Vector2(0, 0); root.anchorMax = new Vector2(0.5f, 1); root.offsetMin = root.offsetMax = Vector2.zero;   // 왼쪽 반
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
            r.uvRect = new Rect((i % 4) / 4f, 1 - (i / 4 + 1) / 4f, 0.25f, 0.25f); r.enabled = false; cells[i] = r;
        }
        pink = UiBits.Img(book, "Select", selectPink, Color.white); pink.rectTransform.anchorMin = pink.rectTransform.anchorMax = new Vector2(0, 1); pink.rectTransform.pivot = new Vector2(0, 1);
        pink.enabled = false;
    }

    RectTransform CellRect(int i) => (RectTransform)cells[i].transform;
    public void Collect(string item)
    {
        Build();
        if (!got.Add(item)) return;
        int index = Array.IndexOf(order, item);
        if (index < 0 || index >= cells.Length) return;
        cells[index].enabled = true;
        if (item == "WebbedHand") MarkHand(index);
    }

    void MarkHand(int index)
    {
        var cell = CellRect(index);
        var stain = UiBits.Img(cell, "Blood border", selectPink, new Color(.49f,.06f,.09f));
        float size = height / TexH;
        stain.rectTransform.anchorMin = stain.rectTransform.anchorMax = stain.rectTransform.pivot = new Vector2(0, 1);
        var cellSize = new Vector2(Grid.width, Grid.height) * (size / 4);
        stain.rectTransform.anchoredPosition = new Vector2(-cellSize.x, cellSize.y) * .09f;
        stain.rectTransform.sizeDelta = cellSize * 1.06f;
        for (int i = 0; i < 3; i++)
        {
            var mark = UiBits.Img(stain.transform, "Claw mark", null, new Color(.31f,.045f,.06f,.9f)).rectTransform;
            mark.anchorMin = mark.anchorMax = new Vector2(1, 1);
            mark.anchoredPosition = new Vector2(-23 + 5 * i, -10 - i);
            mark.sizeDelta = new Vector2(2, 17 + 2 * i);
            mark.localRotation = Quaternion.Euler(0, 0, -28 - i * 4);
        }
    }
    public bool Has(string item) => got.Contains(item);
    // 12/13 스토리보드 D3 「가방 속 물갈퀴 손」: 한 칸의 물건을 다른 그림으로 바꿈(같은 칸 그대로) — Replace("WebbedHand", "WebbedHandGrown")
    //   to의 손그림 = order 안 to 자리(16번째 칸)의 그림. 바꾼 뒤엔 order에서 from 대신 to(Selected도 to로), to의 원래 칸은 비움
    public void Replace(string from, string to)
    {
        Build(); int i = Array.IndexOf(order, from), j = Array.IndexOf(order, to);
        if (i < 0 || j < 0 || i >= 16 || j >= 16 || i == j) return;
        cells[i].uvRect = new Rect((j % 4) / 4f, 1 - (j / 4 + 1) / 4f, 0.25f, 0.25f);
        order = (string[])order.Clone(); order[i] = to; order[j] = ""; cells[j].enabled = false;
        if (got.Remove(from)) got.Add(to);
        if (cur == i && IsOpen) Pick(i);
    }

    public void Open() => Open(false);
    public void Open(bool reviewHand)
    {
        Build();
        IsOpen = AnyOpen = true;
        UiBits.SetAlpha(group, 1);
        if (reviewHand && cur >= 0 && order[cur] == "WebbedHand") cur = -1;
        if (cur >= 0) Pick(cur);
        else Pick(Array.FindIndex(order, item => got.Contains(item)));
    }
    public void Close() { if (!IsOpen) return; IsOpen = AnyOpen = false; UiBits.SetAlpha(group, 0); Closed?.Invoke(); }
    public void Toggle() { if (IsOpen) Close(); else Open(); }

    public void Pick(int i)
    {
        if (i < 0 || i >= 16) return;
        cur = i; float s = height / TexH, cw = Grid.width / 4, ch = Grid.height / 4;
        pink.enabled = true;
        pink.color = i < order.Length && order[i].StartsWith("WebbedHand")
            ? new Color(.52f, .08f, .1f) : Color.white;
        pink.rectTransform.anchoredPosition = new Vector2((Grid.x + (i % 4) * cw - cw * 0.03f) * s, -(Grid.y + (i / 4) * ch - ch * 0.03f) * s);
        pink.rectTransform.sizeDelta = new Vector2(cw * 1.06f * s, ch * 1.06f * s);
        Selected?.Invoke(i < order.Length && got.Contains(order[i]) ? order[i] : null);   // 빈 칸이면 null
    }

    void Update()
    {
        if (!IsOpen) return;
        if (keys && (RbInput.Down(KeyCode.Escape))) { Close(); return; }
        if (!RbInput.Click) return;
        var canvas = book.GetComponentInParent<Canvas>(); var cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        for (int i = 0; i < 16; i++)
            if (i != cur && i < order.Length && got.Contains(order[i]) && RectTransformUtility.RectangleContainsScreenPoint(CellRect(i), RbInput.Mouse, cam)) { Pick(i); break; }
    }
}
}
