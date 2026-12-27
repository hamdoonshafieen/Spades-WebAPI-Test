using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class TableShop
    {
        private const string Key = "Spades.TableWallet.v1";
        private readonly TableWallet _wallet;
        private readonly TableInlay _table, _preview;
        private readonly SpadesAudio _audio;
        private readonly Button _action;
        private readonly Label _menu, _balance, _caption, _hint;
        private readonly VisualElement _overlay;
        private readonly Label[] _prices = new Label[TableWallet.Count];
        private readonly Button[] _tiles = new Button[TableWallet.Count];
        private int _selected;

        public TableShop(VisualElement home, VisualElement shop, TableInlay table, SpadesAudio audio)
        {
            _overlay = shop;
            _table = table;
            _audio = audio;
            _wallet = PlayerPrefs.HasKey(Key)
                ? JsonUtility.FromJson<TableWallet>(PlayerPrefs.GetString(Key)) : new TableWallet();
            if (_wallet == null || !_wallet.Owns(0) || !_wallet.Owns(_wallet.equipped) || _wallet.chips < 0)
                throw new System.InvalidOperationException("Invalid saved table wallet.");

            _preview = new TableInlay(home.Find("sample"));
            home.Click("wallet",Open);
            home.Click("tables",Open);
            _menu = home.Text("balance");
            _balance = shop.Text("balance");
            _hint = shop.Text("hint");
            _caption = shop.Find("buy").Text("caption");
            shop.Click("back",()=>{ audio.Play(SpadesSfx.UiTap); shop.Visible(false); });
            _action = shop.Click("buy",Purchase);
            for (int i=0;i<TableWallet.Count;i++)
            {
                int id = i;
                var tile = _tiles[i] = shop.Click("skin"+i,()=>Select(id));
                _prices[i] = tile.Text("price");
                new TableInlay(tile.Find("sample")).SetSkin(i,true);
            }
            RefreshMenu();
        }

        private void Open()
        {
            _overlay.Open();
            Select(_wallet.equipped);
        }

        private void Select(int id)
        {
            _audio.Play(SpadesSfx.UiTap);
            _selected = id;
            _balance.text = _wallet.chips.ToString("N0");
            for(int i=0;i<_tiles.Length;i++)
            {
                _tiles[i].Paint().Tint(i==id ? Gold : Ink);
                _tiles[i].Q(className:"chip").Visible(!_wallet.Owns(i));
                _prices[i].text = i==_wallet.equipped ? "EQUIPPED" :
                    _wallet.Owns(i) ? "OWNED" : TableWallet.Price(i).ToString("N0");
                _prices[i].style.color = (UnityEngine.Color)(_wallet.Owns(i) ? Mint : Gold);
            }
            bool owned = _wallet.Owns(id);
            int cost = TableWallet.Price(id);
            bool shortfall = !owned && cost > _wallet.chips;
            _action.SetEnabled(!shortfall && id != _wallet.equipped);
            _action.Q(className:"chip").Visible(!owned);
            _caption.text = id == _wallet.equipped ? "EQUIPPED" : owned ? "EQUIP" :
                shortfall ? $"{cost-_wallet.chips:N0} MORE NEEDED" : $"{cost:N0}   •   BUY & EQUIP";
            _hint.text = shortfall || id == _wallet.equipped
                ? "Quick +25   •   Classic +100   •   Wins pay double"
                : owned ? $"Switch to {TableWallet.Name(id)} for free" :
                    $"Unlock {TableWallet.Name(id)}   •   Balance after purchase: {_wallet.chips-cost:N0}";
        }

        private void Purchase()
        {
            if (!_wallet.Equip(_selected)) return;
            Save();
            Select(_selected);
            Reveal(_tiles[_selected]);
        }

        public int Award(bool quick,int winner,string onlineMatch = null)
        {
            if (_wallet.Complete(quick,winner,onlineMatch)) Save();
            return TableWallet.Reward(quick,winner);
        }

        private void Save()
        {
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(_wallet));
            PlayerPrefs.Save();
            RefreshMenu();
        }

        private void RefreshMenu()
        {
            _menu.text = _wallet.chips.ToString("N0");
            _preview.SetSkin(_wallet.equipped,true);
            _table.SetSkin(_wallet.equipped);
        }
    }
}
