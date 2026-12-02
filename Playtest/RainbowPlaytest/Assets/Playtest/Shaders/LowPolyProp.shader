Shader "Rainbow/Playtest/LowPolyProp"
{
    Properties { _BaseMap("Texture", 2D) = "white" {} _BaseColor("Tint", Color) = (1,1,1,1) _SnapRes("Snap", Float) = 160 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float _SnapRes;
            CBUFFER_END
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            V vert(A a) {
                V o; o.p=TransformObjectToHClip(a.p.xyz);
                if (_SnapRes>0) { float2 g=float2(_SnapRes*_ScreenParams.x/_ScreenParams.y,_SnapRes); o.p.xy=round(o.p.xy/o.p.w*g)/g*o.p.w; }
                float shade=0.72+0.28*saturate(dot(TransformObjectToWorldNormal(a.n),normalize(float3(-0.4,1,-0.5))));
                o.color=a.color*_BaseColor; o.color.rgb*=floor(shade*8)/8; o.uv=a.uv; return o;
            }
            half4 frag(V i):SV_Target { return SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*i.color; }
            ENDHLSL
        }
    }
}
