using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class DeckPreview
    {
        private readonly VisualElement _view, _stage, _shine, _celebrate;
        private readonly VisualElement[] _cards = new VisualElement[5];
        private readonly CardSkinCatalog _catalog;
        private readonly CosmeticsWallet _wallet;
        private readonly TableInlay _felt;
        private readonly SpadesAudio _audio;
        private readonly Button _buy;
        private readonly PurchaseDialog _purchase;
        private readonly Card[] _samples = {
            new Card(Suit.Clubs,Rank.Jack), new Card(Suit.Hearts,Rank.Queen),
            new Card(Suit.Spades,Rank.Ace), new Card(Suit.Diamonds,Rank.King), new Card(Suit.Spades,Rank.Ten)
        };
        private CardSkinDefinition _deck;
        private int _focus;
        private bool _back, _busy;
        private Vector2 _down;

        public DeckPreview(VisualElement shop, CardSkinCatalog catalog, CosmeticsWallet wallet, SpadesAudio audio,
            PurchaseDialog purchase)
        {
            _catalog = catalog;
            _wallet = wallet;
            _audio = audio;
            _purchase = purchase;
            _view = shop.Find("deckPreview");
            _celebrate = shop.Find("celebrate");
            _stage = _view.Find("stage");
            _shine = _view.Find("shine");
            _felt = new TableInlay(_view.Find("feltPreview"));
            _view.Click("closePreview",()=>{ if (!_busy) _view.Visible(false); });
            _view.Click("previousDeck",()=>Open((_deck.Id+catalog.Decks.Length-1)%catalog.Decks.Length));
            _view.Click("nextDeck",()=>Open((_deck.Id+1)%catalog.Decks.Length));
            _view.Click("playDemo",Play);
            _buy = _view.Click("equipDeck",Equip);
            for (int i=0;i<5;i++) _cards[i] = _stage.Find("display"+i);
            _stage.RegisterCallback<PointerDownEvent>(e=>
            {
                if (_busy || !e.isPrimary) return;
                _down = e.position;
                _stage.CapturePointer(e.pointerId);
            });
            _stage.RegisterCallback<PointerUpEvent>(e=>
            {
                if (!_stage.HasPointerCapture(e.pointerId)) return;
                _stage.ReleasePointer(e.pointerId);
                if (_busy) return;
                float dx = e.position.x-_down.x;
                if (Mathf.Abs(dx)>48)
                {
                    _focus = (_focus+(dx<0 ? 1 : 4))%5;
                    _back = false;
                    Layout();
                    Reveal(_cards[2],0,.8f);
                    _audio.Play(SpadesSfx.CardDeal);
                }
                else Flip();
            });
        }

        internal static void Face(VisualElement face,CardSkinDefinition deck,Card sample)
        {
            face.EnableInClassList("dark",deck.Finish==DeckFinish.Foil);
            deck.Bind(face,face.Text("rank"),face.Find("pip"),sample);
        }

        public void Open(int id)
        {
            if (_busy) return;
            DOTween.Kill(_stage.Find("previewLight"));
            _deck = _catalog.Decks[id];
            _focus = 2;
            _back = true;
            _felt.SetSkin(_wallet.EquippedTable,true);
            _view.Text("deckName").text = _deck.Title;
            var rarity = _view.Text("rarity");
            rarity.text = _deck.Rarity.ToString().ToUpperInvariant();
            rarity.style.color = _deck.Accent;
            _view.Text("instruction").text = "Tap to flip   •   Swipe to inspect";
            _view.Open();
            _audio.Play(SpadesSfx.UiTap);
            UpdatePrice();
            Layout();
        }

        private void Layout()
        {
            for (int i=0;i<5;i++)
            {
                int n = i-2;
                var slot = _cards[i];
                var face = slot.Find("face");
                face.EnableInClassList("rightIndex",n>0);
                Face(face,_deck,_samples[(_focus+i+3)%5]);
                bool back = _back && i==2;
                face.Text("rank").Visible(!back);
                face.Find("pip").Visible(!back);
                if (back) face.style.backgroundImage = new StyleBackground(_deck.Back);
                slot.style.translate = new Translate(n*132,24*n*n-38);
                slot.style.rotate = new Rotate(Angle.Degrees(n*12));
                slot.style.scale = new Scale(Vector3.one);
            }
        }

        private void UpdatePrice()
        {
            var offer = _wallet.Quote(CosmeticKind.Deck, _deck.Id);
            _view.Text("balance").text = _wallet.Balance.ToString("N0");
            _view.Text("after").text = offer.State switch
            {
                OfferState.Equipped => "Playing with this deck",
                OfferState.Owned => "Switch decks for free",
                OfferState.InsufficientFunds => "Finish matches to earn more",
                _ => $"Balance after purchase: {offer.BalanceAfter:N0}"
            };
            PurchaseDialog.Render(_buy, offer);
        }

        private void Flip()
        {
            _busy = true;
            _audio.Play(SpadesSfx.CardDeal);
            bool switched = false;
            DOVirtual.Float(0,1,.32f,t=>
            {
                if (!switched && t>=.5f) { switched=true; _back=!_back; Layout(); }
                _cards[2].style.scale = new Scale(new Vector3(Mathf.Max(.02f,Mathf.Abs(Mathf.Cos(t*Mathf.PI))),1,1));
            }).SetEase(Ease.Linear).SetTarget(_view).OnComplete(()=>_busy=false);
        }

        private void Play()
        {
            if (_busy) return;
            _busy = true;
            _back = false;
            Layout();
            var card = _cards[2];
            var start = new Vector2(0,228);
            var delta = new Vector2(0,-266);
            var seq = DOTween.Sequence().SetTarget(_view);
            seq.Append(DOVirtual.Float(0,1,CardView.FlightDuration,t=>
            {
                var p = CardView.FlightPoint(start,delta,new Vector2(42,0),t);
                card.style.translate = new Translate(p.x,p.y);
                card.style.rotate = new Rotate(Angle.Degrees(12*Mathf.Sin(t*Mathf.PI)));
                card.style.scale = new Scale(Vector3.one*(1+.19f*Mathf.Sin(t*Mathf.PI)));
            }).SetEase(Ease.Linear));
            seq.AppendCallback(()=>{ _audio.Play(SpadesSfx.CardPlay); Reveal(card,0,.92f);
                TableEffects.PreviewLight(_stage.Find("previewLight"),_deck,false); });
            Shine(seq);
            seq.OnComplete(()=>_busy=false);
        }

        private void Shine(Sequence seq)
        {
            seq.AppendCallback(()=>_shine.Visible(true));
            seq.Append(DOVirtual.Float(-165,165,.32f,x=>_shine.style.translate=new Translate(x,-38)));
            seq.AppendCallback(()=>_shine.Visible(false));
        }

        private void Equip()
        {
            if (_busy) return;
            _purchase.Request(CosmeticKind.Deck, _deck.Id, _deck.Title, spent =>
            {
                UpdatePrice();
                if (spent > 0) Unlock(spent);
                else _audio.Play(SpadesSfx.UiTap);
            });
        }

        private void Unlock(int spent)
        {
            _busy = true;
            _celebrate.Visible(true);
            _view.Text("instruction").text = "UNLOCKING…";
            _back = true;
            Layout();
            var balance = _view.Text("balance");
            var seq = DOTween.Sequence().SetTarget(_view);
            seq.Append(DOVirtual.Int(_wallet.Balance + spent,_wallet.Balance,.5f,x=>balance.text=x.ToString("N0")));
            for (int i=0;i<3;i++)
            {
                var coin = _celebrate.Find("coin"+i);
                float dx = (i-1)*75;
                coin.style.opacity = 0;
                seq.Insert(i*.08f,DOVirtual.Float(0,1,.4f,t=>
                {
                    coin.style.opacity = Mathf.Sin(t*Mathf.PI);
                    coin.style.translate = new Translate(dx*Mathf.Sin(t*Mathf.PI),-510+460*t);
                }));
            }
            seq.InsertCallback(.34f,()=>_audio.PlayUnlock(_catalog.UnlockSound));
            seq.AppendCallback(()=>TableEffects.PreviewLight(_stage.Find("previewLight"),_deck,true));
            seq.Append(DOVirtual.Float(0,1,.36f,t=>
            {
                for (int i=0;i<5;i++)
                {
                    int n = i-2;
                    _cards[i].style.translate = new Translate(n*132*t,24*n*n*t-38);
                    _cards[i].style.rotate = new Rotate(Angle.Degrees(n*12*t));
                }
            }).SetEase(Ease.OutBack));
            Shine(seq);
            seq.AppendCallback(()=>
            {
                _view.Text("instruction").text = "DECK UNLOCKED   •   EQUIPPED";
                Reveal(_view.Text("instruction"));
                if (_deck.Rarity==DeckRarity.Legendary) _audio.Play(SpadesSfx.SpadesBroken,.5f);
            });
            seq.AppendInterval(.35f);
            seq.OnComplete(()=>{ _celebrate.Visible(false); _busy = false; });
        }
    }
}
