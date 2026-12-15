using System.Collections;
using UnityEngine;
using UnityEngine.UI;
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
            foreach (var swimmer in swimmers)
            {
                Destroy(swimmer.sharedMesh);
                Destroy(swimmer.gameObject);
            }
        }

        IEnumerator RaftLogo(Art.EndingSequence ending, Vector3 chest, bool survives, Image leftShade, Image rightShade, Art.EyeFX fx)
        {
            Transform deck = lens.parent.Find("RaftDeck");
            Vector3 centre = deck.GetComponentInChildren<Renderer>().bounds.center + Vector3.up * .16f;
            Vector3 subject = survives ? chest : centre;
            float halfAspect = right.rectTransform.rect.width / right.rectTransform.rect.height;
            words.SetEye(true);
            if (survives) ending.seatedPlayer.GetComponentInChildren<MeshRenderer>().enabled = true;
            text.fieldOfView = survives ? 25 : RaftFov;
            yield return Animate(riseEyeSeconds, t => {
                var pos = Vector3.Lerp(SunkenEye, SurfacedEye, Mathf.SmoothStep(0, 1, t));
                var look = Vector3.Lerp(pos + Vector3.up * 3 + Vector3.forward * .3f, subject, Mathf.SmoothStep(0,1,t));
                AimCamera(text, pos, look);
                Shader.SetGlobalFloat("_EyeAscent", 1 - t);
                text.transform.Rotate(Vector3.forward, -48 * (1 - t) * (1 - t), Space.Self);
                Darken(rightShade, 1 - Mathf.SmoothStep(0, 1, t * 3));
            });
            yield return new WaitForSeconds(survives ? Mathf.Max(4.5f, finalHold) : 1.5f);

            Vector3 end = SurfacedEye + text.transform.right * .95f + Vector3.up * .43f;
            var from = text.transform.rotation;
            var to = Quaternion.LookRotation(centre - end);
            real.rect = new Rect(0, 0, 1, 1);
            real.fieldOfView = RaftFov;
            float beforeFov = text.fieldOfView;
            yield return Animate(1.6f, t => {
                float u = Mathf.SmoothStep(0, 1, t);
                text.transform.SetPositionAndRotation(Vector3.Lerp(SurfacedEye, end, u), Quaternion.Slerp(from, to, u));
                real.transform.SetPositionAndRotation(text.transform.position, text.transform.rotation);
                Darken(leftShade, 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,u)));
                text.aspect = Mathf.Lerp(halfAspect, halfAspect * 2, u);
                text.fieldOfView = Mathf.Lerp(beforeFov, RaftFov, u);
                right.uvRect = new Rect(.5f * u, 0, 1 - .5f * u, 1);
            });
            real.rect = new Rect(0, 0, 1, 1);
            real.fieldOfView = RaftFov;
            real.transform.SetPositionAndRotation(end, to);
            // 오른눈의 마지막 아랫눈 영상을 유지한 채 같은 위치의 왼눈만 전환한다.
            var still = RenderTexture.GetTemporary(target.descriptor);
            still.filterMode = FilterMode.Point;
            Graphics.Blit(target, still);
            right.texture = still;
            var upper = Art.UiBits.Rect("Left upper eye", right.transform.parent).gameObject.AddComponent<RawImage>();
            upper.raycastTarget = false;
            Art.UiBits.Stretch(upper.rectTransform);
            upper.rectTransform.anchorMax = new Vector2(.5f, 1);
            upper.texture = target;
            upper.uvRect = new Rect(0, 0, .5f, 1);
            words.SetEye(false);
            yield return Animate(.27f, t => {
                fx.Noise(true, 1 - .5f * t);

            });
            fx.Clear();
            yield return new WaitForSeconds(1);
            yield return Animate(.23f, t => fx.Noise(true, t));
            upper.enabled = false;
            words.SetEye(true);
            yield return null;
            right.texture = target;
            RenderTexture.ReleaseTemporary(still);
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
        }
    }
}
