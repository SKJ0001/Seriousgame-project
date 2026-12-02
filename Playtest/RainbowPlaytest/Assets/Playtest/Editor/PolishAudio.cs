using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Rainbow.Playtest
{
    public static class PolishAudio
    {
        const string Data="Assets/Playtest/Data/Audio/";
        [MenuItem("Playtest/Polish/P9 Apply Audio")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            AssetDatabase.Refresh();
            foreach(string name in new[]{"Sea","Lens","Throw","Catch","Paper","Surface"})
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(Data+name+".wav");
                var settings=importer.defaultSampleSettings;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=0.6f;
                settings.loadType=name=="Sea"?AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            }
            var flow=UnityEngine.Object.FindAnyObjectByType<BottleFlow>();
            void Slot(UnityEngine.Object obj,string field,string clip){var s=new SerializedObject(obj);s.FindProperty(field).objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>(Data+clip+".wav");s.ApplyModifiedPropertiesWithoutUndo();}
            Slot(flow,"hookSound","Throw");Slot(flow,"catchSound","Catch");Slot(flow,"surfaceSound","Surface");Slot(flow.lens,"clickSound","Lens");Slot(flow.journal,"openSound","Paper");
            var root=GameObject.Find("P9 Sea Audio");if(!root)root=new GameObject("P9 Sea Audio",typeof(AudioSource),typeof(AudioListener),typeof(SeaAmbience));
            foreach(var listener in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include))listener.enabled=listener.gameObject==root;
            var source=root.GetComponent<AudioSource>();source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Data+"Sea.wav");source.loop=true;source.playOnAwake=false;source.spatialBlend=0;source.volume=0;
            var ambience=root.GetComponent<SeaAmbience>();ambience.flow=flow;ambience.source=source;
            EditorUtility.SetDirty(ambience);EditorUtility.SetDirty(source);
            EditorSceneManager.MarkSceneDirty(flow.gameObject.scene);EditorSceneManager.SaveScene(flow.gameObject.scene);AssetDatabase.SaveAssets();
        }
    }
}
