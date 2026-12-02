using UnityEngine;

namespace Rainbow.Playtest
{
    public class SurfaceBob : MonoBehaviour
    {
        public Transform textTwin;
        [SerializeField] float amplitude = 0.09f;
        [SerializeField] float period = 8f;
        [SerializeField] float tiltDegrees = 5f;
        Vector3 rest, twinRest;
        Quaternion rotation, twinRotation;
        float started;

        void OnEnable()
        {
            rest = transform.position;
            rotation = transform.rotation;
            if (textTwin) { twinRest = textTwin.position; twinRotation = textTwin.rotation; }
            started = Time.time;
        }

        void LateUpdate()
        {
            float phase = (Time.time - started) * 2 * Mathf.PI / Mathf.Max(0.1f, period);
            float offset = amplitude * Mathf.Sin(phase);
            var tilt = Quaternion.Euler(tiltDegrees * Mathf.Sin(phase * 0.8f), 0, tiltDegrees * Mathf.Sin(phase * 0.65f));
            transform.position = rest + Vector3.up * offset;
            transform.rotation = tilt * rotation;
            if (textTwin) { textTwin.position = twinRest + Vector3.up * offset; textTwin.rotation = tilt * twinRotation; }
        }
    }
}
