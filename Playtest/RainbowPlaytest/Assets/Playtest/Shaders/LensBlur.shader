Shader "Rainbow/Playtest/LensBlur"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _Blur ("Focus spread", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Blur;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy * _Blur;
                return (tex2D(_MainTex, i.uv) * 2 + tex2D(_MainTex, i.uv + d) + tex2D(_MainTex, i.uv - d)
                    + tex2D(_MainTex, i.uv + float2(d.x, -d.y)) + tex2D(_MainTex, i.uv + float2(-d.x, d.y))) / 6;
            }
            ENDHLSL
        }
    }
}
