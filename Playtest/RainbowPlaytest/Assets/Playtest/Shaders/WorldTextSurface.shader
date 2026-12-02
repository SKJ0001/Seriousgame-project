// 오른눈(기계 눈) — 글자를 물체 표면에 '붙여서' 그림 (한글)
//  - 아는 물체: 그 단어를 표면에 반복해 채움 (건물건물건물…). 물체 기준 좌표라 물체가 움직여도 글자가 붙어 있음
//  - 모르는 물체(지금 눈의 단어표에서 비어 있음): ? # % ※ ◇ … 기호가 뒤섞임 + 강조색
//  - 바다: sea 단어(기름)를 바다 면에 띄엄띄엄. 멀어질수록 작아지고 흐려짐
//  - 하늘: 비움(카메라 배경 = 종이색)
// 단어 번호(_WordId): 1 = 바다, 2 = 모르는 것, 3~ = 아는 단어
// 전역(스크립트에서 설정): _TxAtlas(16x16 글자판), _TxWords(단어표 R8: 가로 32칸 = 글자판 번호, 31번째 = 길이),
//   _TxPaper/_TxInk/_TxAccent, _TxPoolStart/_TxPoolCount(뜻 모를 글자 범위)
Shader "Rainbow/Playtest/WorldTextSurface"
{
    Properties
    {
        _WordId ("Word Id", Float) = 2
        _GlyphSize ("Glyph size (m)", Float) = 0.12
        _Seed ("Seed", Float) = 0
        _NoSnap ("No axis snap (1 = pure object space, for objects you rotate by hand)", Float) = 0
        _Highlight ("Choice highlight", Float) = 0
        _OutlineOnly ("Outline only", Float) = 0
        _OutlineWidth ("Outline width (m)", Float) = 0.035
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _ZWrite ("Depth write", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
        _Depth ("Submerged depth (normalized)", Range(0,1)) = 0
        _Opacity ("Opacity", Range(0,1)) = 1
        _WaveAmp ("Sea wave height", Float) = 0.07
        _WaveLen ("Sea wave length", Float) = 5
        _SnapRes ("Sea vertex snap", Float) = 160
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float _WordId, _GlyphSize, _Seed, _NoSnap, _Highlight, _OutlineOnly, _OutlineWidth, _Depth, _Opacity, _WaveAmp, _WaveLen, _SnapRes; CBUFFER_END
            TEXTURE2D(_TxAtlas); SAMPLER(sampler_TxAtlas);
            TEXTURE2D(_TxWords); SAMPLER(sampler_point_clamp);
            float _WorldYaw;
            float _OilTime;
            float4 _TxPaper, _TxInk, _TxAccent; float _TxPoolStart, _TxPoolCount;

            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 clip : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; };
            // 한 줄에서 절댓값이 가장 큰 칸만 남김(부호 유지) → 가장 가까운 축
            float3 Snap(float3 v)
            {
                float3 a = abs(v);
                if (a.x >= a.y && a.x >= a.z) return float3(sign(v.x), 0, 0);
                if (a.y >= a.z) return float3(0, sign(v.y), 0);
                return float3(0, 0, sign(v.z));
            }
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.pos.xyz);
                bool sea = abs(_WordId - 1) < 0.5;
                if (sea)
                {
                    // Match Rainbow/OilFlipbook exactly; both eyes use the same time and mesh.
                    float k = 6.2831 / _WaveLen, t = _Time.y + _OilTime;
                    w.y += _WaveAmp * (sin(dot(w.xz, float2(0.8, 0.6)) * k + t * 0.9) + 0.6 * sin(dot(w.xz, float2(-0.5, 0.86)) * k * 1.7 + t * 1.3));
                }
                if (_OutlineOnly > 0.5) w += TransformObjectToWorldDir(normalize(i.pos.xyz)) * _OutlineWidth;
                o.w = w;
                float4 c = TransformWorldToHClip(w);
                if (sea && _SnapRes > 0) { float2 g = float2(_SnapRes * _ScreenParams.x / _ScreenParams.y, _SnapRes) * 0.5; c.xy = round(c.xy / c.w * g) / g * c.w; }
                o.clip = c;
                // 물체: 물체 기준 좌표(크기만 반영) → 물체가 움직이거나 돌아도 글자가 붙어 있음 / 바다: 세계 좌표
                float3 sc = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                // 물체 축을 세계 축에 가장 가까운 방향으로 맞춰 읽히게 함(90도 단위). 조금 기울거나 흔들려도 같은 축이라 글자가 붙어 감
                float3x3 R = float3x3(UNITY_MATRIX_M._m00_m01_m02 / sc, UNITY_MATRIX_M._m10_m11_m12 / sc, UNITY_MATRIX_M._m20_m21_m22 / sc);
                float3x3 P = float3x3(Snap(R[0]), Snap(R[1]), Snap(R[2]));
                if (_NoSnap > 0.5) P = float3x3(1, 0, 0, 0, 1, 0, 0, 0, 1);   // 손에 들고 돌려 보는 물건: 글자가 물체에 완전히 붙어 같이 돎
                float a = radians(_WorldYaw);
                float3 seaPoint = float3(cos(a) * w.x - sin(a) * w.z, w.y, sin(a) * w.x + cos(a) * w.z);
                o.p = sea ? seaPoint : mul(P, i.pos.xyz * sc);
                o.n = sea ? float3(0, 1, 0) : mul(P, i.n);
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float WordGlyph(float id, float i) { return round(SAMPLE_TEXTURE2D_LOD(_TxWords, sampler_point_clamp, float2((i + 0.5) / 32, (id + 0.5) / 32), 0).r * 255); }

            half4 frag(V i) : SV_Target
            {
                if (_OutlineOnly > 0.5) return half4(_TxAccent.rgb, 0.5 + 0.3 * sin(_Time.y * 2.1));
                // 면 방향에 따라 글자를 놓을 평면을 고름 (위·옆 세 방향). 바깥에서 볼 때 왼→오른쪽으로 읽히게
                float3 n = normalize(i.n), an = abs(n);
                float2 uv;
                if (an.y >= an.x && an.y >= an.z) uv = float2(i.p.x, i.p.z * sign(n.y));
                else if (an.x >= an.z)            uv = float2(i.p.z * sign(n.x), i.p.y);
                else                              uv = float2(-i.p.x * sign(n.z), i.p.y);
                // 모르는 것 = 지금 끼운 눈의 단어표에서 이 물체 줄이 비어 있음 (눈을 바꾸면 아는 것이 될 수 있음)
                bool sea = abs(_WordId - 1) < 0.5, unknown = !sea && WordGlyph(_WordId, 31) < 0.5;

                float2 g = uv / (_GlyphSize * lerp(1, 0.5, _Depth));
                float2 cell = floor(g); float2 local = frac(g);
                float idx = 0;
                float L = WordGlyph(sea ? 1 : _WordId, 31);
                if (sea)
                {
                    // 바다: 단어 + 빈칸 4. 줄마다 어긋나고, 단어 몇 개는 비움(띄엄띄엄)
                    float span = (L > 0 ? L : 2) + 4;
                    float x = cell.x + fmod(abs(cell.y), 2) * floor(span / 2);
                    float k = x - span * floor(x / span), wi = floor(x / span);
                    bool show = hash(float2(wi, cell.y) + 3.1) < 0.7;
                    if (show && k < (L > 0 ? L : 2))
                        idx = L > 0 ? WordGlyph(1, k) : _TxPoolStart + floor(hash(cell) * _TxPoolCount);
                }
                else if (unknown)   // 기호가 뒤섞임: '?'가 자주(35%), 나머지는 # % ※ ◇ △ ∴ … 아무거나
                    idx = hash(cell + _Seed * 17.3) < 0.35 ? _TxPoolStart : _TxPoolStart + 1 + floor(hash(cell * 1.7 + _Seed * 5.1) * (_TxPoolCount - 1));
                else
                {
                    // 아는 물체: 단어를 빈틈없이 반복, 줄마다 반 단어 어긋나게
                    float x = cell.x + fmod(abs(cell.y), 2) * floor(L / 2);
                    idx = WordGlyph(_WordId, x - L * floor(x / L));   // 모르는 것(2번)은 '??' 반복
                }
                // 글자판에서 글자 읽기 (멀어서 작아지면 자연스럽게 흐려지도록 경사 샘플)
                float2 at = float2(fmod(idx, 16), floor(idx / 16));
                float2 auv = float2((at.x + 0.06 + local.x * 0.88) / 16, 1 - (at.y + 1 - (0.06 + local.y * 0.88)) / 16);
                float blur = lerp(1, 5, _Depth);
                float ink = idx > 0.5 ? SAMPLE_TEXTURE2D_GRAD(_TxAtlas, sampler_TxAtlas, auv, ddx(g) * 0.88 / 16 * blur, ddy(g) * 0.88 / 16 * blur).r : 0;

                float dist = length(i.w - _WorldSpaceCameraPos);
                float3 paper = _TxPaper.rgb;
                if (sea) { ink *= lerp(0.45, 0.0, saturate((dist - 10) / 60)); paper *= 0.97; }   // 바다 글자는 옅게, 멀수록 사라짐. 바다 면은 하늘보다 살짝 어둡게
                else
                {
                    // 물체는 면 방향에 따라 종이를 살짝 어둡게 해서 모양이 읽히게
                    float3 wn = n;   // 축을 세계에 맞춰 두었으므로 거의 세계 방향
                    paper *= 0.86 + 0.1 * saturate(dot(wn, normalize(float3(0.3, 0.8, -0.4))));
                    ink *= lerp(1.0, 0.75, saturate(dist / 80));
                }
                float3 inkCol = unknown ? _TxAccent.rgb : _TxInk.rgb;
                // Keep a faint readable trace against the sea even at maximum depth.
                paper = lerp(paper, inkCol, _Depth * 0.45);
                return half4(lerp(paper, inkCol, saturate(ink)), lerp(1, 0.25, _Depth) * _Opacity);
            }
            ENDHLSL
        }
    }
}
