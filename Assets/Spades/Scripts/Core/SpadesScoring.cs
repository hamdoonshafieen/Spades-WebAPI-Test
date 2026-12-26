using System;

namespace Spades.Core
{
    /// <summary>
    /// Spades v1 partnership scoring rules:
    /// - Made team bid: +10 per bid trick + 1 per extra trick (bag).
    /// - Missed team bid: -10 per bid trick (no bags earned).
    /// - Nil bid (0): +100 if player takes 0 tricks, -100 if player takes 1+ tricks (scored separately from partner's bid).
    /// - Every 10 accumulated bags costs 100 points and subtracts 10 bags.
    /// - First team to reach WinningScore (250) wins. If both reach it, higher score wins; ties continue.
    /// </summary>
    public static class SpadesScoring
    {
        public static TeamHandScoreBreakdown CalculateTeamHandScore(
            int teamIndex,
            TeamScore previousTeamScore,
            int bidA,
            int tricksA,
            int bidB,
            int tricksB)
        {
            if (teamIndex < 0 || teamIndex >= SpadesConstants.TeamCount)
                throw new ArgumentOutOfRangeException(nameof(teamIndex), teamIndex, "Team index must be 0 or 1.");

            var result = new TeamHandScoreBreakdown
            {
                TeamIndex = teamIndex,
                BidTotal = bidA + bidB,
                TricksTotal = tricksA + tricksB,
                PreviousScore = previousTeamScore.Score,
                PreviousBags = previousTeamScore.Bags
            };

            bool aIsNil = bidA == SpadesConstants.NilBid;
            bool bIsNil = bidB == SpadesConstants.NilBid;

            // Score Nil bids independently
            if (aIsNil)
            {
                if (tricksA == 0)
                {
                    result.NilPoints += SpadesConstants.NilBonus;
                    result.NilSuccessCount++;
                }
                else
                {
                    result.NilPoints -= SpadesConstants.NilBonus;
                    result.NilFailCount++;
                }
            }

            if (bIsNil)
            {
                if (tricksB == 0)
                {
                    result.NilPoints += SpadesConstants.NilBonus;
                    result.NilSuccessCount++;
                }
                else
                {
                    result.NilPoints -= SpadesConstants.NilBonus;
                    result.NilFailCount++;
                }
            }

            // Contract bid excludes Nil players' bids and tricks
            int contractBid = (aIsNil ? 0 : bidA) + (bIsNil ? 0 : bidB);
            int contractTricks = (aIsNil ? 0 : tricksA) + (bIsNil ? 0 : tricksB);
            result.ContractBid = contractBid;
            result.ContractTricks = contractTricks;

            if (contractBid > 0)
            {
                if (contractTricks >= contractBid)
                {
                    int bags = contractTricks - contractBid;
                    result.MadeContract = true;
                    result.ContractPoints = (contractBid * SpadesConstants.PointsPerBidTrick) + bags;
                    result.BagsEarned = bags;
                }
                else
                {
                    result.MadeContract = false;
                    result.ContractPoints = -(contractBid * SpadesConstants.PointsPerBidTrick);
                    result.BagsEarned = 0;
                }
            }
            else
            {
                // Double Nil hand: no contract bid; accidental tricks count as bags
                result.MadeContract = true;
                result.ContractPoints = 0;
                result.BagsEarned = tricksA + tricksB;
            }

            // Bag accumulation and 10-bag penalty
            int totalBags = previousTeamScore.Bags + result.BagsEarned;
            int penalties = totalBags / SpadesConstants.BagPenaltyThreshold;
            result.BagPenaltyCount = penalties;
            result.BagPenaltyPoints = penalties * SpadesConstants.BagPenaltyPoints;
            result.NewBags = totalBags % SpadesConstants.BagPenaltyThreshold;

            result.NetPoints = result.ContractPoints + result.NilPoints - result.BagPenaltyPoints;
            result.NewScore = previousTeamScore.Score + result.NetPoints;
            return result;
        }

        /// <summary>
        /// Returns 0 if team 0 wins, 1 if team 1 wins, or -1 if the match continues (including ties >= target).
        /// </summary>
        public static int EvaluateMatchWinner(int team0Score, int team1Score, int winningScore)
        {
            if (team0Score < winningScore && team1Score < winningScore)
                return -1;

            if (team0Score > team1Score)
                return 0;

            if (team1Score > team0Score)
                return 1;

            // Tie at or above winning score: play another hand.
            return -1;
        }
    }
}
