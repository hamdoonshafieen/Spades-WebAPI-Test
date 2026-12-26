using System.Collections.Generic;
using NUnit.Framework;
using Spades.Core;

namespace Spades.Tests.EditMode
{
    [TestFixture]
    public class SpadesRulesTests
    {
        [Test]
        public void Lead_BeforeSpadesBroken_RejectsSpadeWhenNonSpadeAvailable()
        {
            var hand = new List<Card>
            {
                new Card(Suit.Spades, Rank.Ace),
                new Card(Suit.Hearts, Rank.Two)
            };
            var trick = new List<PlayedCard>();

            Assert.AreEqual(MoveError.SpadesNotBroken, SpadesRules.ValidatePlay(hand, new Card(Suit.Spades, Rank.Ace), trick, false));
            Assert.AreEqual(MoveError.None, SpadesRules.ValidatePlay(hand, new Card(Suit.Hearts, Rank.Two), trick, false));
        }

        [Test]
        public void Lead_BeforeSpadesBroken_AllowsSpadeWhenOnlySpadesHeld()
        {
            var hand = new List<Card>
            {
                new Card(Suit.Spades, Rank.Three),
                new Card(Suit.Spades, Rank.King)
            };
            var trick = new List<PlayedCard>();

            Assert.IsTrue(SpadesRules.IsLegalPlay(hand, new Card(Suit.Spades, Rank.Three), trick, false));
        }

        [Test]
        public void Lead_AfterSpadesBroken_AllowsSpade()
        {
            var hand = new List<Card>
            {
                new Card(Suit.Spades, Rank.Two),
                new Card(Suit.Clubs, Rank.Ace)
            };
            var trick = new List<PlayedCard>();

            Assert.IsTrue(SpadesRules.IsLegalPlay(hand, new Card(Suit.Spades, Rank.Two), trick, true));
        }

        [Test]
        public void Follow_MustFollowSuitWhenAvailable()
        {
            var hand = new List<Card>
            {
                new Card(Suit.Hearts, Rank.Five),
                new Card(Suit.Spades, Rank.Ace),
                new Card(Suit.Clubs, Rank.Ten)
            };
            var trick = new List<PlayedCard>
            {
                new PlayedCard(0, new Card(Suit.Hearts, Rank.King))
            };

            Assert.AreEqual(MoveError.None, SpadesRules.ValidatePlay(hand, new Card(Suit.Hearts, Rank.Five), trick, false));
            Assert.AreEqual(MoveError.MustFollowSuit, SpadesRules.ValidatePlay(hand, new Card(Suit.Spades, Rank.Ace), trick, false));
            Assert.AreEqual(MoveError.MustFollowSuit, SpadesRules.ValidatePlay(hand, new Card(Suit.Clubs, Rank.Ten), trick, false));
        }

        [Test]
        public void Follow_CanDiscardOrTrumpWhenVoidInLeadSuit()
        {
            var hand = new List<Card>
            {
                new Card(Suit.Spades, Rank.Two),
                new Card(Suit.Diamonds, Rank.Nine)
            };
            var trick = new List<PlayedCard>
            {
                new PlayedCard(0, new Card(Suit.Hearts, Rank.Ace))
            };

            Assert.IsTrue(SpadesRules.IsLegalPlay(hand, new Card(Suit.Spades, Rank.Two), trick, false));
            Assert.IsTrue(SpadesRules.IsLegalPlay(hand, new Card(Suit.Diamonds, Rank.Nine), trick, false));
        }

        [Test]
        public void ValidatePlay_RejectsCardNotInHand()
        {
            var hand = new List<Card> { new Card(Suit.Clubs, Rank.Two) };
            var trick = new List<PlayedCard>();

            Assert.AreEqual(MoveError.CardNotInHand, SpadesRules.ValidatePlay(hand, new Card(Suit.Clubs, Rank.Three), trick, true));
        }

        [Test]
        public void TrickWinner_HighestLeadSuitWinsWithoutTrump()
        {
            var trick = new List<PlayedCard>
            {
                new PlayedCard(0, new Card(Suit.Hearts, Rank.Ten)),
                new PlayedCard(1, new Card(Suit.Clubs, Rank.Ace)),
                new PlayedCard(2, new Card(Suit.Hearts, Rank.King)),
                new PlayedCard(3, new Card(Suit.Diamonds, Rank.Ace))
            };

            Assert.AreEqual(2, SpadesRules.GetTrickWinnerSeat(trick));
        }

        [Test]
        public void TrickWinner_SpadeBeatsHigherLeadSuit()
        {
            var trick = new List<PlayedCard>
            {
                new PlayedCard(0, new Card(Suit.Hearts, Rank.Ace)),
                new PlayedCard(1, new Card(Suit.Spades, Rank.Two)),
                new PlayedCard(2, new Card(Suit.Hearts, Rank.King)),
                new PlayedCard(3, new Card(Suit.Diamonds, Rank.Ace))
            };

            Assert.AreEqual(1, SpadesRules.GetTrickWinnerSeat(trick));
        }

        [Test]
        public void TrickWinner_HighestSpadeWinsAmongMultipleTrumps()
        {
            var trick = new List<PlayedCard>
            {
                new PlayedCard(0, new Card(Suit.Clubs, Rank.Ace)),
                new PlayedCard(1, new Card(Suit.Spades, Rank.Four)),
                new PlayedCard(2, new Card(Suit.Spades, Rank.Jack)),
                new PlayedCard(3, new Card(Suit.Spades, Rank.Seven))
            };

            Assert.AreEqual(2, SpadesRules.GetTrickWinnerSeat(trick));
        }
    }
}
