using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Art = Rainbow.Playtest.V2Art;

namespace Rainbow.Playtest
{
    static class StoryAssets
    {
        // 16칸은 실제 보관 순서와 무관하게 같은 물건을 가리킨다.
        static readonly string[] Slots = {
            "Lens", "BottleOld", "Buoy", "Crate", "FamilyPhoto", "Clock", "Sign84", "LifeVest",
            "Doll", "Arm", "Knife", "Comb", "WebbedHand", "EggBaby", "MapPlate", "HookOld"
        };

        public static void Configure(Art.InspectView inspect, Art.NotebookView book)
        {
            var sketches = book.order;
            var icons = new Texture2D[Slots.Length];
            const string folder = "Assets/Playtest/Data/Story";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Playtest/Data","Story");
            var old = EditorSceneManager.OpenScene("Assets/Playtest/Scenes/Playtest.unity",OpenSceneMode.Additive);
            var items = new List<Art.InspectView.Item>(inspect.items);
            try
            {
                foreach (var item in old.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<SalvageItem>(true)))
                {
                    if (!item.name.StartsWith("P3 ")) continue;
                    string id = item.name.Substring(3);
                    int slot = System.Array.IndexOf(Slots,id);
                    if (slot < 0) continue;
                    icons[slot] = item.slotIcon;
                    var model = Object.Instantiate(item.realModel);
                    model.name = id;
                    model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    model.SetActive(true);
                    foreach (var node in model.GetComponentsInChildren<Transform>(true))
                        if (node.name == "Choice Outline") Object.DestroyImmediate(node.gameObject);
                    foreach (var node in model.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = 0;
                    if (id == "Arm") model.GetComponentInChildren<MeshFilter>().sharedMesh = StoryDetailArt.Arm(false);
                    var rs = model.GetComponentsInChildren<Renderer>();
                    var bounds = rs[0].bounds;
                    foreach (var r in rs) bounds.Encapsulate(r.bounds);
                    var prefab = PrefabUtility.SaveAsPrefabAsset(model,folder+"/"+id+".prefab");
                    items.Add(new Art.InspectView.Item { name=id, prefab=prefab, center=bounds.center,
                        radius=bounds.extents.magnitude, glyphSize=Mathf.Max(.008f,bounds.extents.magnitude*.095f) });
                    Object.DestroyImmediate(model);
                }
            }
            finally { EditorSceneManager.CloseScene(old,true); }
            items.Find(i => i.name == "Arm").restEuler = new Vector3(-31,58,-15);
            items.Find(i => i.name == "EggBaby").restEuler = new Vector3(18,220,5);
            inspect.grownArmMesh = StoryDetailArt.Arm(true);
            foreach (string id in new[]{"Comb","EggBaby","MapPlate"})
            {
                var item = items.Find(i => i.name == id);
                var model = Object.Instantiate(item.prefab);
                model.name = id;
                StoryDetailArt.Decorate(model);
                item.prefab = PrefabUtility.SaveAsPrefabAsset(model, folder + "/" + id + ".prefab");
                Object.DestroyImmediate(model);
            }
            var hook = items.Find(i => i.name == "HookOld");
            hook.restEuler.z = -59;
            book.order = Slots;
            book.sketchCells = Slots.Select(id => System.Array.IndexOf(sketches,id)).ToArray();
            book.extraIcons = icons;
            inspect.items = items.ToArray();
        }
    }
}
