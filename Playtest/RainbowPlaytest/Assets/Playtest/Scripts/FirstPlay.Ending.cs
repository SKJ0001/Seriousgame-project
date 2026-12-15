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
        static readonly Vector3 TornEyeOffset = new(.92f, .16f, 1.22f);
        static readonly Vector3 GripView = new(1.55f, 1.48f, 2f), GripFollow = new(1.55f, .48f, .95f);
        const float TornEyeFov = 42f, GripFov = 59f, DeckFov = 89f, RaftFov = 50f;
        static readonly Vector3 SunkenEye = new(2.4f, -7f, 5.45f), SurfacedEye = new(2.4f, .40f, 5.45f);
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
            yield return Approach(ending, leftShade);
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
            AimCamera(text, chest + TornEyeOffset, chest);
            // 오른눈이 새 몸에 장착될 때도 마지막으로 끼고 있던 렌즈에서 출발한다.
            words.SetEye(lastEye);
            if (eyeSeatSound) audioSource.PlayOneShot(eyeSeatSound);
            var leftRotation = real.transform.rotation;
            yield return Animate(1,t=>{
                fx.Noise(false,.95f);
                real.transform.rotation = leftRotation * Quaternion.Euler(.32f*Mathf.Sin(t*32), .21f*Mathf.Sin(t*41), 0);
            });
            fx.Clear();
            int changes = lastEye ? 6 : 7;
            for (int i = 0; i < changes; i++)
            {
                float interval = Mathf.Lerp(staticInterval*.24f,staticInterval*.77f,i/(float)(changes-1));
                yield return Animate(interval,t=>fx.Noise(false,.14f+.65f*t*t));
                words.SetEye(!words.lowerEye);
            }
            fx.Clear();
            yield return new WaitForSeconds(.8f);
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
                yield return PullPlayer(ending, leftShade, rightShade);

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
            var drag = ending.CreatePlayerDrag(true);
            var skins = CopySkins(drag.player, "PlayerBody");
            var grip = CopySkins(drag.arm, "ReachArm");
            drag.arm.gameObject.SetActive(false);
            var eyeFrom = real.transform.position;
            var lookFrom = real.transform.rotation;
            var otherFrom = text.transform.position;
            var otherLook = text.transform.rotation;
            float startFov = real.fieldOfView;
            var escape = drag.transform.TransformDirection(Vector3.left);
            drag.Crawl(1);
            drag.FirstPersonView(real,0);
            var crawlEnd = real.transform.position;
            var crawlLook = Quaternion.LookRotation(escape + Vector3.down*.33f);
            drag.View(text,0);
            var overhead = text.transform.position + Vector3.up*.23f;
            drag.Crawl(0);
            yield return Animate(3.3f, t=>{
                float crawl = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,1,t));
                drag.Crawl(crawl);
                SyncSkins(skins);
                real.rect = new Rect(0,0,Mathf.Lerp(1,.5f,crawl),1);
                float search = Mathf.Sin(t*13f) * 22f * (1-crawl);
                float roll = 4f*Mathf.Pow(Mathf.Sin(crawl*Mathf.PI*2),4);
                real.transform.SetPositionAndRotation(Vector3.Lerp(eyeFrom,crawlEnd,crawl),
                    Quaternion.Slerp(lookFrom,crawlLook,crawl)*Quaternion.Euler(0,search,-roll));
                real.fieldOfView = Mathf.Lerp(startFov, surface.farFov,crawl);
                var pos = Vector3.Lerp(otherFrom,overhead,Mathf.SmoothStep(0,1,t));
                var aim = drag.player.TransformPoint(new Vector3(0,.10f,.16f));
                text.transform.SetPositionAndRotation(pos,Quaternion.Slerp(otherLook,Quaternion.LookRotation(aim-pos),Mathf.SmoothStep(0,1,t)));
                text.fieldOfView=Mathf.Lerp(TornEyeFov,55,crawl);
            });
            var crawlPos=real.transform.position;
            var otherPos=text.transform.position;
            var otherRot=text.transform.rotation;
            drag.arm.gameObject.SetActive(true);
            leftShade.gameObject.AddComponent<RectMask2D>();
            var bubbles=Art.UiBits.Rect("Oil bubbles",leftShade.transform);
            Art.UiBits.Stretch(bubbles);
            var foam=bubbles.gameObject.AddComponent<Rainbow.Playtest.V2Art.OilBubbles>();
            foam.raycastTarget=false;
            foam.throughOil = true;
            yield return Animate(Art.PlayerDragPose.Duration,t=>{
                ending.SamplePlayerDrag(drag,t);
                drag.BlendOutCrawl(t);
                SyncSkins(skins); SyncSkins(grip);
                float catchUp=Mathf.SmoothStep(0,1,Mathf.Clamp01(t*3));
                real.transform.SetPositionAndRotation(Vector3.Lerp(crawlPos,real.transform.position,catchUp),
                    Quaternion.Slerp(crawlLook,real.transform.rotation,catchUp));
                var target = drag.player.TransformPoint(new Vector3(0,.07f,0));
                var pos=Vector3.Lerp(otherPos,text.transform.position,catchUp);
                text.transform.SetPositionAndRotation(pos,Quaternion.Slerp(otherRot,Quaternion.LookRotation(target-pos),catchUp));
                Darken(rightShade,Mathf.InverseLerp(.58f,1,t));
                foam.SetFall(Mathf.Lerp(.33f,.65f,Mathf.InverseLerp(.72f,1,t)));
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
