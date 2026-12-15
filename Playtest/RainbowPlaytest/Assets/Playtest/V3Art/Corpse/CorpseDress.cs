// 시체 꾸미기 (팀 노션 12/13 「시체 꾸미기」) — 뗏목 위 시체(Corpse) 아래 Dressing에 물건 자리 12개가 꺼진 채로 있음
//   건진 물건에 이름을 붙이면 게임이 Dress(물건 이름, 고른 이름)를 부름 → 맞는 이름(단어표 candidates의 첫째)이면 그 자리의 물건이 켜짐.
//   틀린 이름이면 아무것도 안 켜짐(노션: '틀리면 쓰이지 않음'). 결말 갈래는 AllCorrect로 봄(다 맞으면 안 죽는 엔딩)
//   자리(위치·방향·크기)는 Blender원본/건질물건/scripts/layout_corpse.py가 만든 Items/corpse_slots.json → 메뉴 1(세상 장면)이 놓음
//   물건 이름 = 단어표 match 이름(BottleOld, TinBox, FamilyPhoto, FloatBuoy, Clock, Sign84, LifeVest, Doll, Knife, Comb, WebbedHand, EggBaby)
//   Dressing 아래 물건은 오른눈에서 각자 제 낱말로 보임(시체는 '빈사람'/'고기', 생수병은 '생수' …)
// 쓰는 법: CorpseDress.I.Dress("BottleOld", "숨주머니");  if (CorpseDress.I.AllCorrect) …
using System;
using System.Linq;
using UnityEngine;

namespace Rainbow.Playtest.V3Art
{
public class CorpseDress : MonoBehaviour
{
    [Serializable] public class Slot { public string item, place; public GameObject target; public bool dressed; }
    public Slot[] slots = new Slot[0];
    public event Action<string, bool> Dressed;   // (물건 이름, 맞았는지)
    public static CorpseDress I { get; private set; }

    void OnEnable() { I = this; }
    void OnDisable() { if (I == this) I = null; }

    public Slot Find(string item) => slots.FirstOrDefault(s => s.item == item || (item != null && item.StartsWith(s.item)));
    public string Answer(string item)   // 정답 = 단어표 후보의 첫째
    {
        var c = RightEyeWords.I ? RightEyeWords.I.Candidates(item) : null;
        return c != null && c.Length > 0 ? c[0] : null;
    }
    public bool IsCorrect(string item, string chosen) { var a = Answer(item); return a != null && a == chosen; }

    // 이름을 붙인 뒤 부름. 맞으면 시체의 자리에 물건이 놓이고 true
    public bool Dress(string item, string chosen)
    {
        var s = Find(item); if (s == null) return false;
        bool ok = IsCorrect(s.item, chosen);
        if (ok) { s.dressed = true; if (s.target) s.target.SetActive(true); }
        Dressed?.Invoke(s.item, ok); return ok;
    }
    public void Show(string item, bool on) { var s = Find(item); if (s == null) return; s.dressed = on; if (s.target) s.target.SetActive(on); }
    public void ShowAll(bool on) { foreach (var s in slots) { s.dressed = on; if (s.target) s.target.SetActive(on); } }

    public int Count => slots.Count(s => s.dressed);
    public bool AllCorrect => slots.Length > 0 && slots.All(s => s.dressed);
}
}
