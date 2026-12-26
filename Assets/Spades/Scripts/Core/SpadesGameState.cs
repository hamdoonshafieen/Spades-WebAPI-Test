using System;
using System.Collections.Generic;

namespace Spades.Core
{
    /// <summary>
    /// Restricted snapshot visible to a single player or bot.
    /// Exposes only that seat's own hand and public table information (never opponents' or partner's hidden cards).
    /// </summary>
    public sealed class PlayerView
    {
        public readonly List<Card> Hand = new List<Card>(SpadesConstants.CardsPerHand);
        public readonly List<PlayedCard> CurrentTrick = new List<PlayedCard>(SpadesConstants.PlayerCount);
        public readonly List<Card> PlayedCards = new List<Card>(SpadesConstants.DeckSize);
        public readonly int[] Bids = new int[SpadesConstants.PlayerCount];
        public readonly int[] TricksWon = new int[SpadesConstants.PlayerCount];
        public readonly TeamScore[] TeamScores = new TeamScore[SpadesConstants.TeamCount];

        public int Seat;
        public int DealerSeat;
        public int CurrentTurnSeat;
        public int HandNumber;
        public int TrickNumber;
        public bool SpadesBroken;
        public GamePhase Phase;

        public int PartnerSeat => SeatHelper.GetPartner(Seat);
        public int MyBid => Bids[Seat];
        public int PartnerBid => Bids[PartnerSeat];
        public int MyTricks => TricksWon[Seat];
        public int PartnerTricks => TricksWon[PartnerSeat];
    }

    /// <summary>
    /// Complete authoritative state for a 4-player Spades match.
    /// </summary>
    public sealed class SpadesGameState
    {
        public readonly List<Card>[] Hands = new List<Card>[SpadesConstants.PlayerCount];
        public readonly List<PlayedCard> CurrentTrick = new List<PlayedCard>(SpadesConstants.PlayerCount);
        public readonly List<Card> PlayedCards = new List<Card>(SpadesConstants.DeckSize);
        public readonly int[] Bids = new int[SpadesConstants.PlayerCount];
        public readonly int[] TricksWon = new int[SpadesConstants.PlayerCount];
        public readonly TeamScore[] TeamScores = new TeamScore[SpadesConstants.TeamCount];
        public readonly List<HandResult> HandHistory = new List<HandResult>(8);

        public GamePhase Phase { get; set; } = GamePhase.Idle;
        public int WinningScore { get; set; } = SpadesConstants.DefaultWinningScore;
        public int HandNumber { get; set; }
        public int TrickNumber { get; set; }
        public int CurrentHandSeed { get; set; }
        public int DealerSeat { get; set; }
        public int CurrentTurnSeat { get; set; }
        public int LastTrickWinnerSeat { get; set; } = -1;
        public int BidsPlacedCount { get; set; }
        public bool SpadesBroken { get; set; }
        public int WinningTeam { get; set; } = -1;

        public SpadesGameState()
        {
            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                Hands[i] = new List<Card>(SpadesConstants.CardsPerHand);
                Bids[i] = -1;
            }
        }

        public void ResetForMatch(int winningScore)
        {
            WinningScore = winningScore;
            HandNumber = 0;
            TrickNumber = 0;
            DealerSeat = 0;
            CurrentTurnSeat = 0;
            LastTrickWinnerSeat = -1;
            BidsPlacedCount = 0;
            SpadesBroken = false;
            WinningTeam = -1;
            Phase = GamePhase.Idle;
            HandHistory.Clear();
            CurrentTrick.Clear();
            PlayedCards.Clear();

            for (int t = 0; t < SpadesConstants.TeamCount; t++)
                TeamScores[t] = default;

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                Hands[i].Clear();
                Bids[i] = -1;
                TricksWon[i] = 0;
            }
        }

        public void PrepareForNewHand(int dealerSeat, int handSeed)
        {
            HandNumber++;
            TrickNumber = 0;
            DealerSeat = dealerSeat;
            CurrentHandSeed = handSeed;
            CurrentTurnSeat = SeatHelper.NextSeat(dealerSeat);
            LastTrickWinnerSeat = -1;
            BidsPlacedCount = 0;
            SpadesBroken = false;
            CurrentTrick.Clear();
            PlayedCards.Clear();

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                Hands[i].Clear();
                Bids[i] = -1;
                TricksWon[i] = 0;
            }
        }

        /// <summary>
        /// Copies only public state and <paramref name="seat"/>'s own hand into <paramref name="view"/>.
        /// Allocation-free when reusing a cached <see cref="PlayerView"/>.
        /// </summary>
        public void FillPlayerView(int seat, PlayerView view)
        {
            if (!SeatHelper.IsValidSeat(seat))
                throw new ArgumentOutOfRangeException(nameof(seat), seat, "Invalid seat.");
            if (view == null)
                throw new ArgumentNullException(nameof(view));

            view.Seat = seat;
            view.DealerSeat = DealerSeat;
            view.CurrentTurnSeat = CurrentTurnSeat;
            view.HandNumber = HandNumber;
            view.TrickNumber = TrickNumber;
            view.SpadesBroken = SpadesBroken;
            view.Phase = Phase;

            view.Hand.Clear();
            var sourceHand = Hands[seat];
            for (int i = 0; i < sourceHand.Count; i++)
                view.Hand.Add(sourceHand[i]);

            view.CurrentTrick.Clear();
            for (int i = 0; i < CurrentTrick.Count; i++)
                view.CurrentTrick.Add(CurrentTrick[i]);

            view.PlayedCards.Clear();
            for (int i = 0; i < PlayedCards.Count; i++)
                view.PlayedCards.Add(PlayedCards[i]);

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                view.Bids[i] = Bids[i];
                view.TricksWon[i] = TricksWon[i];
            }

            for (int t = 0; t < SpadesConstants.TeamCount; t++)
                view.TeamScores[t] = TeamScores[t];
        }
    }
}
