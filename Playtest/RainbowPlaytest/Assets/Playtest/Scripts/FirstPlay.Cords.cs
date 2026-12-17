using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        readonly HashSet<string> tiedItems = new();
        PlacedOffering cordHover;
        const float CordDiameter = .011f, CordLift = .047f;

        IEnumerator PrepareTying()
        {
            stage = Stage.Recalling;
            tutorial.Clear();
            yield return Caption("이제 보내 줄 준비를 할까?", .95f, 1.1f);
            BeginTying();
        }

        void BeginTying()
        {
            if (!babyComplete || offerings.Count != funeral.ItemIds.Count) return;
            if (shots) shots.recallPicking = true;
            stage = Stage.Tying;
            if (tiedItems.Count == 0) tutorial.ShowNow("물건을 눌러 끈을 묶으세요.  0/12", "클릭");
            else tutorial.ShowNow($"묶은 물건  {tiedItems.Count}/{offerings.Count}");
        }

        void UpdateTying()
        {
            PanPlacement();
            if (surface.Amount > -1 || Mouse.current == null) return;
            var point = Mouse.current.position.ReadValue();
            var ray = real.ScreenPointToRay(point);
            PlacedOffering nearest = null;
            float best = float.PositiveInfinity;
            foreach (var offering in offerings.Values)
            {
                var area = offering.clickArea;
                if (!area.enabled || !area.Raycast(ray, out _, real.farClipPlane)) continue;
                Vector2 centre = real.WorldToScreenPoint(area.transform.TransformPoint(area.center));
                float distance = (centre - point).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = offering;
            }
            if (cordHover != nearest)
            {
                if (cordHover != null) Art.Highlight.Set(cordHover.model, false);
                cordHover = nearest;
                if (nearest != null) Art.Highlight.Set(nearest.model, true);
            }
            if (nearest == null || !Art.RbInput.Click || !tiedItems.Add(nearest.choice.itemId)) return;
            nearest.clickArea.enabled = false;
            StartCoroutine(RecallOffering(nearest));
        }

        IEnumerator RecallOffering(PlacedOffering record)
        {
            stage = Stage.Recalling;
            tutorial.Clear();
            // 영구 번호 순서의 앞뒤를 고정 이웃으로 두고 마지막 자리에서 처음으로 닫는다.
            var ids = funeral.ItemIds;
            int index = 0;
            while (ids[index] != record.choice.itemId) index++;
            var cord = funeral.placements.Find(record.choice.choiceId).cord;
            TieHalf(record, offerings[ids[(index + ids.Count - 1) % ids.Count]], cord);
            TieHalf(record, offerings[ids[(index + 1) % ids.Count]], cord);
            yield return OfferingMonologue("[" + record.choice.name + "]\n" + record.choice.monologue, recall: true);
            Art.Highlight.Set(record.model, false);
            cordHover = null;
            if (tiedItems.Count == ids.Count) yield return SendOff();
            else BeginTying();
        }

        void TieHalf(PlacedOffering owner, PlacedOffering neighbour, GameObject prefab)
        {
            var slot = owner.clickArea.transform;
            var start = slot.position + Vector3.up * CordLift;
            var half = (neighbour.clickArea.transform.position - slot.position) * .5f;
            if (half.sqrMagnitude < .0000001f) return;
            GameObject cord;
            if (prefab)
            {
                // 프리팹의 로컬 +Z 한 단위가 시작점에서 끝점까지다.
                cord = Instantiate(prefab, start, Quaternion.LookRotation(half), slot);
                var scale = cord.transform.localScale;
                scale.z *= half.magnitude / slot.lossyScale.z;
                cord.transform.localScale = scale;
            }
            else
            {
                cord = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(cord.GetComponent<Collider>());
                cord.transform.SetPositionAndRotation(start + half * .5f, Quaternion.FromToRotation(Vector3.up, half.normalized));
                cord.transform.localScale = new Vector3(CordDiameter, half.magnitude * .5f, CordDiameter);
                cord.transform.SetParent(slot, true);
                var original = Art.CorpseDress.I.Find(owner.choice.itemId).target.transform.Find("Cord_" + owner.choice.itemId);
                cord.GetComponent<MeshRenderer>().sharedMaterial = original.GetComponent<MeshRenderer>().sharedMaterial;
            }
            cord.name = owner.choice.itemId;
            MakeTextCopy(cord.transform, false, placed: true);
        }
    }
}
