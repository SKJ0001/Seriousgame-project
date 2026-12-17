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
        bool lookHint;
        const string ReturnHint = "고개를 들어 정면 보기";
        const string LookDownHint = "고개를 숙여 빈사람 보기";
        // 배치를 내려다보는 중에는 W(안내 키)와 S 둘 다 정면으로 돌아온다.
        static bool ReturnPressed => Art.RbInput.Down(KeyCode.W) || Art.RbInput.Down(KeyCode.S);

        void UpdateNamingGuide()
        {
            if (funeralItemIndex != 0) tutorial.Clear();
            else if (!inspect.MonocleWorn)
                tutorial.ShowNow("모노클을 끼고 물건을 살펴보세요.", "Space");
            else if (inspect.ShowingKeyboardGuide) tutorial.ShowNow("키로도 돌려볼 수 있습니다.", "WASD");
            else if (inspect.WaitingForDrag)
                tutorial.ShowNow(inspect.SawBareSide || inspect.SawMonocleSide ? "반대쪽으로도 돌려보세요." : "물건을 돌려보세요.", "드래그");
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
            if (offerings.Count == 1) tutorial.ShowNow(ReturnHint, "W");
            stage = Stage.ObservingPlacement;
        }

        static readonly Color MonologueRim = new Color(.045f, .05f, .09f, 1f);

        IEnumerator OfferingMonologue(string message, bool recall = false)
        {
            var canvas = tutorial.GetComponentInParent<Canvas>();
            var line = Art.UiBits.Txt(canvas.transform, "Funeral monologue", tutorial.font, 34, Color.white, TextAnchor.MiddleCenter);
            line.lineSpacing = 1.5f;
            line.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            // 독백 상자 대신 글자에 상자색 테두리
            var rim = line.gameObject.AddComponent<Outline>();
            rim.effectColor = MonologueRim; rim.effectDistance = new Vector2(3, -3);
            Art.RightHalfTint.Add(line);   // 모노클 쪽(화면 오른쪽 절반)에 걸친 글자만 분홍
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.rectTransform.anchorMin = new Vector2(.14f, .3f);
            line.rectTransform.anchorMax = new Vector2(.86f, .7f);
            line.rectTransform.offsetMin = line.rectTransform.offsetMax = Vector2.zero;
            line.text = message;
            // 끈 묶기 회상: 첫 줄 [물건 이름]은 흰 바탕 파란 글자 키로 따로 보인다(자리는 그대로)
            int nameEnd = message.IndexOf('\n');
            if (recall && message.StartsWith("[") && nameEnd > 0)
                Art.NameCap.Apply(line, message.Substring(0, nameEnd), message.Substring(nameEnd + 1));
            GameObject caption = line.gameObject;
            if (recall)
            {
                var backing = Art.UiBits.Img(canvas.transform, "Recall backdrop", null, Color.clear);
                backing.rectTransform.anchorMin = new Vector2(.14f, .135f);
                backing.rectTransform.anchorMax = new Vector2(.86f, .135f);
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
                if (surface.Amount > -1 || !ReturnPressed) return;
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
                // 강제로 다시 보게 하지 않고 안내만 한다. W로 숙이거나 갈고리를 던지면 사라진다.
                lookHint = true;
                tutorial.ShowNow(LookDownHint, "W");
            }
        }
    }
}
