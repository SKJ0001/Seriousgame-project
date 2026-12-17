using System;
using UnityEngine;

namespace Rainbow.Playtest
{
    public sealed class FuneralArtSlots : ScriptableObject
    {
        [Serializable]
        public sealed class Item
        {
            public string itemId;
            public GameObject existingModel, shell, interior, named;
            public GameObject ShellModel => shell ? shell : existingModel;
            public GameObject InteriorModel => interior ? interior : existingModel;
            public GameObject NamedModel => named ? named : existingModel;
        }

        public Item[] items;
        [Header("오프닝")]
        public GameObject shroudedBody, offeredHand, ripple, lensMotion, splash;
        [Header("씻김과 아기")]
        public GameObject wash, babyMembrane, babyInside, takingHand, brokenShell;
        public Vector3 brokenShellScale = Vector3.one;
        [Header("발인")]
        public GameObject funeralHands, underwaterHands, sinkingBody, wetTrace;
        public Item Find(string itemId) => Array.Find(items, item => item.itemId == itemId);
    }
}
