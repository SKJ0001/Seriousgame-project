using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Art = Rainbow.Playtest.V2Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay : MonoBehaviour
    {
        public Art.NotebookView book;
        public Art.TutorialWindow tutorial;
        public Art.SpaceHint hint;
        public Texture2D arrow;
        public AudioClip seaSound, lensSound, throwSound, catchSound, surfaceSound, paperSound;
        public Mesh titleMesh;
        public Material titleMaterial;
        Transform title;
        bool emptyRaft;
        AudioSource audioSource;
        enum Stage { Title, Opening, Turn, Surface, Lens, Swap, Bottle, Journal, Collect, Wrist, FinalReview, Approach, Ending }
        Stage stage;
        const float SurfaceZoomFov = 30f; // 20.2°에서 쓰던 광학 배율의 약 2/3
        Camera real, text;
        Art.RightEyeWords words;
        Art.InspectView inspect;
        Art.HandCover cover;
        Art.HookThrow hook;
        Art.SurfaceView surface;
        Art.TurnArrows turns;
        Art.BagView bag;
        RawImage right;
        RenderTexture target;
        Transform lens, bottle;
        readonly List<Transform> floating = new();
        readonly List<MeshRenderer> aimRenderers = new();
        float rise;
        bool leftTurn, rightTurn, zoomed, sawBook;
        string lensName = "아랫눈";
        readonly Plane water = new Plane(Vector3.up, Vector3.zero);
        void Start()
        {
            Application.targetFrameRate = 30;
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.loop = true; audioSource.volume = .4f; audioSource.clip = seaSound;
            words = GetComponent<Art.RightEyeWords>();
            surface = FindAnyObjectByType<Art.SurfaceView>();
            surface.nearFov = SurfaceZoomFov;
            real = surface.GetComponent<Camera>();
            inspect = FindAnyObjectByType<Art.InspectView>(FindObjectsInactive.Include);
            hook = FindAnyObjectByType<Art.HookThrow>();
            bag = FindAnyObjectByType<Art.BagView>();
            cover = FindAnyObjectByType<Art.HandCover>();
            var props = GameObject.Find("Props").transform;
            lens = props.Find("Lens"); bottle = props.Find("BottleOld");
            foreach (Transform prop in props)
            {
                if (prop == lens || prop == bottle || prop.name == "Sign84" || prop.name == "Clock" || prop.name == "LifeVest")
                    prop.gameObject.SetActive(false);
                MakeTextCopy(prop, false);
            }
            MakeTextCopy(GameObject.Find("Sea").transform, true);
            SetupView();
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
            inspect.waitForTurn = true;
            inspect.Turned += _ => {
                tutorial.Done();
                if (stage == Stage.Lens) tutorial.Show(Art.TutorialWindow.Step.A8_Name);
            };
            words.Changed += () => { if (stage >= Stage.Swap) hint.Set(words.lowerEye,lensName); if (stage == Stage.Bottle && !words.lowerEye && inspect.IsOpen) tutorial.Done(); };
            inspect.NeedUpper += _ => { if (stage == Stage.Bottle) tutorial.Show(Art.TutorialWindow.Step.B4_NameNeedsUpper); };
            inspect.Stored += Stored;
            bag.Open += () => { if (stage >= Stage.Journal && stage <= Stage.FinalReview && hook.state == Art.HookThrow.State.Hold) book.Toggle(); };
            book.Selected += item => {
                if (item == null) { inspect.Close(); return; }
                inspect.Open(item);
                SetReviewLayout(true);
                if (item == "Arm" && (stage == Stage.Wrist || sawWrist)) inspect.ShowGrownWrist();
            };
            book.Closed += () => { inspect.Close(); SetReviewLayout(false); if (stage == Stage.Journal && sawBook || stage == Stage.Wrist && sawWrist) { tutorial.Clear(); NextGroup(); }
                else if (stage == Stage.FinalReview) BeginApproach(); };
            hook.onPulledIn += item => {
                if (!item) return;
                floating.Remove(item);
                item.gameObject.SetActive(false);
                surface.ReturnToDefault();
                inspect.Open(item.name);
                if (item == lens) tutorial.Show(Art.TutorialWindow.Step.A7_Inspect);
            };
            bag.keys = false;
            turns.active = surface.keys = false;
            hint.Show(false);
        }

        void MakeTextCopy(Transform root, bool sea)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var rend = mf.GetComponent<MeshRenderer>();
                if (!rend || !mf.sharedMesh) continue;
                var copy = new GameObject(root.name);
                copy.layer = 31;
                copy.transform.SetParent(mf.transform, false);
                copy.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials = rend.sharedMaterials;
                if (sea) words.TagSea(copy, inspect.textSurface, rend.sharedMaterial);
                else words.Tag(copy, inspect.textSurface, Mathf.Clamp(rend.bounds.extents.magnitude * .08f,.008f,1.2f));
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
            surface.follow = new[]{text};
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
            turns = real.gameObject.AddComponent<Art.TurnArrows>();
            turns.view = real.transform; turns.sheet = arrow;
            turns.left = Arrow(canvas.transform); turns.right = Arrow(canvas.transform);
            turns.Turned += direction => {
                if (stage != Stage.Turn) return;
                leftTurn |= direction < 0; rightTurn |= direction > 0;
                if (leftTurn && rightTurn) { stage = Stage.Surface; tutorial.Done(); tutorial.Show(Art.TutorialWindow.Step.A4b_Surface); }
            };
            surface.Changed += near => {
                if (stage != Stage.Surface) return;
                zoomed |= near;
                if (zoomed && !near) { stage = Stage.Lens; BeginRise(lens); tutorial.Done(); tutorial.Show(Art.TutorialWindow.Step.A5_Catch); }
            };
        }
        static RawImage Arrow(Transform parent)
        {
            var img = new GameObject("Turn arrow",typeof(RectTransform)).AddComponent<RawImage>();
            img.transform.SetParent(parent,false); img.raycastTarget = false; return img;
        }
        IEnumerator Opening()
        {
            if (title) title.gameObject.SetActive(false);
            stage = Stage.Opening; audioSource.Play();
            yield return new WaitForSeconds(2);
            audioSource.PlayOneShot(lensSound);
            cover.Play(()=> { words.SetEye(false); right.enabled = true; });
            yield return new WaitWhile(()=>cover.Playing);
            var whale = FindAnyObjectByType<Art.ShadowWhale>();
            if (whale) { whale.Refresh(); whale.PassA3(); }
            yield return new WaitForSeconds(3);
            stage = Stage.Turn; turns.active = surface.keys = true;
            tutorial.Show(Art.TutorialWindow.Step.A4_Look);
        }
        void SetReviewLayout(bool reviewing)
        {
            // 도감 재열람 때는 물건을 가운데에 남기고 왼쪽 상자와 오른쪽 수첩을 드러낸다.
            var left = inspect.leftImage.rectTransform;
            var rightHalf = inspect.rightImage.rectTransform;
            left.anchorMin = reviewing ? new Vector2(.32f,.28f) : Vector2.zero;
            left.anchorMax = new Vector2(.5f,reviewing ? .72f : 1);
            rightHalf.anchorMin = new Vector2(.5f,reviewing ? .28f : 0);
            rightHalf.anchorMax = reviewing ? new Vector2(.68f,.72f) : Vector2.one;
            left.offsetMin = left.offsetMax = rightHalf.offsetMin = rightHalf.offsetMax = Vector2.zero;
        }
        void BeginRise(Transform item)
        {
            floating.Clear(); floating.Add(item); rise = 0;
            var forward = Vector3.ProjectOnPlane(real.transform.forward,Vector3.up).normalized;
            item.position = real.transform.position + forward*4.7f + real.transform.right*.45f;
            SetDepth(item,-2.3f);
            item.gameObject.SetActive(true);
        }
        static void SetDepth(Transform item,float y) { var p = item.position; p.y = y; item.position = p; }
        void Stored(string item,string name)
        {
            audioSource.PlayOneShot(paperSound);
            tutorial.Done();
            if (item == "Lens" && stage == Stage.Lens) {
                lensName = name; stage = Stage.Swap;
                tutorial.Show(Art.TutorialWindow.Step.A9_Swap);
            } else if (item == bottle.name && stage == Stage.Bottle) {
                stage = Stage.Journal; bag.keys = true; tutorial.Show(Art.TutorialWindow.Step.B7_Notebook);
            } else if (stage == Stage.Collect && floating.Count == 0) FinishGroup();
        }
        void Update()
        {
            if (stage == Stage.Title) {
                if (Art.RbInput.Click) StartCoroutine(Opening());
                return;
            }
            if (stage == Stage.Journal && book.IsOpen && !sawBook) { sawBook = true; tutorial.Done(); }
            if (stage == Stage.Wrist && inspect.IsOpen && inspect.Current == "Arm" && book.IsOpen) sawWrist = true;
            if (stage == Stage.Ending) return;
            if (stage < Stage.Lens || cover.Playing || inspect.IsOpen || book.IsOpen) return;
            if (stage >= Stage.Swap && Art.RbInput.Down(KeyCode.Space)) {
                audioSource.PlayOneShot(lensSound);
                cover.Play(()=> {
                    if (stage == Stage.Ending) return;
                    words.SetEye(!words.lowerEye);
                    hint.Set(words.lowerEye,lensName); hint.Show(true);
                    if (stage == Stage.Swap) { tutorial.Done(); stage = Stage.Bottle; inspect.canSwap = true; BeginRise(bottle); }
                }); return;
            }
            if (stage != Stage.Lens && stage != Stage.Bottle && stage != Stage.Collect) return;
            if (rise < 1) {
                rise = Mathf.MoveTowards(rise,1,Time.deltaTime/2.4f);
                foreach (var item in floating) SetDepth(item, Mathf.Lerp(-2.3f,.065f,rise));
                if (rise == 1) { foreach (var item in floating) Art.Highlight.Set(item.gameObject,true); audioSource.PlayOneShot(surfaceSound); }
                return;
            }
            if (hook.state == Art.HookThrow.State.Float) { audioSource.PlayOneShot(catchSound); hook.Pull(); return; }
            var mouse = Mouse.current;
            if (mouse == null || (!mouse.leftButton.wasPressedThisFrame && hook.state != Art.HookThrow.State.Aim)) return;
            var ray = real.ScreenPointToRay(mouse.position.ReadValue());
            Transform aimed = null;
            float closest = float.PositiveInfinity;
            foreach (var item in floating)
            {
                item.GetComponentsInChildren(false, aimRenderers);
                foreach (var r in aimRenderers)
                {
                    if (r.gameObject.layer == 31 || !r.bounds.IntersectRay(ray,out float distance) || distance >= closest) continue;
                    aimed = item; closest = distance;
                }
            }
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
                if (hit) tutorial.Done();
            }
        }
        static bool LargeTarget(Transform item) => item.name == "Buoy" || item.name == "Crate";
        void PoseTitle()
        {
            const float depth = .40f;
            float width = Mathf.Min(.67f, .95f / real.aspect);
            var origin = real.ViewportToWorldPoint(new Vector3(.5f, emptyRaft ? .73f : .57f, depth));
            title.position = origin;
            title.localScale = Vector3.one * (2 * depth * Mathf.Tan(real.fieldOfView * Mathf.Deg2Rad * .5f) * real.aspect * width / titleMesh.bounds.size.x);
            float tick = Mathf.Floor(Time.unscaledTime * 8) / 8;
            title.localRotation = Quaternion.Euler(-6 + Mathf.Sin(tick)*1.4f, -8 + Mathf.Sin(tick*.73f)*2.4f, -1.2f);
        }
        void LateUpdate() { if (title && title.gameObject.activeSelf) PoseTitle(); if (text && words) text.backgroundColor = words.lowerEye ? words.paperLow : words.paper; }
        void OnGUI()
        {
            if (stage != Stage.Title) return;
            var style = new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, fontSize=Mathf.RoundToInt(Screen.height*.0275f) };
            style.normal.textColor = Color.white;

            GUI.Label(new Rect(0,Screen.height*.53f,Screen.width,Screen.height*.1f),"클릭하여 시작",style);
        }
        void OnDestroy() { if (target) { if (text) text.targetTexture=null; target.Release(); Destroy(target); } }
    }
}
