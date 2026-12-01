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
        public Texture2D atlas, wordTable;
        public float poolStart, poolCount;
        [SerializeField] float turnSeconds = 0.35f;
        [SerializeField] float nearPitch = 28f;
        [SerializeField] float hintSeconds = 30f;
        [SerializeField] Color paper = new(0.95f, 0.93f, 0.88f), ink = new(0.13f, 0.20f, 0.38f), accent = new(0.86f, 0.38f, 0.58f);
        RenderTexture realRT, textRT;
        Quaternion from, target;
        float elapsed, restPitch;
        int side;
        bool moving, close, turned;
        public int Side => side;
        public bool Moving => moving;

        void Start()
        {
            restPitch = transform.eulerAngles.x;
            Shader.SetGlobalTexture("_TxAtlas", atlas);
            Shader.SetGlobalTexture("_TxWords", wordTable);
            Shader.SetGlobalFloat("_TxPoolStart", poolStart);
            Shader.SetGlobalFloat("_TxPoolCount", poolCount);
            Shader.SetGlobalColor("_TxPaper", paper);
            Shader.SetGlobalColor("_TxInk", ink);
            Shader.SetGlobalColor("_TxAccent", accent);
            camText.backgroundColor = paper;
            Resize();
        }

        void Resize()
        {
            int w = Mathf.Max(2, Screen.width), h = Mathf.Max(2, Screen.height);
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
            if (moving)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / turnSeconds);
                transform.rotation = Quaternion.Slerp(from, target, t * t * (3 - 2 * t));
                if (t >= 1) { transform.rotation = target; moving = false; }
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
            if (!turned && Time.timeSinceLevelLoad < hintSeconds)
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
