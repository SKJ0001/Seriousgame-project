using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V2Art
{
    // Thin transparent centres, coloured interference bands and a broken glint on the rim.
    [RequireComponent(typeof(CanvasRenderer))]
    public class OilBubbles : MaskableGraphic
    {
        const int Count = 25, Segments = 22;
        public bool throughOil;
        float fall;

        public void SetFall(float progress) { fall = progress; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float strength = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.63f,fall))
                * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.84f,1f,fall)));
            if (strength <= 0) return;
            Rect frame = rectTransform.rect;
            for (int i=0;i<(throughOil ? Count * 2 : Count);i++)
            {
                float seed = Mathf.Repeat(i*.618034f+.13f,1);
                float phase = Mathf.Repeat(i*.4217f+fall*(.70f+seed*.65f),1);
                float x = Mathf.Repeat(i*.75488f+.06f+Mathf.Sin(phase*5+i)*.032f,1);
                var centre = new Vector2(frame.xMin+x*frame.width,frame.yMin+(phase*1.36f-.18f)*frame.height);
                float radius = (.011f+.061f*seed*seed)*frame.height;
                if (throughOil) radius *= 1.65f;
                int start=mesh.currentVertCount;
                for (int s=0;s<=Segments;s++)
                {
                    float a=2*Mathf.PI*s/Segments;
                    var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a)*1.13f);
                    dir *= radius*(1+.06f*Mathf.Sin(3*a+i+fall*7));
                    var oil=Color.HSVToRGB(Mathf.Repeat(.54f+.24f*Mathf.Sin(a*2+i+fall*5)+seed*.21f,1),.48f,.94f);
                    float glint=Mathf.Pow(Mathf.Max(0,Mathf.Cos(a-2.2f)),12);
                    var edge=Color.Lerp(oil,Color.white,glint*.85f);
                    Add(mesh,centre,oil,(throughOil ? .22f : .025f)*strength);
                    Add(mesh,centre+dir*.78f,oil,(throughOil ? .36f : .08f)*strength);
                    Add(mesh,centre+dir*.93f,edge,(.29f+.49f*glint)*strength);
                    Add(mesh,centre+dir,oil,.03f*strength);
                    if(s==0) continue;
                    int v=start+4*s;
                    for(int band=0;band<3;band++){
                        mesh.AddTriangle(v-4+band,v+band,v+band+1);
                        mesh.AddTriangle(v-4+band,v+band+1,v-3+band);
                    }
                }
            }
        }
        static void Add(VertexHelper mesh,Vector2 p,Color c,float a)
        {
            c.a=a;
            mesh.AddVert(new Vector3(p.x,p.y,0),c,Vector2.zero);
        }
    }
}
