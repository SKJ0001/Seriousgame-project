// 결말 화면 효과 — 피그마 E4·E5 (오른쪽 기계 눈에만 겹침)
//   E4 손을 오른눈에 댐: BloodOut() → 오른쪽 반이 어두워지며(암전) 가장자리부터 핏빛 테두리가 번짐, 심장 뛰듯 두어 번 진해졌다 옅어짐(약 3초). Clear()로 걷음
//   E5 뽑힌 눈 시점(3인칭): StartStatic(3) → 옅은 지직거림이 계속 깔리고, 3초마다 크게 지직 — 크게 지직하는 한가운데에서 Swap 이벤트
//      (Swap(true) = 이제 아랫눈 차례, false = 윗눈 차례. 실제 오른눈 바꾸기는 게임 몫 — 렌즈 교체와 같은 방식). StopStatic()으로 멈춤
// 그림 = UI/ui_fx_blood_edge.png, UI/ui_fx_static_4x4.png (화면UI/make_title_fx.py)
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
public class EyeFX : MonoBehaviour
{
    public Texture2D bloodEdge, staticAtlas;
    public int staticCols = 4, staticRows = 4;
    public float staticFps = 20;
    public float bloodTime = 3f, blackoutTime = 0.25f;
    public float staticBase = 0.10f, staticBurst = 0.85f, burstTime = 0.45f;
    public event Action<bool> Swap;
    public event Action BloodDone;

    RectTransform root; RawImage black, blood, noise; Coroutine bloodCo, staticCo; bool lower;

    void Awake() { Build(); Clear(); }

    void Build()
    {
        if (root) return;
        root = UiBits.Rect("EyeFX", transform);
        UiBits.Stretch(root);
        root.anchorMin = new Vector2(0.5f, 0);
        // 맥동하면서 커지는 핏빛 테두리까지 오른눈 안에서 잘라 낸다.
        root.gameObject.AddComponent<RectMask2D>();
        black = Layer("Black", null); black.color = new Color(0, 0, 0, 0);
        blood = Layer("Blood", bloodEdge);
        noise = Layer("Static", staticAtlas);
    }
    RawImage Layer(string n, Texture t)
    {
        var rt = UiBits.Rect(n, root); UiBits.Stretch(rt); var r = rt.gameObject.AddComponent<RawImage>(); r.texture = t; r.raycastTarget = false; r.color = new Color(1, 1, 1, 0); return r;
    }
    static void A(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }

    public void Clear() { Build(); StopAllCoroutines(); bloodCo = staticCo = null; A(black, 0); A(blood, 0); A(noise, 0); }

    // ---------------- E4
    public void BloodOut(bool blackout = true) { Build(); if (bloodCo != null) StopCoroutine(bloodCo); bloodCo = StartCoroutine(BloodRun(blackout)); }
    IEnumerator BloodRun(bool blackout)
    {
        for (float t = 0; t < blackoutTime; t += Time.deltaTime) { if (blackout) A(black, t / blackoutTime); yield return null; }
        if (blackout) A(black, 1);
        for (float t = 0; t < bloodTime; t += Time.deltaTime)
        {
            float k = t / bloodTime, beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 1.4f)), 6);   // 쿵… 쿵
            A(blood, Mathf.Clamp01(Mathf.SmoothStep(0, 1, k * 2.2f) * (0.8f + 0.2f * beat)));
            blood.rectTransform.localScale = Vector3.one * (1.06f - 0.06f * Mathf.SmoothStep(0, 1, k) + 0.015f * beat);   // 가장자리에서 안으로 번짐
            yield return null;
        }
        A(blood, 1); blood.rectTransform.localScale = Vector3.one; bloodCo = null; BloodDone?.Invoke();
    }

    // ---------------- E5
    public void StartStatic(float every = 3f, bool startLower = false) { Build(); StopStatic(); lower = startLower; staticCo = StartCoroutine(StaticRun(every)); }
    public void StopStatic() { if (staticCo != null) StopCoroutine(staticCo); staticCo = null; if (noise) A(noise, 0); }
    IEnumerator StaticRun(float every)
    {
        float t = 0, next = every; int f = 0; float ft = 0;
        while (true)
        {
            t += Time.deltaTime; ft += Time.deltaTime;
            if (ft > 1f / staticFps) { ft = 0; f = (f + 1 + UnityEngine.Random.Range(0, 5)) % (staticCols * staticRows); Frame(f); }
            float a = staticBase * (0.7f + 0.6f * UnityEngine.Random.value);
            float d = t - (next - burstTime * 0.5f);
            if (d > 0 && d < burstTime) a = Mathf.Max(a, staticBurst * Mathf.Sin(d / burstTime * Mathf.PI));
            if (t >= next) { lower = !lower; Swap?.Invoke(lower); next += every; }
            A(noise, a);
            yield return null;
        }
    }
    void Frame(int f)
    {
        noise.texture = staticAtlas;
        float w = 1f / staticCols, h = 1f / staticRows;
        noise.uvRect = new Rect((f % staticCols) * w, 1 - (f / staticCols + 1) * h, w, h);
    }

    Texture2D spreading, snow;
    Color32[] drops;
    float[] radialDistance;

    public void BloodFill(float amount)
    {
        const int w = 160, h = 160;
        if (!spreading)
        {
            spreading = new Texture2D(w, h, TextureFormat.RGBA32, false) {filterMode = FilterMode.Point};
            drops = new Color32[w*h];
            radialDistance = new float[w*h];
            float aspect = root.rect.width / root.rect.height;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    radialDistance[y*w+x] = new Vector2(((x+.5f)/w-.5f)*aspect, (y+.5f)/h-.5f).magnitude;
        }
        float radius = Mathf.Lerp(.68f, 0, amount);
        for (int i = 0; i < drops.Length; i++)
        {
            float edge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.018f,.018f,radialDistance[i]-radius));
            var color = Color.Lerp(Color.black, new Color(.32f,.008f,.023f), edge*(1-amount));
            color.a = Mathf.Max(edge, amount);
            drops[i] = color;
        }
        spreading.SetPixels32(drops);
        spreading.Apply(false);
        black.texture = spreading;
        black.color = Color.white;
        A(blood, 1-amount);
    }

    public void Noise(bool left, float alpha)
    {
        if (!snow)
        {
            const int size = 192;
            snow = new Texture2D(size, size, TextureFormat.RGBA32, false) {filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat};
            var pixels = new Color32[size*size];
            var random = new System.Random(907);
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)(random.Next(255) * ((i/size)%5 == 0 ? .64f : 1f));
                pixels[i] = new Color32(v,v,v,255);
            }
            snow.SetPixels32(pixels);
            snow.Apply(false,true);
        }
        root.anchorMin = new Vector2(left ? 0 : .5f,0);
        root.anchorMax = new Vector2(left ? .5f : 1,1);
        int frame = Time.frameCount;
        noise.texture = snow;
        noise.uvRect = new Rect(Mathf.Repeat(frame*.391f,1), Mathf.Repeat(frame*.737f,1),root.rect.width/560f,root.rect.height/560f);
        A(noise, alpha);
    }
    void OnDestroy()
    {
        if (spreading) Destroy(spreading);
        if (snow) Destroy(snow);
    }

    // 에디터 미리보기용
    public void PreviewBlood(float a, bool blackout = true) { Build(); A(black, blackout ? 1 : 0); A(blood, a); }
    public void PreviewStatic(int frame, float a) { Build(); Frame(frame); A(noise, a); }
}
}
