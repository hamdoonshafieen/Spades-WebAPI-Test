using System;

namespace Spades.Core
{
    public static class SpadesConstants
    {
        public const int PlayerCount = 4;
        public const int TeamCount = 2;
        public const int CardsPerHand = 13;
        public const int DeckSize = 52;
        public const int MinBid = 0;
        public const int MaxBid = 13;
        public const int NilBid = 0;
        public const int DefaultWinningScore = 250;
        public const int BagPenaltyThreshold = 10;
        public const int BagPenaltyPoints = 100;
        public const int NilBonus = 100;
        public const int PointsPerBidTrick = 10;
    }

    public enum GamePhase : byte
    {
        Idle = 0,
        Dealing = 1,
        Bidding = 2,
        Playing = 3,
        TrickComplete = 4,
        HandComplete = 5,
        MatchComplete = 6
    }

    public enum MoveError : byte
    {
        None = 0,
        WrongPhase = 1,
        InvalidSeat = 2,
        NotPlayersTurn = 3,
        InvalidBid = 4,
        CardNotInHand = 5,
        MustFollowSuit = 6,
        SpadesNotBroken = 7
    }

    [Serializable]
    public readonly struct MoveResult
    {
        public readonly bool Success;
        public readonly MoveError Error;
        public readonly string Message;

        private MoveResult(bool success, MoveError error, string message)
        {
            Success = success;
            Error = error;
            Message = message;
        }

        public static MoveResult Ok() => new MoveResult(true, MoveError.None, string.Empty);

        public static MoveResult Fail(MoveError error, string message) => new MoveResult(false, error, message);

        public override string ToString() => Success ? "OK" : $"{Error}: {Message}";
    }

    [Serializable]
    public readonly struct PlayedCard
    {
        public readonly int Seat;
        public readonly Card Card;

        public PlayedCard(int seat, Card card)
        {
            Seat = seat;
            Card = card;
        }

        public override string ToString() => $"Seat {Seat}: {Card}";
    }

    [Serializable]
    public struct TeamScore
    {
        public int Score;
        public int Bags;

        public TeamScore(int score, int bags)
        {
            Score = score;
            Bags = bags;
        }

        public override string ToString() => $"Score={Score}, Bags={Bags}";
    }

    [Serializable]
    public struct TeamHandScoreBreakdown
    {
        public int TeamIndex;
        public int BidTotal;
        public int TricksTotal;
        public int ContractBid;
        public int ContractTricks;
        public int ContractPoints;
        public int BagsEarned;
        public int NilPoints;
        public int NilSuccessCount;
        public int NilFailCount;
        public int BagPenaltyCount;
        public int BagPenaltyPoints;
        public int NetPoints;
        public int PreviousScore;
        public int NewScore;
        public int PreviousBags;
        public int NewBags;
        public bool MadeContract;
    }

    [Serializable]
    public struct HandResult
    {
        public int HandNumber;
        public int Seed;
        public int DealerSeat;
        public int[] PlayerBids;
        public int[] PlayerTricks;
        public TeamHandScoreBreakdown Team0;
        public TeamHandScoreBreakdown Team1;
        public int WinningTeam; // -1 while playing, -2 for a Quick draw
    }

    [Serializable]
    public struct MatchConfig
    {
        public int WinningScore;
        public int InitialSeed;
        public bool Quick;
        public int CardsPerHand => Quick ? 7 : SpadesConstants.CardsPerHand;
        public int MinimumBid => Quick ? 1 : SpadesConstants.MinBid;
        public const int Draw = -2;

        // Quick has no Nil. Reserve one trick when the partner has yet to bid.
        public static int QuickBidLimit(int partnerBid) => 7 - Math.Max(1, partnerBid);

        public static MatchConfig Default(int seed)
        {
            return new MatchConfig
            {
                WinningScore = SpadesConstants.DefaultWinningScore,
                InitialSeed = seed
            };
        }
    }

    public enum EmoteType : byte
    {
        GoodLuck = 0,
        NicePlay = 1,
        Oops = 2,
        WellPlayed = 3
    }

    public static class SeatHelper
    {
        public static int GetTeam(int seat) => seat & 1;

        public static int GetPartner(int seat) => (seat + 2) & 3;

        public static int NextSeat(int seat) => (seat + 1) & 3;

        public static bool IsValidSeat(int seat) => seat >= 0 && seat < SpadesConstants.PlayerCount;

        public static string GetDefaultSeatName(int seat)
        {
            return seat switch
            {
                0 => "You",
                1 => "West",
                2 => "Partner",
                3 => "East",
                _ => $"Seat {seat}"
            };
        }
    }
}
