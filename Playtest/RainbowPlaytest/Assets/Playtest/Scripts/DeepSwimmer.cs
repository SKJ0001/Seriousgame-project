using UnityEngine;
using UnityEngine.Rendering;

namespace Rainbow.Playtest
{
    // Owns the deforming copy. Scene changes can interrupt either ending mid-swim.
    public sealed class DeepSwimmer : MonoBehaviour
    {
        Mesh mesh;
        Vector3[] rest, bent;
        int axis;
        Bounds bounds;

        public static DeepSwimmer Create(MeshFilter source, int layer, float length, Vector3 heading)
        {
            var body = new GameObject("Passing deep human", typeof(MeshFilter), typeof(MeshRenderer));
            body.layer = layer;
            var swimmer = body.AddComponent<DeepSwimmer>();
            swimmer.mesh = Instantiate(source.sharedMesh);
            swimmer.mesh.MarkDynamic();
            swimmer.rest = swimmer.mesh.vertices;
            swimmer.bent = new Vector3[swimmer.rest.Length];
            swimmer.bounds = swimmer.mesh.bounds;
            var size = swimmer.bounds.size;
            swimmer.axis = size.z >= size.y ? 2 : 1;

            body.GetComponent<MeshFilter>().sharedMesh = swimmer.mesh;
            var renderer = body.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;
            if (layer == 31) renderer.shadowCastingMode = ShadowCastingMode.Off;
            Vector3 localHead = swimmer.axis == 2 ? Vector3.forward : Vector3.up;
            body.transform.rotation = Quaternion.LookRotation(heading) * Quaternion.FromToRotation(localHead, Vector3.forward);
            body.transform.localScale = Vector3.one * (length / size[swimmer.axis]);
            return swimmer;
        }

        public void Swim(Vector3 position, float phase)
        {
            transform.position = position;
            float length = bounds.size[axis];
            for (int j = 0; j < rest.Length; j++)
            {
                float tail = Mathf.InverseLerp(bounds.max[axis], bounds.min[axis], rest[j][axis]);
                bent[j] = rest[j];
                bent[j].x += length * (.012f + .079f * tail) * Mathf.Sin(phase - 6 * tail);
            }
            mesh.vertices = bent;
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }
    }
}
