using UnityEngine;

namespace Rainbow.Playtest
{
    public class HookMeshVisual : MonoBehaviour
    {
        public LineRenderer path;
        public Transform hookModel;
        public Transform[] ropeSegments;
        [SerializeField] float ropeRadius = 0.012f, slack = 0.12f;
        void Awake() => path.enabled = false;
        void LateUpdate()
        {
            if (path.positionCount < 2) return;
            Vector3 start = path.GetPosition(0), end = path.GetPosition(1);
            hookModel.position = end;
            hookModel.rotation = Quaternion.LookRotation((end-start).normalized, Vector3.up);
            Vector3 previous = start;
            for (int i = 0; i < ropeSegments.Length; i++)
            {
                float t = (i + 1f) / ropeSegments.Length;
                Vector3 next = Vector3.Lerp(start, end, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * slack);
                var segment = ropeSegments[i];
                segment.position = (previous + next) * 0.5f;
                segment.rotation = Quaternion.FromToRotation(Vector3.up, next - previous);
                segment.localScale = new Vector3(ropeRadius, Vector3.Distance(previous, next), ropeRadius);
                previous = next;
            }
        }
    }
}
