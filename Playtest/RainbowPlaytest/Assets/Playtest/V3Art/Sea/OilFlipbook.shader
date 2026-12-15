// Blender에서 구운 유막 연속 그림(4x4 시트)을 재생하는 아주 단순한 셰이더.
// 하는 일: 장 넘기기 + 천천히 흘리기 + (선택) 잔물결·PS1 정점 떨림. 다른 엔진에서도 같은 방식으로 쉽게 재현 가능.
// 12/13 밤: 물속에서 올려다본 수면(Underside 패스). 카메라가 수면 아래일 때만 바다 뒷면을 그림
//   바로 위(약 45° 안쪽)는 유막 빛이 비쳐 밝고, 비스듬할수록 물빛(전역 _UwSea, Underwater.cs가 넣음)으로 어두워짐 → 먼 곳은 VNTG 안개가 덮음
Shader "RainbowV3/OilFlipbook"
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
        struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
        float4 _UwSea;   // 물속 물빛(선형). a = 0이면 기본값
        float T() { return _OilFixed > 0.5 ? _OilTime : _Time.y + _OilTime; }
        V vert(A i)
        {
            V o; float3 w = TransformObjectToWorld(i.pos.xyz);
            float k = 6.2831 / _WaveLen, t = T();
            w.y += _WaveAmp * (sin(dot(w.xz, float2(0.8, 0.6)) * k + t * 0.9) + 0.6 * sin(dot(w.xz, float2(-0.5, 0.86)) * k * 1.7 + t * 1.3));
            float4 c = TransformWorldToHClip(w);
            if (_SnapRes > 0) { float2 g = float2(_SnapRes * _ScreenParams.x / _ScreenParams.y, _SnapRes) * 0.5; c.xy = round(c.xy / c.w * g) / g * c.w; }
            o.clip = c; o.uv = TRANSFORM_TEX(i.uv, _MainTex); o.w = w; return o;
        }
        float3 Sheet(float2 iuv)
        {
            float f = floor(fmod(T() * _FPS, _Frames));
            float col = fmod(f, _Cols), row = floor(f / _Cols);
            float2 cell = frac(iuv + _Scroll.xy * T());
            // 시트는 왼쪽 위부터 채워져 있음 (UV의 v=1이 위)
            float2 uv = float2((col + cell.x) / _Cols, 1 - (row + 1 - cell.y) / _Rows);
            return SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, ddx(iuv) * _MipSharp / _Cols, ddy(iuv) * _MipSharp / _Rows).rgb;   // _MipSharp: 멀리서 여러 색이 섞여 회색이 되는 걸 줄임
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
                float3 oil = Sheet(i.uv);
                float blue = smoothstep(.04, .24, oil.b - max(oil.r,oil.g));
                float nearRaft = 1 - smoothstep(6, 19, length(i.w.xz));
                float3 film = Sheet(i.w.xz * .081 + float2(.37,.63));
                return half4(lerp(oil, film, .83 * blue * nearRaft), 1);
            }
            ENDHLSL
        }
        Pass
        {
            // 물속에서 올려다본 수면: 뒷면만, 카메라가 그 점보다 아래일 때만
            Name "Underside"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragU
            half4 fragU(V i) : SV_Target
            {
                if (_WorldSpaceCameraPos.y > i.w.y) discard;
                float3 water = _UwSea.a > 0.5 ? _UwSea.rgb : float3(0.035, 0.07, 0.09);
                float up = normalize(i.w - _WorldSpaceCameraPos).y;          // 1 = 바로 위
                float win = smoothstep(0.62, 0.8, up);                        // 빛이 들어오는 둥근 창(물속에서 하늘이 보이는 범위)
                float3 oil = Sheet(i.uv * 4);   // 수면 가까이에서 올려다봐도 유막 무늬가 보이게 촘촘히
                float3 c = lerp(water * 1.6, oil * 0.55 + water, 0.35);       // 창 밖: 물빛에 유막 무늬가 옅게(수면에 비친 물속)
                c = lerp(c, oil * 1.15 + 0.1, win);                           // 창 안: 유막 빛이 그대로 비쳐 밝음
                return half4(c, 1);   // 거리 안개는 VNTG 화면 안개(Underwater가 켬)
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            Cull Off   // 물속에서 본 뒷면도 깊이에 넣음(VNTG 안개가 거리만큼 덮도록)
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            half4 fd(V i, bool front : SV_IsFrontFace) : SV_Target { if (!front && _WorldSpaceCameraPos.y > i.w.y) discard; return 0; }
            ENDHLSL
        }
        Pass
        {
            // 깊이 텍스처: 이 프로젝트의 PSX_Renderer는 SSAO 때문에 깊이를 이 패스로 만듦. 물속에서 본 뒷면만 넣음
            //   (물 위에서 본 바다는 예전처럼 빠짐 → 평소 화면은 그대로). 이게 없으면 VNTG 안개가 올려다본 수면을 '하늘'로 여겨 통째로 덮음
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fdn
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 fdn(V i) : SV_Target
            {
                if (_WorldSpaceCameraPos.y > i.w.y) discard;
                float3 n = float3(0, -1, 0);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(PackNormalOctQuadEncode(n) * 0.5 + 0.5), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
