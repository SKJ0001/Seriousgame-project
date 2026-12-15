using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        public Art.ReachEyePose eyeArm;
        public Art.CorpseDragPose gripPair;
        public GameObject wetTrace;

        [SerializeField] float staticInterval = .65f;
        [SerializeField] float glimpseSeconds = 1.5f, riseEyeSeconds = 4f, finalHold = 3f;
        // v3 E5·G1·F3/G4 시안의 시점. 각 카메라는 자기 화면 절반의 가운데를 본다.

        static readonly Vector3 GripView = new(1.55f, 1.48f, 2f), GripFollow = new(1.55f, .48f, .95f);
        const float TornEyeFov = 42f, GripFov = 59f, DeckFov = 89f, RaftFov = 50f;
        static readonly Vector3 SurfacedEye = new(2.4f, .40f, 5.45f);
        const float EndingLookSpeed = 65f;
        const float PlayerGlyph = .085f;

        IEnumerator PlayEnding()
        {
            stage = Stage.Ending;
            if (silhouettes) silhouettes.SetActive(false);
            tutorial.Clear();
            hint.Show(false);
            turns.active = false;
            surface.enabled = bag.enabled = hook.enabled = false;

            var ending = FindAnyObjectByType<Art.EndingSequence>();
            ending.follow = new[] { text };
            foreach (var prop in ending.hideAtEnd) if (prop) prop.SetActive(false);
            foreach (var arm in ending.arms) if (arm) arm.SetActive(true);
            ending.PoseArms(0);
            var whale = FindAnyObjectByType<Art.ShadowWhale>();
            if (whale) whale.enabled = false;
            Art.RiseFX.I.Collect(System.Array.ConvertAll(ending.arms, arm => arm ? arm.transform : null));
            var leftShade = Shade("Left fade", 0);
            var rightShade = Shade("Right fade", .5f);
            yield return Approach(ending, leftShade, rightShade);
            joinedEyes = false;
            text.ResetProjectionMatrix();
            bool lastEye = words.lowerEye;
            var fx = FindAnyObjectByType<Art.EyeFX>();
            var player = ending.seatedPlayer;
            player.gameObject.SetActive(true);
            right.uvRect = new Rect(0, 0, 1, 1);
            text.aspect = right.rectTransform.rect.width / right.rectTransform.rect.height;
            var body = player.GetComponentInChildren<MeshRenderer>();
            Vector3 chest = body.bounds.center + Vector3.up * .10f;
            // 주인공의 맨눈 시야에는 자기 후드의 안쪽이 들어오지 않는다.
            body.enabled = false;
            text.fieldOfView = TornEyeFov;
            var witness = FindWitnessDirection(ending);
            AimCamera(text, chest + witness * 1.35f + Vector3.up * .33f, chest);
            // 오른눈이 새 몸에 장착될 때도 마지막으로 끼고 있던 렌즈에서 출발한다.
            words.SetEye(lastEye);
            if (eyeSeatSound) audioSource.PlayOneShot(eyeSeatSound);
            var leftRotation = real.transform.rotation;
            fx.Clear();
            int changes = lastEye ? 8 : 9;
            for (int i = 0; i <= changes; i++)
            {
                float u = i / (float)changes;
                float interval = Mathf.Lerp(.045f, staticInterval * .70f, u*u);
                float strength = Mathf.Lerp(.78f, .045f, u);
                yield return Animate(interval, t => {
                    fx.Noise(false, strength * (1 - .10f*t));
                    Tremble(leftRotation, Mathf.Lerp(.65f,.28f,u));
                });
                if (i < changes) words.SetEye(!words.lowerEye);
            }
            fx.Clear();
            Transform rushHand = null;
            float alignment = -1;
            foreach (var hand in extraArms)
            {
                if (!hand.gameObject.activeSelf || hand.position.y < -.4f) continue;
                float dot = Vector3.Dot((hand.position - real.transform.position).normalized, real.transform.forward);
                if (dot <= alignment) continue;
                rushHand = hand;
                alignment = dot;
            }
            var handFrom = rushHand ? rushHand.position : Vector3.zero;
            yield return Animate(.16f, t => {
                text.fieldOfView = Mathf.Lerp(TornEyeFov, 24, t);
                if (rushHand) rushHand.position = Vector3.Lerp(handFrom, real.transform.position, .47f * t * t);
                Tremble(leftRotation, .28f);
            });
            bool survives = ending.dressing.AllCorrect;
            Transform corpse = ending.dressing.transform;
            int score = ending.dressing.Count, total = ending.dressing.slots.Length;
            if (survives)
            {
                turns.enabled = true;
                real.rect = new Rect(0,0,.5f,1);
                yield return PullCorpse(corpse, rightShade);
                turns.active = false;
                yield return Animate(.5f,t=>Darken(leftShade,t));
            }
            else
                yield return PullPlayer(ending, leftShade, rightShade, witness);

            // F3·G4는 같은 자리에서 뗏목을 본다.
            corpse.gameObject.SetActive(false);
            player.gameObject.SetActive(survives);
            foreach (Transform prop in player.parent)
                if (prop.name.StartsWith("Village") || prop.name.StartsWith("Oil") || prop.name.StartsWith("Building") || prop.name == "Tanker")
                    prop.gameObject.SetActive(false);

            foreach (var arm in ending.arms) arm.SetActive(false);
            foreach (var arm in extraArms) arm.gameObject.SetActive(false);
            if (!survives)
                yield return Caption("빈 사람의 장식 사이로, 매듭짓지 못한 자리가 보였다.", 1.1f, 1.8f);
            yield return Caption($"Ending {(survives ? 2 : 1)}. (가제)\n맞게 채운 자리: {score}/{total}", .9f, 2f);
            yield return RaftLogo(ending, chest, survives, leftShade, rightShade, fx);
            stage = Stage.Finished;
            yield return new WaitForSeconds(1);
            endingClickReady = true;
        }

        IEnumerator PullCorpse(Transform corpse, Image rightShade)
        {
            Vector3 place = corpse.position;
            Vector3 pull = corpse.TransformDirection(new Vector3(.32f, 0, 1).normalized);
            real.fieldOfView = DeckFov;
            text.fieldOfView = GripFov;
            AimCamera(real, surface.eye, place);
            if (gripPair)
            {
                var grip = Instantiate(gripPair, corpse, false);
                var skins = CopySkins(grip.transform, "ReachArm");
                grip.Bind(corpse);
                yield return Animate(Art.CorpseDragPose.Duration, t => {
                    grip.Pose(t);
                    SyncSkins(skins);
                    float follow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, .9f, t));
                    AimCamera(real, surface.eye, place + pull * (.22f + .85f * follow));
                    AimCamera(text, Vector3.Lerp(GripView, corpse.position + GripFollow, follow),
                        Vector3.Lerp(place + pull * .32f, corpse.position, follow) + Vector3.up * .13f);
                    Darken(rightShade, Mathf.InverseLerp(.78f, 1f, t));
                });
            }
            corpse.gameObject.SetActive(false);
            Darken(rightShade, 1);
            var deck = lens.parent.Find("RaftDeck");
            var trace = wetTrace && deck ? Instantiate(wetTrace, deck, false) : null;
            real.fieldOfView = surface.downFov;
            AimCamera(real, surface.eye, place);
            turns.AlignToView();
            turns.active = true;
            yield return new WaitForSeconds(glimpseSeconds);
            if (trace) trace.SetActive(false);
        }

        // Choose a clear sightline across the raft for the whole crawl. Test foreground
        // hands against the path before the new eye opens, so no hand has to disappear.
        Vector3 FindWitnessDirection(Art.EndingSequence ending)
        {
            var bounds = new List<Bounds>();
            void AddHand(Transform arm)
            {
                foreach (var r in arm.GetComponentsInChildren<MeshRenderer>())
                    if (r.gameObject.layer != 31) bounds.Add(r.bounds);
            }
            foreach (var arm in ending.arms) AddHand(arm.transform);
            foreach (var arm in extraArms) AddHand(arm);
            var actor = ending.seatedPlayer;
            foreach (var r in ending.dressing.GetComponentsInChildren<MeshRenderer>())
                if (r.gameObject.layer != 31) bounds.Add(r.bounds);
            var heading = actor.TransformDirection(Art.PlayerDragPose.CrawlDirection);
            Vector3 best = actor.forward;
            float bestCost = float.PositiveInfinity;
            for (int i = 0; i < 16; i++)
            {
                var direction = Quaternion.AngleAxis(22.5f * i, Vector3.up) * actor.forward;
                float headOn = Mathf.Abs(Vector3.Dot(direction, heading));
                if (headOn > .65f) continue;
                float cost = headOn * 4;
                for (int j = 0; j <= 5; j++)
                {
                    float t = j / 5f;
                    var centre = actor.TransformPoint(Art.PlayerDragPose.CrawlDistance * t * Art.PlayerDragPose.CrawlDirection + Vector3.up * (.1f-.28f*t));
                    var eye = centre + direction * Mathf.Lerp(1.35f, 1.62f, t) + Vector3.up * Mathf.Lerp(.33f, .76f, t);
                    for (int k = -1; k <= 1; k++)
                    {
                        var targetPoint = centre + actor.right * (.39f*k);
                        var line = targetPoint-eye;
                        var ray = new Ray(eye, line.normalized);
                        foreach (var hand in bounds)
                            if (hand.IntersectRay(ray, out float distance) && distance < line.magnitude) cost += 1;
                    }
                }
                if (cost >= bestCost) continue;
                best = direction;
                bestCost = cost;
            }
            return best;
        }

        IEnumerator PullPlayer(Art.EndingSequence ending, Image leftShade, Image rightShade, Vector3 witness)
        {
            var drag = ending.CreatePlayerDrag(true);
            var skins = CopySkins(drag.player, "PlayerBody");
            var grip = CopySkins(drag.arm, "ReachArm");
            drag.arm.gameObject.SetActive(false);
            drag.ShowFirstPersonSleeve();
            var eyeFrom = real.transform.position;
            var lookFrom = real.transform.rotation;
            var otherFrom = text.transform.position;
            var otherLook = text.transform.rotation;
            float startFov = real.fieldOfView;
            var escape = drag.transform.TransformDirection(Art.PlayerDragPose.CrawlDirection);
            var crawlLook = Quaternion.LookRotation(escape + Vector3.down * .55f);
            yield return Animate(3.6f, t => {
                drag.Crawl(t);
                SyncSkins(skins);
                float lower = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .33f, t));
                float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, .66f, t));
                real.rect = new Rect(0, 0, Mathf.Lerp(1, .5f, lower), 1);
                float search = Mathf.Sin(t * 29f) * 47 * (1 - settle);
                float roll = -7 * Mathf.Pow(Mathf.Sin(Mathf.PI * 2 * settle), 4);
                real.transform.SetPositionAndRotation(Vector3.Lerp(eyeFrom, drag.CrawlEye, lower),
                    Quaternion.Slerp(lookFrom, crawlLook, settle) * Quaternion.Euler(5 * Mathf.Sin(t * 32) * (1-settle), search, roll));
                real.fieldOfView = Mathf.Lerp(startFov, 70, lower);
                var pullBack = Mathf.SmoothStep(0, 1, t);
                var watch = drag.player.position + witness * 1.62f + Vector3.up * .58f;
                var pos = Vector3.Lerp(otherFrom, watch, pullBack);
                var aim = drag.player.TransformPoint(Vector3.Lerp(new Vector3(0, .10f, .06f), new Vector3(0, -.19f, .02f), lower));
                text.transform.SetPositionAndRotation(pos, Quaternion.Slerp(otherLook, Quaternion.LookRotation(aim-pos), lower));
                text.fieldOfView = Mathf.Lerp(24, 52, pullBack);
            });
            drag.arm.gameObject.SetActive(true);
            var observer = text.transform.position;
            var startLook = real.transform.rotation;
            leftShade.gameObject.AddComponent<RectMask2D>();
            var bubbles = Art.UiBits.Rect("Oil bubbles", leftShade.transform);
            Art.UiBits.Stretch(bubbles);
            var foam = bubbles.gameObject.AddComponent<V2Art.OilBubbles>();
            foam.raycastTarget = false;
            foam.throughOil = true;
            // The wrist stays inside the same animated grip during the struggle and the plunge.
            yield return Animate(2.64f, t => {
                float seconds = 2.64f * t;
                float grasp = Mathf.SmoothStep(0, 1, seconds / .24f);
                float hold = Mathf.InverseLerp(.24f, 1.85f, seconds);
                float strain = Mathf.Sin(hold * 5 * Mathf.PI) * Mathf.Sin(hold * Mathf.PI);
                float yank = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.85f, 2.64f, seconds));
                drag.Seize(grasp, strain, yank);
                SyncSkins(skins);
                SyncSkins(grip);
                var eye = drag.CrawlEye;
                real.transform.SetPositionAndRotation(eye, Quaternion.Slerp(startLook,
                    Quaternion.LookRotation(drag.Contact - eye, Vector3.up), Mathf.SmoothStep(0, 1, seconds / .37f)));
                var aim = drag.player.TransformPoint(new Vector3(0, -.17f, .08f));
                AimCamera(text, observer + drag.transform.TransformVector(new Vector3(-.83f, -.78f, -.14f)) * yank, aim);
                Darken(rightShade, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.34f, 1, yank)));
                foam.SetFall(Mathf.Lerp(.33f, .65f, yank));
            });
            Destroy(drag.gameObject);
            foreach (var arm in ending.arms) arm.SetActive(false);
            foreach (var arm in extraArms) arm.gameObject.SetActive(false);
            yield return SinkPastSwimmers(leftShade,foam);
            Destroy(bubbles.gameObject);
        }

        // 오른눈용 메시도 원래 손가락·옷의 변형과 같은 프레임을 그린다.
        List<(SkinnedMeshRenderer source, SkinnedMeshRenderer copy)> CopySkins(Transform root, string word)
        {
            var pairs = new List<(SkinnedMeshRenderer, SkinnedMeshRenderer)>();
            foreach (var src in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var go = new GameObject(word);
                go.layer = 31;
                go.transform.SetParent(src.transform, false);
                var twin = go.AddComponent<SkinnedMeshRenderer>();
                twin.sharedMesh = src.sharedMesh;
                twin.bones = src.bones;
                twin.rootBone = src.rootBone;
                twin.localBounds = src.localBounds;
                twin.sharedMaterials = src.sharedMaterials;
                words.Tag(go, inspect.textSurface, PlayerGlyph);
                pairs.Add((src, twin));
            }
            return pairs;
        }

        static void SyncSkins(List<(SkinnedMeshRenderer source, SkinnedMeshRenderer copy)> pairs)
        {
            foreach (var (source, copy) in pairs)
                for (int i = 0; i < source.sharedMesh.blendShapeCount; i++)
                    copy.SetBlendShapeWeight(i, source.GetBlendShapeWeight(i));
        }

        void Tremble(Quaternion rest, float strength)
        {
            float tick = Time.time;
            real.transform.rotation = rest * Quaternion.Euler(Mathf.Sin(tick*31)*strength, Mathf.Sin(tick*23)*strength*.72f, 0);
        }

        void LookFromDeck()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            int pitch = (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0)
                - (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0);
            var angles = real.transform.eulerAngles;
            angles.x = Mathf.Clamp(Mathf.DeltaAngle(0, angles.x) + pitch * EndingLookSpeed * Time.deltaTime, -60, 75);
            real.transform.eulerAngles = angles;
        }

        static IEnumerator Animate(float seconds, Action<float> pose)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                pose(t / seconds);
                yield return null;
            }
            pose(1);
        }

        Image Shade(string label, float leftEdge)
        {
            var image = Art.UiBits.Img(right.transform.parent, label, null, Color.clear);
            image.rectTransform.anchorMin = new Vector2(leftEdge, 0);
            image.rectTransform.anchorMax = new Vector2(leftEdge + .5f, 1);
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            return image;
        }

        static void Darken(Image shade, float opacity) => shade.color = new Color(0, 0, 0, opacity);

        static void AimCamera(Camera camera, Vector3 eye, Vector3 subject)
        {
            camera.transform.position = eye;
            camera.transform.LookAt(subject);
        }
    }
}
