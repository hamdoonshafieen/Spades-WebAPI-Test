using System.Text;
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

        private readonly StringBuilder _sb = new StringBuilder(512);

        private void Awake()
        {
            _closeButton.onClick.AddListener(Hide);
            _retryButton.onClick.AddListener(Refresh);
        }

        private void OnDisable() => _panel.DOKill();
        private void OnDestroy() => _panel.DOKill();

        public void Show()
        {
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
            if (_apiClient == null || !_apiClient.IsConfigured)
            {
                _bodyText.text = "Deploy the Cloudflare Worker in /worker and set Base URL on SpadesApiClient to load live scores.";
                _statusText.text = "Offline / Not configured";
                _retryButton.gameObject.SetActive(false);
                return;
            }

            _statusText.text = "Loading...";
            _bodyText.text = "";
            _retryButton.gameObject.SetActive(false);

            _apiClient.FetchLeaderboard(
                entries =>
                {
                    if (entries.Length == 0)
                    {
                        _bodyText.text = "No matches recorded yet. Finish a game to claim #1!";
                        _statusText.text = "Updated";
                        return;
                    }

                    _sb.Clear();
                    for (int i = 0; i < entries.Length; i++)
                    {
                        var e = entries[i];
                        string color = i == 0 ? "#FFD574" : i == 1 ? "#D3E9FF" : i == 2 ? "#FFA487" : "#8CC4D5";
                        _sb.Append("<color=").Append(color).Append("><b>").Append((i + 1).ToString("00"))
                           .Append("</b></color>    ").Append(e.playerName)
                           .Append("    <color=#65F7D2>").Append(e.wins).Append("W</color>  /  ")
                           .Append(e.matchesPlayed).Append("G   <size=21>Best ")
                           .Append(e.bestScore).Append("</size>\n");
                    }
                    _bodyText.text = _sb.ToString();
                    _statusText.text = "TOP 10   /   RANKED BY WINS";
                },
                err =>
                {
                    _statusText.text = "Request failed";
                    _bodyText.text = err;
                    _retryButton.gameObject.SetActive(true);
                });
        }
    }
}
