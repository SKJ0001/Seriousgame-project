// 살펴보기(인스펙트) 화면 — 물건 하나를 화면 가운데 띄우고 360° 돌려 봄. 배경은 어둡게 흐림.
// 화면 가운데가 시선의 중심: 왼쪽 반 = 실제(PS1), 오른쪽 반 = 기계 눈(글자).
//   A: 글자가 물건 표면에 붙어 같이 돎 (Rainbow/TextSurface, '??')
//   B: 물건 윤곽만 점선 글자 + 가운데 이름표 '??' (Rainbow/InspectOutline)
// 눈 두 개: 기본 눈(낯선 말 — 이 병은 모르는 것이라 기호가 뒤섞임) / 바꿔 끼운 눈(지구 말 — '병'). 글자 쪽 색과 단어만 바뀜
// 조작: 마우스 끌기 / Q·E·W·S = 돌리기, 휠 = 가까이·멀리, R = 처음 자세, Space = 눈 바꿔 끼우기, Tab = A↔B(비교용)
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Rainbow.Playtest
{

public class InspectView : MonoBehaviour
{
    public enum Style { A, B }
    public Style style = Style.A;

    [Header("물건 (같은 자리에 세 벌: 실제 / 글자 / 마스크)")]
    public Transform pivot;                  // 돌아가는 중심 (세 벌의 부모)
    public float distance = 0.46f, minDistance = 0.28f, maxDistance = 0.9f;
    public Vector3 restEuler = new(-8, 25, -28);  // 처음 자세 (레퍼런스처럼 비스듬히)

    [Header("카메라 / 화면")]
    public Camera camReal, camText, camMask;
    public RawImage leftImage, rightImage;
    public int width = 1280, height = 720, cell = 14;

    [Header("배경 (어둡게 흐린 그림, A판·B판)")]
    public Renderer bgQuad; public Texture2D bgA, bgB, bgAEarth;

    [Header("기계 눈 글자")]
    public Material outlineMat;
    public Texture2D atlas, wordTable, wordTableEarth;
    public bool earthEye = false;   // false = 기본 눈, true = 바꿔 끼운 눈
    public float poolStart, poolCount;
    public Color paper = new(0.95f, 0.93f, 0.88f), ink = new(0.13f, 0.20f, 0.38f), accent = new(0.86f, 0.38f, 0.58f);
    public Color paperEarth = new(0.13f, 0.12f, 0.26f), inkEarth = new(0.93f, 0.91f, 0.98f), accentEarth = new(0.56f, 0.93f, 0.83f);

    RenderTexture rtReal, rtText, rtMask, rtB;
    Quaternion rot; float dist;

    RenderTexture RT(RenderTextureFormat f = RenderTextureFormat.ARGB32) { var t = new RenderTexture(width, height, 24, f) { antiAliasing = 1 }; t.Create(); return t; }

    public void Init()
    {
        if (rtReal == null) { rtReal = RT(); rtText = RT(); rtMask = RT(); rtB = RT(); }
        camReal.targetTexture = rtReal; camText.targetTexture = rtText; camMask.targetTexture = rtMask;
        foreach (var c in new[] { camReal, camText, camMask }) c.aspect = (float)width / height;
        Shader.SetGlobalTexture("_TxAtlas", atlas);
        Shader.SetGlobalFloat("_TxPoolStart", poolStart); Shader.SetGlobalFloat("_TxPoolCount", poolCount);
        outlineMat.SetTexture("_Mask", rtMask); outlineMat.SetTexture("_BG", bgB);
        outlineMat.SetVector("_Grid", new Vector4(Mathf.Ceil(width / (float)cell), Mathf.Ceil(height / (float)cell), 0, 0));
        ResetPose(); ApplyStyle();
    }

    public void ResetPose() { rot = Quaternion.Euler(restEuler); dist = distance; ApplyPose(); }
    public void SetPose(Quaternion r, float d) { rot = r; dist = d; ApplyPose(); }
    void ApplyPose()
    {
        // 카메라는 고정, 물건만 카메라 앞에서 돎
        var t = camReal.transform;
        pivot.position = t.position + t.forward * dist; pivot.rotation = rot;
    }

    // 눈 바꿔 끼우기: 단어표와 글자 쪽 색만 바꿈 (화면 짜임은 그대로)
    public void ApplyEye()
    {
        Shader.SetGlobalTexture("_TxWords", earthEye ? wordTableEarth : wordTable);
        Shader.SetGlobalColor("_TxPaper", earthEye ? paperEarth : paper); Shader.SetGlobalColor("_TxInk", earthEye ? inkEarth : ink);
        Shader.SetGlobalColor("_TxAccent", earthEye ? accentEarth : accent);
        // Use a runtime instance so changing eyes never changes the supplied material asset.
        bgQuad.material.SetTexture("_MainTex", style == Style.B ? bgB : earthEye ? bgAEarth : bgA);
    }

    public void ApplyStyle()
    {
        ApplyEye();
        camText.enabled = style == Style.A; camMask.enabled = style == Style.B;
        leftImage.texture = rtReal; rightImage.texture = style == Style.A ? rtText : rtB;
    }

    // B: 마스크를 칸 글자로 바꿔 rtB에 그림 (이름표는 물건 중심이 비치는 칸)
    public void UpdateOutline()
    {
        if (style != Style.B) return;
        var v = camMask.WorldToViewportPoint(pivot.position);
        var grid = outlineMat.GetVector("_Grid");
        outlineMat.SetVector("_Label", new Vector4(Mathf.Max(Mathf.Floor(v.x * grid.x) + 1, Mathf.Ceil(grid.x / 2) + 1), Mathf.Floor(v.y * grid.y), 2, 0));   // 오른쪽 반(기계 눈)에만
        Graphics.Blit(null, rtB, outlineMat);
    }

    public RenderTexture RealRT => rtReal;
    public RenderTexture TextRT => rtText;
    public RenderTexture MaskRT => rtMask;
    public RenderTexture RightRT => style == Style.A ? rtText : rtB;

    void Start() => Init();

    [SerializeField] float dragDegreesPerPixel = 0.6f;
    [SerializeField] float keyDegreesPerSecond = 90f;
    [SerializeField] float zoomPerScrollUnit = 0.00025f;

    void Update()
    {
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;
        float yaw = 0, pitch = 0;
        if (mouse != null && mouse.leftButton.isPressed)
        {
            var delta = mouse.delta.ReadValue();
            yaw -= delta.x * dragDegreesPerPixel;
            pitch += delta.y * dragDegreesPerPixel;
        }
        if (keyboard != null && keyboard.qKey.isPressed) yaw += keyDegreesPerSecond * Time.deltaTime;
        if (keyboard != null && keyboard.eKey.isPressed) yaw -= keyDegreesPerSecond * Time.deltaTime;
        if (keyboard != null && keyboard.wKey.isPressed) pitch += keyDegreesPerSecond * Time.deltaTime;
        if (keyboard != null && keyboard.sKey.isPressed) pitch -= keyDegreesPerSecond * Time.deltaTime;
        var t = camReal.transform;
        rot = Quaternion.AngleAxis(yaw, t.up) * Quaternion.AngleAxis(pitch, t.right) * rot;   // 화면 기준으로 돌림
        dist = Mathf.Clamp(dist - (mouse != null ? mouse.scroll.ReadValue().y : 0f) * zoomPerScrollUnit, minDistance, maxDistance);
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame) { rot = Quaternion.Euler(restEuler); dist = distance; }
        if (keyboard != null && keyboard.tabKey.wasPressedThisFrame) { style = style == Style.A ? Style.B : Style.A; ApplyStyle(); }
        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) { earthEye = !earthEye; ApplyEye(); }
        ApplyPose();
    }

    void LateUpdate() => UpdateOutline();   // 마스크는 한 프레임 늦게 반영 (눈에 띄지 않음)
}

}
