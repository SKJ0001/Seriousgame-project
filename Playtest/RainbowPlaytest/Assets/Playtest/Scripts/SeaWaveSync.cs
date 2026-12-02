using UnityEngine;

namespace Rainbow.Playtest
{
    public class SeaWaveSync : MonoBehaviour
    {
        public Material realSea, textSea;
        static readonly int[] Properties = { Shader.PropertyToID("_WaveAmp"), Shader.PropertyToID("_WaveLen"), Shader.PropertyToID("_SnapRes") };

        public void Sync()
        {
            if (!realSea || !textSea) return;
            foreach (int property in Properties) textSea.SetFloat(property, realSea.GetFloat(property));
        }
        void OnEnable() => Sync();
        void LateUpdate() => Sync();
    }
}
