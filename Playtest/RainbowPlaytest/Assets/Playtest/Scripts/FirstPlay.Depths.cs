using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        IEnumerator SinkPastSwimmers(Image shade, V2Art.OilBubbles foam)
        {
            var human = lens.parent.Find("DeepHuman");
            var source = human ? human.GetComponentInChildren<MeshFilter>(true) : null;
            if (!source || !source.sharedMesh)
            {
                yield return Animate(1.2f, t => Darken(shade, t));
                yield break;
            }
            var softened = new System.Collections.Generic.Dictionary<Material, Material>();
            var shader = Resources.Load<Shader>("SubmergedCity");
            var buildings = new System.Collections.Generic.List<(Renderer renderer, Material[] original)>();
            foreach (Transform prop in lens.parent)
            {
                if (!shader || !(prop.name == "UnderCity" || prop.name.StartsWith("Building"))) continue;
                foreach (var r in prop.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.gameObject.layer == 31) continue;
                    var original = r.sharedMaterials;
                    buildings.Add((r, original));
                    r.sharedMaterials = System.Array.ConvertAll(original, m => {
                        if (!m) return m;
                        if (!softened.TryGetValue(m, out var underwater))
                        {
                            underwater = new Material(shader);
                            if (m.HasProperty("_MainTex")) underwater.mainTexture = m.GetTexture("_MainTex");
                            softened[m] = underwater;
                        }
                        return underwater;
                    });
                }
            }
            var material = source.GetComponent<MeshRenderer>().sharedMaterial;
            var start = real.transform.position;
            var rotation = real.transform.rotation;
            var forward = Vector3.ProjectOnPlane(real.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            var across = Vector3.Cross(Vector3.up, forward);
            var towardDepths = Quaternion.LookRotation(forward + Vector3.down * .16f);
            var swimmers = new MeshFilter[4];
            var rest = source.sharedMesh.vertices;
            var bent = new Vector3[rest.Length];
            var bounds = source.sharedMesh.bounds;
            // 모델의 긴 축을 따라 위상이 흐르면 팔과 머리에 이어 꼬리가 늦게 휜다.
            int axis = bounds.size.z >= bounds.size.y ? 2 : 1;
            float length = bounds.size[axis];
            for (int i = 0; i < swimmers.Length; i++)
            {
                var swimmer = new GameObject("Passing deep human", typeof(MeshFilter), typeof(MeshRenderer));
                swimmers[i] = swimmer.GetComponent<MeshFilter>();
                swimmers[i].sharedMesh = Instantiate(source.sharedMesh);
                swimmers[i].sharedMesh.MarkDynamic();
                swimmer.GetComponent<MeshRenderer>().sharedMaterial = material;
                Vector3 heading = across * (i % 2 == 0 ? 1 : -1) + forward * .17f;
                var localHead = axis == 2 ? Vector3.forward : Vector3.up;
                swimmer.transform.rotation = Quaternion.LookRotation(heading.normalized) * Quaternion.FromToRotation(localHead, Vector3.forward);
                swimmer.transform.localScale = Vector3.one * ((1.9f + i * .17f) / length);
            }
            yield return Animate(4.6f, t => {
                real.transform.position = start + (Vector3.down * 2.9f + forward * .9f) * t;
                real.transform.rotation = Quaternion.Slerp(rotation, towardDepths, Mathf.SmoothStep(0, 1, t * 3.8f));
                foam.SetFall(Mathf.Lerp(.65f, 1, t * 2.8f));
                for (int i = 0; i < swimmers.Length; i++)
                {
                    var swimmer = swimmers[i];
                    float along = (t - .17f * i) * 6.8f - 1.05f;
                    swimmer.transform.position = start + forward * (2.5f + .65f * i)
                        + across * (i % 2 == 0 ? along : -along) + Vector3.down * (.58f + .75f * i);
                    for (int j = 0; j < rest.Length; j++)
                    {
                        float tail = Mathf.InverseLerp(bounds.max[axis], bounds.min[axis], rest[j][axis]);
                        bent[j] = rest[j];
                        bent[j].x += length * (.012f + .079f * tail) * Mathf.Sin(16 * t - 6 * tail + i);
                    }
                    swimmer.sharedMesh.vertices = bent;
                }
                Darken(shade, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, 1, t)));
            });
            foreach (var building in buildings) building.renderer.sharedMaterials = building.original;
            foreach (var m in softened.Values) Destroy(m);
            foreach (var swimmer in swimmers)
            {
                Destroy(swimmer.sharedMesh);
                Destroy(swimmer.gameObject);
            }
        }

        // Two or three deep humans swim slow loops to the right of the rising eye, on the
        // right-eye layer only. Call with the elapsed seconds; a negative value removes them.
        System.Action<float> AscentSwimmers(Quaternion view)
        {
            var human = lens.parent.Find("DeepHuman");
            var source = human ? human.GetComponentInChildren<MeshFilter>(true) : null;
            if (!source || !source.sharedMesh || !inspect.textSurface) return null;
            var ink = new Material(inspect.textSurface);
            ink.SetFloat("_Silhouette", .85f);
            ink.SetFloat("_ZWrite", 0);
            ink.renderQueue = 2950;
            var rest = source.sharedMesh.vertices;
            var bounds = source.sharedMesh.bounds;
            int axis = bounds.size.z >= bounds.size.y ? 2 : 1;
            float length = bounds.size[axis];
            var localHead = axis == 2 ? Vector3.forward : Vector3.up;
            var forward = Vector3.ProjectOnPlane(view * Vector3.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            var across = Vector3.Cross(Vector3.up, forward);
            const int count = 3;
            var swimmers = new MeshFilter[count];
            var bent = new Vector3[rest.Length];
            for (int i = 0; i < count; i++)
            {
                var swimmer = new GameObject("Ascent deep human", typeof(MeshFilter), typeof(MeshRenderer));
                swimmer.layer = 31;
                swimmers[i] = swimmer.GetComponent<MeshFilter>();
                swimmers[i].sharedMesh = Instantiate(source.sharedMesh);
                swimmers[i].sharedMesh.MarkDynamic();
                var r = swimmer.GetComponent<MeshRenderer>();
                r.sharedMaterial = ink;
                r.shadowCastingMode = ShadowCastingMode.Off;
                swimmer.transform.localScale = Vector3.one * ((1.25f + .2f * i) / length);
            }
            return seconds => {
                if (seconds < 0)
                {
                    foreach (var s in swimmers) { Destroy(s.sharedMesh); Destroy(s.gameObject); }
                    Destroy(ink);
                    return;
                }
                for (int i = 0; i < count; i++)
                {
                    // Each loop sits in the right half of the rising eye's view and slowly falls
                    // behind as the eye climbs, so the humans stay below while it surfaces.
                    var eye = real.transform;
                    float climb = Mathf.Clamp01(seconds / Mathf.Max(.1f, riseEyeSeconds));
                    var centre = eye.position + eye.rotation * new Vector3(.55f + .42f * i, .35f - .38f * i - 1.6f * climb * climb, 2.5f + .55f * i);
                    float radius = .55f + .15f * i, speed = (i % 2 == 0 ? 1 : -1) * (.9f - .1f * i);
                    float angle = speed * seconds + 2.1f * i;
                    var offset = forward * Mathf.Cos(angle) + across * Mathf.Sin(angle);
                    var tangent = (-forward * Mathf.Sin(angle) + across * Mathf.Cos(angle)) * Mathf.Sign(speed);
                    var tr = swimmers[i].transform;
                    tr.position = centre + offset * radius + Vector3.up * (.18f * Mathf.Sin(1.3f * seconds + i));
                    tr.rotation = Quaternion.LookRotation(tangent + Vector3.up * .12f * Mathf.Cos(1.3f * seconds + i))
                        * Quaternion.FromToRotation(localHead, Vector3.forward);
                    for (int j = 0; j < rest.Length; j++)
                    {
                        float tail = Mathf.InverseLerp(bounds.max[axis], bounds.min[axis], rest[j][axis]);
                        bent[j] = rest[j];
                        bent[j].x += length * (.012f + .07f * tail) * Mathf.Sin(5.5f * seconds - 6 * tail + i);
                    }
                    swimmers[i].sharedMesh.vertices = bent;
                    swimmers[i].sharedMesh.RecalculateBounds();
                }
            };
        }

        Camera upperEye;
        RenderTexture upperTarget;
        void BeforeUpper(ScriptableRenderContext context, Camera camera)
        {
            if (camera == upperEye) words.ApplyCameraEye(false);
        }
        void AfterUpper(ScriptableRenderContext context, Camera camera)
        {
            if (camera == upperEye) words.ApplyCameraEye(true);
        }
        void ReleaseUpperCamera()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeUpper;
            RenderPipelineManager.endCameraRendering -= AfterUpper;
            if (upperEye)
            {
                upperEye.enabled = false;
                upperEye.targetTexture = null;
                Destroy(upperEye.gameObject);
                upperEye = null;
            }
            if (upperTarget) RenderTexture.ReleaseTemporary(upperTarget);
            upperTarget = null;
        }

        IEnumerator RaftLogo(Art.EndingSequence ending, Vector3 chest, bool survives, Image leftShade, Image rightShade, Art.EyeFX fx)
        {
            Transform deck = lens.parent.Find("RaftDeck");
            var deckBounds = deck.GetComponentInChildren<Renderer>().bounds;
            foreach (var plank in deck.GetComponentsInChildren<Renderer>())
                deckBounds.Encapsulate(plank.bounds);
            var centre = deckBounds.center;
            centre.y = deckBounds.max.y + .10f;
            if (survives)
            {
                // The hem hangs below the crossed legs. Seat the legs on the boards.
                const float legBottom = -.38f;
                var player = ending.seatedPlayer;
                float correction = deckBounds.max.y - .008f - player.TransformPoint(Vector3.up * legBottom).y;
                player.position += Vector3.up * correction;
                chest += Vector3.up * correction;
                player.GetComponentInChildren<MeshRenderer>().enabled = true;
            }
            var subject = survives ? chest : centre;
            var city = lens.parent.Find("UnderCity");
            if (city) city.gameObject.SetActive(false);
            words.SetEye(true);
            var surfaceEnd = SurfacedEye + Vector3.up * .95f;
            var endView = Quaternion.LookRotation(centre - surfaceEnd);
            float lensAngle = survives ? 24 : RaftFov;
            var startAt = survives ? Vector3.Lerp(subject, surfaceEnd, .56f) : surfaceEnd;
            startAt.y = SurfacedEye.y + .13f;
            var direction = Quaternion.LookRotation(subject - startAt);
            var across = direction * Vector3.right;
            real.rect = new Rect(0, 0, 1, 1);
            real.ResetAspect();
            float offset = Vector3.Distance(startAt, subject) * Mathf.Tan(lensAngle * .5f * Mathf.Deg2Rad) * real.aspect * .54f;
            var surfaced = startAt - across * offset;
            var submerged = new Vector3(surfaced.x, -5.4f, surfaced.z);
            right.uvRect = new Rect(.5f, 0, .5f, 1);
            joinedEyes = true;
            Shader.SetGlobalFloat("_EyeAscent", 1);
            real.fieldOfView = lensAngle;
            // 12/17 feedback #13: evolved humans circle in the deep while the right eye rises.
            var ascentSwimmers = AscentSwimmers(direction);
            yield return Animate(riseEyeSeconds, t => {
                float u = Mathf.SmoothStep(0, 1, t);
                var pos = Vector3.Lerp(submerged, surfaced, u);
                var tilt = direction * Quaternion.Euler(-73 * (1-u), 0, -14 * (1-u));
                real.transform.SetPositionAndRotation(pos, tilt);
                Darken(rightShade, 1 - Mathf.SmoothStep(0, 1, t * 2.6f));
                ascentSwimmers?.Invoke(t * riseEyeSeconds);
            });
            ascentSwimmers?.Invoke(-1);
            yield return new WaitForSeconds(survives ? 4f : 1.15f);

            // Both halves crop a single full-width projection. The deck crosses the seam as the camera trucks.
            yield return Animate(2.2f, t => {
                float u = Mathf.SmoothStep(0, 1, t);
                real.transform.SetPositionAndRotation(Vector3.Lerp(surfaced, surfaceEnd, u), Quaternion.Slerp(direction, endView, u));
                real.fieldOfView = Mathf.Lerp(lensAngle, RaftFov, u);
                Darken(leftShade, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.01f, .23f, t)));
            });
            upperTarget = RenderTexture.GetTemporary(target.descriptor);
            upperTarget.filterMode = FilterMode.Point;
            upperEye = new GameObject("Upper lens camera").AddComponent<Camera>();
            upperEye.CopyFrom(text);
            upperEye.transform.SetPositionAndRotation(text.transform.position, text.transform.rotation);
            upperEye.projectionMatrix = text.projectionMatrix;
            upperEye.targetTexture = upperTarget;
            upperEye.backgroundColor = words.paper;
            upperEye.GetUniversalAdditionalCameraData().SetRenderer(3);
            RenderPipelineManager.beginCameraRendering += BeforeUpper;
            RenderPipelineManager.endCameraRendering += AfterUpper;
            var upper = Art.UiBits.Rect("Left upper eye", right.transform.parent).gameObject.AddComponent<RawImage>();
            upper.raycastTarget = false;
            Art.UiBits.Stretch(upper.rectTransform);
            upper.rectTransform.anchorMax = new Vector2(.5f, 1);
            upper.texture = upperTarget;
            upper.uvRect = new Rect(0, 0, .5f, 1);
            yield return Animate(.27f, t => fx.Noise(true, 1 - .5f * t));
            fx.Clear();
            yield return new WaitForSeconds(1);
            yield return Animate(.23f, t => fx.Noise(true, t));
            upper.enabled = false;
            upper.texture = null;
            ReleaseUpperCamera();
            Destroy(upper.gameObject);
            yield return Animate(.23f, t => fx.Noise(true, 1 - t));
            fx.Clear();
            yield return Animate(1.2f, t => {
                float split = Mathf.SmoothStep(.5f, 1, t);
                right.rectTransform.anchorMin = new Vector2(split, 0);
                right.uvRect = new Rect(split, 0, 1 - split, 1);
                if (title && t > .55f) title.gameObject.SetActive(true);
            });
            right.enabled = false;
            Shader.SetGlobalFloat("_EyeAscent", 0);
        }
    }
}
