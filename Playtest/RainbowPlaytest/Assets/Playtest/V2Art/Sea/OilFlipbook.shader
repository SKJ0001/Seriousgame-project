// Blender에서 구운 유막 연속 그림(4x4 시트)을 재생하는 아주 단순한 셰이더.
// 하는 일: 장 넘기기 + 천천히 흘리기 + (선택) 잔물결·PS1 정점 떨림. 다른 엔진에서도 같은 방식으로 쉽게 재현 가능.
Shader "RainbowV2/OilFlipbook"
{
    Properties
    {
        _MainTex ("Flipbook Sheet", 2D) = "white" {}
        _Cols ("Columns", Float) = 4
        _Rows ("Rows", Float) = 4
        _Frames ("Frames", Float) = 16
        _FPS ("Frames per second", Float) = 4
        _Scroll ("Drift (UV per sec)", Vector) = (0.004, 0.002, 0, 0)
        _WaveAmp ("Wave Height", Float) = 0.07
        _WaveLen ("Wave Length", Float) = 5
        _SnapRes ("Vertex Snap (0 = off)", Float) = 160
        _MipSharp ("Far sharpness (1 = normal, smaller = keeps colors far away)", Float) = 0.3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        float _OilTime, _OilFixed;   // 배치 렌더용: _OilFixed = 1이면 _OilTime만 씀(프레임마다 같은 물결). 게임에서는 둘 다 0 → _Time만 씀
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _Scroll; float _Cols, _Rows, _Frames, _FPS, _WaveAmp, _WaveLen, _SnapRes, _MipSharp;
        CBUFFER_END
        struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
        struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
        float T() { return _OilFixed > 0.5 ? _OilTime : _Time.y + _OilTime; }
        V vert(A i)
        {
            V o; float3 w = TransformObjectToWorld(i.pos.xyz);
            float k = 6.2831 / _WaveLen, t = T();
            w.y += _WaveAmp * (sin(dot(w.xz, float2(0.8, 0.6)) * k + t * 0.9) + 0.6 * sin(dot(w.xz, float2(-0.5, 0.86)) * k * 1.7 + t * 1.3));
            float4 c = TransformWorldToHClip(w);
            if (_SnapRes > 0) { float2 g = float2(_SnapRes * _ScreenParams.x / _ScreenParams.y, _SnapRes) * 0.5; c.xy = round(c.xy / c.w * g) / g * c.w; }
            o.clip = c; o.uv = TRANSFORM_TEX(i.uv, _MainTex); return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                float f = floor(fmod(T() * _FPS, _Frames));
                float col = fmod(f, _Cols), row = floor(f / _Cols);
                float2 cell = frac(i.uv + _Scroll.xy * T());
                // 시트는 왼쪽 위부터 채워져 있음 (UV의 v=1이 위)
                float2 uv = float2((col + cell.x) / _Cols, 1 - (row + 1 - cell.y) / _Rows);
                return half4(SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, ddx(i.uv) * _MipSharp / _Cols, ddy(i.uv) * _MipSharp / _Rows).rgb, 1);   // _MipSharp: 멀리서 여러 색이 섞여 회색이 되는 걸 줄임
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            half4 fd(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
