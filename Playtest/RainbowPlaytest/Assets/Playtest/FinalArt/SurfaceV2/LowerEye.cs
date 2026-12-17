using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Rainbow.Playtest.V3Art;

public sealed partial class SurfaceV2 {
 [Serializable] class EarthMap { public RightEyeWords.Pair sea=null; public RightEyeWords.Entry[] entries=null; }
 readonly List<(Renderer r,Material maskMat,Material surface,int n)> lowerParts=new();
 readonly Dictionary<LineRenderer,int> echoIDs=new();
 readonly List<Renderer> waterAndCity=new();
 readonly Dictionary<int,Material> itemInk=new();
 LowerEyeAssets lower;
 MaterialPropertyBlock earthBlock,chosenBlock;
 EarthMap earth;
 string upperChars;
 RightEyeWords.Entry UpperEntry(string key)=>Array.Find(earth.entries,e=>key.StartsWith(e.match,StringComparison.Ordinal));
 static string WorldKey(int id)=>id switch{
  14=>"Raft",15=>"Corpse",16=>"Building",17=>"HandPlayer",22=>"Village",
  23=>"OilBarge",24=>"LampPost",25=>"OilBoom",26=>"Tanker",_=>""
 };
 Color clearBefore;
 readonly Color paperLow=new(.122f,.125f,.251f);
 bool surfaceMode;
 public bool OrdinaryEye=>surfaceMode;
 static Vector4 LinearEye(Color c)=>QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c;
 void PrepareLowerEye(){
  lower=Resources.Load<LowerEyeAssets>("RainbowSurface68/LowerEye");
  if(!lower)throw new InvalidOperationException("Missing RainbowSurface68/LowerEye asset");
  clearBefore=mask.backgroundColor;
  // Share the upper-eye vocabulary with FirstPlay. Preserve the lower-eye optics.
  var words=RightEyeWords.I;
  earth=JsonUtility.FromJson<EarthMap>((words&&words.wordMap?words.wordMap:lower.dictionary).text);
  string[] parts=lower.characters.text.Normalize().Split('|');
  upperChars=" "+parts[0]+parts[1];
  // Supply legacy uniforms per renderer. Do not overwrite the main project's global eye or oil clock.
  MaterialPropertyBlock Block(bool chosen){
   var tex=Own(new Texture2D(32,64,TextureFormat.R8,false,true){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp});
   var data=new byte[32*64];
   void Put(int row,string word){
    word=(word??"").Normalize();
    for(int i=0;i<word.Length;i++){
     int idx=(chosen?letters.text:upperChars).IndexOf(word[i]);
     if(idx<0)throw new InvalidOperationException("Missing monocle glyph: "+word[i]);
     data[32*row+i]=(byte)idx;
    }
    data[32*row+31]=(byte)word.Length;
   }
   if(chosen){for(int j=0;j<36;j++)Put(j+3,Row(j).word);}
   else{Put(1,earth.sea.alien);for(int j=0;j<earth.entries.Length;j++)Put(j+3,earth.entries[j].alien);}
   tex.LoadRawTextureData(data);tex.Apply(false,true);
   var block=new MaterialPropertyBlock();
   block.SetTexture("_TxAtlas",chosen?atlas:lower.font);block.SetTexture("_TxWords",tex);
   block.SetFloat("_TxPoolStart",1+parts[0].Length);block.SetFloat("_TxPoolCount",parts[1].Length);
   block.SetVector("_TxPaper",LinearEye(paperLow));block.SetVector("_TxInk",Color.white);
   block.SetVector("_TxAccent",LinearEye(new Color(.56f,.93f,.83f)));
   block.SetVector("_TxLine",LinearEye(new Color(1,.710f,.380f)));
   block.SetFloat("_TxLineWidth",8f/1080);block.SetFloat("_TxUnknownLine",8f/1080);
   block.SetFloat("_TxSeaVeil",.6f);block.SetFloat("_TxSeeDepth",2.5f);
   foreach(string key in new[]{"_TxSeaY","_TxSeaOn","_TxUnknownFill","_UwOn"})block.SetFloat(key,0);
   return block;
  }
  earthBlock=Block(false);chosenBlock=Block(true);
 }
 Material EarthInk(string key,float size){
  int index=Array.FindIndex(earth.entries,e=>key.StartsWith(e.match,StringComparison.Ordinal));
  var m=Own(new Material(lower.surface));
  m.SetFloat("_WordId",index<0?2:3+index);m.SetFloat("_GlyphSize",size);return m;
 }
 void BindLower(Renderer r,int id){
  Material ink=null;
  if(id<=12){
   if(!itemInk.TryGetValue(id,out ink)){
    ink=EarthInk("",Mathf.Max(.007f,items[id-1].glyphSize*1.55f));
    if(items[id-1].name=="WebbedHand") ink.SetFloat("_Cull",0);
    ink.SetFloat("_Seed",id);itemInk.Add(id,ink);
   }
  }else if(id!=21&&id!=18){
   string key=WorldKey(id);
   float size=Mathf.Clamp(.035f*Mathf.Pow(r.bounds.extents.magnitude,1.5f),.035f,1.4f);
   // 산호초(건물)·고래(기름 바지선)·고래뼈(유조선): 멀리 있으면 글자가 너무 작아 못 읽으므로 거리에 비례해 최소 크기를 둠(화면에서 약 20px 이상)
   if(id==16||id==23||id==26)size=Mathf.Max(size,.0214f*Vector3.Distance(transform.position,r.bounds.center));
   ink=EarthInk(key,size);
   if(id==15) ink.SetFloat("_BodyRelief",1);
  }
  if(id!=18)lowerParts.Add((r,r.sharedMaterial,ink,id));
 }
 void LowerScenery(){
  var sea=transform.Find("Sea");
  var water=EarthInk("",.30f);water.SetFloat("_WordId",1);water.SetFloat("_ZWrite",0);water.renderQueue=3000;
  void Add(MeshFilter source,Material mat){
   var o=Node("LowerSurface",source.transform);o.layer=31;
   var mesh=o.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
   var r=o.AddComponent<MeshRenderer>();r.sharedMaterials=Enumerable.Repeat(mat,mesh.subMeshCount).ToArray();
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.SetPropertyBlock(earthBlock);
   r.enabled=false;waterAndCity.Add(r);
  }
  foreach(var mf in sea.GetComponentsInChildren<MeshFilter>(true)){
   var m=mf.GetComponent<Renderer>().sharedMaterial;
   water.SetFloat("_WaveAmp",m.GetFloat("_WaveAmp"));water.SetFloat("_WaveLen",m.GetFloat("_WaveLen"));
   Add(mf,water);
  }
  var city=Instantiate(lower.city,transform,false);city.name="UnderCity";
  city.transform.localPosition=Vector3.zero;city.transform.localRotation=Quaternion.Euler(0,180,0);
  var cityInk=EarthInk("UnderCity",1.4f);
  foreach(var mf in city.GetComponentsInChildren<MeshFilter>(true)){
   mf.GetComponent<Renderer>().enabled=false;Add(mf,cityInk);
  }
 }
 void UseLowerEye(Beat b){
  // The close inspection, washing and authored story shots keep their original v6.7 mask pipeline.
  surfaceMode=b==Beat.Lens||b==Beat.Rise||b==Beat.Hook||b==Beat.Down||b==Beat.Return||
              b==Beat.Look||b==Beat.Twitch||b==Beat.Recall||b==Beat.Memory;
  grid.SetFloat("_SurfaceView",surfaceMode?1:0);
  mask.backgroundColor=surfaceMode?paperLow:clearBefore;
  foreach(var r in waterAndCity)r.enabled=surfaceMode;
  lowerParts.RemoveAll(p=>!p.r);
  foreach(var p in lowerParts){
   if(!p.surface){p.r.enabled=!surfaceMode;continue;}
   bool named=p.n<=12&&picked[p.n-1]>=0;
   if(surfaceMode&&p.n<=12)p.surface.SetFloat("_WordId",named?3+picked[p.n-1]:2);
   p.r.sharedMaterial=surfaceMode?p.surface:p.maskMat;
   p.r.SetPropertyBlock(surfaceMode?(named?chosenBlock:earthBlock):null);
  }
  SetRibbonEye(surfaceMode);
  foreach(var pair in echoIDs){
   var m=pair.Key.sharedMaterial;
   m.SetFloat("_Id",surfaceMode?0:pair.Value);
   if(surfaceMode)m.SetColor("_Color",pair.Value==20?new Color(.65f,.73f,1):new Color(1,.435f,.659f,.82f));
  }
 }
}
