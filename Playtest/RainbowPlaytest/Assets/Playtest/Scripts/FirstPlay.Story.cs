using System.Collections;
using UnityEngine;
using Art = Rainbow.Playtest.V2Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        static readonly string[][] Groups = {
            new[]{"Buoy","Crate","FamilyPhoto"},
            new[]{"Clock","Sign84","LifeVest"},
            new[]{"Doll","Arm","Knife"},
            new[]{"Comb","WebbedHand","EggBaby"},
            new[]{"MapPlate","HookOld"}
        };
        int groupIndex = -1;
        bool sawWrist;
        [SerializeField] float approachSeconds = 8f;

        void NextGroup()
        {
            stage = Stage.Collect;
            string[] ids = Groups[++groupIndex];
            var props = lens.parent;
            var forward = Vector3.ProjectOnPlane(real.transform.forward,Vector3.up).normalized;
            float radius = groupIndex == Groups.Length-1 ? 3.35f : 5.1f;
            floating.Clear();
            rise = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                var item = props.Find(id);
                if (!item)
                {
                    var definition = inspect.Find(id);
                    item = Instantiate(definition.prefab,props).transform;
                    item.name = id;
                    MakeTextCopy(item,false);
                }
                var direction = Quaternion.Euler(0,i * 360f/ids.Length,0)*forward;
                item.position = real.transform.position + direction*radius;
                SetDepth(item,-2.3f);
                item.gameObject.SetActive(true);
                floating.Add(item);
            }
            Art.RiseFX.I.Collect();
        }

        void FinishGroup()
        {
            if (System.Array.IndexOf(Groups[groupIndex],"Arm") >= 0)
            {
                stage = Stage.Wrist;
                StartCoroutine(WristCue());
            }
            else if (groupIndex == Groups.Length-1)
            {
                stage = Stage.FinalReview;
                tutorial.Show("내가 건진 것들을 다시 한번 보자.", "Tab");
            }
            else NextGroup();
        }

        IEnumerator WristCue()
        {
            // 처음 보관한 팔을 다시 꺼낼 이유를 상자의 움직임과 뚜껑 아래 핏자국으로 만든다.
            yield return new WaitForSeconds(.6f);
            if (stage != Stage.Wrist) yield break;
            tutorial.Show("상자 안에서 뭔가 움직인 것 같다…");
            var originally = bag.holdEuler;
            var stain = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(stain.GetComponent<Collider>());
            stain.name = "핏자국";
            var bounds = bag.bag.GetComponentInChildren<MeshRenderer>().bounds;
            stain.transform.position = bounds.center + (real.transform.position-bounds.center).normalized * bounds.extents.z;
            stain.transform.SetParent(bag.bag, true);
            var mat = stain.GetComponent<Renderer>().material;
            mat.color = new Color(.32f,.025f,.035f);
            float elapsed = 0;
            while (stage == Stage.Wrist)
            {
                elapsed += Time.deltaTime;
                float pulse = Mathf.Max(0,Mathf.Cos(elapsed*2));
                bag.holdEuler = originally + Vector3.forward*(Mathf.Sin(elapsed*28)*pulse*pulse*2.2f);
                float size = Mathf.Clamp01(elapsed/2f);
                Vector3 parentScale = bag.bag.lossyScale;
                stain.transform.localScale = new Vector3(.025f/parentScale.x,.085f/parentScale.y,.018f/parentScale.z)*size;
                yield return null;
            }
            bag.holdEuler = originally;
        }

        void BeginApproach()
        {
            stage = Stage.Approach;
            tutorial.Clear();
            surface.SetNear(false);
            StartCoroutine(Approach());
        }

        IEnumerator Approach()
        {
            Vector3 eye = surface.eye;
            for (float t=0; t<approachSeconds; t+=Time.deltaTime)
            {
                float strength = Mathf.SmoothStep(.002f,.033f,t/approachSeconds);
                surface.eye = eye + new Vector3(Mathf.Sin(t*23),Mathf.Sin(t*19),0)*strength;
                yield return null;
            }
            surface.eye = eye;
            while (cover.Playing) yield return null;
            var ending = FindAnyObjectByType<Art.EndingSequence>();
            ending.right = right;
            ending.follow = new[]{text};
            // E1 동안은 두 눈을 계속 갈아 끼울 수 있다.
            ending.Phase += phase => {
                if (phase == "E2") {
                    stage = Stage.Ending;
                    hint.Show(false);
                    audioSource.PlayOneShot(surfaceSound);
                }
            };
            turns.active = false;
            ending.disableDuring = new Behaviour[]{surface,bag,hook};
            ending.Play();
        }
    }
}
