using UnityEngine;

// Parent the grip pair to Corpse at identity. Pose takes normalized time.
namespace Rainbow.Playtest.V3Art
{
public sealed class CorpseDragPose : MonoBehaviour
{
    public const float Duration = 1.25f;
    Transform body;
    Vector3 startPosition;
    Quaternion startRotation;
    Grip sleeve, hem;
    // Lowest leading vertex of the existing shroud as the feet clear the rail.
    static readonly Vector3 EntryHem = new Vector3(.880f, .020f, .242f);
    float previousTravel;
    bool enteredWater;
    int splashId;
    RiseFX splashOwner;

    void ResetEntry()
    {
        if (splashOwner && splashId != 0) splashOwner.Stop(splashId);
        splashId = 0;
        enteredWater = false;
    }

    sealed class Grip
    {
        readonly Transform arm;
        readonly Vector3 contact;
        readonly Quaternion rotation;
        readonly SkinnedMeshRenderer skin;
        readonly int clench;

        public Grip(Transform arm)
        {
            this.arm = arm;
            contact = arm.localPosition;
            rotation = arm.localRotation;
            skin = arm.GetComponentInChildren<SkinnedMeshRenderer>(true);
            clench = skin && skin.sharedMesh ? skin.sharedMesh.GetBlendShapeIndex("Clench") : -1;
        }

        public void Pose(float time, float delay, float lift)
        {
            float reach = Ease(time, delay, delay + .13f);
            float closed = Ease(time, delay + .09f, delay + .19f);
            // Swing around the knuckles so the wrist can settle without sliding the grip.
            Vector3 knuckle = Vector3.up * (.39f * arm.localScale.y);
            var swing = rotation * Quaternion.AngleAxis(-21f * (1f - reach), Vector3.right);
            arm.localRotation = swing;
            arm.localPosition = contact + rotation * knuckle - swing * knuckle
                - rotation * Vector3.up * (.48f * (1f - reach))
                + Vector3.up * (lift * Mathf.Sin(reach * Mathf.PI));
            if (clench >= 0) skin.SetBlendShapeWeight(clench, 100f * closed);
        }
    }

    public void Bind(Transform corpse)
    {
        ResetEntry();
        previousTravel = 0;
        body = corpse;
        startPosition = body.localPosition;
        startRotation = body.localRotation;
        if (sleeve == null) sleeve = new Grip(transform.Find("ReachArmGrip_Sleeve"));
        if (hem == null) hem = new Grip(transform.Find("ReachArmGrip_Hem"));
    }

    static float Ease(float time, float start, float end) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, time));

    public void Pose(float travel)
    {
        if (!body) return;
        float t = Mathf.Clamp01(travel);
        sleeve.Pose(t, .025f, .12f);
        hem.Pose(t, .095f, .085f);

        PlaceBody(t);
        var fx = RiseFX.I;
        var hemPoint = body.TransformPoint(EntryHem);
        if (t < previousTravel && (t == 0 || !fx || hemPoint.y > fx.WaterHeightAt(hemPoint)))
            ResetEntry();
        if (fx && !enteredWater && t > previousTravel)
        {
            if (hemPoint.y <= fx.WaterHeightAt(hemPoint))
            {
                // Locate the crossing even when a frame skips part of the pull.
                float low = previousTravel, high = t;
                for (int i = 0; i < 9; i++)
                {
                    float mid = (low + high) * .5f;
                    PlaceBody(mid);
                    var point = body.TransformPoint(EntryHem);
                    if (point.y > fx.WaterHeightAt(point)) low = mid; else high = mid;
                }
                PlaceBody(high);
                splashOwner = fx;
                splashId = fx.EntrySplash(body.TransformPoint(EntryHem), 1.55f, (t - high) * Duration);
                enteredWater = true;
                PlaceBody(t);
            }
        }
        previousTravel = t;
    }

    void PlaceBody(float t)
    {
        float load = Ease(t, .25f, .34f);
        float yank = Ease(t, .34f, .51f);
        float overboard = Ease(t, .47f, .84f);
        float drop = Ease(t, .44f, .92f);
        var offset = new Vector3(.05f * load + .37f * yank + .32f * overboard,
            .025f * load + .025f * yank - 1.32f * drop,
            .06f * load + 1.03f * yank + .94f * overboard);
        body.localPosition = startPosition + startRotation * offset;
        body.localRotation = startRotation * Quaternion.Euler(
            -5f * load + 19f * yank + 36f * drop,
            -13f * yank + 6f * overboard,
            5f * load - 18f * yank - 8f * drop);
    }
}
}
