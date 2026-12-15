Shader "RainbowV3/SubmergedCity"
{
    Properties { _MainTex ("Building", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            float4 _MainTex_TexelSize;
            struct Input { float4 pos : POSITION; float2 uv : TEXCOORD0; float3 normal : NORMAL; };
            struct Varying { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float shade : TEXCOORD2; };
            Varying vert(Input v)
            {
                Varying o;
                o.world = TransformObjectToWorld(v.pos.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.uv = v.uv;
                o.shade = .78 + .22 * saturate(TransformObjectToWorldNormal(v.normal).y);
                return o;
            }
            half4 frag(Varying i) : SV_Target
            {
                float veil = 1 - exp(-.105 * distance(i.world, _WorldSpaceCameraPos));
                float2 stepUV = _MainTex_TexelSize.xy * (.65 + 2 * veil);
                float3 col = .25 * (SAMPLE_TEXTURE2D(_MainTex, sampler_LinearRepeat, i.uv+stepUV).rgb
                    + SAMPLE_TEXTURE2D(_MainTex, sampler_LinearRepeat, i.uv-stepUV).rgb
                    + SAMPLE_TEXTURE2D(_MainTex, sampler_LinearRepeat, i.uv+float2(stepUV.x,-stepUV.y)).rgb
                    + SAMPLE_TEXTURE2D(_MainTex, sampler_LinearRepeat, i.uv+float2(-stepUV.x,stepUV.y)).rgb);
                col = lerp(col, dot(col, float3(.2126, .7152, .0722)).xxx, .32 + .60 * veil) * i.shade * .68;
                return half4(lerp(col, float3(.021,.039,.054), veil), 1);
            }
            ENDHLSL
        }
    }
}
