Shader "RainbowPickup06/Oil" {
 Properties{_Wash("Rinse",Range(0,1))=0 _Seed("Phase",Float)=0 _Seconds("Time",Float)=0}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5"}
  Pass{
   Tags{"LightMode"="SRPDefaultUnlit"}
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Wash,_Seed,_Seconds;
   CBUFFER_END
   struct Attr{float4 vertex:POSITION;float3 normal:NORMAL;float4 anchor:TEXCOORD0;};
   struct Inter{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 normal:TEXCOORD1;float drop:TEXCOORD2;float3 w:TEXCOORD3;};
   // 12/17 feedback: no drips and no wobble. The coat now follows the item (OilCoat.cs),
   // so the vertices are drawn where they are. anchor/drop are kept only for old meshes.
   Inter vert(Attr v){
    Inter o;
    float3 p=v.vertex.xyz;
    o.drop=0;
    o.p=p;
    o.pos=TransformObjectToHClip(p);
    o.normal=TransformWorldToViewDir(TransformObjectToWorldNormal(v.normal));
    o.w=TransformWorldToView(TransformObjectToWorld(p));return o;
   }
   float hash3(float3 p){
    p=frac(p*.1031);p+=dot(p,p.zyx+31.32);return frac((p.x+p.y)*p.z);
   }
   float field(float3 p){
    float3 a=floor(p),b=frac(p);b=b*b*(3-2*b);
    float4 q=float4(hash3(a),hash3(a+float3(1,0,0)),hash3(a+float3(0,1,0)),hash3(a+float3(1,1,0)));
    a.z+=1;
    float4 h=float4(hash3(a),hash3(a+float3(1,0,0)),hash3(a+float3(0,1,0)),hash3(a+float3(1,1,0)));
    q=lerp(q,h,b.z);return lerp(lerp(q.x,q.y,b.x),lerp(q.z,q.w,b.x),b.y);
   }
   half4 frag(Inter i):SV_Target{
    // Blocky like the rest of the PS1 art: the pattern is read on a coarse grid
    // (about 40 texels across the item) and does not flow over time.
    float3 p=(floor(i.p*20)+.5)/20;
    float time=0;
    float3 q=p*float3(2.25,2.25,1.52)+float3(_Seed,1.3*_Seed,time);
    float warp=field(q+float3(1.7,5.9,.7));
    float pool=field(q+warp*1.42);
    float streak=field(q*float3(4.4,4.4,.82)+.88*pool);
    float vein=field(3.45*q+float3(2.9*pool,.8*streak,warp));
    float f=.65*pool+.17*warp+.11*streak+.07*vein;
    float cut=.5-.34*p.z+.05*sin(10*p.x+_Seed+3*_Wash)+.026*sin(22*p.x+p.y*13+6*_Wash)+.10*(streak-.5);
    float delta=clamp(cut,.035,.973)-_Wash;
    clip(delta);
    float3 n=normalize(i.normal),face=normalize(cross(ddy(i.w),ddx(i.w)));
    if(dot(face,n)<0)face=-face;
    float3 v=normalize(-i.w);
    float3 wet=normalize(lerp(n,face,.8)+float3(.18*(streak-.5),.18*(pool-.5),0));
    float fres=1-saturate(dot(wet,v));
    float3 L=normalize(float3(-.57,.72,.53));
    float key=saturate(dot(wet,L));
    float fac=.21+.52*key+.27*saturate(dot(face,L));
    // Interference bands thin out above almost black, tar-like deposits.
    float phase=23*f+1.8*p.z+2.9*fres+_Seed+.16*sin(time*2);
    float3 tint=.5+.5*cos(phase+float3(0,2.094,4.189));
    tint=tint*tint*float3(.92,.75,1.0)+float3(.067,.013,.069);
    tint.b+=.24*tint.g;
    float thickness=f+.105*p.z+.063*streak-.018*i.drop;
    float film=smoothstep(.426,.625,thickness);
    float3 tar=float3(.004,.003,.011)+float3(.012,.009,.019)*fac;
    float3 col=tar+(.021+.67*film)*(.025+tint)*fac;
    col+=.11*tint*pow(fres,2.0);
    float edge=1-smoothstep(.003,.014,abs(thickness-.498));
    col+=edge*(.08+.18*key)*tint;
    float contour=1-smoothstep(.001,.006,abs(thickness-.538));
    col+=contour*float3(.045,.058,.099)*(.15+.85*streak);
    // Hard broken glints and long reflected strips of sky on the wet facets.
    float3 refl=reflect(-v,wet);
    float shine=pow(saturate(dot(refl,L)),19);
    float ribbon=abs(refl.y-.46+.13*(streak-.5)+.09*sin(8*f));
    float glint=(1-smoothstep(.014,.065,ribbon))*smoothstep(-.38,.75,-refl.x);
    float cold=(1-smoothstep(.02,.095,abs(refl.x-.85)))*saturate(refl.z+.17);
    col+=float3(.8,.91,1)*(.26*shine+1.02*smoothstep(.67,.78,shine)+glint*.69+cold*.38);
    col+=float3(.38,.48,.64)*smoothstep(.862,.95,vein)*(.18+key);
    col+=float3(.65,.37,.31)*pow(fres,4)*.59;
    col+=step(.035,_Wash)*(1-smoothstep(.001,.016,delta))*float3(.42,.59,.53);
    // Few colour steps with an ordered dither on 3-pixel blocks, like the game's PSX screen.
    float2 cell=floor(i.pos.xy/3);
    float bayer=frac(dot(cell,float2(.5,.25))+.125*fmod(cell.y,2))-.5;
    col=floor(saturate(col)*7+.5+bayer*.6)/7;
    return half4(col,1);
   }
   ENDHLSL
  }
 }
}
