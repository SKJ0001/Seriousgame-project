using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rainbow.Funeral
{
    // This component presents the choices supplied by the host. It does not score them.
    public sealed class FuneralDisplay : MonoBehaviour
    {
        [Serializable] public class Choice
        {
            public string id, item, itemKey, model, slot, word, concept, monologue, part, method;
            public Vector3 position, forward, up, anchor, wrist;
            public float scale;
            public float[] referenceCm, angles;
        }

        [Serializable] public class Route
        {
            public string a, b;
            public Vector3[] points;
        }

        [Serializable] public class Layout
        {
            public Choice[] choices;
            public Route[] routes;
        }

        [Serializable] public class View
        {
            public GameObject holder;
            public Transform loop;
            public Renderer[] objects;
            public Collider[] targets;
            public GameObject baby;
        }

        public TextAsset layoutFile, wordMap;
        public View[] views;
        public Material pink, selectedPink;
        public const float ThreadWidth = .0028f;
        public event Action<Choice> SelectionChanged;
        public event Action<Choice, Choice> Linked;
        Layout layout;
        public Layout Data => layout ??= JsonUtility.FromJson<Layout>(layoutFile.text);
        readonly Dictionary<(int,int),LineRenderer> links = new();
        int selected = -1;
        public int LinkCount => links.Count;
        public Choice Selected => selected < 0 ? null : Data.choices[selected];
        public bool Ready
        {
            get
            {
                for (int i = 0; i < views.Length; i += 3)
                    if (!views[i].holder.activeSelf && !views[i+1].holder.activeSelf &&
                        !views[i+2].holder.activeSelf) return false;
                return views.Length == 36;
            }
        }

        public int IndexOf(string id) => Array.FindIndex(Data.choices, c => c.id == id);
        public Choice Place(string id)
        {
            int index = IndexOf(id);
            if (index < 0) throw new ArgumentException("Unknown choice " + id);
            if (views[index].holder.activeSelf) return Data.choices[index];
            int first = index / 3 * 3;
            for (int i = first; i < first + 3; i++)
            {
                if (!views[i].holder.activeSelf) continue;
                if (selected == i) Select(-1);
                foreach (var edge in new List<(int,int)>(links.Keys))
                    if (edge.Item1 == i || edge.Item2 == i) Remove(edge);
                views[i].holder.SetActive(false);
            }
            views[index].holder.SetActive(true);
            return Data.choices[index];
        }

        public void SetBabyVisible(bool visible)
        {
            foreach (var view in views)
                if (view.baby) view.baby.SetActive(visible);
        }

        public void ResetDisplay()
        {
            Select(-1);
            foreach (var key in new List<(int,int)>(links.Keys)) Remove(key);
            foreach (var view in views) view.holder.SetActive(false);
            SetBabyVisible(true);
        }

        void Remove((int,int) key)
        {
            GameObject strand = links[key].gameObject;
            links.Remove(key);
            strand.SetActive(false);
            if (Application.isPlaying) Destroy(strand);
            else DestroyImmediate(strand);
        }

        public bool Unlink(string a, string b)
        {
            int i = IndexOf(a), j = IndexOf(b);
            var key = (Math.Min(i,j),Math.Max(i,j));
            if (!links.ContainsKey(key)) return false;
            Remove(key);
            return true;
        }

        public bool Connect(string a, string b)
        {
            int i = IndexOf(a), j = IndexOf(b);
            if (!Ready || i < 0 || j < 0 || i / 3 == j / 3) return false;
            if (!views[i].holder.activeSelf || !views[j].holder.activeSelf) return false;
            if (i > j) (i,j) = (j,i);
            if (links.ContainsKey((i,j))) return false;
            Choice first = Data.choices[i], last = Data.choices[j];
            Route route = Array.Find(Data.routes, r => r.a == first.slot && r.b == last.slot ||
                                                    r.b == first.slot && r.a == last.slot);
            if (route == null) throw new InvalidOperationException(first.slot + " / " + last.slot);
            var strand = new GameObject("Thread_" + first.slot + "_" + last.slot);
            strand.transform.SetParent(transform, false);
            strand.layer = gameObject.layer;
            var line = strand.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = pink;
            line.widthMultiplier = ThreadWidth * Mathf.Abs(transform.lossyScale.x);
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.positionCount = route.points.Length;
            line.SetPositions(route.points);
            links.Add((i,j),line);
            Linked?.Invoke(first,last);
            return true;
        }

        void Mark(int index, bool on)
        {
            var view = views[index];
            var ring = view.loop;
            ring.GetComponent<Renderer>().sharedMaterial = on ? selectedPink : pink;
            var block = new MaterialPropertyBlock();
            foreach (var r in view.objects)
            {
                if (!r) continue;
                var mat = r.sharedMaterial;
                r.GetPropertyBlock(block);
                foreach (var key in new[]{"_BaseColor","_RimColor","_Color"})
                    if (mat.HasProperty(key))
                        block.SetColor(key,on ? new Color(1.6f,.64f,.89f) : mat.GetColor(key));
                r.SetPropertyBlock(block);
            }
        }

        public void CancelSelection() => Select(-1);
        void Select(int index)
        {
            if (selected >= 0) Mark(selected,false);
            selected = index;
            if (selected >= 0) Mark(selected,true);
            SelectionChanged?.Invoke(Selected);
        }

        // Pass the ray from the actual world camera after the host maps its viewport.
        public Choice Pick(Ray ray)
        {
            // A click on the ring takes precedence over a nearby prop's mesh.
            int ringHit = -1;
            float bestOffset = float.PositiveInfinity;
            for (int i = 0; i < views.Length; i++)
            {
                var loop = views[i].loop;
                if (!loop.gameObject.activeInHierarchy ||
                    !loop.GetComponent<SphereCollider>().Raycast(ray,out _,float.PositiveInfinity)) continue;
                float offset = Vector3.Cross(loop.position-ray.origin,ray.direction).sqrMagnitude;
                if (offset < bestOffset) { bestOffset = offset; ringHit = i; }
            }
            if (ringHit >= 0) return Data.choices[ringHit];
            float closest = float.PositiveInfinity;
            int hit = -1;
            for (int i = 0; i < views.Length; i++)
            {
                if (!views[i].holder.activeInHierarchy) continue;
                foreach (Collider target in views[i].targets)
                {
                    if (!target || !target.gameObject.activeInHierarchy) continue;
                    if (!target.Raycast(ray,out var info,closest)) continue;
                    closest = info.distance;
                    hit = i;
                }
            }
            return hit < 0 ? null : Data.choices[hit];
        }

        public Choice Click(Ray ray)
        {
            if (!Ready) return null;
            Choice choice = Pick(ray);
            if (choice == null) return null;
            int index = IndexOf(choice.id);
            if (selected < 0) Select(index);
            else
            {
                var start = Selected;
                Select(-1);
                if (start.id != choice.id) Connect(start.id,choice.id);
            }
            return choice;
        }
    }
}
