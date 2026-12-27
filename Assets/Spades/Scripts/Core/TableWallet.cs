using System;

namespace Spades.Core
{
    // IDs are saved as bit positions. Append new tables without reordering existing ones.
    [Serializable]
    public sealed class TableWallet
    {
        private static readonly (string name, int cost)[] Tables =
        {
            ("Classic", 0), ("Jade Lotus", 200), ("Ruby Club", 300),
            ("Blue Tide", 450), ("Amethyst", 600), ("Copper Sun", 800),
            ("Polar Star", 1000), ("Rose Garden", 1250), ("Black Gold", 1500)
        };

        public int chips = 300;
        public int owned = 1;
        public int equipped;
        public string lastOnlineMatch;

        public static int Count => Tables.Length;
        public static string Name(int id) => Tables[id].name;
        public static int Price(int id) => Tables[id].cost;
        public bool Owns(int id) => (uint)id < Count && (owned & (1 << id)) != 0;

        public bool Equip(int id)
        {
            if ((uint)id >= Count || id == equipped) return false;
            if (!Owns(id))
            {
                if (chips < Price(id)) return false;
                chips -= Price(id);
                owned |= 1 << id;
            }
            equipped = id;
            return true;
        }

        public static int Reward(bool quick, int winner)
        {
            int basePay = quick ? 25 : 100;
            return winner == 0 ? basePay * 2 : basePay;
        }

        public bool Complete(bool quick, int winner, string onlineMatch = null)
        {
            if (winner != 0 && winner != 1 && winner != MatchConfig.Draw) return false;
            if (onlineMatch != null)
            {
                if (onlineMatch.Length == 0 || onlineMatch == lastOnlineMatch) return false;
                lastOnlineMatch = onlineMatch;
            }
            chips = checked(chips + Reward(quick, winner));
            return true;
        }
    }
}
