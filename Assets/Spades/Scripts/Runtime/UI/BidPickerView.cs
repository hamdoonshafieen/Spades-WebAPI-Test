using System;
using Spades.Core;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class BidPickerView
    {
        private readonly VisualElement _view;
        private readonly Button[] _buttons = new Button[14];
        private Action<int> _selected;

        public BidPickerView(VisualElement view)
        {
            _view = view;
            for (int i=0;i<_buttons.Length;i++)
            {
                int bid = i;
                _buttons[i] = view.Click("bid"+i,()=>_selected?.Invoke(bid));
            }
        }

        public void Show(bool quick,int partnerBid,Action<int> onBidSelected)
        {
            _selected = onBidSelected;
            int limit = quick ? MatchConfig.QuickBidLimit(partnerBid) : 13;
            string partner = partnerBid<0 ? "Reserve one for partner" : $"Partner bid {partnerBid}";
            _view.Text("hint").text = quick ? $"{partner} • 7 tricks" : "Bid how many you can win. Nil means zero.";
            _view.Find("bids").EnableInClassList("fast",quick);
            _view.Open();
            for(int i=0;i<_buttons.Length;i++)
            {
                bool visible = !quick || (i>0 && i<=limit);
                _buttons[i].Visible(visible);
                if (visible) Reveal(_buttons[i],i*.01f);
            }
        }

        public void Hide()
        {
            _selected = null;
            _view.Visible(false);
        }
    }
}
