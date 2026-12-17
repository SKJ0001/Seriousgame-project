using UnityEngine;
using Rainbow.Playtest;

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

    // The host's last normal right-eye frame, shown behind the item during naming (feedback 12/17 #5).
    Texture backdrop;
    public void SetBackdrop(Texture picture)
    {
        backdrop = picture;
        if (grid) grid.SetTexture("_Back", picture);
    }

    public void ShowBaby(bool afterTake) => Set(afterTake ? Beat.Recall : Beat.Twitch);
    public void SkipMemory()
    {
        if (phase == Beat.Memory && elapsed > .35f) elapsed = 3.3f;
    }
}
