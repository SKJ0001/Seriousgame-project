// 살펴보기(인스펙트) 화면 — 건진 물건 하나를 화면 가운데 띄우고 360° 돌려 봄. 배경은 어둡게 흐림.
// 화면 가운데가 시선의 중심: 왼쪽 반 = 실제(PS1), 오른쪽 반 = 오른눈(3D 글자: 글자가 물건 표면에 붙어 같이 돎, RainbowV3/TextSurface)
// 첫 렌즈는 충분히 돌린 뒤, 생수병은 윗눈으로 볼 때 명명 패널을 연다.
// 후보 선택은 미리보기다. 명명하기나 Enter로 확정하면 도감에 보관하고 Stored를 보낸다.
//   Turned(물건): 처음으로 크게(60° 넘게) 돌렸을 때 한 번 — A7 창("마우스로 드래그하며…")을 닫는 데 씀
// 눈 두 개: 윗눈(바닷사람 말) / 아랫눈(우리말). 글자는 세상 화면과 같은 RightEyeWords 단어표를 씀(words가 비면 RightEyeWords.I)
// 조작: 마우스 왼쪽 끌기 = 공 굴리듯 돌리기 / Q·E·W·S = 돌리기, 휠 = 가까이·멀리, R = 처음 자세, Space = 눈 바꿔 끼우기
//   공 굴리듯 돌리기: 물건이 화면 가운데의 보이지 않는 공 안에 들어 있다고 보고, 잡은 곳을 끄는 대로 공이 굴러감.
//   가운데 쪽을 끌면 그 방향으로 구르고, 가장자리(공 바깥)를 원 그리듯 끌면 화면을 마주 본 채 시계처럼 빙글 돎 → 마우스 하나로 모든 방향 360°
//   명명 패널 위를 누르면 물건은 돌지 않음. 새 Input System 사용
// 세상 장면에도 같은 살펴보기 장치(Inspect 아래, 물 아래 500m, 레이어 29~31 — 세상 카메라는 이 레이어를 안 그림)가 들어 있음.
//   열려 있는 동안(AnyOpen) 돌기·W 시야·가방·갈고리가 입력을 안 읽음. 게임의 Space(손으로 가리고 눈 바꾸기)도 AnyOpen이면 막을 것 — 살펴보기 안에서는 이 스크립트가 Space로 바꿈
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;


namespace Rainbow.Playtest.V3Art
{
public class InspectView : MonoBehaviour
{
    // 색을 셰이더에 직접 넘김(선형 색 공간이면 미리 변환). SetGlobalColor의 자동 변환이 Unity 6.3과 6.6에서 달라 글자 쪽 색이 바래던 문제 방지
    static Vector4 Lin(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? (Vector4)c.linear : (Vector4)c;

    // 물건 하나: 모델(실제 재질이 붙은 프리팹), 회전 중심, 크기(반지름), 처음 자세, 글자 크기 — 메뉴 2가 만들어 채움
    [Serializable] public class Item { public string name; public GameObject prefab; public Vector3 center; public float radius = 0.13f; public Vector3 restEuler = new(-8, 25, -28); public float glyphSize = 0.011f; }

    [Header("물건 (같은 자리에 두 벌: 실제 / 글자)")]
    [NonSerialized] public FuneralArtSlots funeralArt;
    public Item[] items = new Item[0];
    public Transform pivot;                  // 돌아가는 중심 (두 벌의 부모)
    public Material textSurface;             // 글자 재질 원본(RainbowV3/TextSurface)
    public float fill = 1.15f;               // 물건이 화면 높이를 채우는 정도(클수록 멀리 = 작게)
    public string startItem = "";            // 비우지 않으면 시작할 때 이 물건을 엶(살펴보기 장면 시험용)
    [Header("마우스로 돌리기 (공 굴리듯)")]
    [Range(0.3f, 1.5f)] public float ballSize = 0.8f;   // 보이지 않는 공의 지름(화면 짧은 변 비율). 이 원 바깥을 돌려 끌면 빙글 돎
    [Range(0.5f, 3f)] public float dragSpeed = 1.5f;    // 1 = 잡은 점이 손가락 밑에 그대로 붙어 감, 클수록 조금만 끌어도 많이 돎
    public float turnedAngle = 60;                      // 이만큼 돌리면 Turned 한 번

    [Header("카메라 / 화면")]
    public Camera camReal, camText;
    public Canvas canvas;
    public RawImage leftImage, rightImage;
    public LensSwap lens;   // 있으면 눈을 바꿀 때 시험렌즈를 갈아 끼우듯 흐려졌다 초점이 맞음(약 1.5초)
    [Range(0, 1)] public float unknownFill = 0;       // 모르는 물체 강조(세상 화면의 RightEyeWords와 같은 뜻). 살펴보기에서는 물건이 화면을 채우므로 기본 끔
    [Range(0, 0.03f)] public float unknownLine = 0;
    public int width = 1280, height = 720;

    [Header("배경 (어둡게 흐린 그림)")]
    public Renderer bgQuad; public Texture2D bgA, bgAEarth;

    [Header("오른눈 글자 · 이름 고르기")]
    public RightEyeWords words;              // 비우면 RightEyeWords.I (세상 장면)
    public bool earthEye = false;            // false = 윗눈, true = 아랫눈
    public bool canSwap = true;              // Space로 눈을 바꿀 수 있음(아랫눈 렌즈를 얻기 전에는 게임이 끔)
    public NamePanel namePanel;              // 비우면 장면에서 찾음
    public NotebookView notebook;            // 비우면 장면에서 찾음(보관하면 그 칸에 손그림)

    public event Action EyeChanged;
    public event Action<string> Opened, Turned, NeedUpper, Closed;
    public event Action<string, string> Stored;   // (물건, 붙인 이름)
    public static bool AnyOpen { get; private set; }
    public static InspectView I { get; private set; }
    public bool IsOpen { get; private set; }
    public string Current => cur != null ? cur.name : "";
    public float distance { get; private set; } = 0.46f;
    public float minDistance => distance * 0.6f;
    public float maxDistance => distance * 2f;
    public Vector3 restEuler => cur != null ? cur.restEuler : new Vector3(-8, 25, -28);

    RenderTexture rtReal, rtText;
    Quaternion rot; float dist, turned; bool turnedSent; Item cur; GameObject goReal, goText; Material mText;
    const int L_REAL = 30, L_TEXT = 31;   // 살펴보기 전용 레이어(메뉴 2와 같음)

    RenderTexture RT() { var t = new RenderTexture(width, height, 24) { antiAliasing = 1 }; t.Create(); return t; }
    RightEyeWords W => words ? words : RightEyeWords.I;

    void Awake() { I = this; }
    void OnDisable() { if (IsOpen) AnyOpen = false; }

    public void Init()
    {
        if (rtReal == null) { rtReal = RT(); rtText = RT(); }
        camReal.targetTexture = rtReal; camText.targetTexture = rtText;
        foreach (var c in new[] { camReal, camText }) c.aspect = (float)width / height;
        leftImage.texture = rtReal; rightImage.texture = rtText; leftImage.color = rightImage.color = Color.white;
        ResetPose();
    }

    void Start()
    {
        Init();
        if (!string.IsNullOrEmpty(startItem)) Open(startItem); else Show(false);
    }

    // ---- 열기·닫기
    public Item Find(string name) => Array.Find(items, x => x.name == name) ?? Array.Find(items, x => name.StartsWith(x.name));
    public bool Has(string name) => Find(name) != null;

    public bool waitForTurn;
    public bool deferNaming;
    public void FinishReaction() { deferNaming = false; NameStep(); }
    bool hooked;
    void Hook()   // 명명 패널·수첩은 화면 UI 프리팹에 있어 늦게 생길 수 있으므로 열 때 찾음
    {
        if (!namePanel) namePanel = FindAnyObjectByType<NamePanel>(FindObjectsInactive.Include);
        if (!notebook) notebook = FindAnyObjectByType<NotebookView>(FindObjectsInactive.Include);
        if (!namePanel || hooked) return;
        hooked = true;
        namePanel.RenameRequested += BeginRename;
        namePanel.Picked += OnPicked;
        namePanel.Stored += OnStored;
    }

    [NonSerialized] public LensSwap reviewLens;
    Camera reviewCamera;
    const float ReviewDepth = .55f, ReviewHeight = .48f;
    int previewIndex;
    readonly Dictionary<string, string[]> displayOrders = new();
    public bool RenamingLocked { get; private set; }

    CorpseDress.Slot CurrentSlot => CorpseDress.I ? CorpseDress.I.Find(Current) : null;
    bool CanRename => IsOpen && reviewCamera && !RenamingLocked && !earthEye && CurrentSlot != null;

    public void LockRenaming()
    {
        RenamingLocked = true;
        if (reviewCamera) Open(Current, reviewCamera);
    }

    void BeginRename()
    {
        if (!CanRename) return;
        NeedsName = true;
        previewIndex = Array.IndexOf(DisplayCandidates(), W.Word(Current, false));
        NameStep();
    }

    string[] DisplayCandidates()
    {
        var slot = CurrentSlot;
        if (slot == null) return W.Candidates(Current);
        if (displayOrders.TryGetValue(slot.item, out var order)) return order;
        order = (string[])W.Candidates(slot.item).Clone();
        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        displayOrders.Add(slot.item, order);
        return order;
    }

    bool funeralInspection;
    [NonSerialized] public FuneralContent funeralContent;
    FuneralContent.Choice[] funeralChoices;
    public event Action<FuneralContent.Choice> FuneralNamed;
    public bool WaitingForDrag => funeralInspection && deferNaming && NeedsName;
    const float SplitMarginHeight = .025f; // 중앙선 근처의 포인터 떨림은 양쪽 경험에서 제외한다.
    float bareDragAngle, monocleDragAngle;
    public bool SawBareSide => bareDragAngle >= turnedAngle * .5f;
    public bool SawMonocleSide => monocleDragAngle >= turnedAngle * .5f;
    public event Action DragGuideChanged;
    public bool MonocleWorn { get; private set; }

    public void OpenFuneral(string itemId, bool monocleWorn)
    {
        funeralInspection = true;
        MonocleWorn = monocleWorn;
        canSwap = true;
        funeralChoices = funeralContent.ChoicesFor(itemId);
        deferNaming = itemId == funeralContent.ItemIds[0];
        bareDragAngle = monocleDragAngle = keyboardGuideEnds = 0;
        dragging = false;
        Open(itemId);
    }

    public void Open(string name) => Open(name, null);

    public void Open(string name, Camera worldCamera)
    {
        var it = Find(name); if (it == null) { Debug.LogWarning("[InspectView] 살펴볼 수 없는 물건: " + name); return; }
        Hook();
        reviewCamera = worldCamera;
        Load(it);
        NeedsName = funeralInspection || W && !NotebookView.AnyOpen && W.Candidates(it.name).Length > 0;
        previewIndex = -1;
        Show(!reviewCamera);
        IsOpen = AnyOpen = true;
        turned = 0;
        turnedSent = false;
        var w0 = W; if (w0) earthEye = w0.lowerEye;   // 세상 화면에서 끼고 있던 눈 그대로
        if (namePanel) namePanel.Close();   // 열린 채 다른 물건으로 바꿔 열어도 그 물건의 후보로 새로 뜨게(12/7 Play 확인에서 발견)
        ResetPose(); ApplyEye(); Opened?.Invoke(it.name); NameStep();
    }
    public void Close()
    {
        if (!IsOpen) return;
        dragging = false;
        IsOpen = AnyOpen = false;
        if (funeralInspection)
        {
            leftImage.rectTransform.anchorMax = new Vector2(.5f, 1);
            leftImage.uvRect = new Rect(0, 0, .5f, 1);
            rightImage.enabled = true;
            deferNaming = false;
            funeralInspection = false;
        }
        if (namePanel) { namePanel.Close(); namePanel.ShowRename(false); }
        Show(false);
        if (reviewCamera)
        {
            goReal.SetActive(false);
            goText.SetActive(false);
            reviewCamera = null;
            pivot.localScale = Vector3.one;
        }
        W?.Reapply();   // 세상 화면의 바다·테두리 값으로 되돌림
        Closed?.Invoke(Current);
    }
    void Show(bool on)
    {
        camReal.enabled = camText.enabled = on;
        if (canvas) canvas.enabled = on; else { leftImage.enabled = rightImage.enabled = on; }
    }

    // 물건 모델 두 벌(실제 / 글자)을 회전 중심에 놓음. 에디터 렌더도 부름
    public void Load(Item it)
    {
        cur = it;
        if (goReal) DestroyNow(goReal); if (goText) DestroyNow(goText);
        goReal = Copy(it, L_REAL, null);
        if (!mText) mText = new Material(textSurface);
        var w = W; mText.SetFloat("_WordId", w ? w.IdFor(it.name) : 3); mText.SetFloat("_GlyphSize", it.glyphSize); mText.SetFloat("_NoSnap", 1);
        mText.SetFloat("_Cull", it.name.StartsWith("WebbedHand") ? 0 : 2);
        goText = Copy(it, L_TEXT, mText);
        // 화면 높이(세로 화각)의 fill배쯤에 물건 지름이 들어오게
        distance = it.radius / Mathf.Sin(camReal.fieldOfView * 0.5f * Mathf.Deg2Rad) * fill;
    }
    public void ShowWashedModel(GameObject named)
    {
        goReal.SetActive(false);
        goText.SetActive(false);
        DestroyNow(goReal);
        DestroyNow(goText);
        goReal = Copy(cur, L_REAL, null, named);
        goText = Copy(cur, L_TEXT, mText, named);
    }
    GameObject Copy(Item it, int layer, Material only, GameObject named = null)
    {
        var slot = funeralArt ? funeralArt.Find(it.name) : null;
        var model = named;
        if (!model && slot != null) model = only ? slot.InteriorModel : slot.ShellModel;
        var g = Instantiate(model ? model : it.prefab, pivot, false); g.name = it.name + (only ? "_Text" : "_Real");
        g.transform.localPosition = -it.center; g.transform.localRotation = Quaternion.identity;
        foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (only) r.sharedMaterials = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Repeat(only, r.sharedMaterials.Length)); }
        return g;
    }
    static void DestroyNow(GameObject g) { if (Application.isPlaying) Destroy(g); else DestroyImmediate(g); }

    public void ResetPose() { rot = Quaternion.Euler(restEuler); dist = distance; ApplyPose(); }
    public void SetPose(Quaternion r, float d) { rot = r; dist = d; ApplyPose(); }
    void ApplyPose()
    {
        // 카메라는 고정, 물건만 카메라 앞에서 돎
        var t = camReal.transform;
        if (reviewCamera)
        {
            float span = 2 * ReviewDepth * Mathf.Tan(reviewCamera.fieldOfView * .5f * Mathf.Deg2Rad);
            float scale = span * ReviewHeight / (2 * cur.radius) * distance / dist;
            var eye = reviewCamera.transform;
            pivot.localScale = Vector3.one * scale;
            pivot.SetPositionAndRotation(eye.position + eye.forward * ReviewDepth, eye.rotation * Quaternion.Inverse(t.rotation) * rot);
            mText.SetFloat("_GlyphSize", cur.glyphSize * scale);
            return;
        }
        pivot.position = t.position + t.forward * dist; pivot.rotation = rot;
    }

    // 눈 바꿔 끼우기: 단어표와 글자 쪽 색만 바꿈 (화면 짜임은 그대로)
    public void ApplyEye()
    {
        var w = W;
        if (funeralInspection)
        {
            earthEye = false; // 장례 모노클은 윗눈 하나다.
            float width = MonocleWorn ? .5f : 1f;
            leftImage.rectTransform.anchorMax = new Vector2(width, 1);
            leftImage.uvRect = new Rect(0, 0, width, 1);
            rightImage.enabled = camText.enabled = MonocleWorn;
        }
        if (w) w.SetEye(funeralInspection || earthEye);
        if (reviewCamera) return;
        Shader.SetGlobalFloat("_TxSeaOn", 0);   // 살펴보기에는 바다가 없음
        Shader.SetGlobalFloat("_TxSeaVeil", 0);
        Shader.SetGlobalFloat("_TxUnknownFill", unknownFill); Shader.SetGlobalFloat("_TxUnknownLine", unknownLine);
        if (bgQuad) bgQuad.material.SetTexture("_MainTex", funeralInspection || earthEye ? bgAEarth : bgA);
    }

    // 눈 바꿔 끼우기: 렌즈 연출이 있으면 가장 흐릿한 순간에 바꿈. 바꾸는 중에는 다시 누르지 못함
    public void SwapEye()
    {
        if (funeralInspection)
        {
            dragOk = false;
            MonocleWorn = !MonocleWorn;
            ApplyEye();
            if (NeedsName) W.Preview(Current, "");
            NameStep();
            EyeChanged?.Invoke();
            return;
        }
        var effect = reviewCamera ? reviewLens : lens;
        if (effect && effect.Busy) return;
        if (namePanel) { namePanel.Close(); namePanel.ShowRename(false); }
        bool to = !earthEye;
        void Do() { earthEye = to; if (IsOpen) { ApplyEye(); NameStep(); EyeChanged?.Invoke(); } else if (W) W.SetEye(to); }
        if (effect) effect.Swap(to, Do); else Do();
    }

    // ---- 이름 고르기
    bool NeedsName { get; set; }
    void NameStep()
    {
        if (!namePanel || cur == null || deferNaming) return;
        if (funeralInspection)
        {
            if (!MonocleWorn || !NeedsName) namePanel.Close();
            else if (!namePanel.IsOpen)
            {
                namePanel.Open(Array.ConvertAll(funeralChoices, choice => choice.name), funeral: true, selectedIndex: previewIndex);
                if (previewIndex >= 0) namePanel.Select(previewIndex);
            }
            return;
        }
        namePanel.ShowRename(CanRename && !NeedsName);
        if (!reviewCamera && waitForTurn && !turnedSent) return;

        if (NeedsName && !earthEye) {
            if (namePanel.IsOpen) return;
            namePanel.Open(DisplayCandidates(), review: reviewCamera, finalChoices: Current == "HookOld" || Current == "DrownedHead");
            if (previewIndex >= 0) namePanel.Select(previewIndex);
        }
        else
        {
            namePanel.Close();
            if (NeedsName && earthEye) NeedUpper?.Invoke(cur.name);   // 피그마 B4: 윗눈으로 바꿔야 이름을 지을 수 있음
        }
    }
    void OnPicked(int i, string word)
    {
        if (!IsOpen || !NeedsName || earthEye) return;
        previewIndex = i;
        W.Preview(cur.name, word);
    }
    void OnStored(string word)
    {
        if (funeralInspection)
        {
            if (!IsOpen || !NeedsName || !MonocleWorn || previewIndex < 0) return;
            var choice = funeralChoices[previewIndex];
            NeedsName = false;
            canSwap = false;
            W.Name(Current, choice.name);
            FuneralNamed?.Invoke(choice);
            return;
        }
        if (IsOpen && NeedsName && !earthEye && (!reviewCamera || CanRename)) Finish(word);
    }
    void Finish(string word)
    {
        var n = cur.name;
        if (NeedsName) W.Name(n, word);
        bool reviewing = reviewCamera;
        if (reviewing)
        {
            NeedsName = false;
            previewIndex = -1;
            NameStep();
        }
        else if (notebook) notebook.Collect(n);
        Stored?.Invoke(n, word);
        if (!reviewing) Close();
    }

    public RenderTexture RealRT => rtReal;
    public RenderTexture TextRT => rtText;

    // ---- 입력 (Input System)
    static bool Drag => Mouse.current != null && Mouse.current.leftButton.isPressed;
    static Vector2 MousePos => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
    // 휠 한 칸의 값이 Input System 설정·기기마다 달라서(1 또는 120 등) 방향만 씀
    static float Wheel { get { float y = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0; return Mathf.Abs(y) < 0.01f ? 0 : Mathf.Sign(y); } }
    static bool Held(Key k) => Keyboard.current != null && Keyboard.current[k].isPressed;
    static bool RotateLeft => Held(Key.Q) || Held(Key.A) || Held(Key.LeftArrow); static bool RotateRight => Held(Key.E) || Held(Key.D) || Held(Key.RightArrow); static bool RotateUp => Held(Key.W) || Held(Key.UpArrow); static bool RotateDown => Held(Key.S) || Held(Key.DownArrow);


    // 화면 위 한 점 → 보이지 않는 공 위의 점(화면 기준: x 오른쪽, y 위, z 보는 사람 쪽). 공 바깥은 공 테두리로 붙임 → 바깥을 원 그리듯 끌면 순수하게 빙글 돎
    public static Vector3 BallPoint(Vector2 screen, Vector2 center, float radius)
    {
        float x = (screen.x - center.x) / radius, y = (screen.y - center.y) / radius, d2 = x * x + y * y;
        float z = d2 < 1 ? Mathf.Sqrt(1 - d2) : 0;
        return new Vector3(x, y, z).normalized;
    }
    // 마우스가 from → to로 움직였을 때 새 자세. cam = 화면 방향(카메라)
    public static Quaternion BallDrag(Quaternion rot, Vector2 from, Vector2 to, Vector2 center, float radius, Transform cam, float speed)
    {
        Vector3 ToWorld(Vector3 b) => cam.right * b.x + cam.up * b.y - cam.forward * b.z;
        var q = Quaternion.FromToRotation(ToWorld(BallPoint(from, center, radius)), ToWorld(BallPoint(to, center, radius)));
        q.ToAngleAxis(out float ang, out Vector3 axis);
        if (float.IsNaN(axis.x) || ang < 1e-4f) return rot;
        if (ang > 180) ang -= 360;
        return Quaternion.AngleAxis(ang * speed, axis) * rot;
    }

    float keyboardGuideEnds;
    public bool ShowingKeyboardGuide => keyboardGuideEnds > 0;
    bool dragging, dragOk; Vector2 lastMouse;

    void RecordBottleDrag(float fromX, float toX, float split, float angle)
    {
        bool hadBare = SawBareSide, hadMonocle = SawMonocleSide;
        // 한 프레임 안에 경계를 넘은 드래그도 양쪽에서 움직인 거리 비율로 나눈다.
        float left = Mathf.Min(fromX, toX), right = Mathf.Max(fromX, toX);
        float margin = SplitMarginHeight * Screen.height;
        float FractionLeftOf(float edge) => right <= edge ? 1 : Mathf.InverseLerp(left, right, edge);
        bareDragAngle += angle * FractionLeftOf(split - margin);
        monocleDragAngle += angle * (1 - FractionLeftOf(split + margin));
        if (hadBare == SawBareSide && hadMonocle == SawMonocleSide) return;
        if (SawBareSide && SawMonocleSide) keyboardGuideEnds = Time.time + 1.15f;
        DragGuideChanged?.Invoke();
    }

    void Update()
    {
        if (!IsOpen || RbInput.Modal) return;
        if (funeralInspection && !NeedsName) return;
        if (ShowingKeyboardGuide && MonocleWorn && Time.time >= keyboardGuideEnds)
        {
            keyboardGuideEnds = 0;
            deferNaming = false;
            NameStep();
            DragGuideChanged?.Invoke();
        }
        float yaw = 0, pitch = 0;
        var t = camReal.transform; var before = rot;
        if (Drag)
        {
            var m = MousePos;
            var center = new Vector2(Screen.width, Screen.height) * .5f;
            float radius = ballSize * .5f * Mathf.Min(Screen.width, Screen.height);
            bool onPanel = namePanel && namePanel.Contains(m);
            if (!dragging)
                dragOk = !onPanel && (!WaitingForDrag || Vector2.Distance(m, center) <= radius);
            if (dragging && dragOk && !onPanel && m != lastMouse)
            {
                rot = BallDrag(rot, lastMouse, m, center, radius, t, dragSpeed);
                if (WaitingForDrag && MonocleWorn && !RbInput.Down(KeyCode.Space))
                    RecordBottleDrag(lastMouse.x, m.x, center.x, Quaternion.Angle(before, rot));
            }
            dragging = true; lastMouse = m;
        }
        else dragging = false;
        if (RotateLeft) yaw += 90 * Time.deltaTime;
        if (RotateRight) yaw -= 90 * Time.deltaTime;
        if (RotateUp) pitch += 90 * Time.deltaTime;
        if (RotateDown) pitch -= 90 * Time.deltaTime;
        rot = Quaternion.AngleAxis(yaw, t.up) * Quaternion.AngleAxis(pitch, t.right) * rot;   // 화면 기준으로 돌림
        dist = Mathf.Clamp(dist - Wheel * 0.07f * distance, minDistance, maxDistance);
        if (RbInput.Down(KeyCode.R)) { rot = Quaternion.Euler(restEuler); dist = distance; }
        if (canSwap && RbInput.Down(KeyCode.Space) && (!namePanel || !namePanel.Confirming)) SwapEye();
        ApplyPose();
        if (!funeralInspection) turned += Quaternion.Angle(before, rot);
        if (!turnedSent && turned > turnedAngle)
        {
            turnedSent = true;
            Turned?.Invoke(Current);
            NameStep();
        }
        // 후보가 없는 물건만 패널 없이 보관한다.
        bool panel = namePanel && namePanel.IsOpen;
        if (!funeralInspection && !NotebookView.AnyOpen && !earthEye && !panel && !NeedsName && (RbInput.Down(KeyCode.Return) || RbInput.Down(KeyCode.KeypadEnter) || RbInput.Down(KeyCode.Escape)))
            Finish(W ? W.Word(Current, false) : "");
    }
}

}
