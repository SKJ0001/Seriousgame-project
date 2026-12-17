using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay : MonoBehaviour
    {
        public FuneralContent funeral = new();
        public Art.NotebookView book;
        public Art.TutorialWindow tutorial;
        public Art.SpaceHint hint;
        public Texture2D arrow;
        public AudioClip seaSound, lensSound, throwSound, catchSound, surfaceSound, paperSound;
        public AudioClip emergenceSound, eyeSeatSound;
        float lastEmergence = -10;
        Transform hover;
        bool lastLower;
        public Mesh titleMesh;
        public Material titleMaterial;
        [SerializeField, Min(.1f)] float riseSeconds = 2.4f;
        const float RiseDepth = -2.3f, FloatingHeight = .065f;
        const float FirstDistance = 4.7f, FirstOffset = .45f;
        Transform title;
        AudioSource audioSource;
        enum Stage { Title, Opening, Turn, Surface, Lens, Swap, Bottle, Check, Journal, Collect, HandReview, Funeral, ObservingPlacement, ReturningFromPlacement, BabyReturned, BabyCheck, BabyCut, Tying, Recalling, Sending, Ending, Finished }
        Stage stage;
        const float SurfaceZoomFov = 30f; // 20.2°에서 쓰던 광학 배율의 약 2/3
        Camera real, text;
        Art.RightEyeWords words;
        Art.InspectView inspect;
        Art.HandCover cover;
        Art.LensSwap worldLens;
        Art.HookThrow hook;
        Art.SurfaceView surface;
        Art.TurnArrows turns;
        Art.BagView bag;
        RawImage right;
        RenderTexture target;
        Transform props, lens, bottle;
        readonly List<Transform> floating = new();
        readonly List<MeshRenderer> aimRenderers = new();
        float rise;
        bool leftTurn, rightTurn, zoomed, lookedDown;
        string lensName = "아랫눈";
        readonly Plane water = new Plane(Vector3.up, Vector3.zero);
        void Start()
        {
            lastActivity = Time.unscaledTime;
            ResolveFinalArt();
            Application.targetFrameRate = 30;
            Shader.SetGlobalFloat("_EyeAscent", 0);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.loop = true; audioSource.volume = .4f; audioSource.clip = seaSound;
            words = GetComponent<Art.RightEyeWords>();
            surface = FindAnyObjectByType<Art.SurfaceView>();
            surface.nearFov = SurfaceZoomFov;
            real = surface.GetComponent<Camera>();
            inspect = FindAnyObjectByType<Art.InspectView>(FindObjectsInactive.Include);
            funeral.Load();
            BabyReturned += HearBaby;
            inspect.funeralArt = funeral.art;
            inspect.funeralContent = funeral;
            inspect.FuneralNamed += ConfirmFuneralChoice;
            hook = FindAnyObjectByType<Art.HookThrow>();
            bag = FindAnyObjectByType<Art.BagView>();
            cover = FindAnyObjectByType<Art.HandCover>();
            props = GameObject.Find("Props").transform;
            lens = props.Find("Lens"); bottle = props.Find("BottleOld");
            foreach (Transform prop in props)
            {
                if (inspect.Has(prop.name))
                    prop.gameObject.SetActive(false);
                MakeTextCopy(prop, false);
            }
            MakeTextCopy(GameObject.Find("Sea").transform, true);
            SetupView();
            book.SetupReview(real);
            Art.RiseFX.I.WatchItems(floating);
            Art.RiseFX.I.Emerged += PlayEmergence;
            if (titleMesh && titleMaterial)
            {
                title = new GameObject("무지개 수면 아래",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                title.SetParent(real.transform,false);
                title.GetComponent<MeshFilter>().sharedMesh = titleMesh;
                var renderer = title.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = titleMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                PoseTitle();
            }
            inspect.gameObject.SetActive(true);
            inspect.canSwap = false;
            inspect.DragGuideChanged += UpdateNamingGuide;
            inspect.Turned += _ => {
                if (funeralRunning) { UpdateNamingGuide(); return; }
                if (stage == Stage.Lens) Guide(Art.TutorialWindow.Step.A8_Name);
            };
            words.Changed += () => { if (!funeralRunning && stage >= Stage.Swap) hint.Set(words.lowerEye, lensName); };
            inspect.Opened += _ => { if (!funeralRunning && stage == Stage.Bottle) BottleGuide(); };
            inspect.EyeChanged += () => {
                if (lensSound) audioSource.PlayOneShot(lensSound);
                if (funeralRunning) { SetMonocle(inspect.MonocleWorn); UpdateNamingGuide(); return; }
                if (stage == Stage.Bottle) BottleGuide();
            };
            inspect.Stored += Stored;
            bag.Open += ToggleBook;
            book.Selected += item => {
                if (item == null) inspect.Close();
                else if (item == "WebbedHand" && stage == Stage.HandReview)
                {
                    tutorial.Clear();
                    book.Replace(item, "WebbedHandGrown");
                }
                else inspect.Open(item, real);
            };
            book.Closed += () => {
                bookClosedFrame = Time.frameCount;
                inspect.Close();
                if (stage == Stage.Journal) NextGroup();
                else if (stage == Stage.HandReview) FinishGroup();
                else if (stage == Stage.Funeral) Guide(Art.TutorialWindow.Step.E2_CheckCorpse);
            };
            hook.deckEdge = GameObject.Find("RaftDeck")?.GetComponent<Renderer>();
            hook.onContact += () => {
                if (funeralRunning && catchSound) audioSource.PlayOneShot(catchSound);
            };
            hook.onPulledIn += item => {
                if (!item)
                {
                    if (funeralRunning)
                    {
                        turns.active = true;
                        tutorial.Clear();
                    }
                    return;
                }
                if (funeralRunning) { InspectRetrieved(item); return; }
                if (item.name == "DrownedHead") inspect.LockRenaming();
                Art.Highlight.Set(item.gameObject, false);
                if (hover == item) hover = null;
                floating.Remove(item);
                item.gameObject.SetActive(false);
                surface.ReturnToDefault();
                inspect.waitForTurn = item == lens;
                bool finalItem = item.name == "HookOld" || item.name == "DrownedHead";
                inspect.deferNaming = finalItem;
                inspect.Open(item.name);
                if (finalItem) StartCoroutine(FinalItemBeat(item.name));
                if (item == lens) tutorial.Show(Art.TutorialWindow.Step.A7_Inspect);
            };
            bag.keys = false;
            turns.active = surface.keys = false;
            hint.Show(false);
            if (fadeInTitle) StartCoroutine(RevealTitle());
            if (practice != Practice.None) StartCoroutine(StartPractice());
        }

        void MakeTextCopy(Transform root, bool sea, bool placed = false)
        {
            bool salvage = !placed && !sea && inspect.Has(root.name);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var rend = mf.GetComponent<MeshRenderer>();
                if (!rend || !mf.sharedMesh) continue;
                var dress = mf.GetComponentInParent<Art.CorpseDress>(true);
                string tag = root.name;
                if (dress)
                    foreach (var entry in dress.slots)
                        if (mf.transform.IsChildOf(entry.target.transform)) { tag = entry.item; break; }
                var copy = new GameObject(tag);
                copy.layer = 31;
                copy.transform.SetParent(mf.transform, false);
                copy.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials = rend.sharedMaterials;
                if (sea) words.TagSea(copy, inspect.textSurface, rend.sharedMaterial);
                else words.Tag(copy, inspect.textSurface, tag == "PlayerBody" ? PlayerGlyph : Mathf.Clamp(rend.bounds.extents.magnitude * .08f,.008f,1.2f), hideBelowOil: salvage);
            }
        }

        void SetupView()
        {
            text = new GameObject("World text camera").AddComponent<Camera>();
            text.CopyFrom(real);
            real.cullingMask &= ~((1<<31)|(1<<30)|(1<<29));
            text.cullingMask = 1<<31;
            text.GetUniversalAdditionalCameraData().SetRenderer(3);
            text.clearFlags = CameraClearFlags.SolidColor;
            if (Art.Underwater.I) Art.Underwater.I.textCam = text;
            surface.follow = new[]{text};
            Art.StarReveal.I.follow = surface.follow;
            target = new RenderTexture(Mathf.RoundToInt(480f*Screen.width/Screen.height),480,24);
            target.filterMode = FilterMode.Point;
            text.targetTexture = target;
            var canvas = new GameObject("World right half").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -5;
            right = new GameObject("Text",typeof(RectTransform)).AddComponent<RawImage>();
            right.transform.SetParent(canvas.transform,false);
            right.rectTransform.anchorMin = new Vector2(.5f,0);
            right.rectTransform.anchorMax = Vector2.one;
            right.rectTransform.offsetMin = right.rectTransform.offsetMax = Vector2.zero;
            right.texture = target; right.uvRect = new Rect(.5f,0,.5f,1);
            right.raycastTarget = false; right.enabled = false;
            cover.right = right;
            worldLens = right.gameObject.AddComponent<Art.LensSwap>();
            worldLens.material = inspect.lens.material;
            worldLens.duration = inspect.lens.duration;
            inspect.reviewLens = worldLens;
            turns = real.gameObject.AddComponent<Art.TurnArrows>();
            turns.view = real.transform; turns.sheet = arrow;
            turns.left = Arrow(canvas.transform); turns.right = Arrow(canvas.transform);
            turns.Turned += direction => {
                if (stage != Stage.Turn) return;
                leftTurn |= direction < 0; rightTurn |= direction > 0;
                if (leftTurn && rightTurn) {
                    stage = Stage.Surface;
                    if (!funeralRunning) Guide(Art.TutorialWindow.Step.A4b_Surface);
                }
            };
        }

        void Guide(Art.TutorialWindow.Step step)
        {
            tutorial.Clear();
            tutorial.Show(step);
        }

        void BottleGuide() => Guide(words.lowerEye
            ? Art.TutorialWindow.Step.B4_NameNeedsUpper : Art.TutorialWindow.Step.B5_NameForCorpse);

        void ToggleBook()
        {
            if (funeralRunning || Art.StarReveal.I.Playing || stage < Stage.Journal || stage > Stage.Funeral || surface.Leaning ||
                hook.state != Art.HookThrow.State.Hold || cover.Playing || worldLens.Busy) return;
            if (book.IsOpen) { book.Close(); return; }
            if (inspect.IsOpen) return;
            surface.ReturnToDefault();
            tutorial.Clear();
            book.Open(stage == Stage.HandReview);
        }

        bool funeralLineShown, funeralPrompt;
        bool corpseSpeaking;
        void UpdateView()
        {
            if (stage < Stage.Surface || stage >= Stage.Ending || turns.Turning ||
                hook.state != Art.HookThrow.State.Hold) return;

            // 안내는 실제로 해당 시야에 도달한 뒤 넘긴다.
            if (surface.Amount == surface.Level) {
                if (stage == Stage.Surface && surface.Near && !zoomed) {
                    zoomed = true;
                    tutorial.Clear();
                    tutorial.Show("한 단계씩 내려가 빈사람을 보세요.", "S");
                }
                if ((stage == Stage.Surface || stage == Stage.Check || stage == Stage.Funeral) && surface.Down && !lookedDown) {
                    lookedDown = true;
                    tutorial.Clear();
                    if (stage == Stage.Funeral || (stage == Stage.Surface && !funeralLineShown))
                        StartCoroutine(CorpseCaption(stage == Stage.Funeral));
                    else if (stage == Stage.Surface)
                        ShowReturnGuide();
                }
                if (surface.Level == 0 && lookedDown) {
                    lookedDown = false;
                    if (stage == Stage.Funeral) {
                        StartCoroutine(PlayEnding());
                        return;
                    }
                    if (stage == Stage.Check) {
                        stage = Stage.Journal;
                        bag.keys = true;
                        Guide(Art.TutorialWindow.Step.B7_Notebook);
                    } else if (stage == Stage.Surface && zoomed) {
                        stage = Stage.Lens;
                        BeginRise(lens);
                        tutorial.Clear();
                    } else if (stage == Stage.Surface) Guide(Art.TutorialWindow.Step.A4b_Surface);
                }
            }

            if (surface.Down && (corpseSpeaking || (stage == Stage.Funeral && !funeralPrompt))) return;
            if (Art.RbInput.Down(KeyCode.W) || Art.RbInput.Down(KeyCode.UpArrow))
            {
                if (stage == Stage.Funeral && surface.Down)
                {
                    surface.keepGearHidden = true;
                    bag.bag.gameObject.SetActive(false);
                    hook.hook.gameObject.SetActive(false);
                }
                surface.SetLevel(surface.Level + 1);
            }
            else if (Art.RbInput.Down(KeyCode.S) || Art.RbInput.Down(KeyCode.DownArrow))
                surface.SetLevel(surface.Level - 1);
        }

        static RawImage Arrow(Transform parent)
        {
            var img = new GameObject("Turn arrow",typeof(RectTransform)).AddComponent<RawImage>();
            img.transform.SetParent(parent,false); img.raycastTarget = false; return img;
        }
        void BeginRise(Transform item)
        {
            var forward = Vector3.ProjectOnPlane(real.transform.forward,Vector3.up).normalized;
            BeginRise(item, real.transform.position + forward*FirstDistance + real.transform.right*FirstOffset);
        }

        void BeginRise(Transform item, Vector3 position)
        {
            floating.Clear(); floating.Add(item); rise = 0;
            item.position = position;
            SetDepth(item,RiseDepth);
            item.gameObject.SetActive(true);
            Art.RiseFX.I.WatchItems(floating);
        }
        static void SetDepth(Transform item,float y) { var p = item.position; p.y = y; item.position = p; }
        void Stored(string item,string name)
        {
            if (funeralRunning) return;
            audioSource.PlayOneShot(paperSound);
            Art.CorpseDress.I.Dress(item, name);
            if (book.IsOpen)
            {
                if (Art.StarReveal.I.Playing) book.Close();
                return;
            }
            tutorial.Clear();
            if (item == "Lens" && stage == Stage.Lens) {
                lensName = name; stage = Stage.Swap;
                hint.Set(false, lensName); hint.Show(true);
                tutorial.Show(Art.TutorialWindow.Step.A9_Swap);
            } else if (item == bottle.name && stage == Stage.Bottle) {
                stage = Stage.Check;
                tutorial.Show(Art.TutorialWindow.Step.B7a_CheckCorpse);
            } else if (stage == Stage.Collect) {
                if (floating.Count == 0) FinishGroup();

            }
        }
        void Update()
        {
            if (HandleReturnPrompt() || ReadPracticeShortcut()) return;
            if (funeralRunning && stage < Stage.Ending) { UpdateFuneralWorld(); return; }
            if (stage == Stage.Title) {
                if (Art.RbInput.Click) StartCoroutine(Opening());
                return;
            }
            if (stage == Stage.Finished) {
                if (endingClickReady && Art.RbInput.Click) StartCoroutine(ReturnAfterEnding());
                return;
            }
            if (stage == Stage.Ending) {
                if (!funeralRunning) EndingInput();
                return;
            }
            if (rise >= 1)
                foreach (var item in floating)
                    if (!hook.IsHauling(item)) SetDepth(item, FloatingHeight + Art.RiseFX.I.WaterHeightAt(item.position));
            if (inspect.IsOpen || book.IsOpen || Art.StarReveal.I.Playing) { SetHover(null); return; }
            UpdateView();
            if (stage == Stage.Ending || stage < Stage.Lens || cover.Playing || worldLens.Busy) return;
            if (stage >= Stage.Swap && hook.state == Art.HookThrow.State.Hold && Art.RbInput.Down(KeyCode.Space)) {
                audioSource.PlayOneShot(lensSound);
                bool lower = !words.lowerEye;
                cover.Play(null);
                worldLens.Swap(lower, () => {
                    if (stage != Stage.Ending)
                    {
                        words.SetEye(lower);
                        var mouse = Mouse.current;
                        hover = mouse != null && !surface.Leaning && !Art.BagView.PointerOver && !Art.TurnArrows.PointerInBand
                            ? AimTarget(real.ScreenPointToRay(mouse.position.ReadValue()), out _) : null;
                        RefreshHighlights();
                    }
                });
                return;
            }
            if (surface.Leaning) { SetHover(null); return; }
            if (stage == Stage.Swap && words.lowerEye && !turns.Turning) {
                tutorial.Clear();
                stage = Stage.Bottle;
                inspect.canSwap = true;
                BeginRise(bottle);
            }
            if (stage != Stage.Lens && stage != Stage.Bottle && stage != Stage.Collect) return;
            if (rise < 1) {
                rise = Mathf.MoveTowards(rise,1,Time.deltaTime/riseSeconds);
                foreach (var item in floating) SetDepth(item, Mathf.Lerp(RiseDepth,FloatingHeight + Art.RiseFX.I.WaterHeightAt(item.position),rise));
                if (rise == 1) {
                    RefreshHighlights();
                    if (stage == Stage.Lens) Guide(Art.TutorialWindow.Step.A5_Catch);
                }
                return;
            }
            if (hook.state == Art.HookThrow.State.Float) { audioSource.PlayOneShot(catchSound); hook.Pull(); return; }
            var mouse = Mouse.current;
            if (mouse == null || (hook.state != Art.HookThrow.State.Hold && hook.state != Art.HookThrow.State.Aim)) { SetHover(null); return; }
            var ray = real.ScreenPointToRay(mouse.position.ReadValue());
            var aimed = AimTarget(ray, out float closest);
            SetHover(Art.BagView.PointerOver || Art.TurnArrows.PointerInBand ? null : aimed);
            bool valid = water.Raycast(ray,out float dist);
            var point = aimed ? (LargeTarget(aimed) ? ray.GetPoint(closest) : aimed.position) : valid ? ray.GetPoint(dist) : ray.GetPoint(100);
            if (hook.state == Art.HookThrow.State.Hold && mouse.leftButton.wasPressedThisFrame && !Art.TurnArrows.PointerInBand && !Art.BagView.PointerOver && (valid || aimed)) hook.Aim(point);
            if (hook.state != Art.HookThrow.State.Aim) return;
            if (mouse.leftButton.isPressed) hook.Aim(point);
            if (mouse.leftButton.wasReleasedThisFrame) {
                Transform hit = aimed;
                float nearest = hook.catchRadius;
                foreach (var item in floating)
                {
                    float distance = Vector3.Distance(point,item.position);
                    if (!aimed && valid && distance <= nearest && (!LargeTarget(item) || distance <= hook.catchRadius * .25f)) { nearest = distance; hit = item; }
                }
                audioSource.PlayOneShot(throwSound);
                hook.Throw(hit && !LargeTarget(hit) ? hit.position : point, hit, aimed && LargeTarget(aimed));
                if (hit) tutorial.Clear();
            }
        }
        Transform AimTarget(Ray ray, out float closest)
        {
            Transform aimed = null;
            closest = float.PositiveInfinity;
            foreach (var item in floating)
            {
                item.GetComponentsInChildren(false, aimRenderers);
                foreach (var r in aimRenderers)
                {
                    if (r == oilShell) continue; // Keep the original aiming bounds under the oil.
                    if (r.gameObject.layer == 31 || !r.bounds.IntersectRay(ray,out float distance) || distance >= closest) continue;
                    aimed = item; closest = distance;
                }
            }
            return aimed;
        }

        void PlayEmergence()
        {
            if (Time.time - lastEmergence < .12f || stage >= Stage.Ending) return;
            lastEmergence = Time.time;
            if (emergenceSound) audioSource.PlayOneShot(emergenceSound, .8f);
        }

        void SetHover(Transform item)
        {
            if (hover == item && lastLower == words.lowerEye) return;
            hover = item;
            RefreshHighlights();
        }
        void RefreshHighlights()
        {
            lastLower = words.lowerEye;
            foreach (var item in floating)
                Art.Highlight.Set(item.gameObject, rise >= 1 && (item == hover || lastLower), highlightReal: !lastLower && item == hover);
        }
        static bool LargeTarget(Transform item) => item.name == "FloatBuoy" || item.name == "TinBox";
        void PoseTitle()
        {
            const float depth = .40f;
            float width = Mathf.Min(.67f, .95f / real.aspect);
            var origin = real.ViewportToWorldPoint(new Vector3(.5f, stage >= Stage.Ending ? .71f : .57f, depth));
            title.position = origin;
            title.localScale = Vector3.one * (2 * depth * Mathf.Tan(real.fieldOfView * Mathf.Deg2Rad * .5f) * real.aspect * width / titleMesh.bounds.size.x);
            float tick = Mathf.Floor(Time.unscaledTime * 8) / 8;
            title.localRotation = Quaternion.Euler(-6 + Mathf.Sin(tick)*1.4f, -8 + Mathf.Sin(tick*.73f)*2.4f, -1.2f);
        }
        bool joinedEyes;
        void MatchWorldCameras()
        {
            text.transform.SetPositionAndRotation(real.transform.position, real.transform.rotation);
            text.fieldOfView = real.fieldOfView;
            text.aspect = real.aspect;
            text.projectionMatrix = real.projectionMatrix;
        }

        void LateUpdate()
        {
            UpdateArt();
            if (joinedEyes || (stage < Stage.Ending && text && surface)) MatchWorldCameras();
            if (title && title.gameObject.activeSelf) PoseTitle();
            if (text && words && text.transform.position.y > .1f)
                text.backgroundColor = words.lowerEye ? words.paperLow : words.paper;
        }
        void OnGUI()
        {
            if (titleFade > 0)
            {
                var tint = GUI.color;
                GUI.color = new Color(.07f, .075f, .12f, titleFade);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = tint;
            }
            DrawCaption();

            if ((stage != Stage.Title && stage != Stage.Finished) || (stage == Stage.Finished && !endingClickReady))
            {
                DrawReturnPrompt();
                return;
            }
            var style = new GUIStyle(GUI.skin.label) { font=tutorial.font, alignment=TextAnchor.MiddleCenter, fontSize=Mathf.RoundToInt(Screen.height*.0275f) };
            style.normal.textColor = Color.white;

            GUI.Label(new Rect(0,Screen.height*(stage == Stage.Finished ? .37f : .53f),Screen.width,Screen.height*.1f),stage == Stage.Title ? "클릭하여 시작" : "클릭하여 처음으로 돌아가기",style);
            DrawReturnPrompt();
        }
        void OnDestroy()
        {
            if (floatingFilm) Destroy(floatingFilm);
            if (seaOil) Destroy(seaOil);
            if (lensRim) Destroy(lensRim);
            if (rightBackdrop)
            {
                rightBackdrop.Release();
                Destroy(rightBackdrop);
            }
            ReleaseUpperCamera();
            Shader.SetGlobalFloat("_EyeAscent", 0);
            if (returnPrompt) { Time.timeScale = savedSpeed; Art.RbInput.SetModal(false); }
            foreach (var mesh in figureMeshes) if (mesh) Destroy(mesh);
            if (shellMesh) Destroy(shellMesh);
            if (silhouetteInk) Destroy(silhouetteInk);
            if (captionGradient) Destroy(captionGradient);
            if (!target) return;
            if (text) text.targetTexture = null;
            target.Release();
            Destroy(target);
        }
    }
}
