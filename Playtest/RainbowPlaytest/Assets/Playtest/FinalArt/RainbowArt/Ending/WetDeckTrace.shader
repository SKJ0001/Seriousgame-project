Shader "Rainbow68/WetDeckTrace"
{
    Properties { _MainTex ("Wetness", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Input { float3 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varying vert(Input v) { Varying o; o.position = TransformObjectToHClip(v.position); o.uv = v.uv; return o; }
            half4 frag(Varying i) : SV_Target
            {
                half wet = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                clip(wet - .015);
                return half4(lerp(half3(1,1,1), half3(.32,.43,.58), wet), 1);
            }
            ENDHLSL
        }
    }
}