using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rainbow.Playtest
{
    public static class PolishUI
    {
        const string Data="Assets/Playtest/Data/PaperUI/";
        [MenuItem("Playtest/Polish/P8 Apply Paper UI")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            Directory.CreateDirectory(Data);AssetDatabase.Refresh();
            var flow=UnityEngine.Object.FindAnyObjectByType<BottleFlow>();
            var ui=flow.GetComponent<PaperUI>();if(!ui)ui=flow.gameObject.AddComponent<PaperUI>();ui.flow=flow;
            ui.font=AssetDatabase.LoadAssetAtPath<Font>(Data+"NeoDunggeunmoPro-Regular.ttf");
            if(!ui.font)throw new InvalidOperationException("NeoDunggeunmo Pro font required");
            const int width=256,height=128;var pixels=new Color[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                float u=x/(float)width,v=y/(float)height;int gx=x/64,gy=y/32;
                bool triangle=(x%64)/64f+(y%32)/32f>1;int face=(gx*7+gy*3+(triangle?5:0))%7;
                float shade=0.94f+face*0.009f,grain=((x*31+y*47)%13-6)*0.0015f;
                float fold=Mathf.Abs(v-(0.2f+u*0.5f));if(fold<0.014f)shade-=0.04f;
                int edge=2+(x/19)%2;float alpha=y<edge||y>height-3-(x/23)%2||x<2+(y/21)%2||x>width-3?0:1;
                pixels[y*width+x]=new Color((0.98f+grain)*shade,(0.95f+grain)*shade,(0.86f+grain)*shade,alpha);
            }
            ui.paperTexture=Save("CrumpledPaper",width,height,pixels);
            ui.cursor=Cursor(false);ui.hoverCursor=Cursor(true);
            EditorUtility.SetDirty(ui);EditorSceneManager.MarkSceneDirty(flow.gameObject.scene);EditorSceneManager.SaveScene(flow.gameObject.scene);AssetDatabase.SaveAssets();
        }
        static Texture2D Cursor(bool hover)
        {
            const int n=36;var pixels=new Color[n*n];var ink=new Color(0.1f,0.17f,0.29f);var fill=hover?new Color(0.85f,0.46f,0.58f):new Color(0.97f,0.94f,0.85f);
            for(int y=0;y<31;y++)for(int x=0;x<23;x++)
            {
                bool arrow=x<=y*0.55f&&y<27;
                bool stem=x>=9&&x<=14&&y>=21&&y<33;
                if(arrow||stem)pixels[(n-1-y)*n+x]=x==0||Mathf.Abs(x-y*0.55f)<1.4f||y==26||stem&&(x==9||x==14)?ink:fill;
            }
            return Save(hover?"CursorHover":"Cursor",n,n,pixels);
        }
        static Texture2D Save(string name,int width,int height,Color[] pixels)
        {
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Data+name+".asset");
            if(!texture){texture=new Texture2D(width,height,TextureFormat.RGBA32,false);AssetDatabase.CreateAsset(texture,Data+name+".asset");}
            texture.alphaIsTransparency=true;texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;texture.SetPixels(pixels);texture.Apply();EditorUtility.SetDirty(texture);return texture;
        }
    }
}
