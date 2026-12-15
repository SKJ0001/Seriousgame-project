using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        bool watchingArms;
        Art.ReachEyePose grippingEye;

        void EndingInput()
        {
            if (watchingArms && Art.RbInput.Down(KeyCode.Space) && !worldLens.Busy)
            {
                bool lower = !words.lowerEye;
                audioSource.PlayOneShot(lensSound);
                worldLens.Swap(lower, () => { if (watchingArms) words.SetEye(lower); });
            }
            if (!watchingArms && turns.active) LookFromDeck();
        }

        IEnumerator Approach(Art.EndingSequence ending, Image blink, Image rightBlink)
        {
            joinedEyes = watchingArms = turns.active = true;
            turns.AlignToView();
            var extra = new Transform[ending.arms.Length / 2];
            for (int i = 0; i < extra.Length; i++)
            {
                var original = ending.arms[i*2].transform;
                extra[i] = Instantiate(original,original.parent);
                var pos = Vector3.Lerp(surface.eye,original.position,.50f);
                pos.y = -3;
                extra[i].position = pos;
            }
            yield return Animate(ending.riseTime + 1, t => {
                ending.PoseArms(t * ending.riseTime);
                for (int i = 0; i < ending.arms.Length; i++)
                {
                    var arm = ending.arms[i].transform;
                    var p = arm.position;
                    float approach = Mathf.SmoothStep(0,.32f,Mathf.InverseLerp(.49f,1,t));
                    arm.position = Vector3.Lerp(p,new Vector3(surface.eye.x,p.y,surface.eye.z),approach);
                }
                for (int i = 0; i < extra.Length; i++)
                {
                    var p = extra[i].position;
                    p.y = Mathf.Lerp(-3,.22f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.39f + (i%4)*.06f,.99f,t)));
                    extra[i].position = p;
                }
            });
            // 시야 앞쪽에서 실제로 올라와 있던 손을 눈까지 추적한다.
            Transform leading = extra[0];
            float best = -2;
            foreach (var arm in extra)
            {
                float alignment = Vector3.Dot((arm.position-real.transform.position).normalized, real.transform.forward);
                if (alignment > best) { best=alignment; leading=arm; }
            }
            var starts = System.Array.ConvertAll(ending.arms,a=>a.transform.position);
            var innerStarts = System.Array.ConvertAll(extra, arm => arm.position);
            var leadFrom = leading.position;
            yield return Animate(.32f,t=>{
                float rush=t*t*t;
                for(int i=0;i<starts.Length;i++)
                    ending.arms[i].transform.position=Vector3.Lerp(starts[i],surface.eye,.45f*rush);
                for (int i = 0; i < extra.Length; i++)
                    extra[i].position = Vector3.Lerp(innerStarts[i], surface.eye, .26f * rush);
                leading.position=Vector3.Lerp(leadFrom, real.transform.position + real.transform.forward*.25f - Vector3.up*.32f,rush);
                float shut = Mathf.InverseLerp(.80f, .96f, t);
                Darken(blink, shut);
                Darken(rightBlink, shut);
            });
            watchingArms = turns.active = false;
            turns.enabled = false;
            turns.left.enabled = turns.right.enabled = false;
            leading.gameObject.SetActive(false);
            if (eyeArm)
            {
                grippingEye=Instantiate(eyeArm,real.transform,false);
                MakeTextCopy(grippingEye.transform,false);
                grippingEye.Pose(1);
            }
            yield return new WaitForSeconds(.075f);
            yield return Animate(.09f, t => { Darken(blink, 1-t); Darken(rightBlink, 1-t); });

            // 끌려갈 통로의 팔만 낮춘다. 나머지는 입수 때까지 뗏목 곁에 남는다.
            var escape = ending.seatedPlayer.TransformDirection(Art.PlayerDragPose.CrawlDirection);
            var corridor = new System.Collections.Generic.List<Transform>();
            foreach (var arm in extra)
                if (Vector3.Dot(Vector3.ProjectOnPlane(arm.position-surface.eye,Vector3.up).normalized,escape)>.80f) corridor.Add(arm);
            foreach (var arm in ending.arms)
                if (Vector3.Dot(Vector3.ProjectOnPlane(arm.transform.position-surface.eye,Vector3.up).normalized,escape)>.80f) corridor.Add(arm.transform);
            var fx=FindAnyObjectByType<Art.EyeFX>();
            fx.BloodOut(false);
            audioSource.PlayOneShot(surfaceSound);
            yield return Animate(fx.bloodTime+fx.blackoutTime,t=>{
                if(grippingEye) grippingEye.transform.localRotation=Quaternion.Euler(Mathf.Sin(t*87)*1.1f,0,Mathf.Sin(t*112)*.8f);
                foreach (var arm in corridor) arm.position += Vector3.down * Time.deltaTime * .95f;
            });
            var baseRot = real.transform.rotation;
            yield return Animate(.10f, t => fx.BloodFill(t));
            yield return Animate(1, t => Tremble(baseRot, .62f));
            if(grippingEye) Destroy(grippingEye.gameObject);
            extraArms=extra;
        }
        Transform[] extraArms;
    }
}
