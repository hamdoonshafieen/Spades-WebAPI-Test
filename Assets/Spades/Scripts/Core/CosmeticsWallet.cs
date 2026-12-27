using System;

namespace Spades.Core
{
    public enum CosmeticKind { Table, Deck }
    public enum OfferState { Equipped, Owned, Available, InsufficientFunds }

    public readonly struct CosmeticOffer
    {
        public readonly OfferState State;
        public readonly int Price;
        public readonly int BalanceAfter;
        public bool IsOwned => State == OfferState.Equipped || State == OfferState.Owned;
        public bool CanEquip => State == OfferState.Owned || State == OfferState.Available;

        internal CosmeticOffer(int balance, int price, bool owned, bool equipped)
        {
            Price = price;
            BalanceAfter = owned ? balance : balance - price;
            State = equipped ? OfferState.Equipped :
                owned ? OfferState.Owned :
                balance >= price ? OfferState.Available : OfferState.InsufficientFunds;
        }
    }

    // Stable JSON field names. Keep the original table IDs and append new entries.
    [Serializable]
    public struct WalletSave
    {
        public int chips, owned, equipped, ownedDecks, equippedDeck;
        public string lastOnlineMatch;

        public static WalletSave Starter => new WalletSave { chips = 300, owned = 1, ownedDecks = 1 };

        public static WalletSave FromTables(WalletSave legacy)
        {
            legacy.ownedDecks = 1;
            legacy.equippedDeck = 0;
            return legacy;
        }
    }

    /// <summary>All prices and ownership checks are resolved here, including at confirmation time.</summary>
    public sealed class CosmeticsWallet
    {
        public const int TableCount = 9;
        public const int DeckCount = 9;
        private readonly int[] _deckPrices;
        private readonly Action<WalletSave> _persist;
        private WalletSave _state;

        public int Balance => _state.chips;
        public int EquippedTable => _state.equipped;
        public int EquippedDeck => _state.equippedDeck;

        public CosmeticsWallet(WalletSave save, int[] deckPrices, Action<WalletSave> persist)
        {
            if (deckPrices == null || deckPrices.Length != DeckCount || deckPrices[0] != 0)
                throw new ArgumentException("Expected a complete catalog with a free Classic deck.", nameof(deckPrices));
            for (int i = 1; i < DeckCount; i++)
                if (deckPrices[i] <= 0) throw new ArgumentException($"Missing price for deck {i}.", nameof(deckPrices));

            if (save.chips < 0 || !ValidSelection(save.owned, save.equipped, TableCount) ||
                !ValidSelection(save.ownedDecks, save.equippedDeck, DeckCount))
                throw new ArgumentException("Invalid saved cosmetics wallet.", nameof(save));

            _state = save;
            _deckPrices = (int[])deckPrices.Clone();
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
        }

        private static bool ValidSelection(int mask, int selected, int count) =>
            (uint)selected < count && (mask & 1) != 0 && (mask & (1 << selected)) != 0;

        public static (string Name, int Price) Table(int id) => id switch
        {
            0 => ("Classic", 0),
            1 => ("Jade Lotus", 200),
            2 => ("Ruby Club", 300),
            3 => ("Blue Tide", 450),
            4 => ("Amethyst", 600),
            5 => ("Copper Sun", 800),
            6 => ("Polar Star", 1000),
            7 => ("Rose Garden", 1250),
            8 => ("Black Gold", 1500),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };

        public CosmeticOffer Quote(CosmeticKind kind, int id)
        {
            bool table = kind == CosmeticKind.Table;
            if (!table && kind != CosmeticKind.Deck) throw new ArgumentOutOfRangeException(nameof(kind));
            if ((uint)id >= (table ? TableCount : DeckCount)) throw new ArgumentOutOfRangeException(nameof(id));

            int price = table ? Table(id).Price : _deckPrices[id];
            int mask = table ? _state.owned : _state.ownedDecks;
            int equipped = table ? EquippedTable : EquippedDeck;
            return new CosmeticOffer(Balance, price, (mask & (1 << id)) != 0, id == equipped);
        }

        public bool TryEquip(CosmeticKind kind, int id)
        {
            var offer = Quote(kind, id);
            if (!offer.CanEquip) return false;

            var next = _state;
            next.chips = offer.BalanceAfter;
            if (kind == CosmeticKind.Table)
            {
                next.owned |= 1 << id;
                next.equipped = id;
            }
            else
            {
                next.ownedDecks |= 1 << id;
                next.equippedDeck = id;
            }
            Commit(next);
            return true;
        }

        public int AwardSolo(bool quick, int winner) => Award(quick, winner, null);

        public int AwardOnline(bool quick, int winner, string matchId)
        {
            if (string.IsNullOrWhiteSpace(matchId) || matchId == _state.lastOnlineMatch) return 0;
            return Award(quick, winner, matchId);
        }

        private int Award(bool quick, int winner, string matchId)
        {
            if (winner != 0 && winner != 1 && winner != MatchConfig.Draw) return 0;
            int reward = (quick ? 25 : 100) * (winner == 0 ? 2 : 1);
            var next = _state;
            next.chips = checked(Balance + reward);
            if (matchId != null) next.lastOnlineMatch = matchId;
            Commit(next);
            return reward;
        }

        private void Commit(WalletSave next)
        {
            // A failed write must not consume a reward ID or change the visible balance.
            _persist(next);
            _state = next;
        }
    }
}
