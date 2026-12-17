using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        [Header("장례 · 배치 관찰")]
        [SerializeField] Vector3 placementViewOffset = new(0, .4f, -.5f);
        [SerializeField, Min(0)] float panRange = .20f, panSpeed = .24f;
        [SerializeField, Min(.1f)] float monologueSeconds = 4, washSeconds = .45f;

        public sealed class PlacedOffering
        {
            public FuneralContent.Choice choice;
            public SphereCollider clickArea;
            public GameObject model;
        }

        readonly Dictionary<string, PlacedOffering> offerings = new();
        public IReadOnlyDictionary<string, PlacedOffering> Offerings => offerings;
        public event System.Action<PlacedOffering> BabyReturned;
        PlacedOffering lastPlaced;
        bool firstRecheck;

        void UpdateNamingGuide()
        {
            if (!inspect.MonocleWorn)
                tutorial.ShowNow("모노클을 끼고 물건을 살펴보세요.", "Space");
            else if (inspect.WaitingForDrag)
            {
                string guide = inspect.SawBareSide ? "오른쪽 모노클 쪽에서 병을 더 돌려 보세요."
                    : inspect.SawMonocleSide ? "왼쪽 맨눈 쪽에서 병을 더 돌려 보세요."
                    : "가운데 병을 왼쪽 맨눈과 오른쪽 모노클 양쪽으로 드래그하세요.";
                tutorial.ShowNow(guide, "드래그");
            }
            else tutorial.Clear();
        }

        void ConfirmFuneralChoice(FuneralContent.Choice choice)
        {
            if (stage != Stage.Check || offerings.ContainsKey(choice.itemId)) return;
            var record = new PlacedOffering { choice = choice };
            offerings.Add(choice.itemId, record);
            StartCoroutine(WashAndPlace(record));
        }

        IEnumerator WashAndPlace(PlacedOffering record)
        {
            var choice = record.choice;
            tutorial.Clear();
            hint.Show(false);
            if (paperSound) audioSource.PlayOneShot(paperSound);
            if (shots) { yield return ArtPlacement(record); yield break; }
            yield return OfferingMonologue(choice.monologue);

            var named = funeral.PlacedModel(choice.choiceId);
            float duration = washSeconds;
            if (funeral.art.wash)
            {
                var wash = Instantiate(funeral.art.wash, inspect.pivot, false);
                // 살펴보기 맨눈 카메라는 전용 레이어 30을 그린다.
                foreach (var part in wash.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 30;
                duration = EffectDuration(wash, washSeconds);
                Destroy(wash, duration);
            }
            yield return Animate(duration * .5f, t => inspect.pivot.localScale = Vector3.one * (1 - t));
            inspect.ShowWashedModel(named);
            yield return Animate(duration * .5f, t => inspect.pivot.localScale = Vector3.one * t);
            inspect.pivot.localScale = Vector3.one;
            inspect.Close();

            PlaceOffering(record, named);
            Art.Highlight.Set(record.model, true);
            surface.downOffset = placementViewOffset;
            surface.SetDown(true);
            hint.Show(true);
            tutorial.ShowNow("좌우로 살펴본 뒤 정면으로 돌아오세요.", "A", "D", "S");
            stage = Stage.ObservingPlacement;
        }

        IEnumerator OfferingMonologue(string message, bool recall = false)
        {
            var canvas = tutorial.GetComponentInParent<Canvas>();
            var line = Art.UiBits.Txt(canvas.transform, "Funeral monologue", tutorial.font, 38, Color.white, TextAnchor.MiddleCenter);
            line.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.rectTransform.anchorMin = new Vector2(.14f, .3f);
            line.rectTransform.anchorMax = new Vector2(.86f, .7f);
            line.rectTransform.offsetMin = line.rectTransform.offsetMax = Vector2.zero;
            line.text = message;
            GameObject caption = line.gameObject;
            if (recall)
            {
                var backing = Art.UiBits.Img(canvas.transform, "Recall backdrop", null, new Color(.045f, .05f, .09f, .96f));
                backing.rectTransform.anchorMin = new Vector2(.14f, .5f);
                backing.rectTransform.anchorMax = new Vector2(.86f, .5f);
                backing.rectTransform.sizeDelta = Vector2.zero;
                line.transform.SetParent(backing.transform, false);
                var layout = backing.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(28, 28, 18, 18);
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandHeight = false;
                var fit = backing.gameObject.AddComponent<ContentSizeFitter>();
                fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                caption = backing.gameObject;
            }
            float until = Time.time + monologueSeconds;
            yield return null;
            while (Time.time < until && (returnPrompt || !Art.RbInput.Click)) yield return null;
            Destroy(caption);
        }

        void PlaceOffering(PlacedOffering record, GameObject named)
        {
            var choice = record.choice;
            var pose = funeral.placements.Find(choice.choiceId);
            var slot = new GameObject(choice.choiceId).transform;
            slot.SetParent(Art.CorpseDress.I.transform, false);
            slot.localPosition = funeral.placements.CorpsePosition(pose);
            record.clickArea = slot.gameObject.AddComponent<SphereCollider>();
            record.clickArea.isTrigger = true;
            record.clickArea.center = pose.clickOffset;
            record.clickArea.radius = pose.clickRadius;
            record.model = Instantiate(named, slot, false);
            record.model.name = choice.itemId;
            record.model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(pose.localEuler));
            record.model.transform.localScale = pose.localScale;
            MakeTextCopy(record.model.transform, false, placed: true);
            lastPlaced = record;
        }

        void PanPlacement()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            int direction = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
            surface.observationPan = Mathf.Clamp(surface.observationPan + direction * panSpeed * Time.deltaTime, -panRange, panRange);
        }

        void UpdatePlacementObservation()
        {
            if (stage == Stage.ObservingPlacement)
            {
                PanPlacement();
                if (surface.Amount > -1 || !Art.RbInput.Down(KeyCode.S)) return;
                surface.ReturnFacingCorpse();
                stage = Stage.ReturningFromPlacement;
                tutorial.Clear();
                return;
            }
            if (surface.Leaning) return;
            Art.Highlight.Set(lastPlaced.model, false);
            turns.AlignToView();
            if (!BeginNextFuneralItem())
            {
                stage = Stage.BabyReturned;
                if (lastPlaced.choice.itemId == "EggBaby") BabyReturned?.Invoke(lastPlaced);
                return;
            }
            if (offerings.Count == 1)
            {
                firstRecheck = true;
                turns.active = false;
                tutorial.ShowNow("고개를 숙여 방금 놓은 물건을 다시 보세요.", "W");
            }
        }
    }
}
