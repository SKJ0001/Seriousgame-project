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
        const int HandGroup = 3;

        void NextGroup()
        {
            stage = Stage.Collect;
            string[] ids = Groups[++groupIndex];
            var props = lens.parent;
            var forward = Vector3.ProjectOnPlane(real.transform.forward,Vector3.up).normalized;
            bool lastPair = groupIndex == Groups.Length - 1;
            float radius = lastPair ? 3.35f : 5.1f;
            floating.Clear();
            rise = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                if (lastPair) words.Name(id, words.Candidates(id)[0]);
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
            SetSilhouettes(groupIndex);
            Art.RiseFX.I.WatchItems(floating);
            var whale = FindAnyObjectByType<Art.ShadowWhale>();
            if (whale) whale.wander = true;
        }

        void ShowHandClue() => tutorial.Show("도감 상자 안에서 무언가 움직인 것 같다....", "Tab");

        System.Collections.IEnumerator BeginHandReview()
        {
            while (Art.StarReveal.I && Art.StarReveal.I.Playing) yield return null;
            ShowHandClue();
            yield return LeakFromBox();
        }

        void FinishGroup()
        {
            if (groupIndex == HandGroup && !book.Has("WebbedHandGrown"))
            {
                if (stage == Stage.HandReview) ShowHandClue();
                else
                {
                    stage = Stage.HandReview;
                    StartCoroutine(BeginHandReview());
                }
                return;
            }
            if (groupIndex == Groups.Length - 1)
            {
                stage = Stage.Funeral;
                Guide(Art.TutorialWindow.Step.E2_CheckCorpse);
                return;
            }
            tutorial.Clear();
            NextGroup();
        }
    }
}
