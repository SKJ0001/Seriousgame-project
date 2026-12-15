using System.Collections;
using UnityEngine;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        public Material boxLeakMaterial;
        GameObject silhouettes;
        Material silhouetteInk;
        Coroutine silhouetteFade;
        float visibility;

        void SetSilhouettes(int group)
        {
            if (!silhouettes)
            {
                var human = lens.parent.Find("DeepHuman");
                var source = human ? human.GetComponentInChildren<MeshFilter>(true) : null;
                if (!source) return;
                silhouettes = new GameObject("Figures below the raft");
                silhouettes.transform.SetParent(lens.parent, false);
                silhouetteInk = new Material(inspect.textSurface);
                silhouetteInk.SetFloat("_Silhouette", 0);
                silhouetteInk.SetFloat("_ZWrite", 0);
                silhouetteInk.renderQueue = 2950; // 물체 뒤쪽 깊이 검사 후, 아랫눈 수면 막보다 먼저 그림
                for (int i = 0; i < 4; i++)
                {
                    var figure = new GameObject("Submerged figure", typeof(MeshFilter), typeof(MeshRenderer));
                    figure.layer = 31;
                    var pivot = figure.transform;
                    pivot.SetParent(silhouettes.transform, false);
                    float bearing = 24f + 91f * i;
                    var facing = Quaternion.Euler(0, bearing, 0);
                    pivot.position = surface.eye + facing * Vector3.forward * (5.4f + i * .83f) - Vector3.up * (2.7f + .24f * i);
                    pivot.rotation = facing * Quaternion.Euler(-81 + 5 * i, 0, i * 3);
                    pivot.localScale = Vector3.one * (.74f + i * .035f);
                    figure.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                    var renderer = figure.GetComponent<MeshRenderer>();
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.sharedMaterial = silhouetteInk;
                }
            }
            if (silhouetteFade != null) StopCoroutine(silhouetteFade);
            silhouetteFade = StartCoroutine(RevealSilhouettes(Mathf.Lerp(.025f, .48f, group / 4f)));
        }

        IEnumerator RevealSilhouettes(float strength)
        {
            float previous = visibility;
            yield return Animate(12f, t => {
                visibility = Mathf.SmoothStep(previous, strength, t);
                silhouetteInk.SetFloat("_Silhouette", visibility);
            });
        }

        IEnumerator LeakFromBox()
        {
            if (!bag.bag || !boxLeakMaterial) yield break;
            var front = bag.bag.GetComponentInChildren<MeshFilter>();
            if (!front) yield break;
            var bounds = front.sharedMesh.bounds;
            var origin = new Vector3(bounds.center.x, bounds.max.y * .7f, bounds.max.z + .003f);
            var leak = new GameObject("Blood at box seam").transform;
            leak.SetParent(front.transform, false);
            leak.localPosition = origin;
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * bounds.extents.x * .41f;
                float floor = bounds.min.y - origin.y + .005f;
                var streak = new GameObject("Blood trail").AddComponent<LineRenderer>();
                streak.transform.SetParent(leak, false);
                streak.sharedMaterial = boxLeakMaterial;
                streak.useWorldSpace = false;
                streak.generateLightingData = true;
                streak.widthMultiplier = .019f - .002f * i;
                streak.widthCurve = new AnimationCurve(new Keyframe(0,.65f),new Keyframe(.48f,.35f),new Keyframe(.72f,1),new Keyframe(1,.08f));
                streak.startColor = new Color32(128, 22, 37, 255);
                streak.endColor = new Color32(79, 13, 28, 255);
                streak.positionCount = 5;
                streak.SetPositions(new[]{new Vector3(x,0,0), new Vector3(x+.006f, floor*.44f,.002f),
                    new Vector3(x-.003f,floor,.004f), new Vector3(x+.006f,floor,.025f), new Vector3(x+.014f,floor,.053f+i*.013f)});
            }
            yield return Animate(2.1f, t => leak.localScale = new Vector3(1, Mathf.Max(.01f,t), Mathf.SmoothStep(.01f,1,t)));
        }
    }
}
