using UnityEngine;
namespace Rainbow.Playtest
{
    public class SeaAmbience : MonoBehaviour
    {
        public BottleFlow flow;
        public AudioSource source;
        [SerializeField, Range(0,1)] float volume = 0.4f;
        [SerializeField] float fadeSeconds = 1.5f;
        void Start() { source.volume = 0; if(source.clip) source.Play(); }
        void Update()
        {
            bool playing = PaperUI.Instance && PaperUI.Instance.Started && flow.State != BottleFlow.Phase.Ending && flow.State != BottleFlow.Phase.End;
            source.volume = Mathf.MoveTowards(source.volume, playing ? volume : 0, Time.deltaTime * volume / Mathf.Max(0.01f,fadeSeconds));
        }
    }
}
