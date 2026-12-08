using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rainbow.Playtest
{
    public static class PolishArt
    {
        const string Data = "Assets/Playtest/Data/PolishArt/";
        [MenuItem("Playtest/Polish/P7 Apply Generated Art")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first");
            Directory.CreateDirectory(Data); AssetDatabase.Refresh();
            var flow = UnityEngine.Object.FindAnyObjectByType<BottleFlow>();
            var plain = Material("LowPoly", null);
            var photo = AssetDatabase.LoadAssetAtPath<Texture2D>(Data + "FamilyPhoto.png");
            if (!photo) throw new InvalidOperationException("FamilyPhoto.png required");
            var importer = (TextureImporter)AssetImporter.GetAtPath(Data + "FamilyPhoto.png");
            importer.maxTextureSize = 128; importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            var imageMat = Material("FamilyPhoto", photo);
            var frame = new Geometry();
            Color wood = new(0.30f,0.24f,0.26f);
            frame.Box(new(0,-0.025f,0),new(0.66f,0.05f,0.53f),wood*0.7f);
            frame.Box(new(0,0.025f,0.235f),new(0.66f,0.07f,0.06f),wood);
            frame.Box(new(0,0.025f,-0.235f),new(0.66f,0.07f,0.06f),wood);
            foreach (float x in new[]{-0.30f,0.30f}) frame.Box(new(x,0.025f,0),new(0.06f,0.07f,0.41f),wood);
            var frameMesh = SaveMesh("Frame",frame);
            var picture = new Geometry();
            picture.Quad(new(-0.27f,0.024f,-0.205f),new(-0.27f,0.024f,0.205f),new(0.27f,0.024f,0.205f),new(0.27f,0.024f,-0.205f),Color.white);
            var pictureMesh = SaveMesh("Picture",picture);
            Replace(flow.items[3], new[]{frameMesh,pictureMesh},new[]{plain,imageMat},Quaternion.Euler(-75,0,0));
            var arm = Arm(false); var armMesh = SaveMesh("WaterloggedArm",arm);
            Replace(flow.items[4],new[]{armMesh},new[]{plain},Quaternion.Euler(-70,0,0));
            var grip = new Geometry();
            grip.Tube(new[]{new Vector3(0,0.1f,0),new Vector3(0,-0.12f,0),new Vector3(0.035f,-0.19f,0),new Vector3(0.12f,-0.19f,0),new Vector3(0.17f,-0.12f,0),new Vector3(0.16f,-0.055f,0)},
                new[]{0.021f,0.023f,0.023f,0.022f,0.016f,0.003f},6,new Color(0.42f,0.47f,0.48f));
            var hookMesh=SaveMesh("Hook",grip);
            var rope=new Geometry(); rope.Tube(new[]{new Vector3(0,-0.5f,0),new Vector3(0,0.5f,0)},new[]{1f,1f},5,new Color(0.58f,0.50f,0.36f));
            var ropeMesh=SaveMesh("Rope",rope);
            var hook=flow.hook; hook.enabled=false;
            foreach(var child in hook.transform.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
            var visual=hook.GetComponent<HookMeshVisual>(); if(!visual)visual=hook.gameObject.AddComponent<HookMeshVisual>();
            visual.path=hook; visual.hookModel=Pair("Hook Mesh",hook.transform,hookMesh,plain);
            visual.ropeSegments=Enumerable.Range(0,4).Select(i=>Pair("Rope "+i,hook.transform,ropeMesh,plain)).ToArray();
            var handMesh=SaveMesh("LensHand",Arm(true));
            flow.items[3].slotIcon=photo; flow.items[4].slotIcon=BakeHand(armMesh,"ArmIcon");
            EditorUtility.SetDirty(flow.items[3]);EditorUtility.SetDirty(flow.items[4]);
            var handTexture=BakeHand(handMesh,"LensHandGraphic");
            var lens=new SerializedObject(flow.lens); lens.FindProperty("frameGraphic").objectReferenceValue=handTexture; lens.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(visual); EditorUtility.SetDirty(flow.lens);
            PolishEyes.Validate();
            EditorSceneManager.MarkSceneDirty(flow.gameObject.scene); EditorSceneManager.SaveScene(flow.gameObject.scene); AssetDatabase.SaveAssets();
        }
        static void Replace(SalvageItem item, Mesh[] meshes, Material[] materials, Quaternion rotation)
        {
            foreach (var root in new[]{item.realModel,item.textModel,item.inspectModel})
                foreach(var child in root.transform.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
            item.realModel.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);item.realModel.transform.localScale=Vector3.one;
            item.textModel.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);item.textModel.transform.localScale=Vector3.one;
            for(int i=0;i<meshes.Length;i++)
            {
                Part(meshes[i].name,item.realModel.transform,meshes[i],materials[i],30);
                Part(meshes[i].name,item.textModel.transform,meshes[i],materials[i],31);
            }
            var real=UnityEngine.Object.Instantiate(item.realModel,item.inspectModel.transform);
            var text=UnityEngine.Object.Instantiate(item.textModel,item.inspectModel.transform);
            real.transform.localRotation=text.transform.localRotation=rotation;
            var bounds=meshes.Select(m=>m.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            real.transform.localPosition=text.transform.localPosition=rotation*(-bounds.center);
            item.inspectModel.transform.localScale=Vector3.one*(0.24f/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z));
            PolishSalvage.Configure(item,item.flow,2,item.wordRow,item.realModel,item.textModel,item.inspectModel,item.slotIcon);
        }
        static Transform Pair(string name,Transform parent,Mesh mesh,Material real)
        {
            var pair=new GameObject(name).transform;pair.SetParent(parent,false);
            Part("Real",pair,mesh,real,30);
            Part("Text",pair,mesh,AssetDatabase.LoadAssetAtPath<Material>("Assets/Playtest/Materials/Text_Utility.mat"),31);
            return pair;
        }
        static void Part(string name,Transform parent,Mesh mesh,Material material,int layer)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=layer;go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        static Material Material(string name,Texture texture)
        {
            string path=Data+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Rainbow/Playtest/LowPolyProp"));AssetDatabase.CreateAsset(mat,path);}
            mat.SetTexture("_BaseMap",texture);EditorUtility.SetDirty(mat);return mat;
        }
        internal static Mesh SaveMesh(string name,Geometry geometry,string folder=Data)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(folder+name+".asset");if(!mesh){mesh=new Mesh{name=name};AssetDatabase.CreateAsset(mesh,folder+name+".asset");}
            mesh.Clear();mesh.SetVertices(geometry.vertices);mesh.SetColors(geometry.colors);mesh.SetUVs(0,geometry.uvs);
            mesh.SetTriangles(Enumerable.Range(0,geometry.vertices.Count).ToArray(),0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            if(mesh.vertexCount/3>1000)throw new InvalidOperationException(name+" over triangle budget");return mesh;
        }
        static Geometry Arm(bool living)
        {
            var g=new Geometry();Color skin=living?new Color(0.62f,0.50f,0.40f):new Color(0.64f,0.73f,0.69f);
            g.Tube(new[]{new Vector3(0,0,-0.48f),new Vector3(0.014f,0,-0.32f),new Vector3(-0.01f,0,-0.09f),new Vector3(0,0,0)},new[]{0.09f,0.085f,0.06f,0.062f},8,skin);
            g.Tube(new[]{new Vector3(0,0,-0.01f),new Vector3(0,0.005f,0.09f),new Vector3(0,0,0.19f)},new[]{0.065f,0.115f,0.10f},8,skin,0.52f);
            for(int i=0;i<4;i++)
            {
                float x=-0.083f+i*0.055f, length=0.18f-Mathf.Abs(i-1)*0.028f, twist=(i-1.5f)*0.012f;
                g.Tube(new[]{new Vector3(x,0,0.17f),new Vector3(x+twist,0.008f,0.25f),new Vector3(x+twist*1.8f,-0.025f,0.17f+length),new Vector3(x+twist*1.6f,-0.048f,0.19f+length)},new[]{0.025f,0.024f,0.021f,0.014f},6,skin*0.95f);
            }
            g.Tube(new[]{new Vector3(-0.074f,0,0.02f),new Vector3(-0.15f,-0.01f,0.09f),new Vector3(-0.16f,-0.03f,0.17f)},new[]{0.035f,0.028f,0.017f},6,skin);
            return g;
        }
        // Bake the low-poly mesh once; the lens gesture needs only a cheap 256px overlay at runtime.
        static Texture2D BakeHand(Mesh mesh,string name)
        {
            const int size=256;var pixels=new Color[size*size];var depth=Enumerable.Repeat(float.NegativeInfinity,size*size).ToArray();
            var vertices=mesh.vertices;var colors=mesh.colors;
            for(int i=0;i<vertices.Length;i+=3)
            {
                Vector3 a=vertices[i],b=vertices[i+1],c=vertices[i+2];Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
                if(normal.y<=0)continue;
                Vector2 Project(Vector3 p)=>new((p.x+0.26f)/0.52f*size,(p.z+0.48f)/0.9f*size);
                Vector2 p0=Project(a),p1=Project(b),p2=Project(c);
                float Cross(Vector2 u,Vector2 v)=>u.x*v.y-u.y*v.x;
                float area=Cross(p1-p0,p2-p0);
                Color color=colors[i]*(0.72f+0.28f*Mathf.Max(0,Vector3.Dot(normal,new Vector3(-0.4f,1,-0.5f).normalized)));color.a=1;
                for(int y=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(p0.y,Mathf.Min(p1.y,p2.y))));y<=Mathf.Min(size-1,Mathf.CeilToInt(Mathf.Max(p0.y,Mathf.Max(p1.y,p2.y))));y++)
                for(int x=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(p0.x,Mathf.Min(p1.x,p2.x))));x<=Mathf.Min(size-1,Mathf.CeilToInt(Mathf.Max(p0.x,Mathf.Max(p1.x,p2.x))));x++)
                {
                    var p=new Vector2(x+0.5f,y+0.5f);float w1=Cross(p-p0,p2-p0)/area,w2=Cross(p1-p0,p-p0)/area,w0=1-w1-w2;
                    if(w0<0||w1<0||w2<0)continue;float z=w0*a.y+w1*b.y+w2*c.y;int k=y*size+x;
                    if(z>depth[k]){depth[k]=z;pixels[k]=color;}
                }
            }
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Data+name+".asset");
            if(!texture){texture=new Texture2D(size,size,TextureFormat.RGBA32,false);AssetDatabase.CreateAsset(texture,Data+name+".asset");}
            texture.filterMode=FilterMode.Point;texture.SetPixels(pixels);texture.Apply();EditorUtility.SetDirty(texture);return texture;
        }
        internal class Geometry
        {
            public readonly List<Vector3> vertices=new();public readonly List<Color> colors=new();public readonly List<Vector2> uvs=new();
            void Tri(Vector3 a,Vector3 b,Vector3 c,Color color,Vector2 ua,Vector2 ub,Vector2 uc)
            {vertices.AddRange(new[]{a,b,c});colors.AddRange(new[]{color,color,color});uvs.AddRange(new[]{ua,ub,uc});}
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
            {Tri(a,b,c,color,new(0,0),new(0,1),new(1,1));Tri(a,c,d,color,new(0,0),new(1,1),new(1,0));}
            public void Box(Vector3 center,Vector3 size,Color color)
            {
                Vector3 P(float x,float y,float z)=>center+Vector3.Scale(size,new Vector3(x,y,z))*0.5f;
                Quad(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),color);
                Quad(P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),color);
                Quad(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),color);
                Quad(P(1,-1,1),P(1,1,1),P(-1,1,1),P(-1,-1,1),color);
                Quad(P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1),color);
                Quad(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),color);
            }
            public void Tube(Vector3[] path,float[] radii,int sides,Color color,float flatten=1)
            {
                var rings=new Vector3[path.Length,sides];
                for(int r=0;r<path.Length;r++)
                {
                    Vector3 tangent=(path[Mathf.Min(r+1,path.Length-1)]-path[Mathf.Max(0,r-1)]).normalized;
                    Vector3 u=Vector3.Cross(Mathf.Abs(tangent.z)>0.9f?Vector3.up:Vector3.forward,tangent).normalized,v=Vector3.Cross(tangent,u);
                    for(int s=0;s<sides;s++){float angle=s*Mathf.PI*2/sides;var offset=(u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*radii[r];offset.y*=flatten;rings[r,s]=path[r]+offset;}
                }
                for(int r=0;r<path.Length-1;r++)for(int s=0;s<sides;s++)
                    Quad(rings[r,s],rings[r,(s+1)%sides],rings[r+1,(s+1)%sides],rings[r+1,s],color*(0.94f+0.03f*((r+s)%3)));
                for(int s=0;s<sides;s++)
                {Tri(path[0],rings[0,(s+1)%sides],rings[0,s],color,Vector2.zero,Vector2.zero,Vector2.zero);int end=path.Length-1;Tri(path[end],rings[end,s],rings[end,(s+1)%sides],color,Vector2.zero,Vector2.zero,Vector2.zero);}
            }
        }
    }
}
