using UnityEngine;

namespace Rainbow.Playtest
{
    public class SalvageItem : MonoBehaviour, IWorldInteractable
    {
        public enum Phase { Hidden, Rising, Floating, Hooking, Hand, Sinking, Sunk }
        public BottleFlow flow;
        public int stage;
        public int wordRow;
        public string[] namingCandidates = System.Array.Empty<string>();
        public string ChosenName { get; set; }
        public bool Named => !string.IsNullOrEmpty(ChosenName);
        public GameObject realModel, textModel, inspectModel;
        public Collider hitBox;
        public Texture2D slotIcon;
        public LineRenderer[] surfaceRings = System.Array.Empty<LineRenderer>();
        public Phase State { get; private set; }
        public bool InHand => State == Phase.Hand;
        public Vector3 Surface { get; private set; }
        [SerializeField] float sinkSeconds = 6f, sinkDepth = 1.8f;
        [SerializeField] float rippleSeconds = 1.3f, rippleRadius = 0.7f;
        SurfaceBob bob;
        Renderer[] outlines;
        Material textMaterial;
        float elapsed;
        Vector3 sinkStart;
        Vector3 rippleCenter;
        float rippleTime = float.PositiveInfinity;
        MaterialPropertyBlock rippleProperties;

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
            rippleProperties = new MaterialPropertyBlock();
            foreach (var ring in surfaceRings) ring.enabled = false;
        }

        public void Rise(float progress, Vector3 submergedOffset, Vector3 drift)
        {
            State = Phase.Rising;
            transform.position = Vector3.Lerp(Surface + submergedOffset, Surface + drift, progress);
            textModel.SetActive(progress >= 1 || LensController.EarthEye); realModel.SetActive(progress >= 1);
            realModel.transform.localPosition = Vector3.zero;
            SetDepth(1 - progress);
        }

        public void Float()
        {
            State = Phase.Floating; hitBox.enabled = true; bob.enabled = true;
            SetHighlight(stage > 0 ? 1 : 0);
            rippleTime = 0; rippleCenter = new Vector3(transform.position.x, 0.13f, transform.position.z);
            Tick(0); // Show the ring on the same frame that the model reaches the surface.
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
            if (rippleTime < rippleSeconds)
            {
                rippleTime += deltaTime;
                float rippleProgress = Mathf.Clamp01(rippleTime / rippleSeconds);
                rippleProperties.SetFloat("_Opacity", 1 - rippleProgress);
                foreach (var ring in surfaceRings)
                {
                    ring.enabled = rippleProgress < 1; ring.SetPropertyBlock(rippleProperties);
                    for (int i = 0; i < ring.positionCount; i++)
                    {
                        float angle = i * 2 * Mathf.PI / ring.positionCount;
                        ring.SetPosition(i, rippleCenter + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * Mathf.Lerp(0.12f, rippleRadius, rippleProgress));
                    }
                }
            }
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
