Shader "SurfaceV2/Stroke" {
 Properties{ _Color("Color",Color)=(1,1,1,1) _Id("Ink",Float)=0 _Fabric("Fabric",Float)=0 _DepthTest("Depth test",Float)=4 }
 SubShader { Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent"}
 Pass { Cull Off ZTest [_DepthTest] ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _Color;float _Id,_Fabric;
 struct Out {float4 pos:SV_POSITION;half4 tint:COLOR;};
 Out vert(float4 p:POSITION,half4 color:COLOR){
  Out o;o.pos=TransformObjectToHClip(p.xyz);
  o.tint=_Fabric>.5?color*_Color:_Color;
  return o;
 }
 half4 frag(Out i):SV_Target{return _Id>0?half4(.99,0,_Id/32.,1):i.tint;}
 ENDHLSL
 } } }
