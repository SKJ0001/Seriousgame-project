using System;
using UnityEngine;

namespace Rainbow.Playtest
{
    public sealed class FuneralPlacements : ScriptableObject
    {
        public enum Anchor { Corpse, RightSleeve }

        [Serializable]
        public sealed class Placement
        {
            public string choiceId;
            public Anchor anchor;
            public Vector3 localPosition, localEuler;
            public Vector3 localScale = Vector3.one;
            public GameObject model, cord;
            [Tooltip("자리 중심 기준, 모델 회전과 배율에 독립적인 클릭 영역")]
            public Vector3 clickOffset;
            [Min(.001f)] public float clickRadius = .08f;
        }

        [Tooltip("빈사람 로컬 좌표. 세 손 포즈가 공유합니다.")]
        public Vector3 rightSleeve;
        public Placement[] choices;
        public Placement Find(string choiceId) => Array.Find(choices, p => p.choiceId == choiceId);
        public Vector3 CorpsePosition(Placement p) =>
            p.localPosition + (p.anchor == Anchor.RightSleeve ? rightSleeve : Vector3.zero);
    }
}
