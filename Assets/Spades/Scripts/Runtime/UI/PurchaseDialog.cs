using System;
using Spades.Core;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    // Both collection tabs use the same confirmation and button states.
    internal sealed class PurchaseDialog
    {
        private readonly VisualElement _view;
        private readonly CosmeticsWallet _wallet;
        private readonly Action _refresh;
        private Action _pending;

        public PurchaseDialog(VisualElement view, CosmeticsWallet wallet, Action refresh)
        {
            _view = view;
            _wallet = wallet;
            _refresh = refresh;
            view.Click("cancel", () => Resolve(false));
            view.Click("confirm", () => Resolve(true));
        }

        public static void Render(Button button, CosmeticOffer offer)
        {
            button.SetEnabled(offer.CanEquip);
            button.Q(className: "chip").Visible(!offer.IsOwned);
            button.Text("caption").text = offer.State switch
            {
                OfferState.Equipped => "EQUIPPED",
                OfferState.Owned => "EQUIP",
                OfferState.InsufficientFunds => $"{-offer.BalanceAfter:N0} MORE NEEDED",
                _ => $"{offer.Price:N0}   •   BUY & EQUIP"
            };
        }

        public void Request(CosmeticKind kind, int id, string title, Action<int> onEquipped)
        {
            if (_pending != null) return;
            var offer = _wallet.Quote(kind, id);
            if (!offer.CanEquip) return;

            void Apply()
            {
                int before = _wallet.Balance;
                if (!_wallet.TryEquip(kind, id)) return;
                _refresh();
                onEquipped(before - _wallet.Balance);
            }

            if (offer.IsOwned)
            {
                Apply();
                return;
            }

            _pending = Apply;
            _view.Text("purchaseTitle").text = $"Unlock {title}?";
            _view.Text("cost").text = offer.Price.ToString("N0");
            _view.Text("remaining").text = $"Balance after purchase: {offer.BalanceAfter:N0}";
            _view.Open();
        }

        private void Resolve(bool accepted)
        {
            var pending = _pending;
            _pending = null;
            _view.Visible(false);
            if (accepted) pending?.Invoke();
        }
    }
}
