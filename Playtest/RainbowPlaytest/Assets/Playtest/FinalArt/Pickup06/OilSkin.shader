Shader "RainbowPickup06/Oil" {
 Properties{_Wash("Rinse",Range(0,1))=0 _Seed("Phase",Float)=0 _Seconds("Time",Float)=0 _Sea("Sea oil flipbook 4x4",2D)="gray"{} _SeaScale("Pattern size",Float)=.45}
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
   float _Wash,_Seed,_Seconds,_SeaScale;
   CBUFFER_END
   TEXTURE2D(_Sea);SAMPLER(sampler_Sea);
   struct Attr{float4 vertex:POSITION;float3 normal:NORMAL;float4 anchor:TEXCOORD0;};
   struct Inter{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 normal:TEXCOORD1;float drop:TEXCOORD2;float3 w:TEXCOORD3;float3 on:TEXCOORD4;};
   // 12/17 feedback: no drips and no wobble. The coat now follows the item (OilCoat.cs),
   // so the vertices are drawn where they are. anchor/drop are kept only for old meshes.
   Inter vert(Attr v){
    Inter o;
    float3 p=v.vertex.xyz;
    o.drop=0;o.on=v.normal;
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
   // 12/17 feedback: the film takes the same colours as the sea. It reads the sea's own
   // baked oil sheet (one still frame per item, no flow) projected over the item's shape.
   float3 seaAt(float2 uv){
    float f=floor(fmod(abs(_Seed)*7+3,16));
    float col=fmod(f,4),row=floor(f/4);
    float2 c=frac(uv);
    return SAMPLE_TEXTURE2D_LOD(_Sea,sampler_Sea,float2((col+c.x)/4,1-(row+1-c.y)/4),0).rgb;
   }
   half4 frag(Inter i):SV_Target{
    // Blocky like the rest of the PS1 art: the pattern is read on a coarse grid.
    float3 p=(floor(i.p*20)+.5)/20;
    float3 q=p*float3(2.25,2.25,1.52)+float3(_Seed,1.3*_Seed,0);
    float pool=field(q+field(q+float3(1.7,5.9,.7))*1.42);
    float streak=field(q*float3(4.4,4.4,.82)+.88*pool);
    float cut=.5-.34*p.z+.05*sin(10*p.x+_Seed+3*_Wash)+.026*sin(22*p.x+p.y*13+6*_Wash)+.10*(streak-.5);
    float delta=clamp(cut,.035,.973)-_Wash;
    clip(delta);
    // Triplanar read of the sea sheet in the shell's own space.
    float3 an=abs(normalize(i.on));an=pow(an,4);an/=an.x+an.y+an.z;
    float2 o=float2(.37,.61)*_Seed;
    float3 sea=seaAt(p.yz*_SeaScale+o)*an.x+seaAt(p.xz*_SeaScale+o.yx)*an.y+seaAt(p.xy*_SeaScale+o)*an.z;
    float3 n=normalize(i.normal),face=normalize(cross(ddy(i.w),ddx(i.w)));
    if(dot(face,n)<0)face=-face;
    float3 v=normalize(-i.w);
    float3 wet=normalize(lerp(n,face,.8));
    float3 L=normalize(float3(-.57,.72,.53));
    float key=saturate(dot(wet,L));
    float fres=1-saturate(dot(wet,v));
    // Lit like the sea: mostly its own colour, a little darker on the shaded side.
    float3 col=sea*(.70+.36*key)+.10*sea*pow(fres,2);
    float3 refl=reflect(-v,wet);
    float shine=pow(saturate(dot(refl,L)),19);
    col+=float3(.9,.95,1)*(.18*shine+.55*smoothstep(.67,.78,shine));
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
