using UnityEditor;
using UnityEngine;
using Geometry = Rainbow.Playtest.PolishArt.Geometry;

namespace Rainbow.Playtest
{
    internal static class StoryDetailArt
    {
        const string Folder = "Assets/Playtest/Data/Story/";
        static readonly Color Skin = new(.53f,.32f,.28f), Pale = new(.70f,.48f,.40f),
            Bruise = new(.32f,.16f,.20f), Cut = new(.27f,.041f,.047f), Bone = new(.81f,.68f,.50f);

        public static Mesh Arm(bool grown)
        {
            var g = new Geometry();
            // Rings change width between the elbow, wrist and knuckles.
            g.Tube(new Vector3[]{new(.002f,0,-.46f),new(.012f,0,-.37f),new(.018f,.004f,-.27f),new(-.006f,0,-.11f),new(0,0,.014f)},
                new[]{.076f,.084f,.077f,.058f,.051f},9,Skin,.83f);
            g.Tube(new Vector3[]{new(0,0,-.025f),new(-.012f,0,.08f),new(.002f,.001f,.158f),new(.004f,-.002f,.183f)},new[]{.058f,.098f,.102f,.079f},9,Pale,.42f);
            for(int i=0;i<4;i++)
            {
                float x=-.068f+i*.048f, spread=(i-1)*.012f, tip=.345f-.021f*Mathf.Abs(i-1);
                var joint=new Vector3(x+spread,.002f,.233f);
                g.Tube(new[]{new Vector3(x,0,.158f),joint},new[]{.025f,.020f},7,i==3?Skin:Pale,.83f);
                var mid=new Vector3(x+spread*1.4f,-.017f,tip-.045f);
                if(i==1 && !grown)
                {
                    g.Tube(new[]{joint,mid},new[]{.019f,.013f},7,Cut);
                    g.Tube(new[]{mid,mid+new Vector3(.003f,-.006f,.031f)},new[]{.010f,.007f},5,Bone);
                    continue;
                }
                var end=new Vector3(x+spread*1.6f,-.043f,tip+(grown&&i==1?.046f:0));
                g.Tube(new[]{joint,mid,end},new[]{.021f,.017f,.012f},7,(grown&&i==1)?new Color(.71f,.34f,.36f):Skin,.82f);
                g.Tube(new[]{Vector3.Lerp(mid,end,.62f)+Vector3.up*.012f,end+Vector3.up*.010f},new[]{.011f,.008f},5,Bone,.27f);
            }
            g.Tube(new Vector3[]{new(-.068f,0,.033f),new(-.125f,-.006f,.083f),new(-.148f,-.022f,.143f),new(-.154f,-.035f,.171f)},new[]{.034f,.028f,.022f,.014f},7,Skin);
            // Uneven lobes leave gaps around the exposed ends of radius and ulna.
            g.Tube(new Vector3[]{new(0,0,-.45f),new(0,0,-.478f)},new[]{.075f,.065f},9,Cut,.81f);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                var rim=new Vector3(.059f*Mathf.Cos(a),.046f*Mathf.Sin(a),-.455f);
                g.Tube(new[]{rim,rim+new Vector3(.002f,0,-.020f-.016f*Mathf.Cos(2.4f*i))},new[]{.018f,.010f},5,i%3==1?Bruise:Cut);
            }
            foreach(float x in new[]{-.026f,.025f})
                g.Tube(new[]{new Vector3(x,0,-.467f),new Vector3(x+.004f,.002f,-.492f+x*.38f)},new[]{.017f,.012f},6,Bone);
            if(grown)
            {
                // New soft tissue reaches past the stump. The original cut stays visible at its base.
                g.Tube(new Vector3[]{new(-.010f,.005f,-.472f),new(-.024f,.017f,-.515f),new(-.048f,.036f,-.581f),new(-.042f,.050f,-.635f)},
                    new[]{.050f,.054f,.041f,.022f},8,new Color(.48f,.19f,.22f),.83f);
            }
            return PolishArt.SaveMesh(grown?"ArmRegrown":"ArmFound",g,Folder);
        }

        public static void Decorate(GameObject item)
        {
            var g = new Geometry();
            switch(item.name)
            {
                case "MapPlate": Scratch(g); break;
                case "EggBaby": Face(g); break;
                case "Comb": Hair(g); break;
            }
            var detail=new GameObject(item.name+" detail", typeof(MeshFilter),typeof(MeshRenderer));
            detail.transform.SetParent(item.transform,false);
            detail.GetComponent<MeshFilter>().sharedMesh=PolishArt.SaveMesh(item.name+"Detail",g,Folder);
            detail.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Playtest/Data/PolishArt/LowPoly.mat");
        }

        static void Hair(Geometry g)
        {
            // Thread through the teeth, cross the spine twice, then tuck the end under the next turn.
            for(int strand=0;strand<4;strand++)
            {
                var points=new Vector3[25]; var widths=new float[points.Length];
                for(int j=0;j<points.Length;j++)
                {
                    float t=j/24f, a=(t*(1.7f+strand*.18f)+strand*.2f)*Mathf.PI*2;
                    points[j]=new Vector3(-.067f+strand*.021f+.045f*t+.004f*Mathf.Sin(a), .080f+(.029f+strand*.0015f)*Mathf.Cos(a), .001f+.009f*Mathf.Sin(a));
                    widths[j]=(j==0||j==24)?.0005f:.0014f;
                }
                g.Tube(points,widths,4,Color.Lerp(new Color(.39f,.33f,.30f),new Color(.87f,.81f,.69f),strand*.27f));
            }
        }

        static void Scratch(Geometry g)
        {
            // A scraped lip on one side of a dark groove catches light as the plate turns.
            for(int i=0;i<4;i++)
            {
                float dx=i*.013f, dy=.007f*Mathf.Sin(i*3);
                var path=new Vector3[]{new(-.105f+dx,.093f+dy,.0034f),new(-.092f+dx,.064f,.0036f),new(-.065f+dx,.042f,.0036f),
                    new(-.039f+dx,.015f,.0036f),new(-.033f+dx,-.006f+dy,.0035f)};
                var width=new[]{.0006f,.0022f,.0031f,.0021f,.0004f};
                g.Tube(path,width,4,i==1||i==2?Cut:new Color(.22f,.145f,.15f));
                for(int j=0;j<path.Length;j++){path[j].x+=.0022f;width[j]*=.42f;}
                g.Tube(path,width,4,new Color(.63f,.48f,.39f));
            }
        }

        static void Face(Geometry g)
        {
            // Heavy lids and a pair of gill folds sit on the face inside the shell opening.
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*.010f;
                g.Tube(new Vector3[]{new(x-.006f,.039f,.026f),new(x,.041f,.0285f),new(x+.006f,.039f,.026f)},
                    new[]{.0011f,.0028f,.0008f},6,new Color(.10f,.059f,.095f));
                for(int i=0;i<3;i++)
                    g.Tube(new Vector3[]{new(side*.011f,.028f-i*.003f,.023f),new(side*.017f,.026f-i*.003f,.019f),new(side*.0195f,.025f-i*.003f,.016f)},
                        new[]{.0006f,.00145f,.0005f},5,new Color(.34f,.095f,.15f));
            }
            g.Tube(new Vector3[]{new(-.004f,.030f,.029f),new(0,.029f,.031f),new(.0045f,.030f,.029f)},new[]{.001f,.0017f,.0008f},5,new Color(.28f,.12f,.16f));
        }
    }
}
