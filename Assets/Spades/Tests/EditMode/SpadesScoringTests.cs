using NUnit.Framework;
using Spades.Core;

namespace Spades.Tests.EditMode
{
    [TestFixture]
    public class SpadesScoringTests
    {
        [Test]
        public void MadeBid_ScoresTenPerBidPlusBags()
        {
            var result = SpadesScoring.CalculateTeamHandScore(0, new TeamScore(0, 0), 3, 4, 2, 3);

            Assert.IsTrue(result.MadeContract);
            Assert.AreEqual(5, result.ContractBid);
            Assert.AreEqual(7, result.ContractTricks);
            Assert.AreEqual(2, result.BagsEarned);
            Assert.AreEqual(52, result.NetPoints);
            Assert.AreEqual(52, result.NewScore);
            Assert.AreEqual(2, result.NewBags);
        }

        [Test]
        public void MissedBid_LosesTenPerBidAndEarnsNoBags()
        {
            var result = SpadesScoring.CalculateTeamHandScore(1, new TeamScore(80, 3), 4, 3, 2, 2);

            Assert.IsFalse(result.MadeContract);
            Assert.AreEqual(-60, result.NetPoints);
            Assert.AreEqual(20, result.NewScore);
            Assert.AreEqual(3, result.NewBags);
        }

        [Test]
        public void NilSuccess_ScoresPlus100SeparatelyFromPartnerContract()
        {
            var result = SpadesScoring.CalculateTeamHandScore(0, new TeamScore(0, 0), 0, 0, 4, 5);

            Assert.AreEqual(100, result.NilPoints);
            Assert.AreEqual(1, result.NilSuccessCount);
            Assert.AreEqual(41, result.ContractPoints);
            Assert.AreEqual(141, result.NetPoints);
            Assert.AreEqual(1, result.NewBags);
        }

        [Test]
        public void NilFailure_ScoresMinus100SeparatelyFromPartnerContract()
        {
            var result = SpadesScoring.CalculateTeamHandScore(0, new TeamScore(120, 0), 0, 1, 3, 3);

            Assert.AreEqual(-100, result.NilPoints);
            Assert.AreEqual(1, result.NilFailCount);
            Assert.AreEqual(30, result.ContractPoints);
            Assert.AreEqual(-70, result.NetPoints);
            Assert.AreEqual(50, result.NewScore);
        }

        [Test]
        public void TenBags_TriggersMinus100PenaltyAndRollsOverRemainder()
        {
            var result = SpadesScoring.CalculateTeamHandScore(0, new TeamScore(150, 8), 3, 6, 2, 2);

            Assert.AreEqual(3, result.BagsEarned);
            Assert.AreEqual(1, result.BagPenaltyCount);
            Assert.AreEqual(100, result.BagPenaltyPoints);
            Assert.AreEqual(1, result.NewBags);
            Assert.AreEqual(53 - 100, result.NetPoints);
            Assert.AreEqual(103, result.NewScore);
        }

        [Test]
        public void DoubleNil_ScoresBothIndependently()
        {
            var result = SpadesScoring.CalculateTeamHandScore(0, new TeamScore(0, 0), 0, 0, 0, 1);

            Assert.AreEqual(0, result.NilPoints); // +100 and -100
            Assert.AreEqual(1, result.NilSuccessCount);
            Assert.AreEqual(1, result.NilFailCount);
            Assert.AreEqual(1, result.BagsEarned);
            Assert.AreEqual(0, result.NetPoints);
        }

        [Test]
        public void EvaluateMatchWinner_HandlesTargetAndTies()
        {
            Assert.AreEqual(-1, SpadesScoring.EvaluateMatchWinner(240, 249, 250));
            Assert.AreEqual(0, SpadesScoring.EvaluateMatchWinner(250, 200, 250));
            Assert.AreEqual(1, SpadesScoring.EvaluateMatchWinner(260, 280, 250));
            Assert.AreEqual(-1, SpadesScoring.EvaluateMatchWinner(255, 255, 250));
        }
    }
}
