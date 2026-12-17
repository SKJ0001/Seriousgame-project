using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Rainbow.Playtest.V3Art
{
    // Shallow, oblique extrusion of the font silhouette. The face keeps the authored
    // glyph atlas, line breaks and the separate monocle tint on top.
    public sealed class StoryTextDepth : BaseMeshEffect
    {
        [SerializeField, Range(0, 6)] int depth = 3;
        readonly List<UIVertex> face = new();

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || depth == 0) return;
            face.Clear();
            mesh.GetUIVertexStream(face);
            mesh.Clear();
            for (int z = depth; z >= 0; z--)
            {
                int start = mesh.currentVertCount;
                foreach (var original in face)
                {
                    var v = original;
                    if (z > 0)
                    {
                        v.position += new Vector3(.75f * z, -z, z);
                        byte shade = (byte)(112 - 16 * z);
                        v.color = new Color32(shade, shade, (byte)(shade + 16), original.color.a);
                    }
                    mesh.AddVert(v);
                }
                for (int i=0; i<face.Count; i+=3) mesh.AddTriangle(start+i,start+i+1,start+i+2);
            }
        }
    }
}
