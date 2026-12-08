// 물 튐 등 4×2칸 연속 그림을 재생하는 판 (RiseFX가 씀)
//   _Flat 1 = 수면에 눕힌 그림(튜토리얼 겨눈 자리 고리 fx_aim), 0 = 카메라 쪽으로 세운 물보라(fx_splash / fx_splash_text)
//   판은 물체 원점(=수면 위 자리)과 크기(스케일)만 쓰고, 모양은 셰이더가 만듦 → 어느 카메라·어느 시야(8방향)에서도 맞음
//   높이는 유막 바다(OilFlipbook)·글자 바다(TextSurface)와 같은 물결 식을 따라 오르내림
//   _Thick = 선을 몇 텍셀 굵게(멀리서·비스듬히 볼 때 가는 고리가 픽셀 화면에서 사라지지 않게), _Whiten = 밝게(유막 위에서 잘 보이게)
//   _UseInk 1 = 오른눈 잉크색(_TxInk)을 곱함(글자용 흰 그림), _SeaOnly 1 = 오른눈 바다가 꺼지면 안 보임(아랫눈은 얇은 수면 _TxSeaVeil이 있으면 보임)
Shader "RainbowV2/FXFlipbook"
{
    Properties
    {
        _MainTex ("Sheet (4x2)", 2D) = "white" {}
        _Cols ("Columns", Float) = 4
        _Rows ("Rows", Float) = 2
        _Frame ("Frame (0-7)", Float) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Flat ("Flat on water (1) / Upright (0)", Float) = 1
        _UseInk ("Multiply by right-eye ink", Float) = 0
        _SeaOnly ("Hide when right-eye sea is off", Float) = 0
        _Base ("Upright: water line in cell (0-1)", Float) = 0.14
        _Thick ("Line thicken (texels)", Float) = 0
        _Whiten ("Whiten (0-1)", Range(0, 1)) = 0
        _WaveAmp ("Wave Height", Float) = 0.07
        _WaveLen ("Wave Length", Float) = 5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Tint;
                float _Cols, _Rows, _Frame, _Alpha, _Flat, _UseInk, _SeaOnly, _Base, _WaveAmp, _WaveLen, _Thick, _Whiten;
            CBUFFER_END
            float _OilTime, _OilFixed, _TxSeaOn, _TxSeaVeil;
            float4 _TxInk;

            float T() { return _OilFixed > 0.5 ? _OilTime : _Time.y + _OilTime; }
            float Wave(float2 xz)   // OilFlipbook·TextSurface와 같은 식
            {
                float k = 6.2831 / _WaveLen, t = T();
                return _WaveAmp * (sin(dot(xz, float2(0.8, 0.6)) * k + t * 0.9) + 0.6 * sin(dot(xz, float2(-0.5, 0.86)) * k * 1.7 + t * 1.3));
            }

            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            V vert(A v)
            {
                float3 c = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                float s = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float2 q = v.pos.xy;   // -0.5 ~ 0.5
                float3 w;
                if (_Flat > 0.5)
                {
                    w = c + float3(q.x * s, 0, q.y * s);
                    w.y += Wave(w.xz) + 0.03;
                }
                else
                {
                    float3 r = float3(UNITY_MATRIX_V[0].x, 0, UNITY_MATRIX_V[0].z);
                    r = r / max(length(r), 1e-4);
                    w = c + r * (q.x * s);
                    w.y += (q.y + 0.5 - _Base) * s + Wave(c.xz);
                }
                V o; o.pos = TransformWorldToHClip(w); o.uv = q + 0.5; return o;
            }

            half4 frag(V i) : SV_Target
            {
                float n = _Cols * _Rows;
                float f = clamp(floor(_Frame), 0, n - 1);
                float col = fmod(f, _Cols), row = floor(f / _Cols);
                float2 cell = float2(col, _Rows - 1 - row), tx = 1.0 / (128.0 * float2(_Cols, _Rows));
                half4 t = 0;
                [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++)   // 둘레 8칸 중 가장 진한 것 → 선이 굵어짐
                {
                    float2 uv = (clamp(i.uv, 0.004, 0.996) + cell) / float2(_Cols, _Rows) + float2(x, y) * _Thick * tx;
                    uv = clamp(uv, (cell + 0.002) / float2(_Cols, _Rows), (cell + 0.998) / float2(_Cols, _Rows));   // 옆 칸으로 안 넘어가게
                    half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                    if (c.a > t.a) t = c;
                }
                t.rgb = lerp(t.rgb, 1, _Whiten);
                float3 rgb = t.rgb * _Tint.rgb * (_UseInk > 0.5 ? _TxInk.rgb : float3(1, 1, 1));
                float a = t.a * _Alpha * _Tint.a * (_SeaOnly > 0.5 ? max(_TxSeaOn, _TxSeaVeil > 0 ? 1 : 0) : 1);
                clip(a - 0.01);
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
}
