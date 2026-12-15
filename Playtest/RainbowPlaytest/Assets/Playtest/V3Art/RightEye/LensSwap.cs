// 눈 바꿔 끼우기 연출 — 안경원에서 시험렌즈를 갈아 끼우듯 (오른쪽 반 화면에만)
// 쓰는 법: 오른쪽 반을 그리는 RawImage에 이 컴포넌트를 붙이고(또는 target 연결) material = M_LensSwap.
//   바꾸는 1.5초 동안만 RawImage의 그림을 '렌즈 효과를 입힌 그림'으로 바꿔 보여 주고, 끝나면 원래 그림으로 되돌림 (쉬는 동안 비용 0)
//   눈을 바꿀 때 lens.Swap(아랫눈으로?, () => { 실제로 눈을 바꾸는 코드 })
//   → 렌즈가 빠지고 가장 흐릿한 순간(전체의 36% 지점)에 넘겨준 코드가 실행되어 단어·색이 바뀜 → 새 렌즈가 들어와 초점을 맞춤
//   예) lens.Swap(true, () => RightEyeWords.I.SetEye(true));   (눈이 바뀌는 순간 함께 할 일도 같은 자리에서. 아랫눈 수면은 RightEyeWords가 알아서 바꿈)
// 시간(duration, 기본 1.5초)은 숫자 하나로 바꿀 수 있음. 바꾸는 동안 Busy = true (그동안 눈 바꾸기 입력은 막을 것)
// 처음 안경 쓰기(튜토리얼 시작): 렌즈 없이 화면 전체가 실제인 상태에서 → lens.PutOn(글자 화면 RT, () => { … })
//   오른쪽 반 RawImage에 처음엔 실제 화면 RT를 걸어 둠(uvRect는 오른쪽 반 그대로) → 빠질 렌즈 없이, 시험테와 윗눈 렌즈가
//   아래에서 올라와 눈앞에 자리 잡고, 가장 흐릿한 순간에 오른쪽 반이 글자 화면으로 바뀜 → 초점을 맞춤
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
public class LensSwap : MonoBehaviour
{
    public RawImage target;                 // 비우면 같은 오브젝트의 RawImage
    public Material material;               // RainbowV3/LensSwap 재질 (실행 중에는 복사본을 씀)
    public float duration = 1.5f;
    public Vector2 pixelGrid = new(852, 480);   // 이 화면의 VNTG 픽셀 해상도(Pixel Resolution)와 같게 — 렌즈 테도 같은 굵은 픽셀로 그림. (0,0) = 끔
    public const float SwitchAt = 0.36f;   // 이 시점(0~1)에 실제로 눈이 바뀜 — 가장 흐릿할 때라 바뀌는 순간이 안 보임
    public bool Busy { get; private set; }
    Material mat; RenderTexture outRT;

    void Awake()
    {
        if (!target) target = GetComponent<RawImage>();
    }
    void OnDestroy() { if (outRT) outRT.Release(); }

    public void Swap(bool toLower, Action atSwitch)
    {
        if (!target) target = GetComponent<RawImage>();
        if (mat == null && material) mat = new Material(material);   // 코드로 붙인 경우에도 동작하도록 처음 쓸 때 복사본을 만듦
        if (Busy || mat == null || !target) { atSwitch?.Invoke(); return; }
        mat.SetVector("_PixelGrid", pixelGrid);
        StartCoroutine(Run(!toLower, toLower, atSwitch, null, false));
    }

    // 처음 안경 쓰기: after = 끝나면 보일 그림(오른눈 글자 화면 RT). 기본은 윗눈 렌즈
    public void PutOn(Texture after, Action atSwitch, bool lowerLens = false)
    {
        if (!target) target = GetComponent<RawImage>();
        if (mat == null && material) mat = new Material(material);
        if (Busy || mat == null || !target) { target.texture = after; atSwitch?.Invoke(); return; }
        mat.SetVector("_PixelGrid", pixelGrid);
        StartCoroutine(Run(false, lowerLens, atSwitch, after, true));
    }

    IEnumerator Run(bool fromLower, bool toLower, Action atSwitch, Texture after, bool putOn)
    {
        Busy = true; bool switched = false; float t0 = Time.time;
        var src = target.texture;
        if (outRT == null || outRT.width != src.width || outRT.height != src.height)
        {
            if (outRT) outRT.Release();
            outRT = new RenderTexture(src.width, src.height, 0) { filterMode = src.filterMode };
        }
        target.texture = outRT;
        while (true)
        {
            float t = (Time.time - t0) / Mathf.Max(0.1f, duration);
            if (!switched && t >= SwitchAt) { switched = true; if (after) src = after; atSwitch?.Invoke(); }
            if (t >= 1) break;
            Evaluate(mat, t, fromLower, toLower, target.uvRect, Aspect, putOn);
            Graphics.Blit(src, outRT, mat, 0);
            yield return null;
        }
        target.texture = src; Busy = false;
    }

    // 오른쪽 반이 화면에 그려지는 가로세로 비율 (렌즈가 찌그러지지 않게)
    float Aspect { get { var r = target.rectTransform.rect; return r.height > 0 ? r.width / r.height : 0.8889f; } }

    // 쉬는 상태: 원래 화면 그대로
    public static void Rest(Material m, Rect half, float aspect)
    {
        Evaluate(m, 1, false, false, half, aspect);
    }

    static readonly Vector2 Center = new(0.32f, 0.5f);   // 렌즈가 자리 잡는 곳(오른쪽 반 안 0~1). 시선 중심인 화면 가운데 이음매 쪽
    static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
    // 시간 표: 이 점들 사이를 곧게 이음
    static float Keys(float t, params float[] tv)
    {
        if (t <= tv[0]) return tv[1];
        for (int i = 2; i < tv.Length; i += 2) if (t <= tv[i]) return Mathf.Lerp(tv[i - 1], tv[i + 1], Mathf.InverseLerp(tv[i - 2], tv[i], t));
        return tv[tv.Length - 1];
    }

    // t(0~1)에서의 모습. 에디터 렌더 도구도 이 함수를 그대로 씀
    //   half = RawImage.uvRect(오른쪽 반이면 0.5,0,0.5,1), aspect = 오른쪽 반의 가로/세로
    //   putOn = 처음 안경 쓰기(빠질 렌즈 없음, 새 렌즈가 아래에서 올라옴)
    public static void Evaluate(Material m, float t, bool fromLower, bool toLower, Rect half, float aspect, bool putOn = false)
    {
        m.SetVector("_HalfRect", new Vector4(half.x, half.y, half.width, half.height));
        if (t >= 1 || t <= 0)
        {
            m.SetFloat("_Blur", 0); m.SetFloat("_Ghost", 0); m.SetFloat("_Frame", 0); m.SetFloat("_Dim", 0);
            m.SetVector("_LensA", Vector4.zero); m.SetVector("_LensB", Vector4.zero); return;
        }
        // 1) 끼워 둔 렌즈가 오른쪽 아래로 빠짐 (0.04~0.24)
        float outT = Ease(0.04f, 0.24f, t); outT *= outT;
        var a = Vector2.Lerp(Center, new Vector2(1.45f, -0.5f), outT);
        // 2) 새 렌즈가 왼쪽 위에서 들어와 '딸깍' 하고 살짝 지나쳤다 자리 잡음 (0.30~0.52)
        float inT = Mathf.InverseLerp(0.30f, 0.48f, t);
        float back = 1 + 2.2f * Mathf.Pow(inT - 1, 3) + 1.2f * Mathf.Pow(inT - 1, 2);   // 살짝 지나침
        var b = Vector2.LerpUnclamped(putOn ? new Vector2(Center.x + 0.15f, -1.0f) : new Vector2(-0.65f, 1.35f), Center, back);
        if (t > 0.48f) b += new Vector2(0, 0.012f * Mathf.Sin((t - 0.48f) * 60) * Mathf.Exp(-(t - 0.48f) * 40));   // 딸깍 떨림
        float showA = putOn ? 0 : t < 0.26f ? Keys(t, 0f, 0f, 0.05f, 1f) : 0;   // 처음에 툭 나타나지 않게
        float showB = t > 0.28f ? Keys(t, 0.8f, 1f, 0.98f, 0f) : 0;   // 끝에서 시험테와 함께 옅어짐
        // 3) 초점 더듬기: 흐림 → 거의 또렷 → 다시 조금 흐림 → 또렷
        float blur = Keys(t, 0f, 0f, 0.06f, 0.15f, 0.2f, 0.9f, 0.45f, 1f, 0.55f, 0.6f, 0.65f, 0.12f, 0.75f, 0.45f, 0.86f, 0.08f, 0.93f, 0.2f, 1f, 0f);
        float ghost = blur * Keys(t, 0f, 0.3f, 0.5f, 1f, 1f, 0.6f);
        float frame = Keys(t, 0f, 0f, 0.1f, 1f, 0.8f, 1f, 1f, 0f);
        float dim = Keys(t, 0f, 0f, 0.15f, 1f, 0.5f, 0.6f, 1f, 0f);
        m.SetFloat("_Aspect", aspect);
        m.SetFloat("_Blur", blur); m.SetFloat("_Ghost", ghost); m.SetFloat("_Frame", frame); m.SetFloat("_Dim", dim);
        m.SetVector("_LensA", new Vector4(a.x, a.y, showA, fromLower ? 1 : 0));
        m.SetVector("_LensB", new Vector4(b.x, b.y, showB, toLower ? 1 : 0));
        // 다각형 테가 움직이며 살짝 돌아감 (빠질 때 시계 방향, 들어올 때 반대로 돌다 멈춤)
        m.SetVector("_Mag", new Vector4(fromLower ? 0.96f : 1.04f, toLower ? 0.96f : 1.04f, -0.5f * outT, 0.45f * (1 - back)));
    }
}
}
