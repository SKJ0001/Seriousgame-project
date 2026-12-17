Shader "SurfaceV2/Navy" {
 Properties{
  [PerRendererData] _MainTex("Live mask",2D)="black"{}
  _Back("Background",2D)="black"{}
  _Fade("Opacity",Float)=1
  _Atlas("Hangul",2D)="white"{}
  _UpperAtlas("Upper eye vocabulary",2D)="white"{}
  _Marks("Marks",Vector)=(0,0,0,0)
  _Mark5("Last mark",Float)=0
  _First("First four",Vector)=(0,0,0,0)
  _Fifth("Fifth",Float)=0
  _Count("Length",Float)=0
  _Pitch("Cell",Float)=15
  _Phase("Reveal",Float)=1
 }
 SubShader{
  Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Pass{
   Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Atlas,_UpperAtlas,_Back;
   float4 _Loupe;float4 _Letter[32],_Info[32]; // fifth, count, emphasized, visible fraction
   float _SurfaceView;
   float _Fit,_EdgeID,_Layered,_HorizonX;
   float _Fade,_Horizon,_Veil,_Pulse;
   float _BackMix; // 12/17 feedback #5: right-eye background stays the normal lower-eye view while naming
   float4 _First,_Marks;float _Mark5;
   float _Fifth,_Count,_Pitch,_Phase;
   struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
   float hash(float2 x){float3 a=frac(x.xyx*float3(.1031,.1030,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
   float3 readCell(float2 uv){return tex2Dlod(_MainTex,float4(uv,0,0)).rgb;}
   float owner(float2 tc){
    float3 p=readCell(tc);
    if(_Loupe.z>.001){
     float3 z=readCell(_Loupe.xy+(tc-_Loupe.xy)/(1+_Loupe.z));
     if(abs(round(z.b*32)-_Loupe.w)<.1)p=z;
    }
    return abs(round(p.b*32)-_EdgeID)<.1?1:0;
   }
   half4 interiorCore(v2f i){
    float2 px=1./float2(1920,1080);
    float2 pitch=px*float2(_Pitch,1.06*_Pitch);
    float2 g=(i.uv-.5)/pitch;
    float2 cell=floor(g),local=frac(g),uv=.5+(cell+.5)*pitch;
    float3 mid=readCell(i.uv),v=readCell(uv);
    if(round(mid.b*32)==28||round(mid.b*32)==18){
     g*=1.55;cell=floor(g);local=frac(g);v=mid;
    }
    if(_Loupe.z>.001){
     float3 focus=readCell(_Loupe.xy+(uv-_Loupe.xy)/(1+_Loupe.z));
     if(abs(round(focus.b*32)-_Loupe.w)<.1)v=focus;
    }
    float3 paper=float3(.009,.012,.044)+float3(.004,.005,.016)*i.uv.y;
    float3 rose=float3(1,.159,.392);
    int id=(int)round(v.b*32), raw=(int)round(mid.b*32);
    if(_EdgeID>0 && owner(i.uv)<.5){
     float2 d=px*4;
     if(owner(i.uv+d*float2(1,0))+owner(i.uv-d*float2(1,0))+owner(i.uv+d*float2(0,1))+owner(i.uv-d*float2(0,1))>.5)return float4(rose,1);
    }
    // Preserve the silhouettes of the two real meshes. The membrane also crosses the
    // interior once every fourth row, with the inner layer visible in the other cells.
    bool inner=id==27;
    if(inner && _Layered>.5 && fmod(cell.y+128.,4.)==0){id=12;v.r=.49;}
    if(raw==19||raw==20)return float4(raw==19?rose*.77:float3(.65,.73,1),1);
    if(raw==21)paper+=float3(.024,.038,.069)*_Veil;
    if(id==21||id==19||id==20)id=0;
    if(id==0 && uv.y<_Horizon){id=13;v.r=.24+.12*hash(cell.yx*.1);v.g=0;}
    if(id==0)return float4(paper,1);
    float4 row=_Letter[id],info=_Info[id];
    float tone=saturate(v.r),dice=hash(cell+37*id);
    bool under=v.g>.50;
    bool item=id<=12||id==27;
    float veil=under?lerp(.72,.35,saturate(2*v.g-1)):1;
    if(id==13&&_Veil>.1)tone*=.67;
    bool marks=info.y<.1 || info.w<.92*(.5*hash(float2(cell.x,id))+.5*(1-uv.y));
    float index=fmod(cell.x+600+fmod(cell.y+128,3),max(1.,info.y));
    float c=index<.5?row.x:index<1.5?row.y:index<2.5?row.z:index<3.5?row.w:info.x;
    if(marks)c=1+floor(clamp(tone*11.+dice*7.,0.,18.));
    if(id==18||id==28){marks=true;c=4+floor(dice*8.);}
    if(id==27){marks=true;c=5+floor(dice*8.);}
    float size=marks?.71+.37*tone:.94;
    if(id==18||id==28)size=1.12;
    float2 q=(local-.5)/size;
    float angle=marks&&!under?(v.g-.24)*2.2:0;
    float s=sin(angle),co=cos(angle);
    q=mul(float2x2(co,-s,s,co),q);
    float2 slot=float2(fmod(c,16),floor(c/16));
    float2 coord=float2(slot.x+.5+q.x,15-slot.y+.5+q.y)/16;
    float4 glyphUV=float4(coord,0,under?2.28:1.37);
    float ink=id>12&&!marks?tex2Dlod(_UpperAtlas,glyphUV).r:tex2Dlod(_Atlas,glyphUV).r;
    ink=smoothstep(.03,.73,ink)*step(max(abs(q.x),abs(q.y)),.495);
    float intensity=item||id==18||id==17?.17+.87*tone:.035+.41*tone;
    if(id==13)intensity*=.26;
    if(id==15)intensity*=.34;
    if(id==16||id>=22)intensity*=.72;
    if(id==15&&under)intensity=.95;
    if(id==18||id==17||item)intensity=min(1.,intensity*1.46);
    if(id==18 && under)intensity=.92;
    if(under)veil=.92-.38*saturate(2*v.g-1.);
    if((item||id==17||id==18)&&under)paper+=float3(.018,.033,.055);
    if(id==17)intensity=1.;
    if(id==19||id==20)intensity*=veil;
    if(id==14)intensity*=.21;
    if(marks)intensity*=step(dice,.50+.84*tone);
    float3 tint=lerp(float3(.94,.97,1),rose,info.z);
    if(info.z>.1)intensity=.48+.6*tone;
    float3 result=lerp(paper,tint,ink*saturate(intensity)*veil);
    if(_Layered>.5 && id==12)result=lerp(paper,float3(.74,.82,1.),ink*(inner?.55:.83));
    if(id==27)result=lerp(paper,float3(1,1,1),ink);
    if(id==28||id==18)result=lerp(paper+float3(.018,.03,.063),id==28?float3(.54,.77,1):float3(.95,.98,1),ink*(id==18?.99:.92));
    return float4(result,1);
   }
   bool isItem(int id){return (id>=1&&id<=12)||id==27;}
   // Only the salvaged item is drawn as 2D ASCII; everything else shows the normal
   // lower-eye picture captured just before the close-up (_Back).
   half4 interior(v2f i){
    half4 c=interiorCore(i);
    UNITY_BRANCH if(_BackMix<.001) return c;
    float2 px=1./float2(1920,1080);
    float2 pitch=px*float2(_Pitch,1.06*_Pitch);
    float2 g=(i.uv-.5)/pitch;
    float2 uv=.5+(floor(g)+.5)*pitch;
    int id=(int)round(readCell(uv).b*32), raw=(int)round(readCell(i.uv).b*32);
    bool keep=isItem(id)||isItem(raw);
    if(!keep && _EdgeID>0 && owner(i.uv)<.5){
     float2 d=px*4;
     keep=owner(i.uv+d*float2(1,0))+owner(i.uv-d*float2(1,0))+owner(i.uv+d*float2(0,1))+owner(i.uv-d*float2(0,1))>.5;
    }
    if(keep) return c;
    float3 back=tex2Dlod(_Back,float4(i.uv,0,0)).rgb;
    // The oil film's own thickness (mask id 21 around the item) stays visible as a
    // translucent pale layer over the background, on the same cell grid as the letters.
    if(id==21||raw==21)back=lerp(back,float3(.46,.56,.82),.36);
    return half4(lerp(c.rgb,back,_BackMix),1);
   }
   float3 lensImage(v2f i){
    UNITY_BRANCH if(_SurfaceView>.5) return readCell(i.uv);
    return interior(i).rgb;
   }
   // V3Art LensSwap.Blurred spiral, sampling decoded glyphs so their IDs stay intact.
   float3 refocus(v2f i){
    float3 base=lensImage(i);
    float pulse=4.*_Fit*(1.-_Fit);
    UNITY_BRANCH if(pulse<.01) return base;
    float2 radius=float2(.5625,1.)*.045*.16*pulse;
    float3 sum=base;
    const int taps=9;
    [loop] for(int k=1;k<taps;k++){
     float a=k*2.39996;
     v2f q=i;
     q.uv=clamp(i.uv+float2(cos(a),sin(a))*radius*sqrt(k/8.),float2(.5,0.),1.);
     sum+=lensImage(q);
    }
    v2f ghost=i;
    ghost.uv=saturate(i.uv+float2(.035,-.012)*float2(.5625,1.)*.27*pulse);
    return lerp(sum/taps,lensImage(ghost),.18*pulse);
   }
   half4 frag(v2f i):SV_Target{
    // The RawImage only occupies the right eye. Move a convex, bevelled glass rim
    // across this rectangle, with an analytical reflection on the inside.
    float2 p=float2((i.uv.x-.5)*1.778,i.uv.y-.5);
    float d=1.47-length(p-float2(2.40-1.94*_Fit,.15*(1.-_Fit)));
    float a=smoothstep(-.003,.003,d);
    float4 ink=float4(refocus(i),1);
    float rim=1.-smoothstep(.016,.019,d);
    float band=exp(-abs(d-.009)*310.);
    float glint=exp(-abs(d-.064-.13*p.y)*52.)+.33*exp(-abs(d-.086-.13*p.y)*220.);
    ink.rgb=lerp(ink.rgb,float3(.051,.034,.084)+band*float3(.82,.55,.53),rim);
    ink.rgb+=float3(.32,.45,.56)*glint*(1.-smoothstep(.8,1.,_Fit));
    ink.a=a;
    return ink;
   }
   ENDCG
  }
 }
}
