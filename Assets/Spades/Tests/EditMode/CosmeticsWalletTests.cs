using System;
using System.IO;
using NUnit.Framework;
using Spades.Core;
using static Spades.Core.CosmeticKind;

namespace Spades.Tests
{
    public sealed class CosmeticsWalletTests
    {
        private int[] _prices;
        private WalletSave _saved;
        private int _writes;
        private CosmeticsWallet _wallet;

        [SetUp]
        public void StartWithFreeItems()
        {
            _prices = new[] { 0, 150, 250, 400, 600, 850, 1100, 1500, 2000 };
            _writes = 0;
            _saved = WalletSave.Starter;
            _wallet = new CosmeticsWallet(_saved, _prices, Persist);
        }

        private void Persist(WalletSave save)
        {
            _saved = save;
            _writes++;
        }

        [TestCase(Table, 2, 300)]
        [TestCase(Deck, 1, 150)]
        public void QuoteMatchesChargeAndReequippingIsFree(CosmeticKind kind, int id, int cost)
        {
            Assert.AreEqual(300, _wallet.Balance);
            Assert.AreEqual(OfferState.Equipped, _wallet.Quote(kind, 0).State);
            var offer = _wallet.Quote(kind, id);
            Assert.AreEqual(OfferState.Available, offer.State);
            Assert.AreEqual(cost, offer.Price);
            Assert.AreEqual(0, _writes);

            Assert.IsTrue(_wallet.TryEquip(kind, id));
            Assert.IsFalse(_wallet.TryEquip(kind, id));
            Assert.AreEqual(1, _writes);
            Assert.AreEqual(offer.BalanceAfter, _saved.chips);

            var reloaded = new CosmeticsWallet(_saved, _prices, Persist);
            Assert.IsTrue(reloaded.TryEquip(kind, 0));
            Assert.AreEqual(OfferState.Owned, reloaded.Quote(kind, id).State);
            Assert.IsTrue(reloaded.TryEquip(kind, id));
            Assert.AreEqual(300 - cost, reloaded.Balance);
        }

        [Test]
        public void PurchaseRechecksAffordabilityAfterAnotherItemWasBought()
        {
            Assert.IsTrue(_wallet.Quote(Table, 1).CanEquip);
            Assert.IsTrue(_wallet.TryEquip(Deck, 1));
            Assert.AreEqual(OfferState.InsufficientFunds, _wallet.Quote(Table, 1).State);
            Assert.IsFalse(_wallet.TryEquip(Table, 1));
            Assert.AreEqual(1, _writes);
            Assert.AreEqual(150, _wallet.Balance);

            _wallet.AwardSolo(true, 0);
            Assert.IsTrue(_wallet.TryEquip(Table, 1));
            Assert.AreEqual(0, _wallet.Balance);
            Assert.AreEqual(1, _wallet.EquippedTable);
            Assert.AreEqual(1, _wallet.EquippedDeck);
        }

        [Test]
        public void MigrationKeepsSpentBalanceAndRewardHistory()
        {
            var legacy = new WalletSave { chips = 0, owned = 5, equipped = 2, lastOnlineMatch = "paid" };
            var wallet = new CosmeticsWallet(WalletSave.FromTables(legacy), _prices, Persist);
            Assert.AreEqual(OfferState.Equipped, wallet.Quote(Deck, 0).State);
            Assert.AreEqual(2, wallet.EquippedTable);
            Assert.IsTrue(wallet.Quote(Table, 0).IsOwned);
            Assert.AreEqual(0, wallet.AwardOnline(true, 0, "paid"));
            Assert.AreEqual(0, wallet.Balance);
            Assert.AreEqual(0, _writes);
        }

        [TestCase(true, 0, 50)]
        [TestCase(true, 1, 25)]
        [TestCase(true, MatchConfig.Draw, 25)]
        [TestCase(false, 0, 200)]
        [TestCase(false, 1, 100)]
        public void DuplicateResultsStayRejectedAfterSoloPlayAndReload(bool quick, int winner, int reward)
        {
            Assert.AreEqual(reward, _wallet.AwardOnline(quick, winner, "first"));
            Assert.AreEqual(reward, _wallet.AwardSolo(quick, winner));
            var reloaded = new CosmeticsWallet(_saved, _prices, Persist);
            Assert.AreEqual(0, reloaded.AwardOnline(quick, winner, "first"));
            Assert.AreEqual(reward, reloaded.AwardOnline(quick, winner, "rematch"));
            Assert.AreEqual(300 + 3 * reward, reloaded.Balance);
            Assert.AreEqual(3, _writes);
        }

        [Test]
        public void MissingMatchIdsAndUnfinishedResultsCannotPay()
        {
            Assert.AreEqual(0, _wallet.AwardOnline(true, 0, null));
            Assert.AreEqual(0, _wallet.AwardOnline(true, 0, "  "));
            Assert.AreEqual(0, _wallet.AwardOnline(false, -1, "unfinished"));
            Assert.AreEqual(0, _wallet.AwardSolo(true, -1));
            Assert.AreEqual(0, _writes);
        }

        [Test]
        public void FailedWriteLeavesPurchaseAndRewardRetryable()
        {
            bool offline = true;
            var wallet = new CosmeticsWallet(_saved, _prices, save =>
            {
                if (offline) throw new IOException();
                Persist(save);
            });
            Assert.Throws<IOException>(() => wallet.TryEquip(Deck, 1));
            Assert.Throws<IOException>(() => wallet.AwardOnline(true, 0, "retry"));
            Assert.AreEqual(300, wallet.Balance);
            Assert.IsFalse(wallet.Quote(Deck, 1).IsOwned);
            offline = false;
            Assert.AreEqual(50, wallet.AwardOnline(true, 0, "retry"));
            Assert.IsTrue(wallet.TryEquip(Deck, 1));
            Assert.AreEqual(200, wallet.Balance);
        }

        [Test]
        public void InvalidPricesAndIdsNeverReachPersistence()
        {
            _prices[1] = -1;
            Assert.Throws<ArgumentException>(() => new CosmeticsWallet(_saved, _prices, Persist));
            Assert.AreEqual(150, _wallet.Quote(Deck, 1).Price);
            Assert.Throws<ArgumentOutOfRangeException>(() => _wallet.TryEquip(Table, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => _wallet.TryEquip(Deck, CosmeticsWallet.DeckCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => _wallet.TryEquip((CosmeticKind)99, 0));
            Assert.AreEqual(0, _writes);
        }

        [Test]
        public void InvalidSelectionsCannotOverwriteSavedProgress()
        {
            _saved.equippedDeck = 2;
            Assert.Throws<ArgumentException>(() => new CosmeticsWallet(_saved, _prices, Persist));
            Assert.AreEqual(0, _writes);
        }
    }
}
