using System;
using System.Collections.Generic;

namespace Spades.Core
{
    public enum ReplayActionType : byte
    {
        StartHand = 0,
        Bid = 1,
        PlayCard = 2
    }

    [Serializable]
    public readonly struct ReplayEntry
    {
        public readonly ReplayActionType Type;
        public readonly int Seat;
        public readonly int Value; // Seed for StartHand, bid amount for Bid, Card.Index for PlayCard

        public ReplayEntry(ReplayActionType type, int seat, int value)
        {
            Type = type;
            Seat = seat;
            Value = value;
        }

        public override string ToString()
        {
            return Type switch
            {
                ReplayActionType.StartHand => $"Hand seed={Value}, dealer={Seat}",
                ReplayActionType.Bid => $"Seat {Seat} bid {Value}",
                ReplayActionType.PlayCard => $"Seat {Seat} play {Card.FromIndex(Value)}",
                _ => $"Unknown({Type})"
            };
        }
    }

    /// <summary>
    /// Records every hand seed, bid, and card play so any bug or match can be replayed deterministically.
    /// </summary>
    public sealed class ReplayLog
    {
        private readonly List<ReplayEntry> _entries = new List<ReplayEntry>(128);

        public IReadOnlyList<ReplayEntry> Entries => _entries;

        public void Clear() => _entries.Clear();

        public void RecordStartHand(int dealerSeat, int handSeed)
        {
            _entries.Add(new ReplayEntry(ReplayActionType.StartHand, dealerSeat, handSeed));
        }

        public void RecordBid(int seat, int bid)
        {
            _entries.Add(new ReplayEntry(ReplayActionType.Bid, seat, bid));
        }

        public void RecordPlay(int seat, Card card)
        {
            _entries.Add(new ReplayEntry(ReplayActionType.PlayCard, seat, card.Index));
        }
    }
}
