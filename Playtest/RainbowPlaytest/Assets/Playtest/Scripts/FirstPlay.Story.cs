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
                if (id == "HookOld") item.rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(12, 0, -62);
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
            book.StainArmCell();
            var originally = bag.holdEuler;
            var stain = new GameObject("Lid seep").transform;
            stain.SetParent(bag.bag, false);
            // Bag body front is +Z. Latch at x=0, plank edges below the lid.
            stain.localPosition = new Vector3(-.026f,.082f,.119f);
            void Patch(Vector3 offset, Vector3 size, float tilt, Color color)
            {
                var patch = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(patch.GetComponent<Collider>());
                patch.transform.SetParent(stain, false);
                patch.transform.localPosition = offset;
                patch.transform.localRotation = Quaternion.Euler(0,0,tilt);
                patch.transform.localScale = size;
                patch.GetComponent<Renderer>().material.color = color;
            }
            var rust = new Color(.30f,.043f,.045f);
            Patch(new Vector3(.005f,-.015f,0), new Vector3(.124f,.022f,.009f),4,rust);
            Patch(new Vector3(.027f,-.050f,.001f), new Vector3(.033f,.084f,.011f),-9,rust);
            Patch(new Vector3(-.026f,-.035f,0), new Vector3(.013f,.050f,.010f),6,new Color(.24f,.028f,.035f));
            stain.localScale = Vector3.zero;
            yield return new WaitForSeconds(.6f);
            if (stage == Stage.Wrist) tutorial.Show("상자 안에서 뭔가 움직인 것 같다…");
            float elapsed = 0;
            while (stage == Stage.Wrist)
            {
                elapsed += Time.deltaTime;
                float pulse = Mathf.Max(0,Mathf.Cos(elapsed*2));
                bag.holdEuler = originally + Vector3.forward*(Mathf.Sin(elapsed*28)*pulse*pulse*2.2f);
                float size = Mathf.Clamp01(elapsed/2f);
                stain.localScale = Vector3.one * size;
                yield return null;
            }
            stain.localScale = Vector3.one;
            bag.holdEuler = originally;
        }

        void BeginApproach()
        {
            stage = Stage.Approach;
            tutorial.Clear();
            surface.keys = false;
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
                if (phase == "E4" && title) {
                    emptyRaft = true;
                    title.gameObject.SetActive(true);
                    PoseTitle();
                }
                if (phase == "E2") {
                    turns.active = false;
                    turns.enabled = surface.enabled = bag.enabled = hook.enabled = false;
                    bag.bag.gameObject.SetActive(false);
                    hook.hook.gameObject.SetActive(false);
                    turns.left.enabled = turns.right.enabled = false;
                    stage = Stage.Ending;
                    hint.Show(false);
                    audioSource.PlayOneShot(surfaceSound);
                }
            };
            ending.disableDuring = System.Array.Empty<Behaviour>();
            ending.Play();
        }
    }
}
