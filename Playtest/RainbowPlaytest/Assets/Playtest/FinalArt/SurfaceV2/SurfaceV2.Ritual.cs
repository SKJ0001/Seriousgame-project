using UnityEngine;
using Rainbow.Playtest.V3Art;
using static UnityEngine.Mathf;

// Keep the existing art for the hands, face, collar and knots.
public sealed partial class SurfaceV2
{
    Transform neck;
    Material shellSkin;
    Quaternion nod, spreadL, spreadR;
    float breath;

    void WakeInfant(float t, float press)
    {
        float awake = phase == Beat.Kick ? E((t-.65f)/1.2f) : 1-E(t/2);
        float rock = phase == Beat.Kick ? Sin(3*t) : Sin(12.9f+3*t);
        breath = awake * (.0016f + .0012f*rock);
        nod = Quaternion.Euler(-6*awake, (8+4*rock)*awake, 0);
        spreadL = Quaternion.AngleAxis((10+4*rock)*awake + 3*press, Vector3.forward);
        spreadR = Quaternion.AngleAxis((-12+3*rock)*awake - 3*press, Vector3.forward);
        shellSkin.SetFloat("_Alpha",1-.21f*awake);
    }

    // Vertex groups in the original 3517-vertex EggBaby mesh. Keep the wrists
    // with their hands, both shoulders fixed and the existing kick deformation.
    Vector3 Stir(int i, Vector3 v)
    {
        if (i < 142) {
            var pivot=V(-.003f,.006f,-.015f);
            return pivot + nod*(v-pivot) + Vector3.up*breath;
        }
        if (i >= 677) {
            bool left=i<2097;
            var shoulder=V(left?-.027f:.020f,0,-.023f);
            return shoulder + (left?spreadL:spreadR)*(v-shoulder);
        }
        return v;
    }

    readonly int[] order = new int[12];
    readonly Transform[] knots = new Transform[12];

    Transform Reuse(MeshFilter source, Vector3 scale, string label)
    {
        var result=Node(label,Body);
        result.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
        result.AddComponent<MeshRenderer>().sharedMaterial=source.GetComponent<Renderer>().sharedMaterial;
        result.transform.localScale=scale;
        result.SetActive(false);
        return result.transform;
    }

    const float RibbonWidth=.008f;
    readonly Mesh[] ribbons=new Mesh[12];
    readonly bool[] finishedLinks=new bool[12];
    readonly Vector3[] pathPoints=new Vector3[17];
    Material fabric, fabricInk;

    void SetRibbonEye(bool ordinary)
    {
        fabricInk.SetFloat("_Id",ordinary?0:19);
        bool tying = phase == Beat.Recall || phase == Beat.Memory;
        var depth = tying ? UnityEngine.Rendering.CompareFunction.Always : UnityEngine.Rendering.CompareFunction.LessEqual;
        foreach (var material in new[] { fabric, fabricInk })
        {
            material.SetFloat("_DepthTest", (float)depth);
            material.renderQueue = tying ? 3100 : 3000;
        }
    }

    void DrawRibbon(int i,int count)
    {
        if(!ribbons[i]){
            var mesh=ribbons[i]=Own(new Mesh{name="Ribbon "+i});
            mesh.MarkDynamic();
            for(int side=0;side<2;side++){
                var go=Node(side==0?"Ribbon_"+i:"RibbonInk_"+i,Body);
                go.layer=side==0?0:31;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=go.AddComponent<MeshRenderer>();
                r.sharedMaterial=side==0?fabric:fabricInk;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        TwistedRibbon.Fill(ribbons[i],pathPoints,count,RibbonWidth,i);
    }

    void BindCords()
    {
        fabric=Own(new Material(stroke));
        fabric.SetFloat("_Fabric",1);
        fabric.SetColor("_Color",new Color(1,1,1,.85f));
        fabricInk=Own(new Material(fabric));
        if (!CorpseDress.I) return;
        var originals=CorpseDress.I.GetComponentsInChildren<MeshFilter>(true);
        var collar=System.Array.Find(originals,m=>m.name=="NeckCord");
        if (collar) {
            neck=Reuse(collar,V(.96f,.85f,.67f),"NeckCord");
            neck.localPosition=V(-.436f,.179f,0)-Vector3.Scale(neck.localScale,collar.sharedMesh.bounds.center);
        }
        // Small, already tied parts of StarCords.fbx, without the long straight spans.
        string[] labels={"Cord_Clock","Cord_WebbedHand","Cord_Sign84"};
        for(int i=0;i<12;i++){
            var piece=System.Array.Find(originals,m=>m.name==labels[i%3]);
            if (!piece) continue;
            knots[i]=Reuse(piece,Vector3.one*(i%3==1?.47f:.58f),"Knot_"+i);
            knots[i].localRotation=Quaternion.Euler(0,37*i,0);
        }
    }

    Vector3 KnotPoint(int i)
    {
        if(i==11)return V(-.404f,.274f,0);
        var point=Body.InverseTransformPoint(Anchor(i));
        point.y+=Clamp(items[i].radius*Row(picked[i]).scale*.62f,.014f,.045f);
        return point;
    }

    void Drape(float progress)
    {
        // The strand follows the order of clicks and settles against the shroud.
        for (int n=0;n<memories;n++) {
            int i=order[n];
            float u=n==memories-1?progress:1;
            Vector3 end=KnotPoint(i);
            if(knots[i]){
                var k=knots[i];
                k.localPosition=end-k.localRotation*Vector3.Scale(k.localScale,k.GetComponent<MeshFilter>().sharedMesh.bounds.center);
                k.gameObject.SetActive(u>.67f);
            }
            if(n==0 || finishedLinks[i] || u<=0)continue;
            Vector3 start=KnotPoint(order[n-1]);
            float span=Vector3.Distance(start,end);
            Vector3 side=Vector3.Cross(end-start,Vector3.up).normalized;
            int segments=Clamp(CeilToInt(span/.09f),5,16);
            for(int j=0;j<=segments;j++){
                float x=j*u/segments;
                float slack=4*x*(1-x);
                var v=Vector3.Lerp(start,end,x);
                v+=side*slack*Min(span*.15f,.057f)*(.62f*Sin(n*2.32f)+.44f*Sin(7*x+n));
                v.y-=slack*Min(.037f,.09f*span);
                pathPoints[j]=v;
            }
            DrawRibbon(i,segments+1);
            finishedLinks[i]=u>=1;
        }
    }
}
