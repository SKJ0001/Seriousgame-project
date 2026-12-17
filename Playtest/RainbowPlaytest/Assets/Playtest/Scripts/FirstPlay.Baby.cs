using System.Collections;
using UnityEngine;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        [Header("장례 · 아기")]
        [SerializeField, Min(.1f)] float stirSeconds = 1.7f, takeSeconds = 1.5f;
        [SerializeField] Vector3 handApproach = new(.16f, .32f, .22f);
        [SerializeField, Range(15, 70)] float babyCheckFov = 34;
        bool babyStarted, babyComplete;
        Mesh shellMesh;

        void HearBaby(PlacedOffering baby)
        {
            if (babyStarted || baby.choice.itemId != "EggBaby") return;
            babyStarted = true;
            if (shots) { PromptBabyCheck(); return; }
            StartCoroutine(BabyWhisper());
        }

        IEnumerator BabyWhisper()
        {
            yield return Caption("빈사람의 옷깃 안쪽에서 꿈틀거림이 느껴진다…", .7f, 1.1f);
            PromptBabyCheck();
        }

        void PromptBabyCheck()
        {
            stage = Stage.BabyCheck;
            tutorial.ShowNow("고개를 숙여 확인하세요.", "W");
        }

        GameObject BabyLayer(GameObject prefab, Transform parent)
        {
            var part = Instantiate(prefab, parent, false);
            part.name = "EggBaby";
            MakeTextCopy(part.transform, false, placed: true);
            CopySkins(part.transform, part.name);
            return part;
        }

        IEnumerator TakeBaby(PlacedOffering baby)
        {
            stage = Stage.BabyCut;
            tutorial.Clear();
            if (shots) { yield return ArtBaby(); yield break; }
            surface.SetDown(true);
            yield return new WaitUntil(() => surface.Amount <= -1);
            surface.enabled = false;
            var overview = real.transform.rotation;
            float overviewFov = real.fieldOfView;
            var focus = Quaternion.LookRotation(baby.clickArea.transform.position - real.transform.position);
            yield return Animate(surface.moveTime, t => {
                real.transform.rotation = Quaternion.Slerp(overview, focus, t);
                real.fieldOfView = Mathf.Lerp(overviewFov, babyCheckFov, t);
            });
            var art = funeral.art;
            var source = art.Find("EggBaby").existingModel.transform;
            var pose = baby.model.transform;
            var layers = new GameObject("양막과 아기").transform;
            layers.SetParent(baby.clickArea.transform, false);
            layers.localRotation = pose.localRotation;
            layers.localScale = pose.localScale;
            baby.model.SetActive(false);
            var membrane = BabyLayer(art.babyMembrane ? art.babyMembrane : source.Find("EggBaby_Sac").gameObject, layers);
            var inside = BabyLayer(art.babyInside ? art.babyInside : source.Find("EggBaby").gameObject, layers);
            var rest = inside.transform.localPosition;
            var size = membrane.transform.localScale;
            float beat = Mathf.Max(EffectDuration(membrane, stirSeconds), EffectDuration(inside, stirSeconds));
            yield return Animate(beat, t => {
                float pulse = Mathf.Sin(4 * Mathf.PI * t) * Mathf.Sin(Mathf.PI * t);
                inside.transform.localPosition = rest + Vector3.right * (.035f * pulse);
                membrane.transform.localScale = size * (1 + .075f * pulse);
            });

            var hand = Instantiate(art.takingHand ? art.takingHand : art.Find("WebbedHand").existingModel);
            hand.name = "WebbedHand";
            MakeTextCopy(hand.transform, false, placed: true);
            CopySkins(hand.transform, hand.name);
            var contact = inside.transform.position;
            var from = contact + handApproach;
            float travel = EffectDuration(hand, takeSeconds);
            yield return Animate(travel * .5f, t => hand.transform.position = Vector3.Lerp(from, contact, Mathf.SmoothStep(0, 1, t)));
            inside.transform.SetParent(hand.transform, true);
            membrane.SetActive(false);
            yield return Animate(travel * .5f, t => hand.transform.position = Vector3.Lerp(contact, from + Vector3.back * .4f, Mathf.SmoothStep(0, 1, t)));
            Destroy(hand);
            Destroy(layers.gameObject);
            LeaveShell(baby);
            yield return new WaitForSeconds(.45f);
            yield return Animate(surface.moveTime, t => {
                real.transform.rotation = Quaternion.Slerp(focus, overview, t);
                real.fieldOfView = Mathf.Lerp(babyCheckFov, overviewFov, t);
            });
            surface.enabled = true;
            yield return PrepareTying();
        }

        void LeaveShell(PlacedOffering baby)
        {
            var art = funeral.art;
            var slot = baby.clickArea.transform;
            var pose = baby.model.transform;
            GameObject shell;
            if (art.brokenShell)
            {
                shell = Instantiate(art.brokenShell, slot, false);
                shell.transform.localRotation = pose.localRotation * shell.transform.localRotation;
            }
            else
            {
                // 낮 대체 모델: 열린 그릇 안팎과 불규칙하게 깨진 테두리.
                shell = new GameObject("Shell", typeof(MeshFilter), typeof(MeshRenderer));
                shell.transform.SetParent(slot, false);
                shellMesh = BrokenRim();
                shell.GetComponent<MeshFilter>().sharedMesh = shellMesh;
                shell.GetComponent<MeshRenderer>().sharedMaterial = art.Find("EggBaby").existingModel
                    .transform.Find("EggBaby").GetComponent<MeshRenderer>().sharedMaterial;
            }
            shell.transform.localScale = Vector3.Scale(shell.transform.localScale, art.brokenShellScale);
            shell.name = "EggBaby";
            MakeTextCopy(shell.transform, false, placed: true);
            CopySkins(shell.transform, shell.name);
            baby.model.SetActive(false);
            Destroy(baby.model);
            baby.model = shell;
            babyComplete = true;
        }

        static Mesh BrokenRim()
        {
            const int sides = 14;
            var vertices = new Vector3[sides * 3];
            var triangles = new int[sides * 12];
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * Mathf.PI * i / sides;
                var rim = new Vector3(.085f * Mathf.Cos(angle), 0, .063f * Mathf.Sin(angle));
                int a = i * 3, b = ((i + 1) % sides) * 3;
                vertices[a] = rim * .38f;
                vertices[a + 1] = rim + Vector3.up * (.045f + .016f * Mathf.Cos(5 * angle));
                vertices[a + 2] = rim * .14f + Vector3.up * .009f;
                int[] face = { a, a+1, b+1, a, b+1, b, a+1, a+2, b+2, a+1, b+2, b+1 };
                System.Array.Copy(face, 0, triangles, i * 12, 12);
            }
            var mesh = new Mesh { name = "Broken membrane", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
