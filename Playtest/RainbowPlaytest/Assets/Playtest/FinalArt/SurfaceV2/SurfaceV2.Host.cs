using UnityEngine;
using Rainbow.Playtest;
using Rainbow.Playtest.V3Art;

// FirstPlay owns input, selection and progression. This component only plays the requested shots.
public sealed partial class SurfaceV2
{
    public bool Hosted { get; private set; }
    public GameObject Necklace => cord.gameObject;
    public float ObservationPan { get; set; }
    Quaternion inspectionPose;
    bool preview;
    Transform deckParent;
    Vector3 baseScale;

    const float TitleBlendSeconds = 1.25f;
    bool titleViewBlend;
    Vector3 titleEye;
    Quaternion titleRotation;
    float titleFov;
    public float TitleBlend => Mathf.SmoothStep(0, 1, elapsed / TitleBlendSeconds);

    public void StartFromTitle(Camera camera)
    {
        titleViewBlend = true;
        titleEye = camera.transform.position;
        titleRotation = camera.transform.rotation;
        titleFov = camera.fieldOfView;
        Sample();
    }

    void BlendFromTitle()
    {
        var pose = stage.transform;
        pose.SetPositionAndRotation(Vector3.Lerp(titleEye, pose.position, TitleBlend),
            Quaternion.Slerp(titleRotation, pose.rotation, TitleBlend));
        stage.fieldOfView = Mathf.Lerp(titleFov, stage.fieldOfView, TitleBlend);
    }

    Camera returnCamera;
    float returnPan;
    public void ReturnToWorld(Camera worldCamera, float pan)
    {
        returnCamera = worldCamera;
        returnPan = pan;
        S();
    }

    void MatchReturn(Transform pose, float amount)
    {
        pose.position += pose.right * returnPan * (1 - amount);
        pose.SetPositionAndRotation(Vector3.Lerp(pose.position, returnCamera.transform.position, amount),
            Quaternion.Slerp(pose.rotation, returnCamera.transform.rotation, amount));
        stage.fieldOfView = Mathf.Lerp(stage.fieldOfView, returnCamera.fieldOfView, amount);
    }

    UnityEngine.UI.RawImage recallShade;
    void CreateRecallShade()
    {
        var rect = UiBits.Rect("회고 하단 그라데이션",hud.transform);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1,.36f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.SetSiblingIndex(monologue.transform.parent.GetSiblingIndex());
        var gradient = Own(new Texture2D(1,64,TextureFormat.RGBA32,false));
        gradient.wrapMode = TextureWrapMode.Clamp;
        for (int y=0;y<64;y++)
            gradient.SetPixel(0,y,new Color(.055f,.05f,.065f,.84f*(1-Mathf.SmoothStep(0,1,y/63f))));
        gradient.Apply();
        recallShade = rect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
        recallShade.texture = gradient;
        recallShade.raycastTarget = false;
        recallShade.enabled = false;
    }

    public void Bind(FuneralContent content)
    {
        Hosted = true;
        deckParent = Body.parent;
        baseScale = Body.localScale;
        for (int i = 0; i < display.views.Length; i++)
        {
            var row = Row(i);
            var choice = content.Find(row.id);
            if (choice == null || choice.itemId != items[i / 3].name)
                throw new System.InvalidOperationException("FirstPlay choice mismatch " + row.id);
            row.word = choice.name;
            row.monologue = choice.monologue;
        }
        panel.enabled = false;
        hud.sortingOrder = 0;
        foreach (var listener in GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
        Init();
    }

    // The same dressed body remains on the original raft between close-ups.
    public void Dock(Transform anchor)
    {
        Body.SetParent(anchor, false);
        Body.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        Body.localScale = Vector3.one;
        Hide(glint);
    }

    public void Undock(bool worn)
    {
        Body.SetParent(deckParent, false);
        Body.localScale = baseScale;
        Body.SetLocalPositionAndRotation(home, Quaternion.identity);
        lens = worn;
        fit = worn ? 1 : 0;
        ObservationPan = 0;
    }

    public void InspectItem(int index, Quaternion pose)
    {
        item = index;
        inspectionPose = pose;
        preview = false;
        Spawn();
        Set(Beat.Name);
    }

    public void InspectPose(Quaternion pose, bool worn)
    {
        inspectionPose = pose;
        lens = worn;
        if (!lens) PreviewWord("");
    }

    public void PreviewWord(string word)
    {
        if (phase != Beat.Name) return;
        preview = !string.IsNullOrEmpty(word);
        if (preview) Word(item+1, word);
        else info[item+1] = Vector4.zero;
    }

    public void WashChoice(string choiceId)
    {
        int index = display.IndexOf(choiceId);
        if (index < 0 || index / 3 != item) throw new System.ArgumentException(choiceId);
        preview = false;
        candidate = index % 3;
        lens = true;
        Confirm();
    }

    public void RestorePlacement(string choiceId)
    {
        int index = display.IndexOf(choiceId);
        item = index / 3;
        picked[item] = index;
        display.Place(choiceId);
        Word(item+1, Row(index).word);
    }

    // ── 명명 뒤: 기름이 씻기며 독백 → 드래그로 살펴보기 → [ 장식하기 ] → 자리로 옮기는 장면(Land) ──
    const float DecorateGap = 24, DecorateWidth = 300, DecorateHeight = 66;
    RectTransform decorate;
    CanvasGroup decorateGroup;
    UnityEngine.UI.Image decorateFill, decorateFrame, decorateFrameHover;
    bool overDecorate;

    // 기름이 다 씻긴 뒤에 버튼을 띄운다.
    public bool DecorateReady => Hosted && phase == Beat.Wash && elapsed >= reading * .89f;

    public void Decorate()
    {
        if (DecorateReady) Set(Beat.Land);
    }

    // 드래그 = 카메라 기준으로 돌리기(가로 → 위축, 세로 → 옆축). delta는 화면 폭 비율
    public void TurnHeld(Vector2 delta)
    {
        if (phase != Beat.Wash) return;
        inspectionPose = Quaternion.AngleAxis(-delta.x * 390, Vector3.up) * Quaternion.AngleAxis(delta.y * 390, Vector3.right) * inspectionPose;
    }

    public bool OverDecorate(Vector2 screen)
    {
        if (!decorate || !decorate.gameObject.activeInHierarchy || decorateGroup.alpha < .5f) return false;
        var canvas = decorate.GetComponentInParent<Canvas>();
        var cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint(decorate, screen, cam);
    }

    void BuildDecorate(RectTransform box)
    {
        decorate = UiBits.Rect("Decorate", box.parent);
        decorate.sizeDelta = new Vector2(DecorateWidth, DecorateHeight);
        decorateGroup = decorate.gameObject.AddComponent<CanvasGroup>();
        decorateGroup.interactable = decorateGroup.blocksRaycasts = false;
        (decorateFill, decorateFrame) = UiBits.Box(decorate, UiBits.Blue, 3, true);
        decorateFrameHover = UiBits.Img(decorate, "FrameHover", UiBits.Frame(5), Color.white);
        UiBits.Stretch(decorateFrameHover.rectTransform);
        var label = UiBits.Txt(decorate, "Text", monologue.font, 32, Color.white, TextAnchor.MiddleCenter);
        label.fontStyle = FontStyle.Bold;
        UiBits.Stretch(label.rectTransform);
        label.text = "[ 장식하기 ]";
    }

    // 피그마 명명 패널 버튼과 같은 모양: 파란 바탕 · 흰 테두리 3 · 굵은 32, 호버 = 흰 20% + 테두리 5
    void DecorateUI(Beat b, float e, RectTransform box)
    {
        if (!decorate) BuildDecorate(box);
        bool show = DecorateReady;
        decorate.gameObject.SetActive(show);
        if (!show) { overDecorate = false; return; }
        decorate.anchorMin = decorate.anchorMax = box.anchorMin;
        decorate.anchoredPosition = new Vector2(0, -(box.sizeDelta.y + DecorateHeight) * .5f - DecorateGap);
        decorateGroup.alpha = E((e - reading * .89f) / .3f);
        overDecorate = Application.isPlaying && OverDecorate(RbInput.Mouse);
        decorateFill.color = overDecorate ? Color.Lerp(UiBits.Blue, Color.white, .2f) : UiBits.Blue;
        decorateFrame.enabled = !overDecorate;
        decorateFrameHover.enabled = overDecorate;
    }

    // The host's last normal right-eye frame, shown behind the item during naming (feedback 12/17 #5).
    Texture backdrop;
    public void SetBackdrop(Texture picture)
    {
        backdrop = picture;
        if (grid) grid.SetTexture("_Back", picture);
    }

    // 오른쪽 배경(_Back)이 보이는 장면: 명명·씻기, 그리고 자리로 옮기며 사라지는 동안
    public bool BackdropShown => Hosted && backdrop && (phase == Beat.Name || phase == Beat.Wash || phase == Beat.Land);

    public void ShowBaby(bool afterTake) => Set(afterTake ? Beat.Recall : Beat.Twitch);
    public void SkipMemory()
    {
        if (phase == Beat.Memory && elapsed > .35f) elapsed = 3.3f;
    }
}
