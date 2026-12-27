using NUnit.Framework;
using Spades.Core;

namespace Spades.Tests
{
    public sealed class TableWalletTests
    {
        [Test]
        public void StarterBalanceAndOwnership()
        {
            var wallet = new TableWallet();
            Assert.AreEqual(9, TableWallet.Count);
            Assert.IsTrue(wallet.Owns(0));
            Assert.IsFalse(wallet.Equip(-1));
            Assert.IsFalse(wallet.Equip(TableWallet.Count));
            Assert.IsFalse(wallet.Equip(3));
            Assert.AreEqual(300, wallet.chips);
            Assert.IsTrue(wallet.Equip(2));
            Assert.AreEqual(0, wallet.chips);
            Assert.IsFalse(wallet.Equip(2));
            Assert.IsTrue(wallet.Equip(0));
            Assert.IsTrue(wallet.Equip(2));
            Assert.AreEqual(0, wallet.chips);
        }

        [TestCase(true, 0, 50)]
        [TestCase(true, 1, 25)]
        [TestCase(true, MatchConfig.Draw, 25)]
        [TestCase(false, 0, 200)]
        [TestCase(false, 1, 100)]
        public void PayCompletedMatchesOnce(bool quick, int winner, int reward)
        {
            var wallet = new TableWallet();
            Assert.IsFalse(wallet.Complete(quick, -1));
            Assert.IsTrue(wallet.Complete(quick, winner));
            Assert.IsTrue(wallet.Complete(quick, winner, "first"));
            Assert.IsFalse(wallet.Complete(quick, winner, "first"));
            Assert.IsTrue(wallet.Complete(quick, winner, "rematch"));
            Assert.AreEqual(300 + reward * 3, wallet.chips);
        }
    }
}
