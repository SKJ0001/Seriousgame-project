using System.Collections;
using UnityEngine;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        [Header("장례 · 발인")]
        [SerializeField, Min(.1f)] float departureSeconds = 5f;

        GameObject DepartureArt(GameObject prefab, Transform parent)
        {
            if (!prefab) return null;
            var part = Instantiate(prefab, parent, false);
            MakeTextCopy(part.transform, false, placed: true);
            CopySkins(part.transform, prefab.name);
            return part;
        }

        IEnumerator SendOff()
        {
            stage = Stage.Sending;
            tutorial.Clear();
            surface.enabled = hook.enabled = bag.enabled = false;
            var ending = FindAnyObjectByType<Art.EndingSequence>();
            var body = ending.dressing.transform;
            var art = funeral.art;
            // 손 착탈은 마지막 문구까지 유지하고, 갑판 장비만 먼저 치운다.
            foreach (var prop in ending.hideAtEnd)
                if (prop && prop.transform != cover.hand) prop.SetActive(false);
            var hands = DepartureArt(art.funeralHands, body);
            if (!hands)
            {
                foreach (var arm in ending.arms) if (arm) arm.SetActive(true);
                yield return Animate(ending.riseTime, t => ending.PoseArms(t * ending.riseTime));
            }
            else yield return new WaitForSeconds(EffectDuration(hands, 1));
            var under = DepartureArt(art.underwaterHands, body);
            if (art.sinkingBody)
            {
                foreach (var renderer in body.GetComponentsInChildren<Renderer>())
                {
                    if (hands && renderer.transform.IsChildOf(hands.transform)) continue;
                    if (under && renderer.transform.IsChildOf(under.transform)) continue;
                    bool offering = false;
                    foreach (var record in offerings.Values)
                        if (renderer.transform.IsChildOf(record.clickArea.transform)) { offering = true; break; }
                    if (!offering) renderer.enabled = false;
                }
            }
            var sinking = DepartureArt(art.sinkingBody, body);
            var start = body.position;
            var cameraFrom = real.transform.rotation;
            var grip = hands || !gripPair ? null : Instantiate(gripPair, body, false);
            var skins = grip ? CopySkins(grip.transform, "ReachArm") : null;
            if (grip) grip.Bind(body);
            float duration = Mathf.Max(EffectDuration(under, 0), EffectDuration(sinking, 0));
            if (duration <= 0) duration = departureSeconds;
            yield return Animate(duration, t => {
                if (grip)
                {
                    grip.Pose(t);
                    SyncSkins(skins);
                }
                else body.position = start + body.forward * Mathf.SmoothStep(0, 1.8f, t) + Vector3.down * Mathf.SmoothStep(0, 1.4f, t);
                var target = Quaternion.LookRotation(body.position - real.transform.position);
                real.transform.rotation = Quaternion.Slerp(cameraFrom, target, Mathf.SmoothStep(0, 1, t));
            });
            foreach (var arm in ending.arms) if (arm) arm.SetActive(false);
            body.gameObject.SetActive(false);
            var trace = DepartureArt(art.wetTrace ? art.wetTrace : wetTrace, props.Find("RaftDeck"));
            var underLook = real.transform.rotation;
            yield return Animate(.75f, t => real.transform.rotation = Quaternion.Slerp(underLook, cameraFrom, t));
            yield return new WaitForSeconds(trace ? EffectDuration(trace, glimpseSeconds) : glimpseSeconds);
            yield return Caption("무지개 아래에서 편히 잠들길...", .9f, 1.8f);

            yield return ReturnToLogo(ending, trace, false);
        }

        IEnumerator ReturnToLogo(Art.EndingSequence ending, GameObject trace, bool alreadyBlack)
        {
            stage = Stage.Ending;
            surface.enabled = hook.enabled = bag.enabled = false;
            yield return new WaitWhile(() => cover.Playing);
            hint.Show(false);
            var leftShade = Shade("Left fade", 0);
            var rightShade = Shade("Right fade", .5f);
            if (alreadyBlack) { Darken(leftShade, 1); Darken(rightShade, 1); }
            else yield return Animate(.5f, t => { Darken(leftShade, t); Darken(rightShade, t); });
            if (trace) trace.SetActive(false);
            ending.seatedPlayer.gameObject.SetActive(false);
            foreach (var prop in ending.hideAtEnd) if (prop) prop.SetActive(false);
            foreach (Transform prop in props)
                if (prop.name.StartsWith("Village") || prop.name.StartsWith("Oil") || prop.name.StartsWith("Building") || prop.name == "Tanker")
                    prop.gameObject.SetActive(false);
            right.enabled = true;
            yield return RaftLogo(ending, Vector3.zero, false, leftShade, rightShade, FindAnyObjectByType<Art.EyeFX>(), swimPast: true);
            stage = Stage.Finished;
            yield return new WaitForSeconds(1);
            endingClickReady = true;
        }
    }
}
