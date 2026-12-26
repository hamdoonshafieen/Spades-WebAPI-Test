using System.Collections.Generic;
using NUnit.Framework;
using Spades.Core;

namespace Spades.Tests
{
    public sealed class QuickTests
    {
        private static SpadesGameEngine Quick(int seed)
        {
            var engine = new SpadesGameEngine();
            var config = MatchConfig.Default(seed);
            config.Quick = true;
            engine.StartNewMatch(config);
            engine.StartNextHand();
            return engine;
        }

        [Test]
        public void ShortDeckContainsEachHighCardOnceAndDisallowsNil()
        {
            var engine = Quick(71);
            var cards = new HashSet<int>();
            foreach (var hand in engine.State.Hands)
            {
                Assert.AreEqual(7, hand.Count);
                foreach (var card in hand)
                {
                    Assert.GreaterOrEqual((int)card.Rank, 8);
                    Assert.IsTrue(cards.Add(card.Index));
                }
            }
            int seat = engine.State.CurrentTurnSeat;
            Assert.IsFalse(engine.PlaceBid(seat, 0).Success);
            Assert.IsFalse(engine.PlaceBid(seat, 8).Success);
            Assert.IsFalse(engine.PlaceBid(seat, 7).Success);
            Assert.IsTrue(engine.PlaceBid(seat, 6).Success);
            engine.PlaceBid(engine.State.CurrentTurnSeat, 1);
            Assert.IsFalse(engine.PlaceBid(engine.State.CurrentTurnSeat, 2).Success);
            Assert.IsTrue(engine.PlaceBid(engine.State.CurrentTurnSeat, 1).Success);
        }

        [Test]
        public void EqualMissedContractsEndInDraw()
        {
            var engine = Quick(1);
            int result = -1;
            engine.OnMatchCompleted += winner => result = winner;
            for (int i = 0; i < 4; ++i)
                engine.PlaceBid(engine.State.CurrentTurnSeat, i < 2 ? 3 : 4);
            for (int i = 0; i < 28; ++i)
            {
                int seat = engine.State.CurrentTurnSeat;
                engine.PlayCard(seat, engine.GetFirstLegalCard(seat), true);
            }
            Assert.AreEqual(MatchConfig.Draw, result);
            Assert.AreEqual(GamePhase.MatchComplete, engine.State.Phase);
            Assert.Throws<System.InvalidOperationException>(() => engine.StartNextHand());
        }

        [Test]
        public void BotsCompleteOneHandAcrossThousandSeeds()
        {
            int misses = Simulate(true);
            int baseline = Simulate(false);
            System.Console.WriteLine($"Missed contracts per 2000: Quick {misses}, Classic heuristic {baseline}");
            Assert.Less(misses, baseline);
        }

        private static int Simulate(bool quickBids)
        {
            int misses = 0;
            var bot = new SpadesBot();
            var view = new PlayerView();
            for (int seed = -500; seed < 500; seed++)
            {
                var engine = Quick(seed);
                var state = engine.State;
                for (int i = 0; i < 32; i++)
                {
                    int seat = state.CurrentTurnSeat;
                    state.FillPlayerView(seat, view);
                    MoveResult move;
                    if (i < 4)
                    {
                        int estimate = bot.ChooseBid(view, quickBids);
                        int bid = quickBids ? estimate : System.Math.Max(1,
                            System.Math.Min(estimate, MatchConfig.QuickBidLimit(view.PartnerBid)));
                        move = engine.PlaceBid(seat, bid);
                    }
                    else move = engine.PlayCard(seat, bot.ChooseCard(view, true), false);
                    if (!move.Success) Assert.Fail($"Seed {seed}, move {i}: {move.Message}");
                    if (state.Phase == GamePhase.TrickComplete) engine.ResolveCompletedTrick();
                }
                Assert.AreEqual(7, state.TrickNumber);
                Assert.AreEqual(1, state.HandHistory.Count);
                Assert.AreEqual(GamePhase.MatchComplete, state.Phase);
                if (!state.HandHistory[0].Team0.MadeContract) misses++;
                if (!state.HandHistory[0].Team1.MadeContract) misses++;
                int diff = state.TeamScores[0].Score - state.TeamScores[1].Score;
                Assert.AreEqual(diff == 0 ? MatchConfig.Draw : diff > 0 ? 0 : 1, state.WinningTeam);
            }
            return misses;
        }
    }
}
