using static Spades.Runtime.MatchUI;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>
    /// Top-10 leaderboard modal backed by <see cref="SpadesApiClient"/> with loading and retry states.
    /// </summary>
    public sealed class LeaderboardView : MonoBehaviour
    {
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Text _bodyText;
        [SerializeField] private Text _statusText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private SpadesApiClient _apiClient;

        internal Texture2D PortraitAtlas { private get; set; }
        private LeaderboardTable _table;
        private RectTransform _cup;
        private Text _title;
        private string _onlineMode;
        private int _request;

        private void Layout(int count)
        {
            float half = count == 0 ? 355 : 215 + count * 41.5f;
            Place(_panel,0,0,944,half*2);
            Place(_cup,0,half-30,60,60);
            Place(_title,0,half-123,720,88);
            Place(_statusText,0,half-187,820,54);
            _table.Layout(count, half);
            Place(_bodyText,0,20,770,174);
            Place(_retryButton,0,-136,390,84);
            Place(_closeButton,0,90-half,540,86);
        }

        private void Awake()
        {
            _title = _panel.Find("Title").GetComponent<Text>();
            _title.fontSize = 52;
            _cup = Tile(_panel,"Cup",0,0,60,60,Gold,TableSkin.Style.Medal);
            _cup.localScale = Vector3.one * 2.3f;
            _statusText.color = Mint;
            _bodyText.fontSize = 29;
            _bodyText.alignment = TextAnchor.MiddleCenter;
            _bodyText.supportRichText = false;

            _table = new LeaderboardTable(_panel, _bodyText);
            _closeButton.onClick.AddListener(Hide);
            _retryButton.onClick.AddListener(Refresh);
        }

        private void OnDisable() { ++_request; _panel.DOKill(); }
        private void OnDestroy() => _panel.DOKill();

        public void ShowOnline(bool quick) => Open(quick ? "quick" : "classic");
        public void Show() => Open(null);

        private void Open(string mode)
        {
            _onlineMode = mode;
            gameObject.SetActive(true);
            _panel.DOKill();
            _panel.localScale = new Vector3(0.9f, 0.9f, 1f);
            _panel.DOScale(1f, 0.2f).SetEase(Ease.OutBack);
            Refresh();
        }

        public void Hide()
        {
            _panel.DOKill();
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            Layout(0);
            if (_apiClient == null || !_apiClient.IsConfigured)
            {
                _bodyText.text = "Rankings are unavailable on this build.";
                _statusText.text = "Offline / Not configured";
                _retryButton.gameObject.SetActive(false);
                return;
            }

            _statusText.text = "Loading...";
            _bodyText.text = "";
            _retryButton.gameObject.SetActive(false);

            int request = ++_request;
            _apiClient.FetchLeaderboard(
                entries =>
                {
                    if (request != _request) return;
                    Layout(Mathf.Min(entries.Length, LeaderboardTable.Capacity));
                    _statusText.text = _onlineMode == null ? "CLASSIC   /   SELF-REPORTED" : "ONLINE   /   " + _onlineMode.ToUpperInvariant();
                    if (entries.Length == 0)
                    {
                        _bodyText.text = "No matches yet.\nFinish a game to claim first place!";
                        return;
                    }

                    _table.Bind(entries, PortraitAtlas);
                },
                err =>
                {
                    if (request != _request) return;
                    _statusText.text = "Request failed";
                    _bodyText.text = err;
                    _retryButton.gameObject.SetActive(true);
                }, _onlineMode);
        }
    }
}
