// Blender에서 구운 하늘 그림을 하늘 돔에 그대로 붙임 (빛 안 받음, 항상 맨 뒤에 그려짐)
Shader "RainbowV3/SkyDomeTex"
{
    Properties { _MainTex ("Sky", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+500" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i)
            {
                V o; o.clip = TransformObjectToHClip(i.pos.xyz);
                #if UNITY_REVERSED_Z
                o.clip.z = 1e-6 * o.clip.w;
                #else
                o.clip.z = o.clip.w * (1 - 1e-6);
                #endif
                o.uv = i.uv; return o;
            }
            half4 frag(V i) : SV_Target { return half4(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb, 1); }
            ENDHLSL
        }
    }
}
