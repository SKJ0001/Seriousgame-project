using System.Collections.Generic;
using UnityEngine;

// Thin oil film that follows the salvaged item's own shape (art feedback 12/17 #3).
// The old Oil01~12 meshes were generic dripping blobs about the size of the item's
// bounding sphere. This builds the coat from the item's meshes instead and pushes it
// out a little along smoothed normals, so the silhouette stays the item's silhouette.
// The result is expressed in the shell's local space: shell.localPosition = center and
// shell.localScale = scale, both in root space. uv0 stays zero, so OilSkin draws no drips.
public static class OilCoat
{
    static readonly Dictionary<string, Mesh> cache = new();

    // space: the shell's parent (center/scale are in its local space); defaults to root.
    public static Mesh Build(Transform root, Vector3 center, float scale, float thickness, Transform space = null)
    {
        if (!space) space = root;
        var filters = new List<MeshFilter>();
        foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!f.sharedMesh || !f.sharedMesh.isReadable) continue;
            if (f.gameObject.layer == 31) continue; // right-eye word twins
            if (f.name == "Oil" || f.name == "Iridescence") continue;
            filters.Add(f);
        }
        string key = center.ToString("F4") + scale.ToString("F4") + thickness.ToString("F4");
        foreach (var f in filters) key += "|" + f.sharedMesh.GetHashCode() + (space.worldToLocalMatrix * f.transform.localToWorldMatrix).GetHashCode();
        if (cache.TryGetValue(key, out var hit) && hit) return hit;

        var pos = new List<Vector3>();
        var nrm = new List<Vector3>();
        var tri = new List<int>();
        foreach (var f in filters)
        {
            var m = f.sharedMesh;
            var toRoot = space.worldToLocalMatrix * f.transform.localToWorldMatrix;
            var v = m.vertices;
            var n = m.normals;
            int start = pos.Count;
            for (int i = 0; i < v.Length; i++)
            {
                pos.Add(toRoot.MultiplyPoint3x4(v[i]));
                nrm.Add(n.Length == v.Length ? toRoot.MultiplyVector(n[i]).normalized : Vector3.up);
            }
            for (int s = 0; s < m.subMeshCount; s++)
            {
                if (m.GetTopology(s) != MeshTopology.Triangles) continue;
                foreach (int i in m.GetTriangles(s)) tri.Add(start + i);
            }
        }

        // Average normals over vertices that share a position, so hard edges do not crack open.
        var smooth = new Dictionary<Vector3Int, Vector3>();
        Vector3Int Cell(Vector3 p) => Vector3Int.RoundToInt(p * 4000f);
        for (int i = 0; i < pos.Count; i++)
        {
            var c = Cell(pos[i]);
            smooth[c] = smooth.TryGetValue(c, out var s) ? s + nrm[i] : nrm[i];
        }
        var outV = new Vector3[pos.Count];
        for (int i = 0; i < pos.Count; i++)
        {
            var push = smooth[Cell(pos[i])];
            push = push.sqrMagnitude > 1e-8f ? push.normalized : nrm[i];
            outV[i] = (pos[i] + push * thickness - center) / scale;
        }

        var mesh = new Mesh { name = "OilCoat_" + root.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = outV;
        mesh.normals = nrm.ToArray();
        mesh.SetUVs(0, new Vector4[outV.Length]);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateBounds();
        cache[key] = mesh;
        return mesh;
    }
}
