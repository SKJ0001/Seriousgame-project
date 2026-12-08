// 도감 가방(낡은 나무 낚시 상자) — 피그마 B7: 가방에 마우스를 올리면 흰 테두리, 클릭하거나 Tab을 누르면 도감 수첩이 열림
//   앉은 자리 왼쪽 앞, 뗏목 위에 놓인 상자. 화면 왼쪽 아래(맨눈 반)에 늘 보이게 둠(오른손 갈고리가 화면 오른쪽 아래에 보이는 것과 짝).
//   좌우 방향만 따라 돎(숙임은 안 따름) → 8방향 어디서든 같은 자리, 바닥은 늘 갑판 위
//   뚜껑: 수첩이 열려 있는 동안(NotebookView.AnyOpen) 이름이 LidHinge인 자식(글자 쌍둥이 것도)을 X축으로 돌려 엶
//   W 시야(SurfaceView)에서는 숨김 — SurfaceView.hideNear에 이 가방 물체를 넣어 둠. 숨어 있어도 Tab으로는 열림
// 쓰는 법: bag = 세상의 Bag 물체(Props 아래, 이름 Bag), cam = 세상 카메라. 도감을 여는 것은 게임 몫: Open 이벤트에 연결
//   클릭이 가방 위에서 일어났는지는 PointerOver로 알 수 있음(이때는 갈고리를 던지지 않게)
using System;
using UnityEngine;

namespace Rainbow.Playtest.V2Art
{
[DefaultExecutionOrder(110)]   // SurfaceView(100)가 카메라를 옮긴 뒤에 따라감
public class BagView : MonoBehaviour
{
    public Transform bag;
    public Camera cam;
    public Vector3 holdPos = new(-0.58f, -0.73f, 1.0f);   // 눈 기준 자리(좌우 방향만 따름): 왼쪽 앞, 높이 = 상자 가운데가 갑판(0.15m) 위 0.07m
    public Vector3 holdEuler = new(0, 155, 0);             // 상자 앞(걸쇠)이 화면 쪽, 조금 비스듬히(오른쪽 옆면이 살짝 보임)
    public float lidOpen = -100, lidTime = 0.3f;            // 뚜껑 열리는 각도(LidHinge X축)·걸리는 시간(초)
    public bool keys = true;                                 // Tab을 이 스크립트가 읽음
    public bool hoverHighlight = true;

    public event Action Open;
    public static bool PointerOver { get; private set; }
    public static BagView I { get; private set; }

    Collider col; bool lit; float lid; Transform[] hinges = new Transform[0];

    void OnEnable() { I = this; }
    void OnDisable() { if (I == this) I = null; PointerOver = false; }

    void Start()
    {
        if (!cam) cam = Camera.main;
        if (bag) hinges = System.Array.FindAll(bag.GetComponentsInChildren<Transform>(true), t => t.name == "LidHinge");
        if (bag && !(col = bag.GetComponentInChildren<Collider>()))
        {
            var mf = bag.GetComponentInChildren<MeshFilter>();
            col = (mf ? mf.gameObject : bag.gameObject).AddComponent<BoxCollider>();   // 메시가 있는 물체에 붙이면 크기가 저절로 맞음
        }
    }

    // 카메라를 따라 자리 잡기 (에디터 렌더도 부름)
    public void Follow()
    {
        if (!bag || !cam) return;
        var yaw = Quaternion.Euler(0, cam.transform.eulerAngles.y, 0);
        bag.SetPositionAndRotation(cam.transform.position + yaw * holdPos, yaw * Quaternion.Euler(holdEuler));
    }
    // 뚜껑 열림 정도(0 = 닫힘, 1 = 열림). 에디터 렌더도 부름
    public void Lid(float open)
    {
        if (bag && hinges.Length == 0) hinges = System.Array.FindAll(bag.GetComponentsInChildren<Transform>(true), t => t.name == "LidHinge");
        lid = Mathf.Clamp01(open); var q = Quaternion.Euler(lidOpen * Mathf.SmoothStep(0, 1, lid), 0, 0);
        foreach (var h in hinges) if (h) h.localRotation = q;
    }

    void LateUpdate()
    {
        Follow();
        float want = NotebookView.AnyOpen ? 1 : 0;
        if (lid != want) Lid(Mathf.MoveTowards(lid, want, Time.deltaTime / Mathf.Max(lidTime, 0.01f)));
        bool shown = bag && bag.gameObject.activeInHierarchy;
        bool over = false;
        if (shown && col && cam)
        {
            // 화면은 왼쪽 반(실제)·오른쪽 반(글자)이 같은 카메라 그림의 반쪽씩이라 화면 비율 = 카메라 비율
            var ray = cam.ViewportPointToRay(new Vector3(RbInput.Mouse.x / Screen.width, RbInput.Mouse.y / Screen.height, 0));
            over = col.Raycast(ray, out _, 5f);
        }
        PointerOver = over;
        if (hoverHighlight && over != lit) { lit = over; Highlight.Set(bag.gameObject, lit); }
        // 클릭은 가방이 보일 때만, Tab은 언제나(W 시야에서 가방이 숨어도 Tab으로 열림 — 피그마)
        if (InspectView.AnyOpen && !NotebookView.AnyOpen) return;   // 살펴보기 중에는 수첩을 열지 않음
        if ((shown && over && RbInput.Click) || (keys && RbInput.Down(KeyCode.Tab))) Open?.Invoke();
    }
}

}
