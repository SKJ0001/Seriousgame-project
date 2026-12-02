using UnityEngine;

namespace Rainbow.Playtest
{
    public class SalvageItem : MonoBehaviour, IWorldInteractable
    {
        public enum Phase { Hidden, Rising, Floating, Hooking, Hand, Sinking, Sunk }
        public BottleFlow flow;
        public int stage;
        public GameObject realModel, textModel, inspectModel;
        public Collider hitBox;
        public Texture2D slotIcon;
        public Phase State { get; private set; }
        public bool InHand => State == Phase.Hand;
        public Vector3 Surface { get; private set; }
        [SerializeField] float sinkSeconds = 6f, sinkDepth = 1.8f;
        SurfaceBob bob;
        Renderer[] outlines;
        Material textMaterial;
        float elapsed;
        Vector3 sinkStart;

        void Awake()
        {
            Surface = transform.position;
            bob = GetComponent<SurfaceBob>(); bob.enabled = false;
            outlines = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), r => r.name == "Choice Outline");
            foreach (var r in textModel.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "Choice Outline") continue;
                if (!textMaterial) textMaterial = new Material(r.sharedMaterial);
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = textMaterial;
                r.sharedMaterials = materials;
            }
            realModel.SetActive(false); textModel.SetActive(false); hitBox.enabled = false;
        }

        public void Rise(float progress, float realProgress, Vector3 submergedOffset, Vector3 drift)
        {
            State = Phase.Rising;
            transform.position = Vector3.Lerp(Surface + submergedOffset, Surface + drift, progress);
            textModel.SetActive(true); realModel.SetActive(realProgress >= 0);
            realModel.transform.localPosition = realProgress < 0 ? Vector3.zero : submergedOffset * (1 - realProgress);
        }

        public void Float()
        {
            State = Phase.Floating; hitBox.enabled = true; bob.enabled = true;
            SetHighlight(stage > 0 ? 1 : 0);
        }

        public void Haul()
        {
            State = Phase.Hooking; hitBox.enabled = false; bob.enabled = false; SetHighlight(0);
        }

        public void Keep()
        {
            State = Phase.Hand; realModel.SetActive(false); textModel.SetActive(false);
        }

        public void Sink()
        {
            State = Phase.Sinking; elapsed = 0; sinkStart = transform.position;
            hitBox.enabled = false; bob.enabled = false; SetHighlight(0);
        }

        public void Tick(float deltaTime)
        {
            if (State != Phase.Sinking) return;
            elapsed += deltaTime;
            float t = Mathf.Clamp01(elapsed / sinkSeconds);
            transform.position = sinkStart + Vector3.down * (sinkDepth * Mathf.SmoothStep(0, 1, t));
            if (transform.position.y < Surface.y - 0.15f)
            {
                realModel.SetActive(false); textModel.SetActive(LensController.EarthEye);
                SetDepth(Mathf.Clamp01((Surface.y - transform.position.y) / sinkDepth));
            }
            if (t >= 1) { State = Phase.Sunk; textModel.SetActive(false); }
        }

        void SetHighlight(float value)
        {
            foreach (var r in outlines) r.enabled = value > 0;
        }

        void SetDepth(float depth)
        {
            textMaterial.SetFloat("_Depth", depth);
            textMaterial.SetFloat("_ZTest", depth > 0 ? 8 : 4);
            textMaterial.SetFloat("_ZWrite", depth > 0 ? 0 : 1);
            textMaterial.renderQueue = depth > 0 ? 3000 : 2000;
        }

        void OnDestroy() { if (textMaterial) Destroy(textMaterial); }

        public void SetHovered(bool value) => flow.SetHovered(value);
        public void Click() => flow.Retrieve(this);
    }
}
