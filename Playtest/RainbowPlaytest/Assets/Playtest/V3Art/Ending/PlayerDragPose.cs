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
    int sleeve = -1, legs = -1, clench = -1, brace, reachPose;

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
            brace = coat.sharedMesh.GetBlendShapeIndex("CrawlBrace");
            reachPose = coat.sharedMesh.GetBlendShapeIndex("CrawlReach");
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

    Mesh firstPersonSleeve;

    // The text camera already owns its renderer of the complete body. Inside the hood
    // the left camera sees the same animated sleeve, isolated by the cuff shape key.
    public void ShowFirstPersonSleeve()
    {
        var source = coat.sharedMesh;
        var displacement = new Vector3[source.vertexCount];
        source.GetBlendShapeFrameVertices(sleeve, 0, displacement, null, null);
        firstPersonSleeve = Instantiate(source);
        for (int sub = 0; sub < source.subMeshCount; sub++)
        {
            var triangles = source.GetTriangles(sub);
            var kept = new System.Collections.Generic.List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (displacement[triangles[i]].sqrMagnitude + displacement[triangles[i+1]].sqrMagnitude
                    + displacement[triangles[i+2]].sqrMagnitude < .000001f) continue;
                kept.Add(triangles[i]);
                kept.Add(triangles[i+1]);
                kept.Add(triangles[i+2]);
            }
            firstPersonSleeve.SetTriangles(kept, sub, false);
        }
        coat.sharedMesh = firstPersonSleeve;
    }

    void OnDestroy() { if (firstPersonSleeve) Destroy(firstPersonSleeve); }

    const float CrawlYaw = -107f;
    public const float CrawlDistance = .99f;
    public static readonly Vector3 CrawlDirection = Quaternion.Euler(0, CrawlYaw, 0) * Vector3.forward;
    static readonly Vector3 HeadLow = new(-.07f, -.015f, .35f);
    static readonly Vector3 CuffLow = new(-.21f, -.365f, .37f);
    public Vector3 CrawlEye => player.TransformPoint(HeadLow);

    public void Crawl(float t)
    {
        float down = Ease(t, 0, .30f);
        float travel = Ease(t, .20f, 1);
        float phase = travel * 4 * Mathf.PI;
        float extend = (1 - Mathf.Cos(phase)) * .5f;
        // Fingers reach ahead, then the planted hand draws the hips after it.
        float advance = travel + .045f * Mathf.Sin(phase);
        player.localPosition = CrawlDistance * advance * CrawlDirection + new Vector3(0, .021f * extend, .035f * Mathf.Sin(phase));
        player.localRotation = Quaternion.Euler(0, CrawlYaw * down, 3 * Mathf.Sin(phase));
        coat.SetBlendShapeWeight(sleeve, 0);
        coat.SetBlendShapeWeight(legs, 0);
        coat.SetBlendShapeWeight(brace, 100 * down * (1 - extend));
        coat.SetBlendShapeWeight(reachPose, 100 * down * extend);
        Contact = player.TransformPoint(Vector3.Lerp(CuffSeated, CuffLow + Vector3.forward * (.2f * extend), down));
    }

    public void Seize(float grasp, float struggle, float yank)
    {
        Crawl(1);
        player.localPosition += new Vector3(.095f * struggle - 1.62f * yank,
            .04f * Mathf.Abs(struggle) + .12f * Mathf.Sin(Mathf.PI * yank) - 1.46f * yank * yank, .08f * yank);
        player.localRotation *= Quaternion.Euler(-5 * struggle + 22 * yank, 3 * struggle, 4 * struggle + 29 * yank);
        Contact = player.TransformPoint(CuffLow);
        var towards = new Vector3(1, .24f - .18f * yank, .10f).normalized;
        arm.localRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, towards), towards);
        var palm = transform.InverseTransformPoint(Contact) + arm.localRotation * new Vector3(0, -.012f, .049f);
        arm.localPosition = palm - arm.localRotation * (Knuckle * arm.localScale.y)
            + new Vector3(-.85f, -.53f, -.18f) * (1 - grasp);
        fingers.SetBlendShapeWeight(clench, 100 * Ease(grasp, .55f, 1));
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
