// 손으로 오른눈 가리기 — 피그마 A2·A9: 렌즈를 갈아 끼울 때마다 같은 동작(2초)
//   오른손이 화면 오른쪽 아래에서 올라와 오른눈(화면 오른쪽 반)을 가리고 → 가린 동안 렌즈가 바뀜 → 손을 내리며 새 눈으로 보임
//   손(HandPlayer)은 Props 아래에 있어 왼쪽 반에선 실제 손, 오른쪽 반에선 그 눈의 글자('손')로 보임 — 갈고리와 같은 방식
// 쓰는 법: Play(() => RightEyeWords.I.SetEye(아랫눈인가)) — 넘긴 일은 손이 눈을 다 가린 순간 한 번 불림
//   맨 처음 끼우기(A2)는 가린 순간에 화면을 둘로 나누면 됨. 쉴 때 손은 카메라 뒤에 숨어 있음
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V2Art
{
[DefaultExecutionOrder(120)]
public class HandCover : MonoBehaviour
{
    public Transform hand;
    public Camera cam;
    public float duration = 2f;
    [Range(0, 1)] public float coverAt = 0.42f;                    // 이 시점(0~1)에 다 가림 → 눈이 바뀜
    public Vector3 restPos = new(0.05f, -0.3f, -1.2f);             // 쉴 때: 카메라 뒤(안 보임)
    public Vector3 fromPos = new(0.42f, -0.62f, 0.30f), fromEuler = new(-10, 180, -38);   // 화면 오른쪽 아래 밖
    public Vector3 coverPos = new(0.125f, -0.15f, 0.085f), coverEuler = new(-4, 182, -12); // 오른쪽 반을 손바닥으로 덮음
    [Range(0, 1)] public float darkness = 0.88f;                   // 가린 동안 오른쪽 반이 어두워지는 정도(가린 눈은 캄캄함 → 바뀌는 순간이 안 보임)
    public RawImage right;                                          // 게임 화면의 오른쪽 반(넣으면 위 어둡기를 이 스크립트가 칠함)
    public event Action Covered, Finished;
    public bool Playing { get; private set; }

    public void Play(Action atCovered = null) { if (!Playing && hand && cam) StartCoroutine(Run(atCovered)); }
    IEnumerator Run(Action atCovered)
    {
        Playing = true; bool done = false;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float u = t / duration; Pose(u); Tint(Dark(u));
            if (!done && u >= coverAt) { done = true; atCovered?.Invoke(); Covered?.Invoke(); }
            yield return null;
        }
        if (!done) { atCovered?.Invoke(); Covered?.Invoke(); }
        Playing = false; Pose(-1); Tint(0); Finished?.Invoke();
    }

    // u: 0~1 동작 중 한 순간(-1 = 쉼). 올라옴(0~0.34) → 덮고 살짝 누름(~0.58) → 내림(~1)
    public void Pose(float u)
    {
        if (!hand || !cam) return;
        Vector3 p; Quaternion r;
        if (u < 0 || u >= 1) { p = restPos; r = Quaternion.Euler(fromEuler); }
        else
        {
            float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / 0.34f)), b = Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - 0.58f) / 0.42f));
            float press = Mathf.Sin(Mathf.Clamp01((u - 0.34f) / 0.24f) * Mathf.PI) * 0.012f;
            float k = a * (1 - b);
            p = Vector3.Lerp(fromPos, coverPos, k) + new Vector3(0, 0, -press);
            r = Quaternion.Slerp(Quaternion.Euler(fromEuler), Quaternion.Euler(coverEuler), k);
        }
        hand.SetPositionAndRotation(cam.transform.TransformPoint(p), cam.transform.rotation * r);
    }

    // 오른쪽 반 어둡기(0~1): 손이 다가오며 어두워져 가린 동안 가장 어둡고, 손을 떼며 밝아짐
    public float Dark(float u) => u < 0 || u >= 1 ? 0 : darkness * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.18f, 0.36f, u)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.52f, 0.72f, u)));
    void Tint(float d) { if (right) right.color = new Color(1 - d, 1 - d, 1 - d, right.color.a); }
    void LateUpdate() { if (!Playing) Pose(-1); }
}

}
