// 맨눈(왼쪽 반, 실제 화면) 테두리 — 상호작용 하이라이트(피그마: 맨눈 = 흰색 8px)
//  - 물체의 원래 재질 뒤에 이 재질을 하나 더 붙이면(Highlight.Set이 해 줌) 물체 둘레에 일정한 굵기의 테두리가 생김
//  - 굵기 = 화면 높이 비율(8 / 1080 ≈ 0.0074). 거리와 상관없이 같은 굵기. 오른눈 TextSurface 테두리와 같은 방식
//  - 수면을 뚫고 올라온 물건: 물 위에 나온 부분 둘레에만 그려짐(테두리 면을 뒤로 밀 때 수면 아래로 내려가지 않게 막음)
Shader "RainbowV3/HighlightLine"
{
    Properties
    {
        _LineColor ("Line color", Color) = (1, 1, 1, 1)
        _LineWidth ("Line width (screen height ratio)", Float) = 0.0074
        _SeaY ("Sea level (m)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _LineColor; float _LineWidth, _SeaY; CBUFFER_END
            struct A { float4 pos : POSITION; };
            struct V { float4 clip : SV_POSITION; };
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.pos.xyz);
                // 테두리 면을 물체 뒤로 밀어 둠(카메라에서 그 점을 지나는 선을 따라 → 화면 위치는 그대로). 얇은 판·오목한 물건에서 테두리가 앞면을 덮지 않게
                float R = length(unity_RendererBounds_Max.xyz - unity_RendererBounds_Min.xyz) * 0.5;
                if (!(R > 1e-4)) R = 0.5;
                float3 V0 = w - _WorldSpaceCameraPos; float L = max(length(V0), 1e-3);
                float s = 1 + 2.2 * R / L;
                // 물 위의 점은 밀어도 수면 아래로 내려가지 않게(기름 바다가 가려 버리지 않도록)
                if (w.y > _SeaY && V0.y < 0) s = clamp((_SeaY + 0.01 - _WorldSpaceCameraPos.y) / V0.y, 1, s);
                o.clip = TransformWorldToHClip(_WorldSpaceCameraPos + V0 * s);
                float4 c0 = TransformWorldToHClip(TransformObjectToWorld(float3(0, 0, 0)));
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 d = (o.clip.xy / o.clip.w - c0.xy / c0.w) * float2(aspect, 1);
                d = normalize(d + float2(1e-5, 0));
                o.clip.xy += d * float2(1 / aspect, 1) * _LineWidth * 2 * o.clip.w;
                return o;
            }
            half4 frag(V i) : SV_Target { return half4(_LineColor.rgb, 1); }
            ENDHLSL
        }
    }
}
