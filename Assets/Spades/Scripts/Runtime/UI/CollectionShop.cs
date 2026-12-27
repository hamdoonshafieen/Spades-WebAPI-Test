using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class CollectionShop
    {
        private readonly CosmeticsWallet _wallet;
        private readonly CardSkinCatalog _catalog;
        private readonly TableInlay _preview;
        private readonly SpadesAudio _audio;
        private readonly TableEffects _effects;
        private readonly Button _action, _tables, _decks;
        private readonly Label _menu, _balance, _hint, _progress;
        private readonly VisualElement _overlay, _icon, _tableGrid, _deckGrid;
        private readonly Button[] _tiles = new Button[CosmeticsWallet.TableCount];
        private readonly Button[] _deckTiles = new Button[CosmeticsWallet.DeckCount];
        private readonly DeckPreview _detail;
        private int _selected;
        private bool _showDecks;
        private readonly PurchaseDialog _purchase;

        public CollectionShop(VisualElement home, VisualElement shop, CosmeticsWallet wallet, SpadesAudio audio,
            CardSkinCatalog catalog, TableEffects effects)
        {
            _overlay = shop;
            _wallet = wallet;
            _audio = audio;
            _effects = effects;
            _catalog = catalog;
            _preview = new TableInlay(home.Find("sample"));
            _icon = home.Find("deckIcon");
            home.Click("wallet",Open);
            home.Click("tables",Open);
            _menu = home.Text("balance");
            _balance = shop.Text("balance");
            _hint = shop.Text("hint");
            _progress = shop.Text("progress");
            _tableGrid = shop.Find("tablesGrid");
            _deckGrid = shop.Find("decksGrid");
            _tables = shop.Click("tableTab",()=>Tab(false));
            _decks = shop.Click("deckTab",()=>Tab(true));
            _purchase = new PurchaseDialog(shop.Find("purchase"), wallet, RefreshAfterEquip);
            shop.Click("back",()=>{ audio.Play(SpadesSfx.UiTap); shop.Visible(false); });
            _action = shop.Click("buy",Purchase);
            _detail = new DeckPreview(shop, catalog, wallet, audio, _purchase);
            for (int i=0;i<_tiles.Length;i++)
            {
                int id = i;
                var tile = _tiles[i] = shop.Click("skin"+i,()=>Select(id));
                new TableInlay(tile.Find("sample")).SetSkin(i,true);
            }
            for (int i=0;i<_deckTiles.Length;i++)
            {
                int id = i;
                var deck = catalog.Decks[id];
                var tile = _deckTiles[id] = _deckGrid.Find("deck"+id).Click("choose",()=>_detail.Open(id));
                tile.Text("deckName").text = deck.Title;
                tile.Find("backArt").style.backgroundImage = new StyleBackground(deck.Back);
                DeckPreview.Face(tile.Find("ace"),deck,new Card(Suit.Spades,Rank.Ace));
                DeckPreview.Face(tile.Find("queen"),deck,new Card(Suit.Hearts,Rank.Queen));
            }
        }

        private void Open()
        {
            _effects.Clear();
            _overlay.Open();
            _selected = _wallet.EquippedTable;
            Tab(_showDecks);
        }

        private void Tab(bool decks)
        {
            _audio.Play(SpadesSfx.UiTap);
            _showDecks = decks;
            _decks.Select(decks);
            _tables.Select(!decks);
            _tableGrid.Visible(!decks);
            _deckGrid.Visible(decks);
            _action.Visible(!decks);
            RefreshGrid();
            Reveal(decks ? _deckGrid : _tableGrid,0,.96f);
        }

        private void Select(int id)
        {
            _audio.Play(SpadesSfx.UiTap);
            _selected = id;
            RefreshGrid();
        }

        private void RefreshGrid()
        {
            _balance.text = _wallet.Balance.ToString("N0");
            var kind = _showDecks ? CosmeticKind.Deck : CosmeticKind.Table;
            var tiles = _showDecks ? _deckTiles : _tiles;
            int count = 0;
            for (int i = 0; i < tiles.Length; i++)
            {
                var offer = _wallet.Quote(kind, i);
                if (offer.IsOwned) count++;
                RenderTile(tiles[i], i, offer);
            }
            _progress.text = $"{count} / {tiles.Length} COLLECTED";
            if (_showDecks)
            {
                _hint.text = "Tap a deck to preview both sides";
                return;
            }

            var selected = _wallet.Quote(CosmeticKind.Table, _selected);
            PurchaseDialog.Render(_action, selected);
            var table = CosmeticsWallet.Table(_selected);
            _hint.text = selected.State switch
            {
                OfferState.Owned => $"Switch to {table.Name} for free",
                OfferState.Available => $"Unlock {table.Name}   •   Balance after purchase: {selected.BalanceAfter:N0}",
                _ => "Quick +25   •   Classic +100   •   Wins pay double"
            };
        }

        private void RenderTile(Button tile, int id, CosmeticOffer offer)
        {
            bool active = offer.State == OfferState.Equipped;
            Color32 tint = id == _selected ? Gold : Ink;
            if (_showDecks) tint = active ? Mint : (Color32)_catalog.Decks[id].Accent;
            tile.Paint().Tint(tint);
            tile.Q(className: "chip").Visible(!offer.IsOwned);
            var label = tile.Text("price");
            label.text = active ? "EQUIPPED" : offer.IsOwned ? "OWNED" : offer.Price.ToString("N0");
            label.style.color = (Color)(offer.IsOwned ? Mint : Gold);
        }

        private void Purchase()
        {
            int id = _selected;
            _purchase.Request(CosmeticKind.Table, id, CosmeticsWallet.Table(id).Name, _ =>
            {
                _audio.Play(SpadesSfx.UiTap);
                Reveal(_tiles[id]);
            });
        }

        private void RefreshAfterEquip()
        {
            RefreshMenu();
            RefreshGrid();
        }

        public void RefreshMenu()
        {
            _menu.text = _wallet.Balance.ToString("N0");
            _preview.SetSkin(_wallet.EquippedTable, true);
            _icon.style.backgroundImage = new StyleBackground(_catalog.Decks[_wallet.EquippedDeck].Back);
        }
    }
}
