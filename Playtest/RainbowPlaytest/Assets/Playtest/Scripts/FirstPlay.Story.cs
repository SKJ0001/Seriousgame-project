using System.Collections;
using UnityEngine;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        static readonly string[][] Groups = {
            new[]{"TinBox","FamilyPhoto","FloatBuoy"},
            new[]{"Clock","Sign84","LifeVest"},
            new[]{"Doll","Knife"},
            new[]{"Comb","WebbedHand","EggBaby"},
            new[]{"HookOld","DrownedHead"}
        };
        int groupIndex = -1;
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
                SetDepth(item,RiseDepth);
                item.gameObject.SetActive(true);
                floating.Add(item);
            }
            Art.RiseFX.I.Collect();
        }

        void FinishGroup()
        {
            if (groupIndex == Groups.Length-1)
            {
                stage = Stage.FinalReview;
                tutorial.Show("내가 건진 것들을 다시 한번 보자.", "Tab");
            }
            else NextGroup();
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
