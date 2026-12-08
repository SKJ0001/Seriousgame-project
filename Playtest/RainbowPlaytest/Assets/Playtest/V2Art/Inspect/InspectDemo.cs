// 살펴보기 장면(Inspect.unity) 시험용 — ← → 로 건질 물건 15종을 차례로 열어 봄(도감 수첩 칸 순서). 게임에서는 쓰지 않음
//   보관하면(명명 패널 [보관하기]·Enter, 이미 이름 있는 물건은 Enter·Esc) 다음 물건이 열림
using UnityEngine;

namespace Rainbow.Playtest.V2Art
{
public class InspectDemo : MonoBehaviour
{
    public InspectView view;
    int i;

    void Start()
    {
        if (!view) view = FindFirstObjectByType<InspectView>();
        i = Mathf.Max(0, System.Array.FindIndex(view.items, x => x.name == view.startItem));
        view.Closed += _ => Invoke(nameof(Next), 0.3f);
    }
    void Next() { if (!view.IsOpen) Go(1); }
    void Go(int d) { i = (i + d + view.items.Length) % view.items.Length; view.Open(view.items[i].name); }
    void Update()
    {
        if (RbInput.Down(KeyCode.RightArrow)) Go(1);
        if (RbInput.Down(KeyCode.LeftArrow)) Go(-1);
    }
}

}
