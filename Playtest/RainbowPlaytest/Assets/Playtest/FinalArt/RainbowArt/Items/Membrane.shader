// 비치는 막(양막 주머니 EggBaby_Sac 등) — VNTG PSXMaster는 불투명·알파 자르기만 되므로 따로 둔 반투명 셰이더 (12/13)
//   그림의 알파 = 막 짙기(핏줄·유막 무지개는 짙고 맨 막은 옅음). 가장자리(비스듬히 보이는 곳)는 _Rim만큼 더 짙고 밝게 → 둥근 막 모양이 살아남
//   뒷면을 먼저, 앞면을 나중에 그림(두 겹으로 보여 속이 찬 주머니처럼). 깊이는 안 씀 → 막 안의 태아가 비쳐 보임
//   _Snap: PS1식 정점 떨림(세상과 맞춤, 0 = 끔). 살펴보기(가까이)에선 0
Shader "Rainbow68/Membrane"
{
    Properties
    {
        _MainTex ("Membrane (RGB color, A density)", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Alpha ("Alpha scale", Range(0, 2)) = 1
        _Rim ("Rim (edge density)", Range(0, 1)) = 0.55
        _RimColor ("Rim color", Color) = (1, 0.9, 0.94, 1)
        _Snap ("PS1 vertex snap (0 = off)", Float) = 48
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _Tint, _RimColor;
            float _Alpha, _Rim, _Snap;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
        struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; };
        V vert(A v)
        {
            V o; o.w = TransformObjectToWorld(v.pos.xyz); o.n = TransformObjectToWorldNormal(v.n);
            o.pos = TransformWorldToHClip(o.w);
            if (_Snap > 0) { float2 s = _ScreenParams.xy / _Snap * 0.5; o.pos.xy = floor(o.pos.xy / o.pos.w * s) / s * o.pos.w; }
            o.uv = TRANSFORM_TEX(v.uv, _MainTex); return o;
        }
        half4 Shade(V i, float side)
        {
            half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Tint;
            float3 n = normalize(i.n) * side, vdir = normalize(GetWorldSpaceViewDir(i.w));
            float rim = pow(1 - saturate(abs(dot(n, vdir))), 2.5);
            Light L = GetMainLight();
            float3 lit = t.rgb * (L.color * (0.35 + 0.65 * saturate(dot(n, L.direction))) + SampleSH(n));
            lit = lerp(lit, _RimColor.rgb * (L.color * 0.6 + SampleSH(n)), rim * _Rim);
            return half4(lit, saturate((t.a + rim * _Rim) * _Alpha));
        }
        ENDHLSL
        Pass   // 뒷면(먼 쪽 막)
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { half4 c = Shade(i, -1); c.a *= 0.7; return c; }
            ENDHLSL
        }
        Pass   // 앞면
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target { return Shade(i, 1); }
            ENDHLSL
        }
    }
}
