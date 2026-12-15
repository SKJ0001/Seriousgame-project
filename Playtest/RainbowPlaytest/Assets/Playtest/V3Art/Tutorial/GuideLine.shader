// 튜토리얼 줄 (HookThrow의 겨누는 점선·밧줄). LineRenderer용, 빛 안 받음
//   _UseInk 1 = 오른눈 잉크색(_TxInk)을 곱함(흰 그림 → 글자색), _SeaOnly 1 = 오른눈 바다가 꺼지면(아랫눈) 옅게
Shader "RainbowV3/GuideLine"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
        _UseInk ("Multiply by right-eye ink", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Color; float _UseInk;
            CBUFFER_END
            float4 _TxInk;
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
            V vert(A v) { V o; o.pos = TransformObjectToHClip(v.pos.xyz); o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw; o.col = v.col; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color * i.col;
                if (_UseInk > 0.5) t.rgb *= _TxInk.rgb;
                clip(t.a - 0.02);
                return t;
            }
            ENDHLSL
        }
    }
}
