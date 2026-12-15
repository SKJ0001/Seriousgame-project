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

        [SerializeField] float reachSeconds = .65f, staticSeconds = 3f, staticInterval = .65f;
        [SerializeField] float glimpseSeconds = 1.5f, riseEyeSeconds = 4f, finalHold = 3f, fadeSeconds = 1.2f;
        // v3 E5·G1·F3/G4 시안의 시점. 각 카메라는 자기 화면 절반의 가운데를 본다.
        static readonly Vector3 TornEyeOffset = new(.92f, .16f, 1.22f);
        static readonly Vector3 GripView = new(1.55f, 1.48f, 2f), GripFollow = new(1.55f, .48f, .95f);
        static readonly Vector3 HumanView = new(.2f, .1f, 1.8f);
        const float TornEyeFov = 42f, GripFov = 59f, DeckFov = 89f, RaftFov = 50f;
        static readonly Vector3 SunkenEye = new(2.4f, -3f, 5.45f), SurfacedEye = new(2.4f, .40f, 5.45f);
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
            yield return Animate(ending.riseTime, t => ending.PoseArms(t * ending.riseTime));

            Art.ReachEyePose reach = null;
            if (eyeArm)
            {
                reach = Instantiate(eyeArm, real.transform, false);
                MakeTextCopy(reach.transform, false);
                var start = Array.ConvertAll(ending.arms, arm => arm ? arm.transform.position : Vector3.zero);
                yield return Animate(reachSeconds, t => {
                    float rush = t * t;
                    for (int i = 0; i < ending.arms.Length; i++)
                        if (ending.arms[i])
                            ending.arms[i].transform.position = Vector3.Lerp(start[i], real.transform.position, rush * .65f);
                    reach.Pose(rush);
                });
            }
            var fx = FindAnyObjectByType<Art.EyeFX>();
            bool eyeCovered = false;
            void OnBloodDone() => eyeCovered = true;
            fx.BloodDone += OnBloodDone;
            fx.BloodOut();
            audioSource.PlayOneShot(surfaceSound);
            yield return new WaitUntil(() => eyeCovered);
            fx.BloodDone -= OnBloodDone;
            if (reach) Destroy(reach.gameObject);
            foreach (var arm in ending.arms) if (arm) arm.SetActive(false);

            var player = ending.seatedPlayer;
            player.gameObject.SetActive(true);
            right.uvRect = new Rect(0, 0, 1, 1);
            text.aspect = right.rectTransform.rect.width / right.rectTransform.rect.height;
            var body = player.GetComponentInChildren<MeshRenderer>();
            Vector3 chest = body.bounds.center + Vector3.up * .10f;
            // 주인공의 맨눈 시야에는 자기 후드의 안쪽이 들어오지 않는다.
            body.enabled = false;
            text.fieldOfView = TornEyeFov;
            AimCamera(text, chest + TornEyeOffset, chest);
            words.SetEye(false);
            fx.Clear();
            fx.Swap += words.SetEye;
            fx.StartStatic(staticInterval);
            yield return new WaitForSeconds(staticSeconds);
            fx.StopStatic();
            fx.Swap -= words.SetEye;
            words.SetEye(true);

            var leftShade = Shade("Left fade", 0);
            var rightShade = Shade("Right fade", .5f);
            real.rect = new Rect(0, 0, .5f, 1);
            bool survives = ending.dressing.AllCorrect;
            Transform corpse = ending.dressing.transform;
            if (survives)
                yield return PullCorpse(corpse, rightShade);
            else
                yield return PullPlayer(ending, leftShade, rightShade);

            // F3·G4는 같은 자리에서 뗏목을 본다.
            corpse.gameObject.SetActive(false);
            player.gameObject.SetActive(survives);
            foreach (Transform prop in player.parent)
                if (prop.name.StartsWith("Village") || prop.name.StartsWith("Oil") || prop.name.StartsWith("Building") || prop.name == "Tanker")
                    prop.gameObject.SetActive(false);

            Vector3 raft = chest - Vector3.up * .22f;
            text.fieldOfView = RaftFov;
            yield return Animate(riseEyeSeconds, t => {
                float u = Mathf.SmoothStep(0, 1, t);
                var eye = Vector3.Lerp(SunkenEye, SurfacedEye, u);
                AimCamera(text, eye, Vector3.Lerp(eye + Vector3.up * 3 + Vector3.forward, raft, u));
                Darken(rightShade, 1 - Mathf.Clamp01(t * 4));
            });
            yield return new WaitForSeconds(finalHold);
            turns.active = false;
            yield return Animate(fadeSeconds, t => {
                Darken(rightShade, t);
                if (survives) Darken(leftShade, t);
            });
            if (!survives)
                yield return Caption("빈사람의 장식 사이로, 매듭짓지 못한 자리가 보였다.", 1.1f, 1.8f);
            stage = Stage.Finished;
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

        IEnumerator PullPlayer(Art.EndingSequence ending, Image leftShade, Image rightShade)
        {
            text.fieldOfView = surface.farFov;
            if (ending.playerDragPrefab)
            {
                var drag = ending.CreatePlayerDrag();
                var body = CopySkins(drag.player, "PlayerBody");
                var arm = CopySkins(drag.arm, "ReachArm");
                yield return Animate(Art.PlayerDragPose.Duration, t => {
                    ending.SamplePlayerDrag(drag, t);
                    SyncSkins(body);
                    SyncSkins(arm);
                    Darken(rightShade, Mathf.InverseLerp(.78f, 1f, t));
                });
                Destroy(drag.gameObject);
            }
            ending.seatedPlayer.gameObject.SetActive(false);
            Darken(rightShade, 1);
            var human = lens.parent.Find("DeepHuman");
            if (human)
            {
                human.gameObject.SetActive(true);
                AimCamera(real, human.position + HumanView, human.position);
            }
            yield return new WaitForSeconds(glimpseSeconds);
            yield return Animate(fadeSeconds, t => Darken(leftShade, t));
            if (human) human.gameObject.SetActive(false);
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
