using UnityEngine;

// F1. Root is aligned to the seated PlayerBody. Time is normalized so both eye cameras
// can sample the same pose, including during pauses and in the editor preview.
namespace Rainbow.Playtest.V3Art
{
public sealed class PlayerDragPose : MonoBehaviour
{
    public const float Duration = 2.05f;
    public Transform player, arm;
    public SkinnedMeshRenderer coat, fingers;
    int sleeve = -1, legs = -1, clench = -1;

    // Centre of the left cuff in the neutral and extended Blender shape keys.
    static readonly Vector3 CuffSeated = new(-.294f, -.153f, .106f);
    static readonly Vector3 CuffExtended = new(-.501f, .239f, .106f);
    static readonly Vector3 Knuckle = new(0, .39f, 0);
    static float Ease(float t, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
    public Vector3 Contact { get; private set; }

    public void Pose(float travel)
    {
        if (sleeve < 0)
        {
            sleeve = coat.sharedMesh.GetBlendShapeIndex("SleevePull");
            legs = coat.sharedMesh.GetBlendShapeIndex("LegsRelease");
            clench = fingers.sharedMesh.GetBlendShapeIndex("Clench");
        }
        float t = Mathf.Clamp01(travel);
        float reach = Ease(t,.02f,.32f), close = Ease(t,.30f,.42f);
        float tension = Ease(t,.42f,.58f), yank = Ease(t,.51f,.70f);
        float rail = Ease(t,.63f,.82f), sink = Ease(t,.76f,1);
        float kick = Ease(t,.63f,.86f);
        player.localPosition = new Vector3(-.11f*tension - .83f*yank - .77f*rail - .54f*sink,
            .045f*tension + .18f*yank + .14f*rail - 1.95f*sink,
            .05f*yank + .13f*rail);
        player.localRotation = Quaternion.Euler(-7f*tension + 14f*sink, -8f*yank + 9f*sink,
            -4f*tension + 23f*yank + 39f*rail + 19f*sink);
        coat.SetBlendShapeWeight(sleeve, 100*tension);
        coat.SetBlendShapeWeight(legs, 100*kick);

        Vector3 cuff = player.TransformPoint(Vector3.Lerp(CuffSeated,CuffExtended,tension));
        Contact = cuff;
        // The fingers curl towards local -Z. Keep the palm on the near surface of
        // the sleeve while its centre follows the deforming forearm through the pull.
        var direction = new Vector3(1,.48f - .32f*reach + .38f*yank,-.12f).normalized;
        arm.localRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(new Vector3(0,.94f,.58f),direction),direction);
        Vector3 palm = transform.InverseTransformPoint(cuff) + arm.localRotation * new Vector3(0,-.012f,.049f);
        var approach = new Vector3(-1.57f,-.61f,-.07f)*(1-reach);
        approach.y += .19f*Mathf.Sin(Mathf.PI*reach);
        arm.localPosition = palm - arm.localRotation*(Knuckle*arm.localScale.y) + approach;
        fingers.SetBlendShapeWeight(clench,100*close);
    }

    public void Crawl(float progress)
    {
        float gait = Mathf.Sin(progress * Mathf.PI * 2);
        float brace = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress * 3));
        player.localRotation = Quaternion.Euler(20 * brace, -19 * brace, -23 * brace + gait * 3);
        player.localPosition = new Vector3(-.29f * progress, -.065f * brace, .10f * progress);
        coat.SetBlendShapeWeight(coat.sharedMesh.GetBlendShapeIndex("CrawlBrace"), (82 + 17 * gait) * brace);
        coat.SetBlendShapeWeight(legs, 28 * brace);
    }

    public void BlendOutCrawl(float t)
    {
        float carry = 1 - Ease(t,0,.38f);
        player.localRotation *= Quaternion.Euler(20*carry,-19*carry,-23*carry);
        player.localPosition += new Vector3(-.29f,-.065f,.10f)*carry;
        coat.SetBlendShapeWeight(coat.sharedMesh.GetBlendShapeIndex("CrawlBrace"),82*carry);
    }

    public void FirstPersonView(Camera camera, float time)
    {
        var eye = player.TransformPoint(new Vector3(.025f,.31f,.34f));
        float down = Ease(time,.44f,.87f);
        camera.transform.SetPositionAndRotation(eye, player.rotation *
            Quaternion.LookRotation(new Vector3(-.48f,-.16f-.75f*down,.94f)));
    }

    // The torn-out eye looks back across the boards, then follows just far enough
    // to keep the cuff and the last boot in frame at the gunwale.
    public void View(Camera camera, float time)
    {
        float follow = Ease(time,.50f,.92f);
        var target = Vector3.Lerp(new Vector3(-.33f,-.025f,.06f),new Vector3(-1.82f,-.40f,.10f),follow);
        var from = Vector3.Lerp(new Vector3(-.55f,.50f,1.47f),new Vector3(-2.23f,.57f,1.78f),follow);
        camera.transform.SetPositionAndRotation(transform.TransformPoint(from),
            transform.rotation*Quaternion.LookRotation(target-from));
    }
}
}
