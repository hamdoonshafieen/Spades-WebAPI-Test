using System;
using NUnit.Framework;
using Spades.Core;

namespace Spades.Tests.EditMode
{
    [TestFixture]
    public class HostAuthoritativeRoomTests
    {
        [Test]
        public void EmptyIdentityCannotDisconnectOrClaimABot()
        {
            var room = new HostAuthoritativeRoom("ABCD12");
            Assert.IsFalse(room.MarkDisconnected(""));
            Assert.IsFalse(room.RejoinPlayer("", out _));
            Assert.AreEqual(0, room.HumanCount);
        }

        [Test]
        public void Room_JoinsHumans_FillsEmptyWithBots_AndHandlesDisconnectRejoin()
        {
            var room = new HostAuthoritativeRoom("ABCD12");
            Assert.AreEqual("ABCD12", room.RoomCode);
            Assert.AreEqual(0, room.HumanCount);

            Assert.IsTrue(room.TryJoinPlayer("p1", "Hamdoon", out int seat1));
            Assert.IsTrue(room.TryJoinPlayer("p2", "Guest", out int seat2));
            Assert.AreEqual(0, seat1);
            Assert.AreEqual(1, seat2);
            Assert.AreEqual(2, room.HumanCount);
            Assert.IsTrue(room.IsBotControlled(2));
            Assert.IsTrue(room.IsBotControlled(3));

            Assert.IsTrue(room.MarkDisconnected("p2"));
            Assert.IsTrue(room.IsBotControlled(seat2));

            Assert.IsTrue(room.RejoinPlayer("p2", out int rejoinedSeat));
            Assert.AreEqual(seat2, rejoinedSeat);
            Assert.IsFalse(room.IsBotControlled(seat2));
        }

        [Test]
        public void Room_PreventsUnauthorizedMoveAndPrivateHandPeeking()
        {
            var room = new HostAuthoritativeRoom("XYZ789");
            room.TryJoinPlayer("p1", "Host", out int seat1);
            room.TryJoinPlayer("p2", "Peer", out int seat2);
            room.Engine.StartNewMatch(MatchConfig.Default(99));
            room.Engine.StartNextHand();

            var view = new PlayerView();
            Assert.Throws<UnauthorizedAccessException>(() => room.GetPrivateView("p1", seat2, view));
            Assert.DoesNotThrow(() => room.GetPrivateView("p1", seat1, view));
            Assert.AreEqual(13, view.Hand.Count);

            var badMove = room.SubmitBid("p1", seat2, 3);
            Assert.IsFalse(badMove.Success);
            Assert.AreEqual(MoveError.InvalidSeat, badMove.Error);
        }
    }
}
