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
            // Keep the last normal lower-eye frame for the naming close-up (feedback 12/17 #5).
            if (text.targetTexture)
            {
                if (!rightBackdrop) rightBackdrop = new RenderTexture(text.targetTexture.width, text.targetTexture.height, 0) { filterMode = FilterMode.Point };
                Graphics.Blit(text.targetTexture, rightBackdrop);
                shots.SetBackdrop(rightBackdrop);
            }
            real.enabled = text.enabled = right.enabled = false;
        }
        RenderTexture rightBackdrop;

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
            shell.GetComponent<MeshFilter>().sharedMesh = shots.OilMesh(index);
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
            while (shots.phase != Beat.Lens) yield return null;
            shots.Space();
            if (lensSound) audioSource.PlayOneShot(lensSound);
            yield return new WaitForSeconds(SinkSeconds);
            HideArt(true);
            stage = Stage.Swap;
            hint.Show(true);
            tutorial.ShowNow("모노클을 벗어 맨눈으로 보세요.", "Space");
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

        IEnumerator ArtPlacement(PlacedOffering record)
        {
            shots.WashChoice(record.choice.choiceId);
            inspect.Close();
            yield return new WaitUntil(() => shots.phase == Beat.Down);
            RecordArtPlacement(record);
            hint.Show(true);
            if (offerings.Count == 1) tutorial.ShowNow(ReturnHint, "W");
            stage = Stage.ObservingPlacement;
        }

        void ArtObservation()
        {
            if (stage == Stage.ObservingPlacement)
            {
                PanPlacement();
                shots.ObservationPan = surface.observationPan;
                if (!ReturnPressed) return;
                surface.observationPan = 0;
                shots.ObservationPan = 0;
                tutorial.Clear();
                shots.S();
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
            BeginTying();
        }

        IEnumerator ArtBaby()
        {
            shots.W();
            yield return new WaitUntil(() => shots.phase == Beat.Recall);
            ArtNecklace();
        }

        IEnumerator ArtRecall(PlacedOffering record)
        {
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
            shots.Tick(Time.deltaTime);
            if (shots.phase == Beat.Last) hint.Show(false);
        }
    }
}
