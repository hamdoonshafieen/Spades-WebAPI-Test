using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>
    /// Full scoreboard overlay showing current totals, bags, and hand-by-hand scoring breakdown.
    /// </summary>
    public sealed class ScoreboardView : MonoBehaviour
    {
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Text _summaryText;
        [SerializeField] private Text _historyText;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _nextHandButton;

        private Action _onNextHand;
        private readonly StringBuilder _sb = new StringBuilder(512);

        private void Awake()
        {
            if (_closeButton != null)
                _closeButton.onClick.AddListener(Hide);
            if (_nextHandButton != null)
                _nextHandButton.onClick.AddListener(HandleNextHand);
        }

        private void OnDisable() => _panel.DOKill();
        private void OnDestroy() => _panel.DOKill();

        public void Show(
            TeamScore team0,
            TeamScore team1,
            IReadOnlyList<HandResult> history,
            bool showNextHandButton,
            Action onNextHand = null, bool quick = false)
        {
            _onNextHand = onNextHand;
            _summaryText.text =
                $"<color=#65F7D2>US    {team0.Score}</color>      <size=23>{team0.Bags} / 10 bags</size>\n" +
                $"<color=#FF938A>THEM    {team1.Score}</color>      <size=23>{team1.Bags} / 10 bags</size>";

            if (quick)
                _summaryText.text = "One hand • Highest score wins";
            _sb.Clear();
            if (history.Count == 0)
            {
                _sb.Append(quick ? "Make your team bid for 10 per trick bid, plus 1 per extra.\nMiss it and lose 10 per trick bid. No Nil."
                    : "Follow suit if possible. Spades beat other suits.\nNil scores +100 for no tricks or -100 otherwise.");
            }
            else
            {
                for (int i = history.Count - 1; i >= 0; i--)
                {
                    HandResult h = history[i];
                    _sb.Append("<color=#FFD574>Hand ").Append(h.HandNumber).Append("</color>     ");
                    _sb.Append("You: ").Append(FormatNet(h.Team0.NetPoints));
                    if (h.Team0.BagPenaltyCount > 0) _sb.Append(" (-100 bag)");
                    _sb.Append("   Opp: ").Append(FormatNet(h.Team1.NetPoints));
                    if (h.Team1.BagPenaltyCount > 0) _sb.Append(" (-100 bag)");
                    _sb.Append('\n');
                    if (i == history.Count - 1)
                        _sb.Append("Tricks / bid  |  Contract  |  Nil  |  Bag penalty\nUS   ")
                            .Append(Breakdown(h.Team0)).Append("\nTHEM   ").Append(Breakdown(h.Team1)).Append('\n');
                }
            }
            _historyText.text = _sb.ToString();

            if (_nextHandButton != null)
                _nextHandButton.gameObject.SetActive(showNextHandButton);
            if (_closeButton != null)
                _closeButton.gameObject.SetActive(!showNextHandButton);

            gameObject.SetActive(true);
            _panel.DOKill();
            _panel.localScale = new Vector3(0.93f, 0.81f, 1f);
            _summaryText.transform.localScale = Vector3.one * 0.84f;
            var entrance = DOTween.Sequence().SetTarget(_panel);
            entrance.Append(_panel.DOScale(1f, 0.24f).SetEase(Ease.OutBack));
            entrance.Insert(0.09f, _summaryText.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
        }

        public void Hide()
        {
            _panel.DOKill();
            gameObject.SetActive(false);
        }

        private void HandleNextHand()
        {
            Hide();
            _onNextHand?.Invoke();
        }

        internal static string Breakdown(TeamHandScoreBreakdown team) =>
            $"{team.ContractTricks}/{team.ContractBid}    |    {FormatNet(team.ContractPoints)}    |    {FormatNet(team.NilPoints)}    |    {FormatNet(-team.BagPenaltyPoints)}";

        private static string FormatNet(int value) => value >= 0 ? $"+{value}" : value.ToString();
    }
}
