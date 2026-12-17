Shader "SurfaceV2/Stroke" {
 Properties{ _Color("Color",Color)=(1,1,1,1) _Id("Ink",Float)=0 }
 SubShader { Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _Color;float _Id;
 float4 vert(float4 p:POSITION):SV_POSITION{return TransformObjectToHClip(p.xyz);}
 half4 frag():SV_Target{return _Id>0?half4(.99,0,_Id/32.,1):_Color;}
 ENDHLSL
 } } }
