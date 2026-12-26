using NUnit.Framework;
using Spades.Core;

namespace Spades.Tests.EditMode
{
    [TestFixture]
    public class SpadesEngineTests
    {
        [Test]
        public void CannotRedealBeforeMatchOrDuringActiveHand()
        {
            var engine = new SpadesGameEngine();
            Assert.Throws<System.InvalidOperationException>(() => engine.StartHandWithSeed(0, 42));
            engine.StartNewMatch(MatchConfig.Default(7));
            engine.StartNextHand();
            Assert.Throws<System.InvalidOperationException>(() => engine.StartNextHand());
            Assert.Throws<System.InvalidOperationException>(() => engine.StartHandWithSeed(1, 42));
            Assert.AreEqual(1, engine.State.HandNumber);
            Assert.AreEqual(1, engine.Replay.Entries.Count);
        }

        [Test]
        public void ManualCollectionWaitsForAnimationAndScoresOnlyAfterLastTrick()
        {
            var engine = new SpadesGameEngine();
            engine.StartNewMatch(MatchConfig.Default(99));
            engine.StartNextHand();
            var state = engine.State;
            for (int i = 0; i < 4; i++)
                Assert.IsTrue(engine.PlaceBid(state.CurrentTurnSeat, 2).Success);

            for (int trick = 0; trick < 13; trick++)
            {
                for (int i = 0; i < 4; i++)
                {
                    int seat = state.CurrentTurnSeat;
                    Assert.IsTrue(engine.PlayCard(seat, engine.GetFirstLegalCard(seat), false).Success);
                }
                Assert.AreEqual(GamePhase.TrickComplete, state.Phase);
                Assert.AreEqual(4, state.CurrentTrick.Count);
                Assert.AreEqual(0, state.HandHistory.Count);
                int winner = state.LastTrickWinnerSeat;
                Assert.AreEqual(winner, engine.ResolveCompletedTrick());
                Assert.AreEqual(0, state.CurrentTrick.Count);
                if (trick < 12) Assert.AreEqual(winner, state.CurrentTurnSeat);
            }
            Assert.AreEqual(GamePhase.HandComplete, state.Phase);
            Assert.AreEqual(1, state.HandHistory.Count);
            Assert.Throws<System.InvalidOperationException>(() => engine.ResolveCompletedTrick());
            engine.StartNextHand();
            Assert.AreEqual(GamePhase.Bidding, state.Phase);
            Assert.AreEqual(2, state.HandNumber);
        }

        [Test]
        public void SeededShuffle_ProducesIdenticalHands()
        {
            var engineA = new SpadesGameEngine();
            var engineB = new SpadesGameEngine();

            engineA.StartNewMatch(MatchConfig.Default(12345));
            engineB.StartNewMatch(MatchConfig.Default(12345));
            engineA.StartNextHand();
            engineB.StartNextHand();

            for (int seat = 0; seat < SpadesConstants.PlayerCount; seat++)
            {
                Assert.AreEqual(13, engineA.State.Hands[seat].Count);
                CollectionAssert.AreEqual(engineA.State.Hands[seat], engineB.State.Hands[seat]);
            }
        }

        [Test]
        public void FullMatch_WithBots_CompletesDeterministicallyAndReplaysIdentically()
        {
            var engine = new SpadesGameEngine();
            var bot = new SpadesBot();
            var view = new PlayerView();

            engine.StartNewMatch(MatchConfig.Default(42));
            int safetyHands = 0;

            while (engine.State.Phase != GamePhase.MatchComplete && safetyHands < 30)
            {
                safetyHands++;
                engine.StartNextHand();

                while (engine.State.Phase == GamePhase.Bidding)
                {
                    int seat = engine.State.CurrentTurnSeat;
                    engine.State.FillPlayerView(seat, view);
                    int bid = bot.ChooseBid(view);
                    var result = engine.PlaceBid(seat, bid);
                    Assert.IsTrue(result.Success, result.ToString());
                }

                while (engine.State.Phase == GamePhase.Playing)
                {
                    int seat = engine.State.CurrentTurnSeat;
                    engine.State.FillPlayerView(seat, view);
                    Card card = bot.ChooseCard(view);
                    var result = engine.PlayCard(seat, card, autoResolveTrick: true);
                    Assert.IsTrue(result.Success, result.ToString());
                }
            }

            Assert.AreEqual(GamePhase.MatchComplete, engine.State.Phase);
            Assert.IsTrue(engine.State.WinningTeam == 0 || engine.State.WinningTeam == 1);

            // Replay from log and verify identical final scores.
            var replayEngine = new SpadesGameEngine();
            replayEngine.StartNewMatch(MatchConfig.Default(42));
            foreach (var entry in engine.Replay.Entries)
            {
                switch (entry.Type)
                {
                    case ReplayActionType.StartHand:
                        replayEngine.StartHandWithSeed(entry.Seat, entry.Value);
                        break;
                    case ReplayActionType.Bid:
                        Assert.IsTrue(replayEngine.PlaceBid(entry.Seat, entry.Value).Success);
                        break;
                    case ReplayActionType.PlayCard:
                        Assert.IsTrue(replayEngine.PlayCard(entry.Seat, Card.FromIndex(entry.Value), autoResolveTrick: true).Success);
                        break;
                }
            }

            Assert.AreEqual(engine.State.TeamScores[0].Score, replayEngine.State.TeamScores[0].Score);
            Assert.AreEqual(engine.State.TeamScores[1].Score, replayEngine.State.TeamScores[1].Score);
            Assert.AreEqual(engine.State.WinningTeam, replayEngine.State.WinningTeam);
        }

        [Test]
        public void PlaceBid_RejectsOutOfTurnAndOutOfRangeBids()
        {
            var engine = new SpadesGameEngine();
            engine.StartNewMatch(MatchConfig.Default(7));
            engine.StartNextHand();

            int turn = engine.State.CurrentTurnSeat;
            Assert.AreEqual(MoveError.NotPlayersTurn, engine.PlaceBid(SeatHelper.NextSeat(turn), 3).Error);
            Assert.AreEqual(MoveError.InvalidBid, engine.PlaceBid(turn, -1).Error);
            Assert.AreEqual(MoveError.InvalidBid, engine.PlaceBid(turn, 14).Error);
        }
    }
}
