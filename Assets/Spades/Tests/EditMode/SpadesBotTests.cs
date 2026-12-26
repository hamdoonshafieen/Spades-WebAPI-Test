using NUnit.Framework;
using Spades.Core;

namespace Spades.Tests.EditMode
{
    [TestFixture]
    public class SpadesBotTests
    {
        [Test]
        public void Bot_NilBid_ChoosesHighestLosingCardToDuck()
        {
            var bot = new SpadesBot();
            var view = new PlayerView
            {
                Seat = 1,
                Phase = GamePhase.Playing,
                SpadesBroken = false
            };
            view.Bids[1] = 0; // Nil
            view.Bids[3] = 4;
            view.Hand.Add(new Card(Suit.Hearts, Rank.Two));
            view.Hand.Add(new Card(Suit.Hearts, Rank.Eight));
            view.Hand.Add(new Card(Suit.Hearts, Rank.King));
            view.CurrentTrick.Add(new PlayedCard(0, new Card(Suit.Hearts, Rank.Ten)));

            Card chosen = bot.ChooseCard(view);
            Assert.AreEqual(new Card(Suit.Hearts, Rank.Eight), chosen);
        }

        [Test]
        public void Bot_StrongHand_BidsHigherThanWeakHand()
        {
            var bot = new SpadesBot();

            var weak = new PlayerView { Seat = 0 };
            weak.Bids[2] = -1;
            weak.Hand.Add(new Card(Suit.Clubs, Rank.Two));
            weak.Hand.Add(new Card(Suit.Clubs, Rank.Four));
            weak.Hand.Add(new Card(Suit.Diamonds, Rank.Three));
            weak.Hand.Add(new Card(Suit.Hearts, Rank.Five));
            weak.Hand.Add(new Card(Suit.Spades, Rank.Two));

            var strong = new PlayerView { Seat = 0 };
            strong.Bids[2] = -1;
            strong.Hand.Add(new Card(Suit.Spades, Rank.Ace));
            strong.Hand.Add(new Card(Suit.Spades, Rank.King));
            strong.Hand.Add(new Card(Suit.Spades, Rank.Queen));
            strong.Hand.Add(new Card(Suit.Spades, Rank.Jack));
            strong.Hand.Add(new Card(Suit.Hearts, Rank.Ace));
            strong.Hand.Add(new Card(Suit.Clubs, Rank.Ace));

            Assert.Greater(bot.ChooseBid(strong), bot.ChooseBid(weak));
            Assert.AreEqual(0, bot.ChooseBid(weak));
        }
    }
}
