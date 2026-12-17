using System.Collections.Generic;
using UnityEngine;

// Body-local coordinates. Refill a dedicated readable mesh with a stable seed per link.
// Full width 0.0065f is a starting point. Use Cull Off and vertex COLOR * white tint
// (alpha ~0.82). Keep the existing _Id branch for the right-eye mask.
public static class TwistedRibbon
{
    // Reused on the Unity main thread. Mesh.Set* copies each stream.
    static readonly List<Vector3> path = new List<Vector3>(24);
    static readonly List<Vector3> positions = new List<Vector3>(512);
    static readonly List<Vector3> normals = new List<Vector3>(512);
    static readonly List<Color32> colors = new List<Color32>(512);
    static readonly List<Vector2> uv = new List<Vector2>(512);
    static readonly List<int> indices = new List<int>(768);

    struct Section
    {
        public Vector3 left, fold, right;
        public float distance;
    }

    static float Variation(uint n)
    {
        unchecked {
            n ^= n >> 16; n *= 0x7feb352du;
            n ^= n >> 15; n *= 0x846ca68bu;
            n ^= n >> 16;
        }
        return (n & 65535u) / 65535f;
    }

    static Vector3 WidthAxis(Vector3 t)
    {
        var axis = Vector3.Cross(Vector3.up, t);
        if (axis.sqrMagnitude < 0.0001f) axis = Vector3.Cross(Vector3.forward, t);
        return axis.normalized;
    }

    static Section Slice(Vector3 center, Vector3 t, Vector3 axis, float s,
                         float width, float phase, float rate, float hand)
    {
        // Twist is measured from the fixed end in metres, so the pattern stays
        // on the cloth while Drape grows the last link.
        float a = hand * (s * rate + 0.23f * Mathf.Sin(22f * s + phase))
                  + 0.27f * Mathf.Sin(phase);
        var across = axis * Mathf.Cos(a) + Vector3.Cross(t, axis) * Mathf.Sin(a);
        var face = Vector3.Cross(t, across);
        float half = width * (0.48f + 0.022f * Mathf.Sin(35f*s + phase));
        // An off-centre shallow crease keeps a thin edge visible at a quarter turn.
        return new Section {
            left = center - half * across,
            right = center + half * across,
            fold = center + half * (0.105f * across + 0.155f * face),
            distance = s
        };
    }

    static void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                      float start, float end, float lo, float hi, Color pink, float tone)
    {
        int i = positions.Count;
        var n = Vector3.Cross((c-a)+(d-b), (b-a)+(d-c));
        float length = n.magnitude;
        if (length < 1e-13f) return;
        n /= length;
        // One constant shade per panel, including on the reverse.
        float facing = Mathf.Abs(Vector3.Dot(n, new Vector3(-0.31f, 0.907f, 0.285f)));
        Color tint = pink * (tone * (0.54f + 0.38f * facing));
        tint.a = 1f;
        Color32 col = tint;
        positions.Add(a); positions.Add(b); positions.Add(c); positions.Add(d);
        uv.Add(new Vector2(lo,start)); uv.Add(new Vector2(hi,start));
        uv.Add(new Vector2(lo,end));   uv.Add(new Vector2(hi,end));
        for (int k = 0; k < 4; k++) { normals.Add(n); colors.Add(col); }
        indices.Add(i); indices.Add(i+2); indices.Add(i+1);
        indices.Add(i+1); indices.Add(i+2); indices.Add(i+3);
    }

    public static void Fill(UnityEngine.Mesh mesh, UnityEngine.Vector3[] points,
                            int count, float width, int seed)
    {
        if (!mesh) return;
        mesh.Clear(false);
        if (points == null || count < 2 || !(width > 0f) || float.IsInfinity(width)) return;
        path.Clear(); positions.Clear(); normals.Clear(); colors.Clear(); uv.Clear(); indices.Clear();
        int limit = Mathf.Min(count, points.Length);
        for (int i = 0; i < limit; i++) {
            Vector3 p = points[i];
            if (float.IsNaN(p.sqrMagnitude) || float.IsInfinity(p.sqrMagnitude)) return;
            if (path.Count == 0 || (p-path[path.Count-1]).sqrMagnitude > 1e-9f) path.Add(p);
        }
        if (path.Count < 2) return;

        uint key = unchecked((uint)seed);
        float phase = Variation(key ^ 0x7331u) * 6.2831853f;
        float rate = Mathf.PI / Mathf.Lerp(0.31f, 0.45f, Variation(key ^ 0x5bfdu));
        float hand = (key & 1u) == 0 ? 1f : -1f;
        Color pink = new Color(1f, 0.435f, 0.659f, 1f);
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) pink = pink.linear;

        Vector3 tangent = (path[1]-path[0]).normalized;
        Vector3 axis = WidthAxis(tangent);
        Section prev = Slice(path[0], tangent, axis, 0f, width, phase, rate, hand);
        float s = 0f;
        for (int i = 1; i < path.Count; i++) {
            Vector3 delta = path[i]-path[i-1];
            float span = delta.magnitude;
            Vector3 dir = delta / span;
            Vector3 next = i+1 < path.Count ? (path[i+1]-path[i]).normalized : dir;
            Vector3 joint = dir + next;
            joint = joint.sqrMagnitude < 0.0001f ? dir : joint.normalized;
            int steps = Mathf.Clamp(Mathf.CeilToInt(span / 0.037f), 1, 8);
            for (int j = 1; j <= steps; j++) {
                Vector3 t = j == steps ? joint : dir;
                // Parallel transport keeps the fabric from flipping at bends.
                axis = Quaternion.FromToRotation(tangent, t) * axis;
                axis -= t * Vector3.Dot(t, axis);
                axis = axis.sqrMagnitude < 0.0001f ? WidthAxis(t) : axis.normalized;
                tangent = t;
                float u = j / (float)steps;
                Vector3 center = j == steps ? path[i] : path[i-1] + delta*u;
                Section cur = Slice(center,t,axis,s+span*u,width,phase,rate,hand);
                Panel(prev.left,prev.fold,cur.left,cur.fold,prev.distance,cur.distance,0f,0.5525f,pink,0.94f);
                Panel(prev.fold,prev.right,cur.fold,cur.right,prev.distance,cur.distance,0.5525f,1f,pink,1f);
                prev = cur;
            }
            s += span;
        }
        if (indices.Count == 0) return;
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0,true);
    }
}
