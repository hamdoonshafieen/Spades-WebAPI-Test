using UnityEngine;
using UnityEngine.UI;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    /// <summary>Builds the ranking cells once and reuses them across all three boards.</summary>
    internal sealed class LeaderboardTable
    {
        public const int Capacity = 10;
        private static readonly Color32 Bronze = new Color32(255, 167, 116, 255);
        private static readonly Color32 Standard = new Color32(49, 99, 143, 255);
        private readonly RectTransform _header;
        private readonly Row[] _rows = new Row[Capacity];

        public LeaderboardTable(RectTransform panel, Text fontSource)
        {
            _header = Tile(panel, "Columns", 0, 0, 860, 54, Ink);
            Label(fontSource, _header, "#", -379, 0, 76, 20, Mist);
            PlayerLabel(fontSource, _header, "PLAYER", 20, Mist);
            Label(fontSource, _header, "WINS", 115, 0, 110, 20, Mist);
            Label(fontSource, _header, "GAMES", 244, 0, 124, 20, Mist);
            Label(fontSource, _header, "BEST", 369, 0, 110, 20, Mist);

            for (int i = 0; i < Capacity; i++)
                _rows[i] = new Row(panel, fontSource, i);
        }

        private static Text PlayerLabel(Text source, Transform parent, string value, int size, Color color)
        {
            var label = Label(source, parent, value, -102, 0, 312, size, color);
            label.alignment = TextAnchor.MiddleLeft;
            return label;
        }

        public void Layout(int count, float top)
        {
            _header.gameObject.SetActive(count > 0);
            Place(_header, 0, top - 250, 860, 54);
            for (int i = 0; i < Capacity; i++)
            {
                var root = _rows[i].Root;
                root.gameObject.SetActive(i < count);
                if (i < count) Place(root, 0, top - 311 - i * 83, 860, 74);
            }
        }

        public void Bind(LeaderboardEntryDto[] entries, Texture2D atlas)
        {
            for (int i = 0; i < Mathf.Min(entries.Length, Capacity); i++)
            {
                _rows[i].Bind(entries[i], atlas);
                Reveal(_rows[i].Root, i * .045f, .91f);
            }
        }

        private static int PortraitIndex(LeaderboardEntryDto entry)
        {
            if (entry.avatarId > 0 && entry.avatarId <= AvatarGraphic.Count)
                return entry.avatarId - 1;

            // Stable across devices and rank changes without touching Unity's gameplay RNG.
            uint hash = 2166136261u;
            foreach (char c in entry.playerName ?? string.Empty)
                hash = unchecked((hash ^ c) * 16777619u);
            return (int)(hash % AvatarGraphic.Count);
        }

        private sealed class Row
        {
            public RectTransform Root { get; }
            private readonly AvatarGraphic _portrait;
            private readonly Text _player, _wins, _games, _best;

            public Row(RectTransform panel, Text source, int index)
            {
                Color accent = index switch { 0 => Gold, 1 => Mist, 2 => Bronze, _ => Mist };
                Root = Tile(panel, "Rank " + (index + 1), 0, 0, 860, 74, index < 3 ? accent : Standard);
                Label(source, Root, (index + 1).ToString("00"), -379, 0, 76, 27, accent);
                _portrait = new GameObject("Portrait", typeof(RectTransform), typeof(AvatarGraphic))
                    .GetComponent<AvatarGraphic>();
                _portrait.transform.SetParent(Root, false);
                Place(_portrait, -298, 0, 60, 60);
                _portrait.raycastTarget = false;
                _player = PlayerLabel(source, Root, "", 27, Color.white);
                _wins = Label(source, Root, "", 115, 0, 110, 34, Mint);
                _games = Label(source, Root, "", 244, 0, 124, 27, Color.white);
                _best = Label(source, Root, "", 369, 0, 110, 27, Color.white);
            }

            public void Bind(LeaderboardEntryDto entry, Texture2D atlas)
            {
                _portrait.gameObject.SetActive(atlas != null);
                if (atlas) _portrait.Show(atlas, PortraitIndex(entry));
                _player.text = entry.playerName;
                _wins.text = entry.wins.ToString();
                _games.text = entry.matchesPlayed.ToString();
                _best.text = entry.bestScore.ToString();
            }
        }
    }
}
