// 눈 바꿔 끼우기 — 안경원 시험테에 렌즈를 갈아 끼우듯 (오른쪽 반 = 오른눈 화면에만 씀)
//  · 끼워 둔 렌즈(손잡이 달린 금속 테)가 빠져나가고 → 맨눈이라 흐릿 → 새 렌즈가 미끄러져 들어와
//    두어 번 초점을 더듬다(흐림·겹쳐 보임) 또렷해짐. 그동안 시험테 가장자리가 시야를 흐리게 가림
//  · 눈앞 1~2cm라 렌즈 테·시험테는 초점이 안 맞아 부드럽게 보임. 렌즈 안쪽은 살짝 굴절(확대/축소, 가장자리 무지개 번짐)
//  · 렌즈 테 색: 검정 = 윗눈 렌즈(네모 손잡이), 빨강 = 아랫눈 렌즈(둥근 손잡이) — 실제 시험렌즈의 플러스/마이너스 구분을 빌림. 손잡이에 글씨 없음
//  · 로우폴리: 렌즈 테·시험테는 _Sides각형, 세상 화면과 같은 굵은 픽셀(_PixelGrid), 흐린 가장자리는 계단+점무늬(_Steps)
//  · 값은 LensSwap.cs가 시간에 따라 넣음. 쉬는 때는 모든 값이 0 → 원래 화면 그대로 통과
// Graphics.Blit(원래 오른쪽 그림, 결과 그림, 재질)로 씀 — LensSwap.cs가 바꾸는 동안만 매 프레임 그림
Shader "RainbowV2/LensSwap"
{
    Properties
    {
        _MainTex ("Right eye RT", 2D) = "white" {}
        _HalfRect ("Half rect in uv (x, y, w, h)", Vector) = (0.5, 0, 0.5, 1)
        _Aspect ("Half width / height", Float) = 0.8889
        _Blur ("Blur (0-1)", Float) = 0
        _Ghost ("Double image (0-1)", Float) = 0
        _Frame ("Trial frame (0-1)", Float) = 0
        _Dim ("Darken (0-1)", Float) = 0
        _LensA ("Old lens: center xy (local 0-1), visible 0-1, kind (0 black / 1 red)", Vector) = (0.5, 0.5, 0, 0)
        _LensB ("New lens: center xy, visible, kind", Vector) = (0.5, 0.5, 0, 1)
        _LensR ("Lens radius (half heights)", Float) = 0.62
        _Mag ("Magnify old, new, turn old, turn new", Vector) = (1.04, 0.96, 0, 0)
        _Sides ("Polygon sides (0 = smooth circle)", Float) = 8
        _PixelGrid ("Screen pixel grid (0 = off)", Vector) = (852, 480, 0, 0)
        _Steps ("Edge steps (0 = smooth; 4 = 4 steps with dots between)", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        float4 _HalfRect, _LensA, _LensB, _Mag; float _Aspect, _Blur, _Ghost, _Frame, _Dim, _LensR, _Sides, _Steps; float4 _PixelGrid;
        // 로우폴리 원: 꼭짓점 _Sides개인 다각형까지의 '반지름'(변 위에서 = 원 반지름). facet = 그 변이 바라보는 방향
        float PolyLen(float2 d, float n, float rot, out float2 facet)
        {
            float l = length(d);
            if (n < 2.5) { facet = d / max(l, 1e-5); return l; }
            float s = 6.28318 / n, a = atan2(d.y, d.x) - rot, k = round(a / s);
            float fa = rot + k * s; facet = float2(cos(fa), sin(fa));
            return dot(d, facet) / cos(s * 0.5);
        }
        float PolyLen(float2 d, float n, float rot) { float2 f; return PolyLen(d, n, rot, f); }
        // 흐린 가장자리를 몇 단계 계단으로 나누고, 단계 사이만 화면 픽셀 단위 점무늬(4x4)로 섞음 — VNTG 색 단계·디더와 같은 느낌
        float Bayer(float2 px)
        {
            int2 q = int2(fmod(px, 4));
            const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            return (m[q.y * 4 + q.x] + 0.5) / 16;
        }
        float Dots(float a, float2 px) { return _Steps < 0.5 ? a : saturate(floor(a * _Steps + Bayer(px)) / _Steps); }
        struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
        struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

        // 좌표: p = 오른쪽 반 안의 위치를 '반 높이 = 1' 단위로 (가로는 _Aspect배)
        float2 ToP(float2 uv) { return (uv - _HalfRect.xy) / _HalfRect.zw * float2(_Aspect, 1); }
        float2 ToUV(float2 p) { return _HalfRect.xy + clamp(p / float2(_Aspect, 1), 0.001, 0.999) * _HalfRect.zw; }
        float3 Tex(float2 p) { return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, ToUV(p), 0).rgb; }

        // 흐림: 황금각 나선으로 20점 (초점 안 맞은 렌즈처럼 둥글게 퍼짐) + 겹쳐 보임
        float3 Blurred(float2 p, float b, float ghost)
        {
            float r = b * 0.045;
            float3 s = Tex(p); float w = 1;
            if (r > 0.0005)
            {
                [unroll] for (int k = 1; k < 20; k++)
                {
                    float a = k * 2.39996, rr = r * sqrt(k / 19.0);
                    s += Tex(p + float2(cos(a), sin(a)) * rr); w += 1;
                }
                s /= w;
            }
            if (ghost > 0.001) s = lerp(s, Tex(p + float2(0.035, -0.012) * ghost), 0.38 * saturate(ghost * 2));
            return s;
        }

        // 렌즈 하나: 안쪽이면 굴절된 위치를 돌려줌(가장자리로 갈수록 더 휨)
        float2 Refract(float2 p, float2 c, float mag, out float edge)
        {
            float2 d = p - c; float l = length(d) / _LensR;
            edge = pow(saturate(l), 5);
            return c + d / mag - normalize(d + 1e-5) * edge * 0.035 * sign(mag - 1);
        }

        // 금속 테 + 손잡이(눈앞이라 부드럽게). 돌려줌: rgb, a
        float4 LensRim(float2 p, float2 c, float kind, float rot)
        {
            float2 d = p - c; float2 fn; float l = PolyLen(d, _Sides, rot, fn);
            float soft = 0.1;   // 눈앞이라 많이 흐림
            float ring = 1 - smoothstep(-soft * 0.5, soft, abs(l - _LensR) - 0.03);
            // 손잡이: 오른쪽 아래(-38°)로 뻗은 납작한 판. 빨강 = 둥근 끝, 검정 = 네모 끝
            float ang = -0.66 + rot; float2 ax = float2(cos(ang), sin(ang)), ay = float2(-ax.y, ax.x);
            float2 h = float2(dot(d, ax) - _LensR, dot(d, ay));
            float len = 0.34, wid = 0.085;
            float tab;
            if (kind > 0.5) { float2 q = float2(max(h.x - len + wid, 0), h.y); tab = 1 - smoothstep(-soft * 0.5, soft, max(PolyLen(q, _Sides > 2.5 ? 6 : 0, 0) - wid, -h.x - 0.03)); }
            else { float2 q = abs(h - float2(len * 0.5 - 0.015, 0)) - float2(len * 0.5, wid) + 0.02; tab = 1 - smoothstep(-soft * 0.5, soft, length(max(q, 0)) + min(max(q.x, q.y), 0) - 0.02); }
            float a = saturate(max(ring, tab));
            float3 base = kind > 0.5 ? float3(0.62, 0.10, 0.12) : float3(0.10, 0.10, 0.12);
            // 금속 빛: 왼쪽 위에서 오는 빛을 테 둘레가 받음 + 테 안쪽 가는 은색 선
            // 변마다 한 가지 밝기(면 단위 음영) — 로우폴리 모델처럼 띠가 나뉨
            float spec = (pow(saturate(dot(fn, normalize(float2(-0.6, 0.8)))), 4) + 0.4 * pow(saturate(dot(fn, normalize(float2(0.7, -0.7)))), 8)) * ring;
            float inner = (1 - smoothstep(0, 0.06, abs(l - (_LensR - 0.02)))) * ring;
            float3 col = base + spec * 0.4 + inner * 0.2;
            col += tab * 0.08 * (h.y / wid);   // 판의 둥근 면
            return float4(col, a * 0.9);
        }

        // 시험테의 눈 구멍 (눈 바로 앞이라 초점이 전혀 안 맞음): 가장자리가 부드럽게 어두워지고,
        // 테 안쪽 위에 플라스틱·금속이 빛을 받은 흐린 반사 한 줄. 눈금은 검안사 쪽을 향해 있어 환자 눈에는 안 보이므로 그리지 않음
        float4 TrialFrame(float2 p)
        {
            float2 c = float2(_Aspect * 0.32, 0.5);   // 시선 중심(화면 가운데 이음매) 쪽으로 치우침
            float2 d = (p - c) * float2(1, 1.06); float l = PolyLen(d, _Sides, 0.31);
            float Ra = 0.5;
            float a = smoothstep(Ra - 0.28, Ra + 0.2, l);
            float ang = atan2(d.y, d.x);
            float glint = exp(-pow((l - (Ra - 0.06)) / 0.09, 2)) * pow(saturate(cos(ang - 2.2)), 8) * 0.35
                        + exp(-pow((l - (Ra - 0.04)) / 0.07, 2)) * pow(saturate(cos(ang + 0.9)), 12) * 0.12;
            float3 col = float3(0.035, 0.035, 0.045) + glint * float3(1, 0.98, 0.95);
            return float4(col, saturate(a * 0.94 + glint));
        }

        half4 Frag(V i) : SV_Target
        {
            float2 uv = i.uv, px = uv * _ScreenParams.xy;
            if (_PixelGrid.x > 0) { px = floor(uv * _PixelGrid.xy); uv = (px + 0.5) / _PixelGrid.xy; }   // 세상 화면과 같은 굵은 픽셀
            float2 p = ToP(uv);
            float2 cA = _LensA.xy * float2(_Aspect, 1), cB = _LensB.xy * float2(_Aspect, 1);
            // 렌즈 안/밖을 딱 자르지 않고 테 두께만큼 부드럽게 섞음 (z = 보이는 정도 0~1)
            float dA = PolyLen(p - cA, _Sides, _Mag.z), dB = PolyLen(p - cB, _Sides, _Mag.w);
            float wA = _LensA.z > 0.01 ? smoothstep(_LensR + 0.05, _LensR - 0.07, dA) : 0;
            float wB = _LensB.z > 0.01 ? smoothstep(_LensR + 0.05, _LensR - 0.07, dB) : 0;
            // 맨눈(렌즈 밖)
            float3 col = Blurred(p, (_LensA.z + _LensB.z) > 0.01 ? max(_Blur, 0.8 * saturate(_LensA.z + _LensB.z)) : _Blur, _Ghost);
            if (wA > 0.001)   // 빠져나가는 렌즈 안: 아직 초점이 맞음
            {
                float e; float2 q = Refract(p, cA, lerp(1, _Mag.x, _LensA.z), e); e *= _LensA.z;
                float3 s = Tex(q); float2 rd = normalize(p - cA + 1e-5) * e * 0.012;
                s.r = lerp(s.r, Tex(q + rd).r, e); s.b = lerp(s.b, Tex(q - rd).b, e);
                s += _LensA.z * 0.05 * saturate(1 - length(p - cA - float2(-0.18, 0.22)) / 0.35);   // 유리 반사
                col = lerp(col, s, wA);
            }
            if (wB > 0.001)   // 새 렌즈 안: 굴절 + 초점 더듬기(흐림·겹침) + 가장자리 무지개 번짐
            {
                float e; float2 q = Refract(p, cB, lerp(1, _Mag.y, _LensB.z), e); e *= _LensB.z;
                float3 s = Blurred(q, _Blur, _Ghost); float2 rd = normalize(p - cB + 1e-5) * e * 0.012;
                s.r = lerp(s.r, Tex(q + rd).r, e * 0.6); s.b = lerp(s.b, Tex(q - rd).b, e * 0.6);
                s += _LensB.z * 0.05 * saturate(1 - length(p - cB - float2(-0.18, 0.22)) / 0.35);
                col = lerp(col, s, wB);
            }
            col *= 1 - _Dim * 0.25;
            float4 fr = TrialFrame(p); col = lerp(col, fr.rgb, Dots(fr.a * _Frame, px));
            if (_LensA.z > 0.01) { float4 r = LensRim(p, cA, _LensA.w, _Mag.z); col = lerp(col, r.rgb, Dots(r.a * _LensA.z, px + 1)); }
            if (_LensB.z > 0.01) { float4 r = LensRim(p, cB, _LensB.w, _Mag.w); col = lerp(col, r.rgb, Dots(r.a * _LensB.z, px + 2)); }
            return half4(col, 1);
        }
        ENDHLSL
        Pass   // Graphics.Blit 전용 (UI 재질로 직접 쓰면 URP에서 위치가 어긋나므로, LensSwap.cs가 그림에 먼저 그린 뒤 RawImage에 보여 줌)
        {
            HLSLPROGRAM
            #pragma vertex VertBlit
            #pragma fragment Frag
            V VertBlit(A i)
            {
                V o; o.pos = float4(i.pos.xy * 2 - 1, 0, 1); o.uv = i.uv;
            #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
            #endif
                return o;
            }
            ENDHLSL
        }
    }
}
