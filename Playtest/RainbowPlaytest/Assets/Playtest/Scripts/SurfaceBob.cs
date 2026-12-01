using UnityEngine;

namespace Rainbow.Playtest
{
    public class SurfaceBob : MonoBehaviour
    {
        public Transform textTwin;
        [SerializeField] float amplitude = 0.035f;
        [SerializeField] float period = 8f;
        Vector3 rest, twinRest;
        float started;

        void OnEnable()
        {
            rest = transform.position;
            if (textTwin) twinRest = textTwin.position;
            started = Time.time;
        }

        void LateUpdate()
        {
            float offset = amplitude * Mathf.Sin((Time.time - started) * 2 * Mathf.PI / Mathf.Max(0.1f, period));
            transform.position = rest + Vector3.up * offset;
            if (textTwin) textTwin.position = twinRest + Vector3.up * offset;
        }
    }
}
