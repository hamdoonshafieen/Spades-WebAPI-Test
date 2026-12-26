using NUnit.Framework;
using Spades.Core;

namespace Spades.Tests
{
    public sealed class OnlineSnapshotTests
    {
        [Test]
        public void EverySeatSeesOwnHandAtSouthAndPartnerAtNorth()
        {
            var state = new SpadesGameState();
            for (int seat = 0; seat < 4; seat++)
            {
                var data = new OnlineSnapshot {
                    phase = "play", seat = seat, turn = seat, handNumber = 1,
                    bids = new[] {1,2,3,4}, tricks = new[] {0,0,0,0},
                    hand = new[] {6,50}, scores = new[] {10,20}, bags = new[] {0,2},
                    trick = new[] { new OnlineSnapshot.Play {seat = seat ^ 2, card = 11} },
                    history = new OnlineSnapshot.Hand[0], winner = -1
                };
                data.Project(state);
                Assert.AreEqual(0,state.CurrentTurnSeat);
                Assert.AreEqual(2,state.CurrentTrick[0].Seat);
                Assert.AreEqual(seat + 1,state.Bids[0]);
                Assert.AreEqual(2,state.Hands[0].Count);
                Assert.AreEqual(data.scores[seat % 2],state.TeamScores[0].Score);
                for (int i=1;i<4;i++) Assert.IsEmpty(state.Hands[i]);
                data.winner = seat % 2;
                Assert.AreEqual(0,data.Winner);
                data.winner = MatchConfig.Draw;
                Assert.AreEqual(MatchConfig.Draw,data.Winner);
            }
        }
    }
}
