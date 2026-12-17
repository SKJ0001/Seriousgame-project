using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        [Header("장례 · 건지기")]
        [SerializeField, Min(.01f)] float metresPerScrollUnit = .42f;
        [SerializeField, Min(.01f)] float minFloatingDiameter = .28f;
        [SerializeField, Range(.005f, .08f)] float clickRadiusScreenHeight = .028f;
        [SerializeField, Min(.01f)] float reelMetresPerUnit = .11f, maxReelMetresPerSecond = .78f;
        float reelAllowance;
        int previousSector;
        const string BottleCastGuide = "누른 채 떠오른 물건을 겨눈 뒤 놓아 갈고리를 던지세요.";

        void ReelByHand(float scroll)
        {
            if (!shots) { hook.Reel(-scroll * metresPerScrollUnit); return; }
            // Refill the rate limit, never carry over unused input.
            reelAllowance = Mathf.Min(reelMetresPerUnit, reelAllowance + maxReelMetresPerSecond * Time.deltaTime);
            if (scroll >= 0) return;
            float amount = Mathf.Min(reelAllowance, -scroll * reelMetresPerUnit);
            reelAllowance -= amount;
            hook.Reel(amount);
        }
        const float OfferSeconds = .85f, SinkSeconds = 1.4f;
        bool funeralRunning, monocleWorn, removedMonocle, pullGuideShown;
        int funeralItemIndex = -1;

        float titleFade;
        float nextSwapGuide;
        [SerializeField] AudioClip cutSound;

        Art.ShadowWhale passingWhale;
        float whaleWait = 12;
        void UpdateWhale()
        {
            if (!passingWhale || passingWhale.Busy || !monocleWorn || surface.Leaning || turns.Turning) return;
            whaleWait -= Time.deltaTime;
            if (whaleWait > 0) return;
            whaleWait = Random.Range(40f, 65f);
            var across = real.transform.right;
            var forward = Vector3.ProjectOnPlane(real.transform.forward, Vector3.up).normalized;
            var middle = surface.eye + forward * 8 + across * 2;
            middle.y = -2;
            passingWhale.Pass(new Art.ShadowWhale.Path {
                from = middle + across * 9, to = middle - across * 9,
                lift = .8f, duration = 10
            });
        }

        void EnterFuneral()
        {
            funeralRunning = true;
            passingWhale = FindAnyObjectByType<Art.ShadowWhale>();
            if (passingWhale) passingWhale.transform.localScale *= .85f;
            stage = Stage.Opening;
            if (title) title.gameObject.SetActive(false);
            bag.enabled = false;
            bag.bag.gameObject.SetActive(false);
            surface.hideNear = System.Array.FindAll(surface.hideNear, go => go != bag.bag.gameObject);
            surface.hideDown = System.Array.FindAll(surface.hideDown, go => go != bag.bag.gameObject);
            if (!cutSound) cutSound = Resources.Load<AudioClip>("KnifeScrape");
            audioSource.Play();
            words.funeralMonocle = true;
            words.lineLow = new Color32(255, 111, 168, 255);
            words.SetEye(true);
            PrepareArt();
            if (!shots && funeral.art.shroudedBody)
            {
                var shroud = Instantiate(funeral.art.shroudedBody, Art.CorpseDress.I.transform, false);
                MakeTextCopy(shroud.transform, false);
            }
        }

        IEnumerator Opening()
        {
            stage = Stage.Opening;
            yield return Animate(.38f, t => titleFade = Mathf.SmoothStep(0, 1, t));
            EnterFuneral();
            if (shots) shots.StartFromTitle(real);
            SetMonocle(false);
            if (shots) { yield return ArtOpening(); yield break; }
            titleFade = 0;

            var body = Art.CorpseDress.I.transform;
            yield return Caption("일을 시작하자.", .6f, .8f);
            surface.SetDown(true);
            yield return new WaitForSeconds(surface.moveTime);
            var handPrefab = funeral.art.offeredHand ? funeral.art.offeredHand : funeral.art.Find("WebbedHand").existingModel;
            var hand = Instantiate(handPrefab).transform;
            hand.name = "HandPlayer";
            MakeTextCopy(hand, false);
            var sleeve = body.TransformPoint(funeral.placements.rightSleeve);
            var waterPoint = surface.eye + Quaternion.Euler(0, surface.downYaw, 0) *
                new Vector3(FirstOffset * 2, 0, FirstDistance);
            waterPoint.y = FloatingHeight;
            yield return Animate(OfferSeconds, t => hand.position = Vector3.Lerp(sleeve, waterPoint, t)
                + Vector3.up * (.55f * Mathf.Sin(t * Mathf.PI)));
            if (funeral.art.ripple) PlayEffect(funeral.art.ripple, waterPoint, SinkSeconds);
            else Art.RiseFX.I.Splash(waterPoint, .8f);
            surface.SetDown(false);
            yield return new WaitForSeconds(surface.moveTime);
            ChangeWorldMonocle(true);
            yield return new WaitWhile(() => cover.Playing);
            yield return Animate(SinkSeconds, t => SetDepth(hand, Mathf.Lerp(FloatingHeight, RiseDepth, t)));
            Destroy(hand.gameObject);
            stage = Stage.Swap;
            hint.Show(true);
            tutorial.ShowNow("모노클을 벗고 맨눈으로 보기", "Space");
        }

        static void PlayEffect(GameObject prefab, Vector3 position, float fallbackSeconds)
        {
            var effect = Instantiate(prefab, position, prefab.transform.rotation);
            Destroy(effect, EffectDuration(effect, fallbackSeconds));
        }

        static float EffectDuration(GameObject effect, float fallbackSeconds)
        {
            if (!effect) return fallbackSeconds;
            var animator = effect.GetComponentInChildren<Animator>();
            var clips = animator && animator.runtimeAnimatorController ? animator.runtimeAnimatorController.animationClips : null;
            float duration = 0;
            if (clips != null) foreach (var clip in clips) duration = Mathf.Max(duration, clip.length);
            return duration > 0 ? duration : fallbackSeconds;
        }

        void SetMonocle(bool worn)
        {
            monocleWorn = worn;
            right.enabled = worn;
            turns.textTintLow = worn ? words.lineLow : turns.realTint;
            hint.SetMonocle(worn);
        }

        void ChangeWorldMonocle(bool worn)
        {
            if (lensSound) audioSource.PlayOneShot(lensSound);
            if (shots) { SetMonocle(worn); return; }
            if (funeral.art.lensMotion) PlayEffect(funeral.art.lensMotion, real.transform.position, cover.duration);
            if (cover.hand && cover.cam) cover.Play(() => SetMonocle(worn));
            else SetMonocle(worn);
        }

        // 첫 병 또는 배치 관찰 뒤에 하나씩 띄운다.
        bool BeginNextFuneralItem()
        {
            if (floating.Count != 0 || inspect.IsOpen || funeralItemIndex + 1 >= funeral.ItemIds.Count) return false;
            string id = funeral.ItemIds[++funeralItemIndex];
            Transform item = props.Find(id);
            if (!item)
            {
                item = Instantiate(funeral.art.Find(id).existingModel, props).transform;
                item.name = id;
                MakeTextCopy(item, false);
            }
            float diameter = inspect.Find(id).radius * 2 * Mathf.Abs(item.lossyScale.x);
            if (diameter > 0 && diameter < minFloatingDiameter) item.localScale *= minFloatingDiameter / diameter;
            if (shots) CoatSalvage(item, funeralItemIndex);
            if (funeralItemIndex == 0)
            {
                previousSector = 0;
                BeginRise(item, surface.eye + Vector3.forward * FirstDistance + Vector3.right * FirstOffset);
            }
            else
            {
                previousSector = (previousSector + Random.Range(1, 8)) % 8;
                var heading = Quaternion.Euler(0, previousSector * turns.step, 0) * Vector3.forward;
                BeginRise(item, surface.eye + heading * FirstDistance);
            }
            stage = Stage.Collect;
            turns.active = true;
            tutorial.Clear();
            return true;
        }

        void UpdateFuneralWorld()
        {
            if (stage == Stage.Opening || inspect.IsOpen || cover.Playing) return;
            if (showingArt)
            {
                if (stage == Stage.ObservingPlacement || stage == Stage.ReturningFromPlacement) ArtObservation();
                else if (stage == Stage.BabyCheck && ReturnPressed) StartCoroutine(TakeBaby(offerings["EggBaby"]));
                else if (stage == Stage.Tying) ArtTie();
                return;
            }
            if (stage == Stage.Swap)
            {
                if (Time.time < nextSwapGuide || !Art.RbInput.Down(KeyCode.Space)) return;
                ChangeWorldMonocle(!monocleWorn);
                if (!removedMonocle)
                {
                    removedMonocle = true;
                    tutorial.HideNow();
                    nextSwapGuide = Time.time + .5f;
                    StartCoroutine(NextSwapGuide(false));
                }
                else
                {
                    stage = Stage.Turn;
                    tutorial.HideNow();
                    StartCoroutine(NextSwapGuide(true));
                }
                return;
            }
            bool canChangeLens = hook.state is Art.HookThrow.State.Hold or Art.HookThrow.State.Float
                or Art.HookThrow.State.Pull or Art.HookThrow.State.Lift;
            if (canChangeLens && Art.RbInput.Down(KeyCode.Space))
            {
                ChangeWorldMonocle(!monocleWorn);
                return;
            }
            if (stage == Stage.ObservingPlacement || stage == Stage.ReturningFromPlacement)
            {
                UpdatePlacementObservation();
                return;
            }
            if (stage == Stage.BabyCheck && ReturnPressed)
                StartCoroutine(TakeBaby(offerings["EggBaby"]));
            if (stage == Stage.Tying) UpdateTying();
            if (stage == Stage.Surface && !turns.Turning) BeginNextFuneralItem();
            if (stage != Stage.Collect) return;
            UpdateWhale();
            if (hook.state > Art.HookThrow.State.Aim)
            {
                if (hook.state == Art.HookThrow.State.Float && funeralItemIndex == 0 && !pullGuideShown && hook.IsHauling(floating[0]))
                {
                    pullGuideShown = true;
                    tutorial.ShowNow("아래로 스크롤해 물건을 당기세요.", "↓");
                }
                if (hook.state >= Art.HookThrow.State.Float && Mouse.current != null) ReelByHand(Mouse.current.scroll.ReadValue().y);
                return;
            }
            // W는 숙이기/돌아오기 전환. 숙인 상태에서 W(또는 S)를 누르면 정면으로 돌아온다.
            if (ReturnPressed && hook.state == Art.HookThrow.State.Hold && !turns.Turning)
            {
                if (lookHint) { lookHint = false; tutorial.Clear(); }
                surface.SetDown(!surface.Down);
            }
            if (surface.Down) PanPlacement();
            var item = floating[0];
            bool rising = rise < 1;
            rise = Mathf.MoveTowards(rise, 1, Time.deltaTime / riseSeconds);
            SetDepth(item, Mathf.Lerp(RiseDepth, FloatingHeight + Art.RiseFX.I.WaterHeightAt(item.position), rise));
            if (rising && rise == 1)
            {
                if (funeral.art.splash) PlayEffect(funeral.art.splash, item.position, 1);
                if (funeralItemIndex == 0) tutorial.ShowNow(BottleCastGuide, "마우스");
            }
            if (rise < 1 || surface.Leaning || turns.Turning || Mouse.current == null) return;
            Vector2 pointer = Mouse.current.position.ReadValue();
            var ray = real.ScreenPointToRay(pointer);
            bool inBand = Art.TurnArrows.Band(pointer, new Vector2(Screen.width, Screen.height), turns.edgeBand, turns.bandMarginY) != 0;
            var center = oilShell ? oilShell.bounds.center : item.position;
            var screen = real.WorldToScreenPoint(center);
            bool hitBounds = oilShell ? oilShell.bounds.IntersectRay(ray) : AimTarget(ray, out _) != null;
            bool over = !inBand && (hitBounds ||
                (screen.z > 0 && Vector2.Distance(pointer, screen) <= clickRadiusScreenHeight * Screen.height));
            if (hover != (over ? item : null) || rising || lastMonocle != monocleWorn)
            {
                hover = over ? item : null;
                lastMonocle = monocleWorn;
                Art.Highlight.Set(item.gameObject, over || monocleWorn, over);
            }
            bool onWater = water.Raycast(ray, out float distance);
            var point = over ? center : ray.GetPoint(onWater ? distance : hook.maxDistance);
            var button = Mouse.current.leftButton;
            if (hook.state == Art.HookThrow.State.Hold)
            {
                if (!button.wasPressedThisFrame || inBand || !(over || onWater)) return;
                turns.active = false;
                hook.Aim(point);
            }
            if (button.isPressed) hook.Aim(point);
            if (!button.wasReleasedThisFrame)
            {
                if (!button.isPressed) { hook.CancelAim(); turns.active = true; }
                return;
            }
            if (throwSound) audioSource.PlayOneShot(throwSound);
            reelAllowance = reelMetresPerUnit;
            hook.Throw(point, over ? item : null, over);
            tutorial.Clear();
            lookHint = false;
        }

        IEnumerator NextSwapGuide(bool turn)
        {
            yield return new WaitForSeconds(.5f);
            if (turn && stage == Stage.Turn)
            {
                turns.active = true;
                tutorial.ShowTurnGuide(arrow);
            }
            else if (!turn && stage == Stage.Swap) tutorial.ShowNow("모노클을 다시 끼세요.", "Space");
        }

        bool lastMonocle;
        void InspectRetrieved(Transform item)
        {
            stage = Stage.Check;
            tutorial.Clear();
            Art.Highlight.Set(item.gameObject, false);
            hover = null;
            floating.Clear();
            item.gameObject.SetActive(false);
            surface.ReturnToDefault();
            inspect.OpenFuneral(item.name, monocleWorn);
            if (shots) StartArtInspection();
            UpdateNamingGuide();
        }
    }
}
