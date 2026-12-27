using DG.Tweening;
using Spades.Core;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class SeatBadgeView
    {
        public readonly VisualElement Root;
        private readonly Label _name, _bid, _emote;
        private Tween _delay;

        public SeatBadgeView(VisualElement root)
        {
            Root = root;
            _name = root.Text("name");
            _name.enableRichText = false;
            _bid = root.Text("bid");
            _emote = root.Text("emote");
        }

        public void ShowAvatar(int index) => Root.Find("avatar").Portrait(index);
        public void SetName(string value) => _name.text = value;
        public void SetBidAndTricks(int bid,int tricks)
        {
            bool nil = bid==SpadesConstants.NilBid;
            _bid.style.color = (UnityEngine.Color)(nil && tricks>0 ? Coral : bid>0 && tricks>=bid ? Mint : Gold);
            _bid.text = bid<0 ? "BID  –" : nil ? $"NIL  ·  {tricks}" : $"{tricks} / {bid}";
        }
        public void PopBid() => Reveal(_bid,0,1.25f);
        public void SetTurnActive(bool active)
        {
            if (active && !Root.ClassListContains("turn")) Reveal(Root);
            Root.EnableInClassList("turn",active);
        }
        public void ShowEmote(EmoteType emote)
        {
            _delay?.Kill();
            _emote.text = emote switch
            {
                EmoteType.GoodLuck => "GL!", EmoteType.NicePlay => "Nice!",
                EmoteType.Oops => "Oops!", EmoteType.WellPlayed => "GG!", _ => "..."
            };
            _emote.Visible(true);
            Reveal(_emote,0,.25f);
            _delay = DOVirtual.DelayedCall(1.6f,()=>_emote.Visible(false)).SetTarget(Root);
        }
        public void Reset()
        {
            _delay?.Kill();
            _emote.Visible(false);
            SetTurnActive(false);
        }
    }
}
