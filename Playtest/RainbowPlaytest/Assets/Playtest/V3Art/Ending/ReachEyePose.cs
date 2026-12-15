using UnityEngine;

// Parent the prefab to the seated camera at identity. Call Pose(0..1) during E4.
namespace Rainbow.Playtest.V3Art
{
public sealed class ReachEyePose : MonoBehaviour
{
    public Transform arm;

    public void Pose(float reach)
    {
        reach = Mathf.Clamp01(reach);
        var roll = Quaternion.Slerp(Quaternion.Euler(-28, 154, -48), Quaternion.Euler(-12, 174, -33), reach);
        var palm = Vector3.Lerp(new Vector3(-.40f, -.10f, 1.48f), new Vector3(.095f, .005f, .20f), reach);
        const float scale = 2.15f;
        arm.localRotation = roll;
        arm.localScale = Vector3.one * scale;
        arm.localPosition = palm - roll * (Vector3.up * (.35f * scale));
    }
}
}
