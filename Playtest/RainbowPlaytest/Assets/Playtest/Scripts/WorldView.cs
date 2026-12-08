using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Rainbow.Playtest
{
    public class WorldView : MonoBehaviour
    {
        public Camera camReal, camText;
        public RawImage leftImage, rightImage;
        public Transform sky;
        public Texture2D atlas, wordTable, wordTableEarth;
        public float poolStart, poolCount;
        [SerializeField] int renderHeight = 240;
        [SerializeField] float turnSeconds = 0.35f;
        [SerializeField] float nearPitch = 28f;
        [SerializeField] float hintSeconds = 30f;
        RenderTexture realRT, textRT;
        Quaternion from, target;
        float elapsed, restPitch, hintElapsed;
        int side;
        bool moving, close, turned;
        public int Side => side;
        public int ViewChanges { get; private set; }
        public bool Moving => moving;

        void Start()
        {
            restPitch = transform.eulerAngles.x;
            Resize();
        }

        void Resize()
        {
            int h = Mathf.Max(2, renderHeight), w = Mathf.Max(2, Mathf.RoundToInt(h * Screen.width / (float)Screen.height));
            if (realRT != null && realRT.width == w && realRT.height == h) return;
            Release();
            realRT = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point };
            textRT = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point };
            realRT.Create(); textRT.Create();
            camReal.targetTexture = realRT; camText.targetTexture = textRT;
            camReal.aspect = camText.aspect = (float)w / h;
            leftImage.texture = realRT; rightImage.texture = textRT;
        }

        void Update()
        {
            Resize();
            hintElapsed += Time.deltaTime;
            if (moving)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / turnSeconds);
                transform.rotation = Quaternion.Slerp(from, target, t * t * (3 - 2 * t));
                if (t >= 1) { transform.rotation = target; moving = false; ViewChanges++; }
            }
            else if (Keyboard.current is {} k)
            {
                if (k.aKey.wasPressedThisFrame != k.dKey.wasPressedThisFrame)
                {
                    side = (side + (k.dKey.wasPressedThisFrame ? 1 : 3)) % 4;
                    turned = true;
                    BeginMove();
                }
                else if (k.wKey.wasPressedThisFrame || (close && k.sKey.wasPressedThisFrame))
                {
                    close = !close;
                    BeginMove();
                }
            }
            Shader.SetGlobalFloat("_WorldYaw", transform.eulerAngles.y);
            if (sky) sky.position = transform.position;
        }

        void BeginMove()
        {
            from = transform.rotation;
            target = Quaternion.Euler(close ? nearPitch : restPitch, side * 90, 0);
            elapsed = 0; moving = true;
        }

        void OnGUI()
        {
            if (PaperUI.Active) return;
            if (!turned && hintElapsed < hintSeconds)
                {
                float scale = Screen.height / 720f;
                GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
                GUI.Box(new Rect(16, 656, 300, 48), "A  <    W / S    >  D\nMouse: point / click");
                GUI.matrix = Matrix4x4.identity;
            }
        }

        void Release()
        {
            camReal.targetTexture = null; camText.targetTexture = null;
            if (realRT) { realRT.Release(); Destroy(realRT); }
            if (textRT) { textRT.Release(); Destroy(textRT); }
        }
        void OnDestroy() => Release();
    }
}
