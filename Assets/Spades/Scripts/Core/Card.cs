using System;

namespace Spades.Core
{
    public enum Suit : byte
    {
        Clubs = 0,
        Diamonds = 1,
        Hearts = 2,
        Spades = 3
    }

    public enum Rank : byte
    {
        Two = 2,
        Three = 3,
        Four = 4,
        Five = 5,
        Six = 6,
        Seven = 7,
        Eight = 8,
        Nine = 9,
        Ten = 10,
        Jack = 11,
        Queen = 12,
        King = 13,
        Ace = 14
    }

    /// <summary>
    /// Immutable playing card value type. Compact 2-byte layout for mobile memory efficiency.
    /// </summary>
    [Serializable]
    public readonly struct Card : IEquatable<Card>, IComparable<Card>
    {
        public readonly Suit Suit;
        public readonly Rank Rank;

        public Card(Suit suit, Rank rank)
        {
            if (suit < Suit.Clubs || suit > Suit.Spades)
                throw new ArgumentOutOfRangeException(nameof(suit), suit, "Invalid suit.");
            if (rank < Rank.Two || rank > Rank.Ace)
                throw new ArgumentOutOfRangeException(nameof(rank), rank, "Invalid rank.");

            Suit = suit;
            Rank = rank;
        }

        /// <summary>
        /// Stable unique index in range [0, 51], ordered by Suit (Clubs, Diamonds, Hearts, Spades) then Rank (2..A).
        /// </summary>
        public int Index => ((int)Suit * 13) + ((int)Rank - 2);

        public bool IsSpade => Suit == Suit.Spades;

        public bool IsRed => Suit == Suit.Hearts || Suit == Suit.Diamonds;

        public static Card FromIndex(int index)
        {
            if (index < 0 || index >= 52)
                throw new ArgumentOutOfRangeException(nameof(index), index, "Card index must be between 0 and 51.");

            var suit = (Suit)(index / 13);
            var rank = (Rank)((index % 13) + 2);
            return new Card(suit, rank);
        }

        public int CompareTo(Card other)
        {
            int suitCompare = ((int)Suit).CompareTo((int)other.Suit);
            return suitCompare != 0 ? suitCompare : ((int)Rank).CompareTo((int)other.Rank);
        }

        /// <summary>
        /// Compares cards for display order: Clubs, Diamonds, Spades, Hearts? No — alternating colors:
        /// Spades (rightmost or leftmost), Hearts, Clubs, Diamonds for high readability on mobile.
        /// </summary>
        public static int CompareForHandDisplay(Card a, Card b)
        {
            int suitA = GetDisplaySuitOrder(a.Suit);
            int suitB = GetDisplaySuitOrder(b.Suit);
            if (suitA != suitB) return suitA.CompareTo(suitB);
            return ((int)a.Rank).CompareTo((int)b.Rank);
        }

        private static int GetDisplaySuitOrder(Suit suit)
        {
            return suit switch
            {
                Suit.Clubs => 0,
                Suit.Diamonds => 1,
                Suit.Hearts => 2,
                Suit.Spades => 3,
                _ => throw new ArgumentOutOfRangeException(nameof(suit), suit, "Invalid suit.")
            };
        }

        public bool Equals(Card other) => Suit == other.Suit && Rank == other.Rank;

        public override bool Equals(object obj) => obj is Card other && Equals(other);

        public override int GetHashCode() => Index;

        public static bool operator ==(Card left, Card right) => left.Equals(right);

        public static bool operator !=(Card left, Card right) => !left.Equals(right);

        public string GetRankLabel()
        {
            return Rank switch
            {
                Rank.Two => "2",
                Rank.Three => "3",
                Rank.Four => "4",
                Rank.Five => "5",
                Rank.Six => "6",
                Rank.Seven => "7",
                Rank.Eight => "8",
                Rank.Nine => "9",
                Rank.Ten => "10",
                Rank.Jack => "J",
                Rank.Queen => "Q",
                Rank.King => "K",
                Rank.Ace => "A",
                _ => "?"
            };
        }

        public string GetSuitSymbol()
        {
            return Suit switch
            {
                Suit.Clubs => "\u2663",
                Suit.Diamonds => "\u2666",
                Suit.Hearts => "\u2665",
                Suit.Spades => "\u2660",
                _ => "?"
            };
        }

        public string GetShortName()
        {
            string r = Rank switch
            {
                Rank.Ten => "T",
                Rank.Jack => "J",
                Rank.Queen => "Q",
                Rank.King => "K",
                Rank.Ace => "A",
                _ => ((int)Rank).ToString()
            };
            char s = Suit switch
            {
                Suit.Clubs => 'C',
                Suit.Diamonds => 'D',
                Suit.Hearts => 'H',
                Suit.Spades => 'S',
                _ => '?'
            };
            return $"{r}{s}";
        }

        public override string ToString() => $"{GetRankLabel()}{GetSuitSymbol()}";
    }
}
