using System;
using System.Collections.Generic;

namespace Spades.Core
{
    /// <summary>
    /// Authoritative pure C# Spades game engine.
    /// Supports seeded dealing, bidding, trick play, spades breaking, Nil/bag scoring, and replay logging.
    /// </summary>
    public sealed class SpadesGameEngine
    {
        private readonly CardDeck _deck = new CardDeck();
        private readonly List<Card> _legalBuffer = new List<Card>(SpadesConstants.CardsPerHand);
        private SeededRng _matchRng;

        public SpadesGameState State { get; } = new SpadesGameState();
        public ReplayLog Replay { get; } = new ReplayLog();
        public MatchConfig Config { get; private set; }

        public event Action<int> OnHandDealt;
        public event Action<int, int> OnBidPlaced;
        public event Action<int, Card, bool> OnCardPlayed; // seat, card, justBrokeSpades
        public event Action<int, IReadOnlyList<PlayedCard>> OnTrickCompleted;
        public event Action<HandResult> OnHandCompleted;
        public event Action<int> OnMatchCompleted;

        public void StartNewMatch(MatchConfig config)
        {
            if (config.WinningScore <= 0)
                throw new ArgumentOutOfRangeException(nameof(config), config.WinningScore, "WinningScore must be positive.");

            Config = config;
            _matchRng = new SeededRng(config.InitialSeed);
            Replay.Clear();
            State.ResetForMatch(config.WinningScore);
        }

        private void RequireBetweenHands()
        {
            if (_matchRng == null)
                throw new InvalidOperationException("Call StartNewMatch before StartNextHand.");
            if (State.Phase != GamePhase.Idle && State.Phase != GamePhase.HandComplete)
                throw new InvalidOperationException($"Cannot start a hand during {State.Phase}.");
        }

        public void StartNextHand()
        {
            RequireBetweenHands();

            int dealerSeat = State.HandNumber == 0 ? 0 : SeatHelper.NextSeat(State.DealerSeat);
            int handSeed = unchecked((int)_matchRng.NextUInt());
            StartHandWithSeed(dealerSeat, handSeed);
        }

        public void StartHandWithSeed(int dealerSeat, int handSeed)
        {
            RequireBetweenHands();
            if (!SeatHelper.IsValidSeat(dealerSeat))
                throw new ArgumentOutOfRangeException(nameof(dealerSeat), dealerSeat, "Invalid dealer seat.");

            State.PrepareForNewHand(dealerSeat, handSeed);
            Replay.RecordStartHand(dealerSeat, handSeed);

            var handRng = new SeededRng(handSeed);
            _deck.Reset();
            _deck.Shuffle(handRng);

            int dealt = 0;
            for (int i = 0; i < SpadesConstants.DeckSize; i++)
            {
                // Filtering the shuffled deck keeps card IDs and Classic replays stable.
                if (Config.Quick && (int)_deck[i].Rank < 8) continue;
                int seat = dealt++ & 3;
                State.Hands[seat].Add(_deck[i]);
            }

            for (int seat = 0; seat < SpadesConstants.PlayerCount; seat++)
            {
                State.Hands[seat].Sort(Card.CompareForHandDisplay);
            }

            State.Phase = GamePhase.Bidding;
            OnHandDealt?.Invoke(State.HandNumber);
        }

        public MoveResult PlaceBid(int seat, int bid)
        {
            if (State.Phase != GamePhase.Bidding)
                return MoveResult.Fail(MoveError.WrongPhase, $"Cannot bid during {State.Phase}.");
            if (!SeatHelper.IsValidSeat(seat))
                return MoveResult.Fail(MoveError.InvalidSeat, $"Invalid seat {seat}.");
            if (seat != State.CurrentTurnSeat)
                return MoveResult.Fail(MoveError.NotPlayersTurn, $"Expected seat {State.CurrentTurnSeat}, got {seat}.");
            int maximum = Config.Quick ? MatchConfig.QuickBidLimit(State.Bids[SeatHelper.GetPartner(seat)])
                : Config.CardsPerHand;
            if (bid < Config.MinimumBid || bid > maximum)
                return MoveResult.Fail(MoveError.InvalidBid, $"Bid must be between {Config.MinimumBid} and {maximum}.");

            State.Bids[seat] = bid;
            State.BidsPlacedCount++;
            Replay.RecordBid(seat, bid);

            if (State.BidsPlacedCount == SpadesConstants.PlayerCount)
            {
                State.Phase = GamePhase.Playing;
                State.CurrentTurnSeat = SeatHelper.NextSeat(State.DealerSeat);
            }
            else
            {
                State.CurrentTurnSeat = SeatHelper.NextSeat(seat);
            }

            OnBidPlaced?.Invoke(seat, bid);
            return MoveResult.Ok();
        }

        public MoveResult PlayCard(int seat, Card card, bool autoResolveTrick = true)
        {
            if (State.Phase != GamePhase.Playing)
                return MoveResult.Fail(MoveError.WrongPhase, $"Cannot play card during {State.Phase}.");
            if (!SeatHelper.IsValidSeat(seat))
                return MoveResult.Fail(MoveError.InvalidSeat, $"Invalid seat {seat}.");
            if (seat != State.CurrentTurnSeat)
                return MoveResult.Fail(MoveError.NotPlayersTurn, $"Expected seat {State.CurrentTurnSeat}, got {seat}.");

            var hand = State.Hands[seat];
            MoveError error = SpadesRules.ValidatePlay(hand, card, State.CurrentTrick, State.SpadesBroken);
            if (error != MoveError.None)
                return MoveResult.Fail(error, $"Illegal play {card} by seat {seat}: {error}.");

            hand.Remove(card);
            State.CurrentTrick.Add(new PlayedCard(seat, card));
            State.PlayedCards.Add(card);
            Replay.RecordPlay(seat, card);

            bool justBrokeSpades = false;
            if (!State.SpadesBroken && card.IsSpade)
            {
                State.SpadesBroken = true;
                justBrokeSpades = true;
            }

            if (State.CurrentTrick.Count < SpadesConstants.PlayerCount)
            {
                State.CurrentTurnSeat = SeatHelper.NextSeat(seat);
            }
            else
            {
                State.LastTrickWinnerSeat = SpadesRules.GetTrickWinnerSeat(State.CurrentTrick);
                State.Phase = GamePhase.TrickComplete;
            }

            OnCardPlayed?.Invoke(seat, card, justBrokeSpades);

            if (State.Phase == GamePhase.TrickComplete && autoResolveTrick)
            {
                ResolveCompletedTrick();
            }

            return MoveResult.Ok();
        }

        /// <summary>
        /// Completes the trick after animations finish, awards it to the winner, and scores the hand after the final trick.
        /// </summary>
        public int ResolveCompletedTrick()
        {
            if (State.Phase != GamePhase.TrickComplete)
                throw new InvalidOperationException($"Cannot resolve trick during {State.Phase}.");

            int winner = State.LastTrickWinnerSeat;
            State.TricksWon[winner]++;
            State.TrickNumber++;

            var snapshot = State.CurrentTrick.ToArray();
            State.CurrentTrick.Clear();
            OnTrickCompleted?.Invoke(winner, snapshot);

            if (State.TrickNumber == Config.CardsPerHand)
            {
                ScoreCurrentHand();
            }
            else
            {
                State.CurrentTurnSeat = winner;
                State.Phase = GamePhase.Playing;
            }

            return winner;
        }

        public int GetLegalCardsForSeat(int seat, List<Card> buffer)
        {
            if (!SeatHelper.IsValidSeat(seat))
                throw new ArgumentOutOfRangeException(nameof(seat), seat, "Invalid seat.");

            return SpadesRules.GetLegalCards(State.Hands[seat], State.CurrentTrick, State.SpadesBroken, buffer);
        }

        public Card GetFirstLegalCard(int seat)
        {
            int count = GetLegalCardsForSeat(seat, _legalBuffer);
            if (count == 0)
                throw new InvalidOperationException($"Seat {seat} has no legal cards.");
            return _legalBuffer[0];
        }

        private void ScoreCurrentHand()
        {
            var t0 = SpadesScoring.CalculateTeamHandScore(
                0,
                State.TeamScores[0],
                State.Bids[0], State.TricksWon[0],
                State.Bids[2], State.TricksWon[2]);

            var t1 = SpadesScoring.CalculateTeamHandScore(
                1,
                State.TeamScores[1],
                State.Bids[1], State.TricksWon[1],
                State.Bids[3], State.TricksWon[3]);

            State.TeamScores[0] = new TeamScore(t0.NewScore, t0.NewBags);
            State.TeamScores[1] = new TeamScore(t1.NewScore, t1.NewBags);

            int winningTeam = Config.Quick
                ? (t0.NewScore == t1.NewScore ? MatchConfig.Draw : t0.NewScore > t1.NewScore ? 0 : 1)
                : SpadesScoring.EvaluateMatchWinner(t0.NewScore, t1.NewScore, State.WinningScore);
            State.WinningTeam = winningTeam;

            var handResult = new HandResult
            {
                HandNumber = State.HandNumber,
                Seed = State.CurrentHandSeed,
                DealerSeat = State.DealerSeat,
                PlayerBids = new[] { State.Bids[0], State.Bids[1], State.Bids[2], State.Bids[3] },
                PlayerTricks = new[] { State.TricksWon[0], State.TricksWon[1], State.TricksWon[2], State.TricksWon[3] },
                Team0 = t0,
                Team1 = t1,
                WinningTeam = winningTeam
            };

            State.HandHistory.Add(handResult);
            State.Phase = winningTeam != -1 ? GamePhase.MatchComplete : GamePhase.HandComplete;

            OnHandCompleted?.Invoke(handResult);

            if (winningTeam != -1)
            {
                OnMatchCompleted?.Invoke(winningTeam);
            }
        }
    }
}
