// 살펴보기 화면 B(2D) 방식: 물체 모양(마스크)을 칸으로 나눠 윤곽만 점선 글자(- . ?)로, 가운데 이름표('??') 하나
//  _BG   : 어둡게 흐린 배경 그림 (B판)
//  _Mask : 물체만 하얗게 그린 그림 (카메라 camMask)
//  _Label: 이름표 첫 칸 (x, y, 글자 수, 0)  /  _G : 글자판 번호 (? - . 빈칸)
Shader "Rainbow/InspectOutline"
{
    Properties
    {
        _BG ("Background", 2D) = "black" {}
        _Mask ("Mask", 2D) = "black" {}
        _Grid ("Cols, Rows", Vector) = (92, 52, 0, 0)
        _Label ("Label cell x, y, len", Vector) = (45, 26, 2, 0)
        _G ("Glyph index: ? - .", Vector) = (1, 2, 3, 0)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            TEXTURE2D(_BG); SAMPLER(sampler_BG);
            TEXTURE2D(_Mask); SAMPLER(sampler_point_clamp);
            TEXTURE2D(_TxAtlas); SAMPLER(sampler_TxAtlas);
            float4 _Grid, _Label, _G, _TxInk, _TxAccent;
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = float4(i.pos.xy * 2 - 1, 0, 1); o.uv = i.uv;
            #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
            #endif
                return o; }
            // 칸 안 5곳 중 3곳 이상이 물체면 '물체 칸'
            bool Cov(float2 cell)
            {
                if (any(cell < 0) || any(cell >= _Grid.xy)) return false;
                float n = 0;
                float2 o[5] = { float2(0.5, 0.5), float2(0.2, 0.2), float2(0.8, 0.2), float2(0.2, 0.8), float2(0.8, 0.8) };
                [unroll] for (int k = 0; k < 5; k++) n += SAMPLE_TEXTURE2D_LOD(_Mask, sampler_point_clamp, (cell + o[k]) / _Grid.xy, 0).r > 0.5 ? 1 : 0;
                return n >= 3;
            }
            float Glyph(float idx, float2 local)
            {
                float2 at = float2(fmod(idx, 16), floor(idx / 16));
                float2 auv = float2((at.x + 0.06 + local.x * 0.88) / 16, 1 - (at.y + 1 - (0.06 + local.y * 0.88)) / 16);
                return idx > 0.5 ? SAMPLE_TEXTURE2D_LOD(_TxAtlas, sampler_TxAtlas, auv, 0).r : 0;
            }
            half4 frag(V i) : SV_Target
            {
                float3 bg = SAMPLE_TEXTURE2D(_BG, sampler_BG, i.uv).rgb;
                float2 g = i.uv * _Grid.xy; float2 cell = floor(g), local = frac(g);
                float idx = 0; bool accent = true;
                bool c = Cov(cell);
                bool up = Cov(cell + float2(0, 1)), dn = Cov(cell - float2(0, 1)), lf = Cov(cell - float2(1, 0)), rt = Cov(cell + float2(1, 0));
                if (c && !(up && dn && lf && rt))
                {
                    bool vEdge = !(up && dn);
                    idx = fmod(cell.x + cell.y, 2) < 0.5 ? _G.x : (vEdge ? _G.y : _G.z);
                }
                if (cell.y == _Label.y && cell.x >= _Label.x && cell.x < _Label.x + _Label.z) idx = _G.x;   // 이름표 '??'
                float ink = Glyph(idx, local);
                return half4(lerp(bg, accent ? _TxAccent.rgb : _TxInk.rgb, ink), 1);
            }
            ENDHLSL
        }
    }
}
