using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Art = Rainbow.Playtest.V3Art;
using Beat = SurfaceV2.Beat;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        const string FinalArtPath = "FinalArt68/SurfaceV2";
        [SerializeField, HideInInspector] SurfaceV2 finalArtPrefab;
        SurfaceV2 shots;
        bool showingArt;
        Material seaOil, lensRim;
        MeshRenderer oilShell;
        [SerializeField, Range(0, .25f)] float floatingFilmThickness = .045f;
        Mesh floatingFilm;
        float lensProgress;
        readonly List<Renderer> hiddenWorld = new();
        readonly List<Light> hiddenLights = new();

        // The saved scene references the prefab directly. Older scenes and the scene
        // builder can resolve the same root component without an Inspector setting.
        public void ResolveFinalArt()
        {
            if (finalArtPrefab) return;
            var prefab = Resources.Load<GameObject>(FinalArtPath);
            if (prefab && prefab.TryGetComponent(out finalArtPrefab)) return;

            enabled = false;
            throw new MissingReferenceException(
                $"FirstPlay requires Resources/{FinalArtPath}.prefab with SurfaceV2 on its root.");
        }

        void PrepareArt()
        {
            shots = Instantiate(finalArtPrefab);
            shots.Bind(funeral);
            seaOil = new Material(shots.oilSource);
            lensRim = new Material(shots.navy);
            lensRim.SetFloat("_SurfaceView", 1);
            right.material = lensRim;
            foreach (var renderer in Art.CorpseDress.I.GetComponentsInChildren<Renderer>(true))
                renderer.forceRenderingOff = true;
            ShowArt();
        }

        void PickArt(int index, string word)
        {
            if (shots && inspect.MonocleWorn) shots.PreviewWord(word);
        }

        // Only one world is visible. The host keeps its input, UI, audio and title scene.
        void ShowArt()
        {
            if (showingArt) return;
            showingArt = true;
            shots.Undock(monocleWorn);
            shots.gameObject.SetActive(true);
            foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (renderer.forceRenderingOff || renderer.transform.IsChildOf(shots.transform)) continue;
                hiddenWorld.Add(renderer);
                renderer.forceRenderingOff = true;
            }
            foreach (var light in FindObjectsByType<Light>())
            {
                if (!light.enabled || light.transform.IsChildOf(shots.transform)) continue;
                hiddenLights.Add(light);
                light.enabled = false;
            }
            // The naming close-up shows the normal lower-eye picture behind the item (feedback 12/17 #5).
            // It is rendered every frame from the close-up camera in RenderArtBackdrop, so it lines up with the left eye.
            if (text.targetTexture) RenderArtBackdrop();
            real.enabled = text.enabled = right.enabled = false;
        }
        RenderTexture rightBackdrop;
        readonly List<Renderer> backdropShown = new List<Renderer>();

        // 명명 근접 장면의 오른쪽 배경: 평소 아랫눈 화면을, 왼쪽 눈(근접 카메라 shots.stage)과
        // 같은 위치·시야각·화면 비율로 매 프레임 다시 그린다. 예전에는 진입 순간의 한 장(다른 카메라,
        // 853×480 고정 비율)을 깔아서 중앙선에서 수면·건물이 어긋나고 배경이 멈춰 보였다.
        void RenderArtBackdrop()
        {
            var eye = shots ? shots.stage : null;
            if (!text || !eye) return;
            const int Height = 480;
            int width = Mathf.Max(1, Mathf.RoundToInt(Height * eye.aspect));
            if (!rightBackdrop || rightBackdrop.width != width)
            {
                if (rightBackdrop) { rightBackdrop.Release(); Destroy(rightBackdrop); }
                rightBackdrop = new RenderTexture(width, Height, 24) { filterMode = FilterMode.Point };
                shots.SetBackdrop(rightBackdrop);
            }

            // 아랫눈 카메라에 보이는 층의 세상 물건만 잠깐 켠다. 근접 장면 자체의 물건(같은 층의 마스크)은 끈다.
            int layers = text.cullingMask;
            bool Seen(Renderer r) => r && (layers & (1 << r.gameObject.layer)) != 0;
            backdropShown.Clear();
            foreach (var r in hiddenWorld)
                if (Seen(r)) { r.forceRenderingOff = false; backdropShown.Add(r); }
            var closeUp = shots.GetComponentsInChildren<Renderer>();
            var muted = new List<Renderer>();
            foreach (var r in closeUp)
                if (Seen(r) && !r.forceRenderingOff) { r.forceRenderingOff = true; muted.Add(r); }

            var pose = text.transform;
            var (position, rotation) = (pose.position, pose.rotation);
            var (target, fov, aspect, projection) = (text.targetTexture, text.fieldOfView, text.aspect, text.projectionMatrix);
            pose.SetPositionAndRotation(eye.transform.position, eye.transform.rotation);
            text.targetTexture = rightBackdrop;
            text.fieldOfView = eye.fieldOfView;
            text.aspect = eye.aspect;
            text.projectionMatrix = eye.projectionMatrix;
            text.Render();
            pose.SetPositionAndRotation(position, rotation);
            text.targetTexture = target;
            text.fieldOfView = fov;
            text.aspect = aspect;
            text.projectionMatrix = projection;

            foreach (var r in backdropShown) r.forceRenderingOff = true;
            foreach (var r in muted) r.forceRenderingOff = false;
        }

        void HideArt(bool dock)
        {
            if (!showingArt) return;
            if (dock) shots.Dock(Art.CorpseDress.I.transform);
            shots.gameObject.SetActive(false);
            foreach (var r in hiddenWorld) if (r) r.forceRenderingOff = false;
            foreach (var l in hiddenLights) if (l) l.enabled = true;
            hiddenWorld.Clear();
            hiddenLights.Clear();
            real.enabled = text.enabled = true;
            showingArt = false;
            SetMonocle(shots.lens);
            lensProgress = monocleWorn ? 1 : 0;
            lensRim.SetFloat("_Fit", lensProgress);
            words.Reapply();
        }

        void CoatSalvage(Transform target, int index)
        {
            var size = shots.items[index];
            foreach (var renderer in target.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.gameObject.layer != 31) renderer.enabled = false;
            var shell = new GameObject("Oil", typeof(MeshFilter), typeof(MeshRenderer));
            shell.transform.SetParent(target, false);
            shell.transform.localPosition = size.center;
            shell.transform.localScale = Vector3.one * (size.radius * 1.02f);
            // Thin film that keeps the item's silhouette (art feedback 12/17 #3).
            if (floatingFilm) Destroy(floatingFilm);
            floatingFilm = OilCoat.Build(target, size.center, size.radius, floatingFilmThickness);
            if (floatingFilm.vertexCount > 0)
                shell.GetComponent<MeshFilter>().sharedMesh = floatingFilm;
            else
            {
                Destroy(floatingFilm);
                floatingFilm = OilCoat.Build(size.prefab.transform, size.center, size.radius, floatingFilmThickness);
                shell.GetComponent<MeshFilter>().sharedMesh = floatingFilm.vertexCount > 0 ? floatingFilm : shots.OilMesh(index);
            }
            oilShell = shell.GetComponent<MeshRenderer>();
            oilShell.sharedMaterial = seaOil;
            seaOil.SetFloat("_Seed", index * .73f);
            seaOil.SetFloat("_Wash", 0);
        }

        Quaternion InspectionRotation => Quaternion.Inverse(inspect.camReal.transform.rotation) * inspect.pivot.rotation;

        void StartArtInspection()
        {
            ShowArt();
            // InspectView retains the drag threshold, candidate preview and confirm button.
            inspect.leftImage.enabled = inspect.rightImage.enabled = false;
            inspect.camReal.enabled = inspect.camText.enabled = false;
            inspect.namePanel.Picked -= PickArt;
            inspect.namePanel.Picked += PickArt;
            shots.InspectItem(funeralItemIndex, InspectionRotation);
        }

        IEnumerator ArtOpening()
        {
            yield return Animate(.55f, t => titleFade = 1 - Mathf.SmoothStep(0, 1, t));
            yield return new WaitUntil(() => shots.phase == Beat.Offer && shots.OfferPoseTime >= 1.73f);
            if (cutSound) audioSource.PlayOneShot(cutSound, .5f);
            yield return new WaitUntil(() => shots.phase == Beat.Lens);
            yield return new WaitForSeconds(.24f);
            shots.Space();
            if (lensSound) audioSource.PlayOneShot(lensSound);
            yield return new WaitForSeconds(4.25f);
            HideArt(true);
            stage = Stage.Swap;
            hint.Show(true);
            tutorial.ShowNow("모노클을 벗고 맨눈으로 보기", "Space");
        }

        void RecordArtPlacement(PlacedOffering record)
        {
            int i = shots.display.IndexOf(record.choice.choiceId);
            record.model = shots.Pose(i).gameObject;
            var anchor = new GameObject(record.choice.choiceId).transform;
            anchor.SetParent(shots.Body, false);
            anchor.position = shots.Anchor(i / 3);
            record.clickArea = anchor.gameObject.AddComponent<SphereCollider>();
            record.clickArea.isTrigger = true;
            record.clickArea.radius = funeral.placements.Find(record.choice.choiceId).clickRadius;
            lastPlaced = record;
        }

        bool firstPanPending;
        float returnGuideAt;

        IEnumerator ArtPlacement(PlacedOffering record)
        {
            shots.WashChoice(record.choice.choiceId);
            inspect.Close();
            yield return new WaitUntil(() => shots.phase == Beat.Down);
            RecordArtPlacement(record);
            hint.Show(true);
            firstPanPending = offerings.Count == 1;
            if (firstPanPending) tutorial.ShowNow("좌우로 살펴보기", "A", "D");
            stage = Stage.ObservingPlacement;
        }

        void ArtObservation()
        {
            if (stage == Stage.ObservingPlacement)
            {
                PanPlacement();
                shots.ObservationPan = surface.observationPan;
                if (firstPanPending)
                {
                    if (!Art.RbInput.Down(KeyCode.A) && !Art.RbInput.Down(KeyCode.D)) return;
                    firstPanPending = false;
                    tutorial.HideNow();
                    returnGuideAt = Time.time + .45f;
                    return;
                }
                if (returnGuideAt > 0)
                {
                    if (Time.time < returnGuideAt) return;
                    returnGuideAt = 0;
                    tutorial.ShowNow(ReturnHint, "W");
                }
                if (!ReturnPressed) return;
                shots.ReturnToWorld(real, surface.observationPan);
                surface.observationPan = 0;
                tutorial.Clear();
                stage = Stage.ReturningFromPlacement;
                return;
            }
            if (shots.phase == Beat.Return) return;
            if (shots.phase == Beat.Twitch)
            {
                stage = Stage.BabyReturned;
                BabyReturned?.Invoke(lastPlaced);
                return;
            }
            HideArt(true);
            turns.AlignToView();
            if (!BeginNextFuneralItem()) return;
            if (offerings.Count == 1)
            {
                // 강제로 다시 보게 하지 않고 안내만 한다. W로 숙이거나 갈고리를 던지면 사라진다.
                lookHint = true;
                tutorial.ShowNow(LookDownHint, "W");
            }
        }

        void ArtNecklace()
        {
            var baby = offerings["EggBaby"];
            baby.model = shots.Necklace;
            baby.clickArea.transform.position = shots.Anchor(11);
            babyComplete = true;
            StartCoroutine(PrepareTying());
        }

        IEnumerator ArtBaby()
        {
            shots.W();
            yield return new WaitUntil(() => shots.phase == Beat.Recall);
            ArtNecklace();
        }

        IEnumerator ArtRecall(PlacedOffering record)
        {
            shots.recallPicking = false;
            stage = Stage.Recalling;
            tutorial.Clear();
            record.clickArea.enabled = false;
            yield return new WaitUntil(() => shots.phase != Beat.Memory);
            if (tiedItems.Count == funeral.ItemIds.Count)
            {
                stage = Stage.Sending;
                yield return new WaitUntil(() => shots.phase == Beat.Black);
                HideArt(false);
                right.material = null;
                yield return ReturnToLogo(FindAnyObjectByType<Art.EndingSequence>(), null, true);
            }
            else BeginTying();
        }

        void ArtTie()
        {
            PanPlacement();
            shots.ObservationPan = surface.observationPan;
            if (!Art.RbInput.Click || shots.phase != Beat.Recall) return;
            var uv = shots.stage.ScreenToViewportPoint(Art.RbInput.Mouse);
            int i = shots.Pick(uv);
            if (i < 0 || shots.remembered[i]) return;
            var id = funeral.ItemIds[i];
            if (!tiedItems.Add(id)) return;
            shots.Click(uv);
            StartCoroutine(ArtRecall(offerings[id]));
        }

        // 독백 동안 드래그로 물건을 돌려 보고, [ 장식하기 ](또는 Enter)로 자리에 놓는 장면을 재생한다.
        bool washDragging;
        Vector2 washPointer;
        void WashInput()
        {
            var pointer = Art.RbInput.Mouse;
            if (Art.RbInput.Click)
            {
                washDragging = !shots.OverDecorate(pointer);
                if (!washDragging) { shots.Decorate(); return; }
                washPointer = pointer;
            }
            if (Art.RbInput.Down(KeyCode.Return) || Art.RbInput.Down(KeyCode.KeypadEnter)) { washDragging = false; shots.Decorate(); return; }
            if (UnityEngine.InputSystem.Mouse.current?.leftButton.isPressed != true) washDragging = false;
            if (!washDragging) return;
            shots.TurnHeld((pointer - washPointer) / Screen.width);
            washPointer = pointer;
        }

        void ArtPractice(Practice entry)
        {
            shots.Undock(true);
            if (entry == Practice.Name)
            {
                funeralItemIndex = 0;
                stage = Stage.Check;
                inspect.OpenFuneral(funeral.ItemIds[0], true);
                StartArtInspection();
                UpdateNamingGuide();
                return;
            }
            foreach (var id in funeral.ItemIds)
            {
                var choices = funeral.ChoicesFor(id);
                var choice = choices[++funeralItemIndex % choices.Length];
                var record = new PlacedOffering { choice = choice };
                offerings.Add(id, record);
                words.Name(id, choice.name);
                shots.RestorePlacement(choice.choiceId);
                RecordArtPlacement(record);
            }
            shots.ShowBaby(entry == Practice.Cords);
            if (entry == Practice.Cords) ArtNecklace();
            else PromptBabyCheck();
        }

        float firstPanelSeconds;
        bool thoughtFinished;
        void UpdateBottleThought()
        {
            bool visible = funeralItemIndex == 0 && shots.phase == Beat.Name && inspect.IsOpen && inspect.namePanel.IsOpen && !inspect.namePanel.Confirming;
            if (visible && !thoughtFinished) firstPanelSeconds += Time.deltaTime;
            if (firstPanelSeconds >= 7 || (!visible && firstPanelSeconds >= 5)) thoughtFinished = true;
            shots.namingThought = visible && !thoughtFinished && firstPanelSeconds >= 5 ? "물건은 이름 불리는 대로 쓰이기도 하지..." : null;
        }

        void UpdateArt()
        {
            if (seaOil) seaOil.SetFloat("_Seconds", Time.time);
            if (!shots || returnPrompt || returning) return;
            if (!showingArt)
            {
                if (stage < Stage.Ending)
                {
                    lensProgress = Mathf.MoveTowards(lensProgress, monocleWorn ? 1 : 0, Time.deltaTime / SurfaceV2.FocusSeconds);
                    right.enabled = lensProgress > 0;
                    lensRim.SetFloat("_Fit", Mathf.SmoothStep(0, 1, lensProgress));
                }
                return;
            }
            right.enabled = false;
            if (inspect.IsOpen)
            {
                inspect.camText.enabled = inspect.rightImage.enabled = false;
                shots.InspectPose(InspectionRotation, inspect.MonocleWorn);
            }
            else if (stage != Stage.Opening && Art.RbInput.Down(KeyCode.Space))
            {
                shots.Space();
                monocleWorn = shots.lens;
                hint.SetMonocle(monocleWorn);
                if (lensSound) audioSource.PlayOneShot(lensSound);
            }
            if (shots.phase == Beat.Wash) WashInput();
            else if (Art.RbInput.Click && shots.phase == Beat.Memory) shots.SkipMemory();
            UpdateBottleThought();
            shots.Tick(Time.deltaTime);
            if (shots.BackdropShown) RenderArtBackdrop();
            if (shots.phase == Beat.Last) hint.Show(false);
        }
    }
}
