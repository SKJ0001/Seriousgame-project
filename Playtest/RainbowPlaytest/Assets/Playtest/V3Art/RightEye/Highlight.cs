// 상호작용 하이라이트(테두리) 켜고 끄기 — 피그마 와이어프레임: 물건이 수면을 뚫고 올라올 때, 가방에 마우스를 올렸을 때 등
//   맨눈(왼쪽 반, 실제)   = 흰 테두리. 물체의 원래 재질 뒤에 HighlightLine 재질(Resources/V3_M_HighlightLine)을 하나 더 붙임
//   오른눈(오른쪽 반, 글자) = 글자 재질(TextSurface)의 _Highlight를 켬 → 윗눈 파랑 #192EB2 / 아랫눈 연주황 #FFB561 (색·굵기는 RightEyeWords)
// 쓰는 법: Highlight.Set(물체 루트, true) / Highlight.Set(물체 루트, false). 루트 아래 모든 렌더러(실제 물체·글자 쌍둥이 모두)에 적용
//   주의: 실제 물체가 재질을 여러 개 쓰는 모델이면 테두리는 마지막 부분 둘레에만 생김(Unity가 남는 재질을 마지막 부분에 그림)
using System.Linq;
using UnityEngine;

namespace Rainbow.Playtest.V3Art
{
public static class Highlight
{
    static Material line;
    static readonly int Id = Shader.PropertyToID("_Highlight");
    public static Material Line => line ? line : line = Resources.Load<Material>("V3_M_HighlightLine");

    public static void Set(GameObject root, bool on, bool highlightReal = true)
    {
        if (!root) return;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            var mats = r.sharedMaterials;
            if (mats.Any(m => m && m.shader && m.shader.name == "RainbowV3/TextSurface"))
            {
                // 오른눈 글자 물체: 재질은 그대로 두고 이 렌더러만 켬
                var b = new MaterialPropertyBlock(); r.GetPropertyBlock(b); b.SetFloat(Id, on ? 1 : 0); r.SetPropertyBlock(b);
                continue;
            }
            if (!Line) { Debug.LogWarning("[Highlight] Resources/V3_M_HighlightLine 재질이 없음"); return; }
            bool has = mats.Contains(Line);
            if (on && highlightReal && !has) r.sharedMaterials = mats.Append(Line).ToArray();
            else if ((!on || !highlightReal) && has) r.sharedMaterials = mats.Where(m => m != Line).ToArray();
        }
    }
}
}
