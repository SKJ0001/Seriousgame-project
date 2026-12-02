using UnityEngine;

namespace Rainbow.Playtest
{
    public class TextHook : MonoBehaviour
    {
        public LineRenderer source;
        LineRenderer target;
        readonly Vector3[] points = new Vector3[5];
        void Awake() => target = GetComponent<LineRenderer>();
        void LateUpdate()
        {
            target.enabled = source.enabled;
            target.positionCount = source.positionCount;
            source.GetPositions(points);
            target.SetPositions(points);
        }
    }
}
