using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Rainbow.Playtest
{
    [Serializable]
    public sealed class FuneralContent
    {
        public TextAsset manuscript;
        public FuneralPlacements placements;
        public FuneralArtSlots art;

        public sealed class Choice
        {
            public readonly string itemId, choiceId, itemName, name, perspective, monologue, location, method;

            internal Choice(string[] cells)
            {
                itemId = cells[0];
                choiceId = cells[1];
                itemName = cells[2];
                name = cells[3];
                perspective = cells[4];
                monologue = cells[5];
                location = cells[6];
                method = cells[7];
            }
        }

        Choice[] rows;
        public IReadOnlyList<string> ItemIds { get; private set; }
        public void Load()
        {
            var choices = new List<Choice>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            using var reader = new StringReader(manuscript.text);
            reader.ReadLine();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cells = line.Split('\t');
                if (cells.Length != 8 || cells.Any(string.IsNullOrWhiteSpace) || !ids.Add(cells[1]))
                    throw new FormatException($"장례 원고 {choices.Count + 2}행의 열 또는 선택 번호를 확인하세요.");
                choices.Add(new Choice(cells));
            }
            rows = choices.OrderBy(row => row.choiceId, StringComparer.Ordinal).ToArray();
            ItemIds = rows.Select(row => row.itemId).Distinct().ToArray();
        }

        public Choice[] ChoicesFor(string itemId) => Array.FindAll(rows, row => row.itemId == itemId);
        public Choice Find(string choiceId) => Array.Find(rows, row => row.choiceId == choiceId);

        public GameObject PlacedModel(string choiceId)
        {
            var placement = placements.Find(choiceId);
            if (placement != null && placement.model) return placement.model;
            var slot = art.Find(Find(choiceId)?.itemId);
            return slot == null ? null : slot.NamedModel;
        }
    }
}
