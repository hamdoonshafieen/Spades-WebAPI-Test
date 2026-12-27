using UnityEngine;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class LeaderboardView
    {
        private readonly VisualElement _view;
        private readonly Label _bodyText, _statusText;
        private readonly Button _retryButton;
        private readonly SpadesApiClient _apiClient;
        private readonly Button[] _tabs = new Button[3];
        private readonly VisualElement[] _rows = new VisualElement[10];
        private static readonly string[] Modes = {null,"classic","quick"};
        private string _onlineMode;
        private int _request;

        public LeaderboardView(VisualElement view,SpadesApiClient api)
        {
            _view = view;
            _apiClient = api;
            _bodyText = view.Text("body");
            _statusText = view.Text("status");
            _retryButton = view.Click("retry",Refresh);
            view.Click("close",Hide);
            for(int i=0;i<3;i++)
            {
                string mode = Modes[i];
                _tabs[i] = view.Click("tab"+i,()=>
                {
                    if (_onlineMode==mode) return;
                    _onlineMode = mode;
                    Refresh();
                });
            }
            for(int i=0;i<_rows.Length;i++)
            {
                _rows[i] = view.Find("rank"+i);
                _rows[i].Text("player").enableRichText = false;
                _rows[i].Paint().Tint(i==0 ? Gold : i==1 ? Mist : i==2 ? new Color32(255,167,116,255) : Ink);
            }
        }

        public void ShowOnline(bool quick) => Open(quick ? "quick" : "classic");
        public void Show() => Open(null);
        private void Open(string mode)
        {
            _onlineMode = mode;
            _view.Open();
            Refresh();
        }
        public void Hide()
        {
            ++_request;
            _view.Visible(false);
        }

        private void Layout(int count)
        {
            _bodyText.Visible(count==0);
            _view.Find("columns").Visible(count>0);
            for(int i=0;i<_rows.Length;i++) _rows[i].Visible(i<count);
        }

        private void Refresh()
        {
            for(int i=0;i<_tabs.Length;i++) _tabs[i].Select(Modes[i]==_onlineMode);
            Layout(0);
            if (_apiClient == null || !_apiClient.IsConfigured)
            {
                _bodyText.text = "Rankings are unavailable on this build.";
                _statusText.text = "Offline / Not configured";
                _retryButton.Visible(false);
                return;
            }

            _statusText.text = "Loading...";
            _bodyText.text = "";
            _retryButton.Visible(false);

            int request = ++_request;
            _apiClient.FetchLeaderboard(
                entries =>
                {
                    if (request != _request) return;
                    Layout(Mathf.Min(entries.Length, _rows.Length));
                    _statusText.text = _onlineMode == null ? "CLASSIC   /   SELF-REPORTED" : "ONLINE   /   " + _onlineMode.ToUpperInvariant();
                    if (entries.Length == 0)
                    {
                        _bodyText.text = "No matches yet.\nFinish a game to claim first place!";
                        return;
                    }

                    Bind(entries);
                },
                err =>
                {
                    if (request != _request) return;
                    _statusText.text = "Request failed";
                    _bodyText.text = err;
                    _retryButton.Visible(true);
                }, _onlineMode);
        }
        private static int PortraitIndex(LeaderboardEntryDto entry)
        {
            if (entry.avatarId > 0 && entry.avatarId <= 36)
                return entry.avatarId - 1;

            // Stable across devices and rank changes without touching Unity's gameplay RNG.
            uint hash = 2166136261u;
            foreach (char c in entry.playerName ?? string.Empty)
                hash = unchecked((hash ^ c) * 16777619u);
            return (int)(hash % 36);
        }

        private void Bind(LeaderboardEntryDto[] entries)
        {
            for(int i=0;i<Mathf.Min(entries.Length,_rows.Length);i++)
            {
                var row = _rows[i];
                var entry = entries[i];
                row.Find("avatar").Portrait(PortraitIndex(entry));
                row.Text("player").text = entry.playerName;
                row.Text("wins").text = entry.wins.ToString();
                row.Text("games").text = entry.matchesPlayed.ToString();
                row.Text("best").text = entry.bestScore.ToString();
                Reveal(row,i*.045f);
            }
        }
    }
}
