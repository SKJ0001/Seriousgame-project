using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Rainbow.Playtest.V3Art;
using UnityEngine.UI;
using Rainbow.Funeral;
using Choice=Rainbow.Funeral.FuneralDisplay.Choice;
using static UnityEngine.Mathf;

[DefaultExecutionOrder(390)]
public sealed partial class SurfaceV2 : MonoBehaviour {
 public enum Beat { Start, Offer, Lens, Rise, Hook, Name, Wash, Land, Down, Return, Look, Twitch, Kick, Take, Recall, Memory, Carry, Sink, Last, Black }
 public FuneralDisplay display;
 public Camera stage,mask;
 public Canvas hud;
 public SurfaceNames panel;
 public RawImage half;
 public Text monologue,hint,tutor;
 [TextArea] public string completionLine="";
 public Image fade;
 public Transform deck,raft,gift,armSource,wet,world;
 public Rainbow.Playtest.V3Art.InspectView.Item[] items;
 public Mesh[] skins;
 public Material navy,depth,stroke,oilSource;
 public Texture2D atlas;
 public TextAsset letters;

 public Beat phase{get;private set;}
 public int item{get;private set;}
 public float elapsed{get;private set;}
 public bool lens{get;private set;}
 public int facing{get;private set;}
 public int memories{get;private set;}
 public float reading{get;private set;}
 public int candidate=-1;
 public int[] picked=Enumerable.Repeat(-1,12).ToArray();
 public bool[] remembered=new bool[12];
 public event Action<Choice,string> Named,Recalled;
 public event Action<Choice> Placed;
 public event Action<Beat> Changed;
 public Transform Body=>display.transform;
 public Transform Pose(int i)=>display.views[i].holder.transform.Find("Pose");
 public Choice Row(int i)=>display.Data.choices[i];
 public string Story(int i)=>Row(i).monologue;
 public Vector3 Wrist=>Row(30).wrist;
 public Transform Held;
 public Vector3 Target=>Held.TransformPoint(items[item].center);
 Material grid,oil;
 RenderTexture map;
 readonly List<UnityEngine.Object> owned=new();
 Vector4[] code=new Vector4[32],info=new Vector4[32];
 Transform[] arms=new Transform[10];
 Vector3 home=new(0,.15f,.24f), eye=new(0,1.03f,-.95f);
 Vector3[] star=new Vector3[241];
 float lensClock,yaw,time,sweep,slide,bow,turn,tilt;
 bool turned,crossed,practiced,dragging;
 Vector2 previous;
 Vector3[] original;
 Mesh sac;
 Transform baby;
 Vector3 peak;
 GameObject clean,skin,ink;
 LineRenderer arc,ripple,hook,cord,thread,rope,glint,drop;
 LineRenderer[] leads=new LineRenderer[12];
 LineRenderer[] spray=new LineRenderer[12];
 readonly Dictionary<LineRenderer,LineRenderer> echoes=new();
 static float E(float x)=>SmoothStep(0,1,Clamp01(x));
 static Vector3 V(float x,float y,float z)=>new(x,y,z);
 static Vector3 Wave(float t)=>V(Cos(t),0,Sin(t));
 static GameObject Node(string name,Transform parent){var o=new GameObject(name);o.transform.SetParent(parent,false);return o;}
 T Own<T>(T obj) where T:UnityEngine.Object {owned.Add(obj);return obj;}
 void OnDestroy(){if(map)map.Release();foreach(var o in owned)if(o){if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}}
 // Match the lighting of the approved preview while this scene owns the view.
 static readonly int AmbientID=Shader.PropertyToID("_VNTGAmbientColor");
 Color ambientBefore,ambientForScene;
 bool ownsAmbient;
 void OnEnable(){
  ambientBefore=Shader.GetGlobalColor(AmbientID);
  ownsAmbient=ambientBefore.maxColorComponent<=.0001f;
  if(!ownsAmbient)return;
  ambientForScene=RenderSettings.ambientLight;
  Shader.SetGlobalColor(AmbientID,ambientForScene);
 }
 void OnDisable(){
  if(ownsAmbient&&Shader.GetGlobalColor(AmbientID)==ambientForScene)
   Shader.SetGlobalColor(AmbientID,ambientBefore);
  ownsAmbient=false;
 }
 void Start()=>Init();
 void Word(int n,string s){
  int Id(int j)=>letters.text.IndexOf(s[j%s.Length]);
  code[n]=new Vector4(Id(0),Id(1),Id(2),Id(3));
  info[n]=new Vector4(Id(4),s.Length,0,1);
  if(code[n].x<0||code[n].y<0||code[n].z<0||code[n].w<0||info[n].x<0)throw new Exception(s);
 }
 void Project(MeshFilter r,int n,int k=0){
  var o=Node("Glyphs",r.transform);o.layer=31;
  var m=Own(new Material(depth));var mesh=r.sharedMesh;
  m.SetFloat("_Id",n);m.SetFloat("_Kind",k);m.SetVector("_Center",mesh.bounds.center);m.SetVector("_Half",mesh.bounds.extents);
  var src=r.GetComponent<Renderer>().sharedMaterial;
  if(src.HasProperty("_MainTex"))m.SetTexture("_Albedo",src.GetTexture("_MainTex"));
  if(k==13){m.renderQueue=2730;m.SetFloat("_ZWrite",0);}
  if(n==21){m.renderQueue=1990;m.SetFloat("_ZWrite",0);}
  o.AddComponent<MeshFilter>().sharedMesh=mesh;
  var rend=o.AddComponent<MeshRenderer>();rend.sharedMaterial=m;rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  BindLower(rend,n);
 }
 void Cast(Transform t,int id,int k=0){
  foreach(var r in t.GetComponentsInChildren<MeshFilter>(true))if(r.gameObject.layer!=31)Project(r,id,r.name.Contains("EggBaby_Sac")?13:k);
 }
 LineRenderer Line(string name,Transform parent,float w,Color c,int id=19){
  LineRenderer Add(int layer,int n){
   var o=Node(name,parent);o.layer=layer;var l=o.AddComponent<LineRenderer>();
   var m=Own(new Material(stroke));m.SetFloat("_Id",n);m.SetColor("_Color",c);l.sharedMaterial=m;
   l.numCapVertices=4;l.numCornerVertices=4;l.widthMultiplier=w*(n>0?1.24f:1);l.positionCount=0;l.useWorldSpace=false;
   l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return l;
  }
  var l=Add(0,0);echoes[l]=Add(31,id);echoIDs.Add(echoes[l],id);return l;
 }
 void Path(LineRenderer l,int n,Func<float,Vector3> point){
  var e=echoes[l];l.positionCount=e.positionCount=n;
  for(int j=0;j<n;j++){var p=point(j/(float)Max(1,n-1));l.SetPosition(j,p);e.SetPosition(j,p);}
 }
 void Hide(LineRenderer l){l.positionCount=echoes[l].positionCount=0;}
 public void Init(){
  if(grid)return;
  PrepareLowerEye();
  display.ResetDisplay();Body.localPosition=home;
  grid=Own(new Material(navy));oil=Own(new Material(oilSource));grid.SetTexture("_Atlas",atlas);
  map=Own(new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){antiAliasing=1,filterMode=FilterMode.Point});map.Create();
  mask.targetTexture=map;half.texture=map;half.material=grid;
  stage.enabled=hud.enabled=true;stage.aspect=mask.aspect=16f/9;
  panel.Picked+=(i,w)=>candidate=i;panel.Stored+=w=>Confirm();
  Word(13,"무지개");Word(14,"등뼈");Word(15,"빈사람");Word(16,"바위");Word(17,"손");Word(22,"마을");Word(23,"고래");Word(24,"해초대");Word(25,"미역띠");Word(26,"고래뼈");
  Cast(raft,14);Cast(Body.Find("Corpse"),15);Cast(gift,17);
  foreach(Transform t in world)Cast(t,t.name.StartsWith("Village")?22:t.name.Contains("Boom")?25:t.name=="Tanker"?26:t.name.Contains("Oil")?23:t.name.Contains("Lamp")?24:16);
  for(int i=0;i<36;i++){
   var v=display.views[i];v.loop.gameObject.SetActive(false);
   Cast(Pose(i),i/3+1,i/3+1);
   foreach(Transform t in v.holder.transform)if(t.name.StartsWith("Fold")||t.name=="Tuck")Cast(t,15);
  }
  for(int i=0;i<arms.Length;i++){
   var t=arms[i]=Instantiate(armSource,transform,false);Cast(t,18);t.gameObject.SetActive(false);
  }
  MakeDeep();
  LowerScenery();
  var pink=new Color(1,.435f,.659f,.82f);
  thread=Line("Star",Body,.0039f,pink);
  cord=Line("Umbilical",Body,.009f,new Color(.74f,.32f,.38f));
  rope=Line("BottleLashing",display.views[2].holder.transform,.0034f,new Color(.41f,.31f,.26f),20);
  arc=Line("Path",transform,.003f,new Color(1,1,1,.75f));
  glint=Line("Focus",transform,.003f,Color.white);
  ripple=Line("Wake",transform,.006f,new Color(1,1,1,.68f),20);
  hook=Line("Hook",transform,.006f,new Color(.45f,.34f,.34f),20);
  drop=Line("Line",transform,.002f,new Color(.84f,.81f,.75f),20);
  for(int i=0;i<spray.Length;i++)spray[i]=Line("Droplet",transform,.009f,Color.white,20);
  for(int i=0;i<12;i++)leads[i]=Line("Tie"+i,Body,.0027f,pink);
  BuildOffering();PrepareMotion();Tie();Set(Beat.Start);
 }
 void Tie(){
  var neck=Pose(2).localPosition+Pose(2).localRotation*Vector3.forward*.058f;
  var end=Wrist+V(0,-.014f,-.012f);
  Vector3 Collar(float u)=>neck+Pose(2).localRotation*V(.018f*Cos(u*PI*4),.018f*Sin(u*PI*4),.007f*u);
  Vector3 Loop(float u)=>end+V(-.051f*Cos(PI*4*u),.034f*Sin(PI*4*u),.009f*u);
  Path(rope,161,t=>t<.3f?Collar(t/.3f):t<.7f?Vector3.Lerp(Collar(1),Loop(.5f), (t-.3f)/.4f)+Vector3.up*(.039f*Sin(PI*(t-.3f)/.4f)):Loop(.5f+(t-.7f)/.3f));
  Path(cord,101,u=>V(-.445f+.058f*Cos(u*PI*2),.291f-.025f*Cos(u*PI*2)-.021f*Abs(Sin(u*PI*2)),.086f*Sin(u*PI*2)));
  for(int j=0;j<241;j++){
   int i=Min(4,j/48);float f=(j-i*48)/48f;
   Vector3 Tip(int k)=>V(.61f*Cos(PI*(.5f+.8f*k)),.39f,.277f*Sin(PI*(.5f+.8f*k)));
   float s=Sin(f*PI);
   star[j]=Vector3.Lerp(Tip(i),Tip(i+1),f)+V(.009f*s,.003f*i-.027f*s,.013f*s);
  }
 }
 void Set(Beat b){
  elapsed=0;phase=b;
  if(b==Beat.Rise)Spawn();
  if(b==Beat.Name){slide=turn=tilt=0;candidate=-1;if(!Hosted)UpdateNames();}
  UseLowerEye(b);
  if(b==Beat.Kick)StartKick();
  if(b==Beat.Recall&&memories==0)display.views[picked[11]].holder.SetActive(false);
  Changed?.Invoke(b);Sample();
 }
 void Spawn(){
  var s=items[item];turn=tilt=slide=0;crossed=false;
  Held=Node("Catch"+item,transform).transform;
  Held.localScale=Vector3.one*(Row(item*3).scale*Body.lossyScale.x);
  clean=Instantiate(s.prefab,Held,false);
  ink=Instantiate(s.prefab,Held,false);
  foreach(var r in ink.GetComponentsInChildren<MeshFilter>()){r.GetComponent<Renderer>().enabled=false;Project(r,item+1,r.name.Contains("EggBaby_Sac")?13:item+1);}
  skin=Node("Iridescence",Held);skin.transform.localPosition=s.center;skin.transform.localScale=Vector3.one*s.radius*1.02f;
  edges=skins[item].triangles;hull=skins[item].vertices;
  skin.AddComponent<MeshFilter>().sharedMesh=skins[item];skin.AddComponent<MeshRenderer>().sharedMaterial=oil;
  Cast(skin.transform,21);oil.SetFloat("_Seed",.73f*item);info[item+1]=Vector4.zero;
  peak=Quaternion.Euler(0,yaw,0)*V(.70f,.068f,1.94f);
 }
 void UpdateNames(){
  if(panel.IsOpen)panel.Close();
  if(!lens||phase!=Beat.Name)return;
  panel.Open(new[]{Row(item*3).word,Row(item*3+1).word,Row(item*3+2).word});
  if(candidate>=0)panel.Select(candidate);
 }
 public void Space(){
  if(phase<Beat.Lens||phase==Beat.Black||phase==Beat.Last&&elapsed>=3.45f)return;lens=!lens;
  if(!Hosted&&phase==Beat.Name)UpdateNames();Sample();
 }
 public void Turn(int step){
  if((phase!=Beat.Lens&&phase!=Beat.Rise)||bow>.01f)return;
  facing=(facing+step+8)%8;yaw=facing*45;turned=true;Sample();
 }
 public void Drag(Vector2 delta){
  if(phase!=Beat.Name)return;
  slide=Clamp(slide+delta.x,-.19f,.079f);turn+=delta.x*390;tilt=Clamp(tilt-delta.y*260,-82,82);
  if(Abs(slide)>.07f)crossed=true;
  Sample();
 }
 public void Confirm(){
  if(phase!=Beat.Name||!lens||candidate<0||candidate>2)return;
  if(panel.IsOpen)panel.Close();
  int n=picked[item]=3*item+candidate;
  reading=Max(4.3f,1.6f+.101f*Story(n).Length);
  Word(item+1,Row(n).word);
  Named?.Invoke(Row(n),Story(n));Set(Beat.Wash);
 }
 int memory;
 public Vector3 Anchor(int i)=>i==11?Body.TransformPoint(V(-.387f,.266f,0)):i==10?Body.TransformPoint(Wrist+V(0,.022f,.065f)):Pose(picked[i]).TransformPoint(items[i].center);
 public int Pick(Vector2 uv){
  int best=-1;float dmin=999;
  for(int i=0;i<12;i++){
   var a=stage.WorldToViewportPoint(Anchor(i));float d=Vector2.Scale((Vector2)a-uv,new Vector2(1920,1080)).magnitude;
   if(d<dmin&&d<=(i==11?46:35)){dmin=d;best=i;}
  }
  if(best>=0)return best;
  if(Enumerable.Range(0,cord.positionCount).Any(i=>Vector2.Scale((Vector2)stage.WorldToViewportPoint(Body.TransformPoint(cord.GetPosition(i)))-uv,new Vector2(1920,1080)).magnitude<15))return 11;
  var c=display.Pick(stage.ViewportPointToRay(uv));return c==null?-1:display.IndexOf(c.id)/3;
 }
 public void Click(Vector2 uv){
  if(phase==Beat.Rise&&elapsed>=2&&bow==0&&sweep==0){
   var pt=stage.WorldToViewportPoint(Target);
   if(pt.z>0&&Vector2.Scale((Vector2)pt-uv,new Vector2(1.78f,1)).magnitude<.104f)Set(Beat.Hook);
  }else if(phase==Beat.Wash&&elapsed>.36f){elapsed=reading;Tick(0);}
  else if(phase==Beat.Recall){
   int m=Pick(uv);if(m<0||remembered[m])return;
   memory=m;memories++;remembered[m]=true;Recalled?.Invoke(Row(picked[m]),Story(picked[m]));Set(Beat.Memory);
  }
 }
 public void W(){
  if(phase==Beat.Twitch)Set(Beat.Kick);
  else if(phase==Beat.Rise||phase==Beat.Lens){sweep=1;if(item==1)practiced=true;}
 }
 public void S(){
  if(phase==Beat.Down)Set(Beat.Return);
  else if(phase==Beat.Rise||phase==Beat.Lens)sweep=0;
 }
 public void Tick(float dt){
  fit=MoveTowards(fit,lens?1:0,dt/.36f);
  elapsed+=dt;time+=dt;if(phase==Beat.Lens&&lens)lensClock+=dt;
  if(phase==Beat.Rise||phase==Beat.Lens)bow=MoveTowards(bow,sweep,dt*1.8f);
  Sample();
  switch(phase){
   case Beat.Start:if(elapsed>=2.6f)Set(Beat.Offer);break;
   case Beat.Offer:if(elapsed>=4.9f)Set(Beat.Lens);break;
   case Beat.Lens:if(lens&&turned&&lensClock>=2.8f&&bow==0)Set(Beat.Rise);break;
   case Beat.Hook:if(elapsed>=1.6f)Set(Beat.Name);break;
   case Beat.Wash:if(elapsed>=reading)Set(Beat.Land);break;
   case Beat.Land:if(elapsed>=2.6f){
    display.Place(Row(picked[item]).id);Held.gameObject.SetActive(false);if(Application.isPlaying)Destroy(Held.gameObject);
    Placed?.Invoke(Row(picked[item]));Set(Beat.Down);
   }break;
   case Beat.Return:if(elapsed>=.85f){if(item==11)Set(Beat.Twitch);else if(Hosted)Set(Beat.Look);else{item++;Set(Beat.Rise);}}break;
   case Beat.Kick:if(elapsed>=4.3f)Set(Beat.Take);break;
   case Beat.Take:if(elapsed>=4.2f)Set(Beat.Recall);break;
   case Beat.Memory:if(elapsed>=3.3f)Set(memories==12?Beat.Carry:Beat.Recall);break;
   case Beat.Carry:if(elapsed>=5)Set(Beat.Sink);break;
   case Beat.Sink:if(elapsed>=7.6f)Set(Beat.Last);break;
   case Beat.Last:if(elapsed>=7)Set(Beat.Black);break;
  }
 }

 void Wake(Vector3 p,float u){
  if(u<=0||u>=1)return;
  p.y=.011f;
  Path(ripple,61,t=>p+Wave(t*PI*1.72f+u*.52f)*(.052f+.43f*u+.016f*Sin(34*t)));
  for(int i=0;i<12;i++){
   var dir=Wave(i*2.4f);
   var pt=p+dir*(.07f+u*(.15f+i*.026f))+Vector3.up*(Sin(PI*u)*(.068f+.033f*(i%5)));
   Path(spray[i],2,t=>pt+t*.036f*(dir+Vector3.up*(1-u*2)));
  }
 }
 public float landingError;
 public Vector4 LensRow(int i)=>code[i+1];
 public Vector4 LensInfo(int i)=>info[i+1];
 void Catch(float e){
  var b=phase;var s=items[item];var cam=stage.transform;
  float w=b==Beat.Wash?e/reading:b==Beat.Land?1:0;
  float fly=b==Beat.Land?E((e-.92f)/1.54f):0;
  float pull=b==Beat.Rise?0:b==Beat.Hook?E((e-.38f)/1.22f):1;
  float lift=b==Beat.Rise?E(e/2.25f):1;
  float r=s.radius*Row(item*3).scale*Body.lossyScale.x;
  float zoom=Tan(stage.fieldOfView*Deg2Rad*.5f);
  Vector3 start=peak+Vector3.up*((lift-1)*1.09f+.016f*Sin(time*2.3f));
  float arrange=E(w*9f);float centerY=.5f+.166f*arrange+.007f*Sin(time*2);
  var center=stage.ViewportToWorldPoint(V(.5f+slide*(1-E(w*3)),centerY,r/(zoom*Lerp(.56f,.463f,arrange))));
  Vector3 pos=Vector3.Lerp(start,center,pull)+Vector3.up*.42f*Sin(PI*pull);
  Quaternion rot=cam.rotation*Quaternion.Euler(tilt+Sin(time*2)*3,turn+Cos(time*1.6f)*5,0)*Quaternion.Euler(s.restEuler);
  if(Hosted)rot=cam.rotation*inspectionPose;
  if(b==Beat.Rise||b==Beat.Hook)rot=Quaternion.Slerp(Quaternion.Euler(23+9*Sin(time),yaw,62)*Quaternion.Euler(s.restEuler),rot,pull);
  if(b==Beat.Hook){
   var handle=stage.ViewportToWorldPoint(V(.78f,1.13f,.7f));var end=Vector3.Lerp(handle,pos,E(e/.4f));
   Path(drop,32,t=>Vector3.Lerp(handle,end,t)-Vector3.up*.073f*Sin(t*PI));
   Path(hook,28,t=>end+cam.right*(.044f*Cos(t*4.4f))+cam.up*(.052f*Sin(-t*4.4f)));
   Wake(peak,(e-.3f)/.84f);
  }
  if(b==Beat.Rise)Wake(peak,(e-1.85f)/.87f);
  float grow=item==10?E((e-1.88f)/.64f):1;
  if(b==Beat.Land){
   var p=Pose(picked[item]);var dest=p.TransformPoint(s.center);
   float blend=item==10?E((e-.92f)/.96f):fly;
   var end=item==10?Body.TransformPoint(Wrist)+(dest-Body.TransformPoint(Wrist))*grow:dest;

   pos=Vector3.Lerp(pos,end,blend)+cam.up*.058f*Sin(blend*PI);
   rot=Quaternion.Slerp(rot,p.rotation,blend);
   if(item==10)Held.localScale=p.lossyScale*Max(.025f,1-blend+grow);
   if(e>.85f&&blend<.99f)Path(arc,49,t=>Vector3.Lerp(pos,dest,t)+cam.up*.038f*Sin(t*PI));
   if(e>=2.59f)landingError=Vector3.Distance(pos,dest);
  }
  Held.SetPositionAndRotation(pos-rot*Vector3.Scale(s.center,Held.lossyScale),rot);
  float rinse=E((w-.04f)/.85f);oil.SetFloat("_Wash",rinse);oil.SetFloat("_Seconds",time);
  clean.SetActive(rinse>.0001f);skin.SetActive(rinse<.9999f&&(b!=Beat.Rise||pos.y+r>=0));
  info[item+1].w=Hosted&&preview&&b==Beat.Name?1:E(w*1.26f);
  if(b==Beat.Rise)info[item+1].z=1;
  if(b==Beat.Rise&&lift>.97f||b==Beat.Hook||b==Beat.Land){
   info[item+1].z=1;
   if(b==Beat.Rise||b==Beat.Hook&&pull<.45f){Outline64();grid.SetFloat("_EdgeID",item+1);}
   else if(b==Beat.Land)Focus(pos,r*1.05f);
  }
 }
 void Focus(Vector3 pos,float r){
  echoes[glint].enabled=true;glint.widthMultiplier=.006f;
  var c=stage.transform;
  Path(glint,61,t=>pos+r*(c.right*Cos(.29f+t*PI*1.81f)+c.up*Sin(.29f+t*PI*1.81f)));
 }
 void Ritual(float e){
  var b=phase;
  if(b==Beat.Twitch)Body.localPosition=home+V(.005f,.024f,0)*Pow(Abs(Sin(6*e)),9);
  if(b==Beat.Kick||b==Beat.Take){
   Flutter(e);if(b==Beat.Take)Take64(e);
  }
  if(b>=Beat.Recall&&b<=Beat.Sink){
   float progress=memories-(b==Beat.Memory?1-E(e/1.55f):0);
   int count=RoundToInt(240*progress/12f);
   Path(thread,count+1,t=>star[RoundToInt(t*count)]);
   for(int i=0;i<12;i++)if(remembered[i]){
    var a=Body.InverseTransformPoint(Anchor(i));a.y+=i==11?.004f:.026f;
    var dest=star.OrderBy(x=>Vector2.Distance(new Vector2(x.x,x.z),new Vector2(a.x,a.z))).First();
    if(i==11)dest=star[48];
    float u=b==Beat.Memory&&memory==i?E(e/1.25f):1;
    Path(leads[i],42,t=>Vector3.Lerp(a,dest,t*u)+V(0,.019f,.006f)*Sin(t*u*PI));
   }
  }
  if(b==Beat.Carry||b==Beat.Sink)Carry64(b,e);
 }
 public void Sample(){
  var b=phase;float e=elapsed;
  Hide(arc);Hide(glint);Hide(ripple);Hide(drop);Hide(hook);foreach(var l in spray)Hide(l);
  foreach(var t in arms)t.gameObject.SetActive(false);
  if(b!=Beat.Carry&&b!=Beat.Sink)foreach(var h in deep)h.gameObject.SetActive(false);
  for(int i=1;i<=12;i++)info[i].z=0;
  deck.localRotation=Quaternion.Euler(0,yaw,0);
  Body.localPosition=home;Body.localRotation=Quaternion.identity;
  Body.gameObject.SetActive(b<Beat.Last);wet.gameObject.SetActive(b>=Beat.Last);
  cord.enabled=echoes[cord].enabled=b>=Beat.Down&&item==11||b==Beat.Land&&item==11&&e>1.99f;
  gift.gameObject.SetActive(b<=Beat.Lens);
  if(b<=Beat.Lens)Offer66(e);
  Ritual(e);
  float top=b switch{Beat.Offer=>E(e/1.1f)*(1-E((e-2.45f)/1.28f)),Beat.Land=>E(e/.92f),Beat.Down=>1,Beat.Return=>1-E(e/.85f),Beat.Kick=>E(e/.85f),Beat.Take=>1,Beat.Recall=>1,Beat.Memory=>1,Beat.Carry=>1-E(e/2),_=>E(bow)};
  float close=b==Beat.Kick?E((e-.08f)/1.06f):b==Beat.Take?1-E(e/1.31f):0;
  cord.widthMultiplier=Lerp(.009f,.0036f,close);
  echoes[cord].widthMultiplier=cord.widthMultiplier*1.13f;
  float follow=b==Beat.Sink?E(e/2.7f):b==Beat.Last?1-E(e/1.4f):0;
  float carry=b==Beat.Carry?E(e/2.35f):b==Beat.Sink?1:b==Beat.Last?1-E(e/1.5f):0;
  float sink=b==Beat.Sink?E((e-2.52f)/4.9f):b==Beat.Last?1-E(e/1.54f):0;
  float pitch=12+carry*24-20*follow+sink*38+(b==Beat.Last?6*E(e/1.65f):0);
  var basePos=deck.TransformPoint(eye+V(0,.64f,-.61f)*carry+V(0,-.22f,1.73f)*follow);
  var overhead=deck.TransformPoint(home+V(0,4.9f,0));
  var tr=stage.transform;
  var cameraPos=Vector3.Lerp(basePos,overhead,top);
  var angle=Atan2(cameraPos.y-.33f,Max(.001f,1.19f*(1-top)))*Rad2Deg;
  angle=Lerp(pitch,angle,1-Pow(1-top,4));
  tr.SetPositionAndRotation(cameraPos,deck.rotation*Quaternion.Euler(angle,0,0));
  stage.fieldOfView=Lerp(56,14.8f,top);
  Dolly64(b,e,close);
  if(Hosted&&(b==Beat.Down||b==Beat.Recall))tr.position+=tr.right*ObservationPan;
  if(b==Beat.Sink||b==Beat.Last){
   float followBody=b==Beat.Last?1-E(e/1.4f):E((e-2.15f)/2.05f);
   var subject=b==Beat.Last?deck.TransformPoint(home+V(.75f,-1.91f,1.92f)):Body.position;
   var view=deck.InverseTransformVector(subject-tr.position);view.x=0;
   if(view.sqrMagnitude>.001f)tr.rotation=Quaternion.Slerp(tr.rotation,deck.rotation*Quaternion.LookRotation(view,Vector3.up),followBody);
   stage.fieldOfView=Lerp(stage.fieldOfView,42,followBody);
  }
  mask.fieldOfView=stage.fieldOfView;mask.transform.SetPositionAndRotation(tr.position,tr.rotation);
  mask.enabled=half.enabled=(lens||fit>0)&&b!=Beat.Black;
  grid.SetFloat("_Fit",E(fit)*(b==Beat.Last?1-E((e-3.45f)/.50f):1));grid.SetFloat("_EdgeID",0);
  grid.SetFloat("_Layered",b==Beat.Kick||b==Beat.Take?1:0);
  if(b>=Beat.Rise&&b<=Beat.Hook)echoes[glint].enabled=false;
  if(b>=Beat.Rise&&b<=Beat.Land)Catch(e);
  if(b==Beat.Down){
   info[item+1].z=1;Focus(Pose(picked[item]).TransformPoint(items[item].center),items[item].radius*Pose(picked[item]).lossyScale.x*1.03f);
  }
  if(b==Beat.Recall&&Application.isPlaying){int mark=Pick(stage.ScreenToViewportPoint(RbInput.Mouse));if(mark>=0&&!remembered[mark]){info[mark+1].z=1;Focus(Anchor(mark),mark==11?.052f:.079f);}}
  if(b==Beat.Memory){info[memory+1].z=1;if(memory!=11)Focus(Anchor(memory),.083f);}
  var focus=b==Beat.Lens?gift.position:b==Beat.Rise?Target:Vector3.zero;
  var point=stage.WorldToViewportPoint(focus);
  float power=b==Beat.Lens?1.85f:b==Beat.Rise?1.6f*(1-E((e-1.6f)/.54f)):0;
  grid.SetVector("_Loupe",new Vector4(point.x,point.y,point.z>0?power:0,b==Beat.Lens?17:item+1));
  grid.SetVectorArray("_Letter",code);grid.SetVectorArray("_Info",info);
  grid.SetFloat("_Horizon",.5f+Tan(Min(89,angle)*Deg2Rad)*.5f/Tan(stage.fieldOfView*Deg2Rad*.5f));
  grid.SetFloat("_Pitch",b==Beat.Name||b==Beat.Wash?16:close>.7f?15:top>.85f?12:b==Beat.Rise||b==Beat.Lens?11:14);
  grid.SetFloat("_Veil",b>=Beat.Hook&&b<=Beat.Wash?1:0);
  UI(e);
 }
 void UI(float e){
  var b=phase;
  hint.transform.parent.gameObject.SetActive(!Hosted&&b>=Beat.Lens&&b<Beat.Last);
  hint.text=lens?"Space   렌즈 빼기":"Space   렌즈 끼기";
  string tip="";
  if(b>=Beat.Last)hint.text="";
  if(b==Beat.Lens)tip=!lens?"Space   렌즈를 끼세요.":!turned?"A / D   좌우를 둘러보세요.":"";
  if(item==0&&b==Beat.Rise)tip=stage.WorldToViewportPoint(Target).z<=0||Abs(stage.WorldToViewportPoint(Target).x-.5f)>.48f?"A / D   물건이 떠오른 곳으로 돌아오세요.":e>1.96f?"클릭   떠오른 물건을 건지세요.":"";
  if(item==0&&b==Beat.Name)tip=!lens?"렌즈를 껴야 이름을 붙일 수 있습니다.":!crossed?"드래그   물건을 양쪽 눈 사이로 옮겨 보세요.":candidate<0?"1 / 2 / 3   이름을 고르세요.":"[ 명명하기 ] 를 눌러 주세요.";
  if(b==Beat.Down&&item==0)tip="S   고개를 드세요.";
  if(b==Beat.Rise&&item==1)tip=!practiced?"W   빈사람을 내려다보세요.":sweep>0?"S   고개를 드세요.":"";
  
  
  
  if(item==0&&sweep==1&&b==Beat.Rise)tip="S   고개를 드세요.";
  tutor.transform.parent.gameObject.SetActive(!Hosted&&tip!="");tutor.text=tip;
  string story=b switch{Beat.Start=>"일을 시작하자.",Beat.Recall=>memories==0&&e<1.45f?completionLine:"",Beat.Wash=>Story(picked[item]),Beat.Twitch=>"시체가 꿈틀거린다.",Beat.Memory=>Row(picked[memory]).word+"   ·   "+Story(picked[memory]),Beat.Last=>e>1.18f&&e<3.96f?"무지개 아래에서 편히 잠들길...":"",_=>""};
  if(b==Beat.Memory&&memory==11){
   cord.widthMultiplier=.011f+.0014f*Sin(e*7);
   echoes[cord].widthMultiplier=cord.widthMultiplier;
  }
  if(b==Beat.Name&&panel.IsOpen){
   var group=panel.transform.Find("NamePanel").GetComponent<CanvasGroup>();
   group.alpha=E((fit-.59f)/.41f);
  }
  var box=(RectTransform)monologue.transform.parent;box.gameObject.SetActive(story!="");monologue.text=story;
  box.anchorMin=box.anchorMax=new Vector2(.5f,b==Beat.Wash?.296f:b==Beat.Memory?MemoryHeight():.5f);box.anchoredPosition=Vector2.zero;
  if(!dialogue)dialogue=box.GetComponent<CanvasGroup>()??box.gameObject.AddComponent<CanvasGroup>();
  dialogue.alpha=b==Beat.Wash?E((e-.24f)/.22f):b==Beat.Memory?E(e/.18f):1;
  box.sizeDelta=new Vector2(story.Length>26?1280:Max(570,story.Length*40+120),story.Length>26?155:112);
  fade.color=new Color(0,0,0,b==Beat.Black?1:b==Beat.Last?E((e-6.18f)/.82f):0);
 }
 void Update(){
  if(Hosted)return;
  if(RbInput.Down(KeyCode.Space))Space();
  if(RbInput.Down(KeyCode.A))Turn(-1);
  if(RbInput.Down(KeyCode.D))Turn(1);
  if(RbInput.Down(KeyCode.W))W();
  if(RbInput.Down(KeyCode.S))S();
  var pos=RbInput.Mouse;
  if(RbInput.Click){
   dragging=phase==Beat.Name&&!panel.Contains(pos);
   if(!dragging&&!panel.Contains(pos))Click(stage.ScreenToViewportPoint(pos));
   previous=pos;
  }
 #if ENABLE_INPUT_SYSTEM
  bool held=UnityEngine.InputSystem.Mouse.current?.leftButton.isPressed==true;
 #else
  bool held=Input.GetMouseButton(0);
 #endif
  if(!held)dragging=false;
  if(dragging){Drag((pos-previous)/Screen.width);previous=pos;}
  Tick(Time.deltaTime);
 }

 // v6.4. Geometry lives in the same coordinate frame as the authored hand and collar.
 CanvasGroup dialogue;
 float MemoryHeight(){
  var a=stage.WorldToViewportPoint(Anchor(memory));
  if(Abs(a.x-.5f)>.4f||Abs(a.y-.5f)>.195f)return .5f;
  return a.y>.5f?.34f:.66f;
 }
 float fit;
 public float LensFit=>fit;
 Mesh innerMesh;
 Vector3[] infantRest,infantPose,membranePose;
 int toe,push,toeLeft;
 public float KickAmount{get;private set;}
 public float ContactGap=>Vector3.Distance(baby.TransformPoint(infantPose[toe]),baby.TransformPoint(membranePose[push]));
 public Vector3 Impact=>baby.TransformPoint(membranePose[push]);
 Mesh[] palms=new Mesh[10]; Vector3[] reachRest;
 Vector3[][] bent=new Vector3[10][];
 Vector3[] seats=new Vector3[10];
 public float MaxSupportGap{get;private set;}
 public float GrabGap{get;private set;}
 void PrepareMotion(){
  // Anchor every palm to an actual shroud vertex instead of using a rectangle.
  var cloth=Body.Find("Corpse").GetComponent<MeshFilter>().sharedMesh.vertices;
  reachRest=armSource.GetComponent<MeshFilter>().sharedMesh.vertices;
  for(int j=0;j<10;j++){
   float x=-.69f+.35f*(j%5);
   seats[j]=cloth.OrderBy(v=>4*(v.x-x)*(v.x-x)+Pow(v.z-(j<5?.36f:-.36f),2)+Pow(v.y-.067f,2)).First();
   palms[j]=Own(Instantiate(armSource.GetComponent<MeshFilter>().sharedMesh));
   bent[j]=new Vector3[reachRest.Length];
   foreach(var m in arms[j].GetComponentsInChildren<MeshFilter>(true))m.sharedMesh=palms[j];
  }
 }
 // O2/O3. All moving parts are local to the demonstration. The left hand travels with the shroud.
 Transform bearer, cutter, fingers66, thumb66, leftRest;
 readonly Transform[,] sleeves66=new Transform[2,4];
 Mesh tube66;
 void BuildOffering(){
  leftRest=Node("LeftHandAtRest",Body).transform;
  leftRest.gameObject.AddComponent<MeshFilter>().sharedMesh=gift.GetComponent<MeshFilter>().sharedMesh;
  leftRest.gameObject.AddComponent<MeshRenderer>().sharedMaterial=gift.GetComponent<Renderer>().sharedMaterial;
  float s=gift.lossyScale.x/Body.lossyScale.x;
  leftRest.localScale=V(-s,s,s);
  leftRest.localRotation=Quaternion.Euler(34,114,0);
  leftRest.localPosition=V(-.096f,.275f,.136f)-leftRest.localRotation*V(-.014f*s,0,-.081f*s);
  Cast(leftRest,15);

  // Faceted oilskins, a short utility knife and articulated gloves.
  Material Dye(string name,Color c){
   var m=Own(new Material(gift.GetComponent<Renderer>().sharedMaterial){name=name});
   m.SetTexture("_MainTex",Texture2D.whiteTexture);m.SetColor("_BaseColor",c);
   m.SetFloat("_VertexPrecision",890);m.SetFloat("_Cull",0);return m;
  }
  var glove=Dye("Storm",new Color(.345f,.39f,.43f));
  var fold=Dye("Palm",new Color(.27f,.31f,.35f));
  var coat=Dye("Oilskin",new Color(.40f,.46f,.48f));
  var brass=Dye("Brass",new Color(.63f,.48f,.33f));
  var grip=Dye("Wood",new Color(.43f,.21f,.18f));
  var steel=Dye("Steel",new Color(.54f,.69f,.78f));
  var edge=Dye("Edge",new Color(.95f,.99f,1));
  var vs=new List<Vector3>();var tr=new List<int>();
  void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
   int n=vs.Count;vs.AddRange(new[]{a,b,c,d});tr.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
  }
  Mesh Finish(string key){
   var m=Own(new Mesh{name=key});m.SetVertices(vs);m.SetTriangles(tr,0);m.RecalculateNormals();m.RecalculateBounds();vs.Clear();tr.Clear();return m;
  }
  Vector3 P(int i,float r,float z){float a=2*PI*(i+.44f)/5;return V(r*Cos(a),r*Sin(a),z);}
  for(int i=0;i<5;i++){
   Quad(P(i,.75f,0),P(i+1,.75f,0),P(i+1,1,.115f),P(i,1,.115f));
   Quad(P(i,1,.115f),P(i+1,1,.115f),P(i+1,.95f,.86f),P(i,.95f,.86f));
   Quad(P(i,.95f,.86f),P(i+1,.95f,.86f),P(i+1,.66f,1),P(i,.66f,1));
   Quad(Vector3.zero,P(i+1,.75f,0),P(i,.75f,0),Vector3.zero);
   Quad(Vector3.forward,P(i,.66f,1),P(i+1,.66f,1),Vector3.forward);
  }
  tube66=Finish("Bevel");
  Transform Part(Transform parent,Mesh mesh,Material m){
   var t=Node(m.name,parent).transform;t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
   t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;return t;
  }
  Transform Rod(Transform parent,Material mat,Vector3 a,Vector3 b,float r,float h=0){
   var t=Part(parent,tube66,mat);Span66(t,a*.001f,b*.001f,r*.001f,(h==0?r:h)*.001f);return t;
  }
  bearer=Node("Bearer",transform).transform;cutter=Node("KnifeHand",transform).transform;
  for(int i=0;i<2;i++){
   var group=Node("Coat",i==0?bearer:cutter).transform;
   int j=0;foreach(var m in new[]{glove,fold,brass,coat})sleeves66[i,j++]=Part(group,tube66,m);
  }
  // Two broad finger groups curl beneath the palm.
  Rod(bearer,glove,V(-99,-16,-18),V(-19,-20,0),46,21);
  fingers66=Node("Fingers",bearer).transform;fingers66.localPosition=V(-.03f,-.02f,0);
  for(int j=0;j<2;j++){
   float z=19-34*j,x=47-j*9;
   Rod(fingers66,glove,V(-5,0,z),V(x,1,z),18,11);
   Rod(fingers66,glove,V(x-4,0,z),V(x+17,16,z),16,12);
   Rod(fingers66,fold,V(x+13,13,z),V(x+16,32,z-2),15,10);
  }
  thumb66=Node("Thumb",bearer).transform;thumb66.localPosition=V(-.078f,-.008f,-.018f);
  Rod(thumb66,glove,V(-6,-7,0),V(30,26,0),16);
  Rod(thumb66,glove,V(24,22,0),V(60,27,10),14);
  Rod(thumb66,fold,V(55,27,9),V(79,25,13),12);
  // Handle axis follows the draw across the cuff. The bright bevel faces the camera.
  Rod(cutter,grip,V(70,0,0),V(219,0,0),16);
  Rod(cutter,brass,V(200,0,0),V(215,0,0),18);
  Rod(cutter,brass,V(74,0,0),V(84,0,0),32,9);
  Vector3 A(float x,float z,float h=0)=>V(x,h,z)*.001f;
  Quad(A(-77,9),A(-35,4),A(76,4),A(76,18));
  Quad(A(-77,9),A(-45,-5,4),A(76,-6,4),A(76,5));
  Part(cutter,Finish("Blade"),steel);
  Quad(A(-77,9),A(-36,-15),A(76,-15),A(76,-6,4));
  Part(cutter,Finish("Honed edge"),edge);
  Rod(cutter,glove,V(180,3,-43),V(145,11,21),50,25);
  for(int j=0;j<2;j++){
   float x=116+40*j;
   Rod(cutter,glove,V(x,12,-17),V(x,18,20),23,15);
   Rod(cutter,fold,V(x,18,16),V(x,-7,24),21,14);
   Rod(cutter,fold,V(x,-5,25),V(x,-16,6),18,11);
  }
  Rod(cutter,glove,V(144,15,-26),V(111,27,-18),17);
  Rod(cutter,glove,V(115,26,-18),V(93,23,9),14);
 }
 static void Span66(Transform t,Vector3 a,Vector3 b,float w,float h){
  t.localPosition=a;t.localRotation=Quaternion.LookRotation(b-a,Vector3.up);
  t.localScale=V(w,h,(b-a).magnitude);
 }
 void Sleeve66(int j,Transform t,Vector3 wrist,Vector3 elbow){
  var end=t.InverseTransformPoint(elbow);var v=(end-wrist).normalized;
  void Seg(int i,float from,float to,float r)=>Span66(sleeves66[j,i],wrist+v*from,wrist+v*to,r,r*.92f);
  Seg(0,-.025f,.056f,.036f);Seg(1,.018f,.083f,.047f);
  Seg(2,.052f,.062f,.048f);Seg(3,.057f,(end-wrist).magnitude,.057f);
 }
 void Offer66(float e){
  bool offering=phase==Beat.Offer,submerged=phase==Beat.Lens;
  float t=offering?e:submerged?4.9f:0;
  float reach=E((t-1.02f)/.55f),hold=E((t-1.45f)/.24f),cut=E((t-1.73f)/.36f);
  float lift=E((t-2.07f)/.45f),draw=E((t-2.48f)/.42f);
  var contact=Body.TransformPoint(Wrist);
  var water=V(.54f,-.103f,2.01f);
  var start=contact+V(.093f,.125f,.065f)*lift+V(-.119f,.048f,-.105f)*draw;
  var release=V(.079f,.737f,.487f);
  const float duration=.69f;
  var gravity=V(0,-9.81f,0);
  var velocity=(water-release)/duration-gravity*(.5f*duration);
  float air=Clamp(t-3.24f,0,duration);
  float u=Clamp01((t-2.90f)/.34f);
  var launch=Vector3.Lerp(start,release,E(u))+.34f*u*u*(u-1)*velocity;
  var pivot=launch+air*(velocity+.5f*air*gravity);
  var rot=Quaternion.Slerp(Body.rotation*Quaternion.Euler(-6,25,0),Quaternion.Euler(-23,7,-25),lift);
  rot=Quaternion.Slerp(rot,Quaternion.Euler(-9,16,5),E(u));
  bearer.gameObject.SetActive(offering&&t>1.02f&&t<3.84f);
  cutter.gameObject.SetActive(offering&&t>1.32f&&t<2.55f);
  if(bearer.gameObject.activeSelf){
   float open=E((t-3.19f)/.15f),back=E((t-3.32f)/.52f);
   var follow=velocity*(.071f*(1-Exp(-air*14)))-V(0,.15f,.06f)*E(air/.42f);
   var grip=launch+rot*V(0,0,.063f)+follow;
   var entry=V(-.60f,.23f,-.34f)*(1-reach)+V(-.57f,-.41f,-1.51f)*back;
   bearer.SetPositionAndRotation(grip+entry,Quaternion.Slerp(rot,Quaternion.Euler(12,-24,19),open));
   thumb66.localRotation=Quaternion.Euler(0,18*(1-hold+open),37*(1-hold+open));
   fingers66.localRotation=Quaternion.Euler(0,0,-34*(1-hold+open));
   Sleeve66(0,bearer,V(-.082f,-.016f,-.016f),V(-.73f,.82f,-1.26f));
  }
  if(cutter.gameObject.activeSelf){
   float arrive=E((t-1.32f)/.43f),retreat=E((t-2.1f)/.45f);
   var foot=contact+V(.005f,.039f,.014f);
   var q=Quaternion.Euler(0,25,-5);
   var knife=foot+q*V(Lerp(-.001f,.140f,cut),-.027f*Sin(cut*PI),0)
     +V(.56f,.19f,-.07f)*(1-arrive)+V(.62f,.22f,-.25f)*retreat;
   cutter.SetPositionAndRotation(knife,q*Quaternion.Euler(-12,-3+7*cut,8-15*cut));
   Sleeve66(1,cutter,V(.18f,.005f,-.035f),V(.52f,.9f,-1.21f));
  }
  rot*=Quaternion.Euler(air*385,air*67,air*97);
  if(submerged){
   float fall=E(lensClock/3.12f);
   pivot+=V(.12f*Sin(4*fall),-.97f*fall,.16f*fall);
   rot*=Quaternion.Euler(32*fall,43*fall,99*fall);
  }
  gift.SetPositionAndRotation(pivot-rot*(V(.014f,0,-.081f)*gift.lossyScale.x),rot);
  gift.GetComponent<Renderer>().enabled=!submerged&&pivot.y>-.005f;
  if(offering)Wake(water,(e-3.88f)/1.02f);
 }
 void StartKick(){
  var p=Pose(picked[11]);baby=display.views[picked[11]].baby.transform;
  var shell=p.GetComponentsInChildren<MeshFilter>().First(m=>m.name=="EggBaby_Sac");
  sac=Own(Instantiate(shell.sharedMesh));original=sac.vertices;membranePose=new Vector3[original.Length];
  innerMesh=Own(Instantiate(baby.GetComponent<MeshFilter>().sharedMesh));infantRest=innerMesh.vertices;infantPose=new Vector3[infantRest.Length];
  foreach(var mf in shell.GetComponentsInChildren<MeshFilter>()){
   mf.sharedMesh=sac;
   if(mf.gameObject.layer==31){
    var mat=mf.GetComponent<Renderer>().sharedMaterial;
    mat.SetFloat("_Kind",14);mat.renderQueue=2710;
   }
  }
  foreach(var mf in baby.GetComponentsInChildren<MeshFilter>()){
   mf.sharedMesh=innerMesh;
   if(mf.gameObject.layer==31){
    var mat=mf.GetComponent<Renderer>().sharedMaterial;
    mat.SetFloat("_Id",27);mat.renderQueue=2720;
   }
  }
  // Three distinct vertices on the authored sac. The nearest side of the
  // same foot leads each movement. Indices refer to the v6.3 mesh.
  toeLeft=Enumerable.Range(376,30).OrderBy(i=>infantRest[i].x-infantRest[i].y).First();
  toe=394;push=65;
 }
 public int ImpactVertex=>push;
 public Vector3 ToePoint=>baby.TransformPoint(infantPose[toe]);
 void Flutter(float e){
  int j=e<2.005f?0:e<3.07f?1:2;
  float t=e-(j==0?1.21f:j==1?2.10f:3.22f);
  float release=j==0?.48f:j==1?.62f:.53f;
  float press=phase==Beat.Kick?E(t/.235f)*(1-E((t-.235f)/release)):0;
  float reach=phase==Beat.Kick?E((t+.073f)/.164f)*(1-E((t-.255f)/release)):0;
  toe=j==0?toeLeft:394;
  push=j==0?65:j==1?67:90;
  var hit=original[push];
  var outward=(hit-V(-.002f,0,-.016f)).normalized;
  float a=KickAmount=press*(j==0?.82f:j==1?1:.90f);
  var bend=outward*((j==2?.026f:.022f)*a);
  var shift=(hit-infantRest[toe]-outward*.0014f)*reach+bend;
  for(int i=0;i<original.Length;i++){
   var v=original[i];float d=(v-hit).sqrMagnitude;
   membranePose[i]=v+bend*Exp(-1450*d);
  }
  for(int i=0;i<infantRest.Length;i++){
   var v=infantRest[i];bool shin=i>=332&&i<=375;
   float w=i>=376&&i<=405?1:shin?E((v.y+.003f)/.033f):0;
   var flex=shin?V(.003f*reach,0,.003f*reach)*4*w*(1-w):Vector3.zero;
   infantPose[i]=v+shift*w+flex;
  }
  sac.vertices=membranePose;sac.RecalculateNormals();sac.RecalculateBounds();
  innerMesh.vertices=infantPose;innerMesh.RecalculateNormals();innerMesh.RecalculateBounds();
 }
 void Dolly64(Beat b,float e,float close){
  var tr=stage.transform;
  if(b==Beat.Offer){
   float zoom=E((e-.66f)/.62f)*(1-E((e-2.32f)/.66f));
   var pos=Body.TransformPoint(Wrist)+V(.018f,1.16f,.115f);
   float track=E((e-2.18f)/.87f)*(1-E((e-3.17f)/.57f));
   tr.position+=Vector3.forward*(.29f*track);
   tr.position=Vector3.Lerp(tr.position,pos,zoom);
   stage.fieldOfView=Lerp(stage.fieldOfView,26f,zoom);
  }
  if(b==Beat.Take){
   float hold=E(e/1.15f)*(1-E((e-2.19f)/1.06f));
   tr.position=Vector3.Lerp(tr.position,Body.TransformPoint(V(-.439f,1.62f,.114f)),hold);
   stage.fieldOfView=Lerp(stage.fieldOfView,21f,hold);
  }
  if(close>.001f){
   var p=Pose(picked[11]);
   var axis=(p.up+.28f*p.forward).normalized;
   var target=p.TransformPoint(-.041f,0,-.019f);
   var r=Quaternion.Slerp(tr.rotation,Quaternion.LookRotation(-axis,p.forward),close);
   float distance=Vector3.Dot(target-tr.position,tr.forward);
   var aim=Vector3.Lerp(tr.position+tr.forward*distance,target,close);
   float radius=distance*Pow(.282f/distance,close);
   tr.SetPositionAndRotation(aim-r*Vector3.forward*radius,r);
   stage.fieldOfView=Lerp(stage.fieldOfView,29f,close);
  }
 }

 void PoseArm(int j,Vector3 from,Vector3 center,Quaternion q,float grip,bool grasp){
  var tr=arms[j];tr.gameObject.SetActive(true);
  var v=bent[j];float s=tr.lossyScale.x;
  // The arm's local +Z runs from the forearm to the fingertips.
  var pivot=V(.010f,0,.357f);
  var goal=grasp?center+Vector3.up*.041f-q*Vector3.forward*.018f:center;
  tr.SetPositionAndRotation(Vector3.Lerp(from,goal,grip)-q*pivot*s,q);
  for(int i=0;i<v.Length;i++){
   var x=reachRest[i];var rel=x-pivot;
   float f=E((x.z-.312f)/.15f);
   float thumb=E((-x.x-.036f)/.04f)*E((x.z-.22f)/.078f);
   if(grasp){
    float a=Clamp((x.z-.344f)*13f,-1.0f,2.17f);
    float lane=(x.x-.010f)*.51f;
    var finger=V(lane,x.y*.34f+.036f*(Cos(a)-1),.039f*Sin(a));
    var thumbTip=V(-.031f+x.x*.064f,-.034f+.32f*x.y,(x.z-.304f)*.76f);
    var dst=Vector3.Lerp(rel,finger,E((x.z-.255f)/.109f));
    dst=Vector3.Lerp(dst,thumbTip,thumb);
    v[i]=x+(dst-rel)*grip;
   }else{
    float a=Clamp01((x.z-.355f)/.141f);
    // Hook the four fingers around the shroud edge while the palm takes the weight.
    v[i]=x+V(-.14f*rel.x*f,.050f*a*a,-.056f*a*a)*grip;
   }
  }
  // Fit a patch of skin to each target, not just the wrist pivot.
  if(grasp){
   // Fit in the final grip frame, so fingers never stretch towards a distant egg.
   GrabGap=0;
   int[] tips={180,313,435,550,674};
   foreach(int tip in tips){
    var at=goal+q*((v[tip]-pivot)*s);
    var eggFrame=Pose(picked[11]);
    var point=eggFrame.InverseTransformPoint(at);
    float best=100;Vector3 nearest=Vector3.zero;
    foreach(var shell in original){float d=(shell-point).sqrMagnitude;if(d<best){best=d;nearest=shell;}}
    var end=eggFrame.TransformPoint(nearest);
    var diff=(Quaternion.Inverse(q)*(end-at))/s;
    var start=reachRest[tip];
    for(int i=0;i<v.Length;i++){
     float w=E(1-Vector3.Distance(reachRest[i],start)/.061f);
     v[i]+=diff*w*E((grip-.8f)/.2f);
    }
   }
   if(grip>=.9999f)foreach(int tip in tips){
    var point=Pose(picked[11]).InverseTransformPoint(tr.TransformPoint(v[tip]));
    float gap=float.MaxValue;foreach(var x in original)gap=Min(gap,(x-point).sqrMagnitude);
    GrabGap=Max(GrabGap,Sqrt(gap)*Pose(picked[11]).lossyScale.x);
   }
  }else{
   int anchor=0;float dist=100;
   for(int i=0;i<76;i++)if((v[i]-pivot).sqrMagnitude<dist){anchor=i;dist=(v[i]-pivot).sqrMagnitude;}
   tr.position+=q*(pivot-v[anchor])*s*grip;
   if(grip>=.9999f)MaxSupportGap=Max(MaxSupportGap,Vector3.Distance(tr.TransformPoint(v[anchor]),center));
  }
  // Match the truncated forearm ring to the palm base.
  for(int i=904;i<v.Length;i++)v[i]+=V(.005f,0,.026f)*E((reachRest[i].z-.12f)/.114f);
  // Bend the sleeve back through the water rather than ending the arm above deck.
  float height=tr.TransformPoint(.016f,.015f,-.505f).y;
  if(height>-.12f){
   var lower=tr.InverseTransformVector(Vector3.down*(height+.16f));
   for(int i=904;i<v.Length;i++){
    float t=Clamp01((.245f-reachRest[i].z)/.74f);
    v[i]+=lower*t*t*t;
   }
  }
  palms[j].vertices=v;palms[j].RecalculateNormals();palms[j].RecalculateBounds();
 }
 void Take64(float e){
  var p=Pose(picked[11]);var start=Body.TransformPoint(Row(33).position);
  var sea=deck.TransformPoint(V(-.42f,-.39f,1.18f));
  float reach=E((e-.34f)/1.51f),away=E((e-2.18f)/1.94f);
  var egg=Vector3.Lerp(start,sea,away)+Vector3.up*(.46f*Sin(PI*away));
  p.position=egg;
  var aim=p.TransformPoint(-.003f,0,-.014f);
  var q=deck.rotation*Quaternion.Euler(13+22*reach-18*away,144+8*away,-16);
  var from=sea+deck.TransformVector(V(-.42f,.27f,0));
  PoseArm(0,from,aim,q,reach,true);
  arms[0].position+=Vector3.up*(.64f*Sin(PI*reach));
  Wake(sea,(e-3.37f)/.83f);
 }
 // The deep silhouettes exist on the glyph layer only, below the water.
 readonly Transform[] deep=new Transform[8];
 public int DeepHands=>deep.Count(x=>x&&x.gameObject.activeInHierarchy);
 void MakeDeep(){
  var sample=arms[0].GetComponentsInChildren<MeshFilter>(true).First(x=>x.gameObject.layer==31);
  var ink=Own(new Material(sample.GetComponent<MeshRenderer>().sharedMaterial));
  ink.SetFloat("_Id",28);
  for(int i=0;i<deep.Length;i++){
   var o=Node("Submerged_"+i,deck);o.layer=31;
   o.AddComponent<MeshFilter>().sharedMesh=armSource.GetComponent<MeshFilter>().sharedMesh;
   var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=ink;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   deep[i]=o.transform;deep[i].localScale=Vector3.Scale(armSource.localScale,V(1.64f,1.2f,1.48f));
   o.SetActive(false);
  }
 }
 void Below67(float t,float go){
  float join=E(go/3.6f),fall=E((go-2.15f)/5.45f);
  for(int i=0;i<deep.Length;i++){
   var h=deep[i];h.gameObject.SetActive(true);
   int col=i%4;float hand=i<4?1:-1;
   float u=E((t-.24f*(i%3)) / (1.48f+.13f*(i%4)));
   float wobble=Sin(.87f*(t+go)+2.1f*i);
   var start=V(i<4?.21f+.51f*col:1.22f+.19f*col,
    -.455f-.06f*(i%3)-1.13f*(1-u),
    i<4?1.235f+.09f*Sin(i*4f):-.14f+.42f*col);
   var end=V(.05f+.51f*col,-.50f-.12f*(i%3)-2.1f*fall,2.15f+hand*.83f);
   var palm=Vector3.Lerp(start,end,join)+V(.068f*wobble,.051f*wobble,.034f*Cos(t+go+i));
   float roll=(i%2==0?1:-1)*(10+8*wobble);
   var q=Quaternion.Euler(-13-37*E((t-.85f)/1.6f)+8*wobble,hand>0?157+11*col:275+9*col,roll);
   h.localRotation=q;
   h.localPosition=palm-q*Vector3.Scale(V(.01f,0,.357f),h.localScale);
  }
 }
 void Carry64(Beat b,float e){
  float reach=b==Beat.Carry?e:5,go=b==Beat.Sink?e:0;
  float away=E(go/3.32f),down=E((go-2.68f)/4.92f);
  Body.localPosition=home+V(.75f*away,.36f*E((reach-3.83f)/1.17f)-2.27f*down,1.92f*away);
  Body.localRotation=Quaternion.Euler(13*down,6*away,-9*down);
  Below67(reach,go);
  MaxSupportGap=0;
  for(int j=0;j<10;j++){
   float u=E((reach-.92f-j*.065f)/2.31f);
   var edge=seats[j];float dir=j<5?1:-1;
   var from=deck.TransformPoint(V(edge.x*1.32f,-.34f,home.z+dir*(1.18f+.12f*Sin(j))));
   var q=Body.rotation*Quaternion.Euler(-21-13*(1-u),dir>0?180:0,5*Sin(j*8));
   PoseArm(j,from,Body.TransformPoint(edge),q,u,false);
   arms[j].position+=Vector3.up*(.58f*Sin(u*PI));
  }
  Wake(Body.position,(go-3.94f)/1.56f);
 }
 // Trace a closed screen contour through outer ray/edge intersections on the lifted oil mesh.
 readonly Vector2[] rim=new Vector2[112];
 Vector3[] hull;int[] edges;
 void Outline64(){
  var c=stage;var tr=skin.transform;
  var mid=c.WorldToScreenPoint(tr.position);
  if(mid.z<.02f)return;
  var v=(Vector2)mid;
  for(int j=0;j<rim.Length;j++)rim[j]=Vector2.zero;
  for(int i=0;i<edges.Length;i+=3){
   for(int q=0;q<3;q++){
    int a=edges[i+q],b=edges[i+(q+1)%3];if(a>=b)continue;
    Vector2 x=(Vector2)c.WorldToScreenPoint(tr.TransformPoint(hull[a]))-v;
    Vector2 y=(Vector2)c.WorldToScreenPoint(tr.TransformPoint(hull[b]))-v;
    int count=Min(70,CeilToInt(Vector2.Angle(x,y)*rim.Length/180f)+2);
    for(int l=0;l<=count;l++){
     Vector2 pt=Vector2.Lerp(x,y,l/(float)count);
     int k=(RoundToInt(Atan2(pt.y,pt.x)*rim.Length/(2*PI))+rim.Length)%rim.Length;
     if(pt.sqrMagnitude>rim[k].sqrMagnitude)rim[k]=pt;
    }
   }
  }
  var prev=rim.Last();var local=glint.transform;
  for(int j=0;j<rim.Length;j++){
   if(rim[j].sqrMagnitude<.001f)rim[j]=prev;
   else prev=rim[j];
  }
  glint.widthMultiplier=mid.z*Tan(c.fieldOfView*Deg2Rad*.5f)*.006f;
  Path(glint,rim.Length+1,t=>{
   int j=RoundToInt(t*rim.Length)%rim.Length;float a=j*2*PI/rim.Length;
   float r=(rim[(j+111)%112].magnitude+2*rim[j].magnitude+rim[(j+1)%112].magnitude)*.25f;
   Vector2 px=v+(r+4)*new Vector2(Cos(a),Sin(a));
   return local.InverseTransformPoint(c.ScreenToWorldPoint(V(px.x,px.y,mid.z*.87f)));
  });
  echoes[glint].enabled=false;
 }

}




