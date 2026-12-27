using NUnit.Framework;
using Spades.Core;

namespace Spades.Tests
{
    public sealed class OnlineSnapshotTests
    {
        [TestCase(6, 1, false, SnapshotChange.Stale)]
        [TestCase(7, 1, false, SnapshotChange.Refresh)]
        [TestCase(7, 1, true, SnapshotChange.RestoreTable)]
        [TestCase(8, 1, false, SnapshotChange.Move)]
        [TestCase(8, 2, false, SnapshotChange.RestoreTable)]
        [TestCase(10, 1, false, SnapshotChange.RestoreTable)]
        public void OnlyConsecutiveMovesAnimate(int version, int hand, bool reconnecting, SnapshotChange expected)
        {
            var old = new OnlineSnapshot { room = "room", match = "one", version = 7, handNumber = 1 };
            var next = new OnlineSnapshot { room = "room", match = "one", version = version, handNumber = hand };
            Assert.AreEqual(expected, next.ChangeFrom(old, reconnecting));
        }

        [Test]
        public void LobbyAndRematchEventsAreNotCardPlays()
        {
            var lobby = new OnlineSnapshot { phase = "lobby" };
            var first = new OnlineSnapshot { match = "one", phase = "bid", version = 1 };
            var again = new OnlineSnapshot { match = "two", phase = "bid", version = 2 };
            Assert.AreEqual(SnapshotChange.Lobby, lobby.ChangeFrom(null, false));
            Assert.AreEqual(SnapshotChange.NewMatch, first.ChangeFrom(lobby, false));
            Assert.AreEqual(SnapshotChange.NewMatch, again.ChangeFrom(first, false));
            Assert.AreEqual(SnapshotChange.NewMatch, again.ChangeFrom(null, true));
        }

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
