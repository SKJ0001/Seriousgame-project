// 오른눈(기계 눈) — 2D 글자판 방식: 화면을 칸으로 나누고, 칸마다 스크립트가 정해 준 글자 하나를 그림
//  _Cells (RG8, 칸 수 크기): R = 글자판 번호(0 = 빈칸), G = 색 (0 잉크 / 0.5 옅은 잉크 / 1 강조색)
// 어떤 글자를 어디에 놓을지는 RightEyeTest.cs(BuildLabelCells)가 정함: 물체 이름표·바다 이름표·윤곽 점선
Shader "Rainbow/GlyphCells"
{
    Properties
    {
        _MainTex ("(unused)", 2D) = "white" {}
        _Cells ("Cells", 2D) = "black" {}
        _Grid ("Cols, Rows", Vector) = (91, 51, 0, 0)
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
            TEXTURE2D(_Cells); SAMPLER(sampler_point_clamp);
            TEXTURE2D(_TxAtlas); SAMPLER(sampler_TxAtlas);
            float4 _Grid; float4 _TxPaper, _TxInk, _TxAccent;
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = float4(i.pos.xy * 2 - 1, 0, 1); o.uv = i.uv;
            #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
            #endif
                return o; }
            half4 frag(V i) : SV_Target
            {
                float2 g = i.uv * _Grid.xy; float2 cell = floor(g), local = frac(g);
                float4 c = SAMPLE_TEXTURE2D_LOD(_Cells, sampler_point_clamp, (cell + 0.5) / _Grid.xy, 0);
                float idx = round(c.r * 255);
                float2 at = float2(fmod(idx, 16), floor(idx / 16));
                float2 auv = float2((at.x + 0.06 + local.x * 0.88) / 16, 1 - (at.y + 1 - (0.06 + local.y * 0.88)) / 16);
                float ink = idx > 0.5 ? SAMPLE_TEXTURE2D_LOD(_TxAtlas, sampler_TxAtlas, auv, 0).r : 0;
                float3 col = c.g > 0.75 ? _TxAccent.rgb : _TxInk.rgb;
                ink *= (c.g > 0.25 && c.g < 0.75) ? 0.5 : 1;
                return half4(lerp(_TxPaper.rgb, col, ink), 1);
            }
            ENDHLSL
        }
    }
}
