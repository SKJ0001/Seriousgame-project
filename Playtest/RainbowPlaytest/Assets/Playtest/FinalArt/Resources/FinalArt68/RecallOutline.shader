Shader "Rainbow/RecallOutline"
{
    Properties { _MainTex ("Item mask", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4x4 _MaskVP;
            float _Paint, _Lens;
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(appdata_base input)
            {
                V o;
                o.pos = _Paint > .5 ? mul(_MaskVP,mul(unity_ObjectToWorld,input.vertex)) : UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord.xy;
                return o;
            }
            fixed4 frag(V i) : SV_Target
            {
                if (_Paint > .5) return 1;
                float2 dx = float2(abs(_MainTex_TexelSize.x)*2,0);
                float2 dy = float2(0,abs(_MainTex_TexelSize.y)*2);
                float outside = 1-tex2D(_MainTex,i.uv).r;
                float neighbor = max(max(tex2D(_MainTex,i.uv+dx).r,tex2D(_MainTex,i.uv-dx).r),
                                 max(tex2D(_MainTex,i.uv+dy).r,tex2D(_MainTex,i.uv-dy).r));
                return fixed4(lerp(float3(1,1,1),float3(1,.435,.659),step(.5,i.uv.x)*_Lens), outside*neighbor);
            }
            ENDCG
        }
    }
}
