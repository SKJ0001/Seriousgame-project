Shader "SurfaceV2/Depth" {
 Properties {
  _Id("Glyph row",Float)=0
  _Kind("Kind", Float)=0
  _Center("Center", Vector)=(0,0,0,0)
  _Half("Extents",Vector)=(1,1,1,0)
  _Albedo("Surface",2D)="white"{}
  _ZWrite("Depth", Float)=1
  _Cull("Sides", Float)=0
 }
 SubShader {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
  Pass {
   Tags{"LightMode"="SRPDefaultUnlit"}
   Cull [_Cull] ZWrite [_ZWrite] Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct In {float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0;};
   struct Out {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2;float h:TEXCOORD3;};
   TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo);
   CBUFFER_START(UnityPerMaterial)
    float _Id,_Kind,_Cull,_ZWrite;
    float4 _Center,_Half;
   CBUFFER_END
   Out vert(In a){
    Out o; o.pos=TransformObjectToHClip(a.vertex.xyz); o.p=a.vertex.xzy;
    o.n=TransformWorldToViewDir(TransformObjectToWorldNormal(a.normal));o.uv=a.uv;o.h=TransformObjectToWorld(a.vertex.xyz).y;return o;
   }
   float person(float2 p,float x,float h,float w){
    float face=1-step(1.,length((p-float2(x,h-.01))/float2(w*.79,.072)));
    float body=step(abs(p.x-x),w)*step(.12,p.y)*step(p.y,h-.07);
    float feet=step(abs(abs(p.x-x)-w*.45),w*.3)*step(.06,p.y)*step(p.y,.12);
    return saturate(face+body+feet);
   }
   half4 frag(Out i):SV_Target {
    int k=(int)(_Kind+.5);
    float3 u=(i.p-_Center.xzy)/max(_Half.xzy,.00001);
    float3 n=normalize(i.n); float2 a=abs(u.xy);
    float f=abs(n.z);
    float L=saturate(.43+.56*dot(n,float3(-.46,.67,.51)));
    float tex=dot(SAMPLE_TEXTURE2D(_Albedo,sampler_Albedo,i.uv).rgb,float3(.30,.58,.12));
    float q=.16+.42*L+.34*sqrt(tex);
    if(k==1) {
     if(u.y>.71)q=.86;
     else if(abs(u.y-.11)<.32)q=.40+.46*sqrt(tex);
     else q=.14+.35*L+.19*step(.72,sin(u.y*46));
    }
    if(k==2 && max(a.x,a.y)>.83)q=.87;
    if(k==3) {
     float2 face=i.p.xy-float2(0,.0488697);
     float2 t=face/float2(.16,.11)+.5;
     if(min(t.x,t.y)<0||max(t.x,t.y)>1||i.p.z<.02) q=.60+.35*L;
     else {
      float people=person(t,.24,.66,.065)+person(t,.42,.46,.05)+person(t,.57,.42,.048)+person(t,.75,.70,.068);
      q=.12+.07*t.y+.69*saturate(people)+.16*step(.88,frac(t.x-.62*t.y+.37));
     }
    }
    if(k==4)q=a.y>.73?.92:q;
    if(k==5)q=length(u.xy)>.83?.91:.12+.70*(1-sqrt(tex));
    if(k==6)q=max(a.x,a.y)>.84?.94:.20+.43*L;
    if(k==7 && abs(u.y+.42)<.10)q=.93;
    if(k==8 && u.y>.54)q=.24+.5*L;
    if(k==9)q=u.x<-.18?.23+.28*L:.57+.41*L;
    if(k==10 && u.y>.66)q=.94;
    if(k==11)q=.12+.54*L+.28*sqrt(tex);
    if(k==12)q=.57+.41*L;
    float angle=atan2(n.y,n.x+.0001)/6.283+.5;
    if(k==14){q=.31+.47*(1-f);angle=.06;}
    if(k==13){clip(frac(i.pos.x*.371+i.pos.y*.131)-.62);q=.28+.32*(1-f);angle=.06;}
    float depth=i.h<-.01?.51+.48*saturate(-i.h*.48):.48*angle;
    return half4(clamp(q,.08,.99),depth,_Id/32.,1);
   }
   ENDHLSL
  }
 }
}


