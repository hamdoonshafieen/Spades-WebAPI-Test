using System;
using System.Collections.Generic;
using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    public sealed class ScoreboardView : MonoBehaviour
    {
        [Serializable]
        private sealed class Column
        {
            public Text total, bags, tricks, contract, nil, penalty, net;
            public Image[] pips;

            public void ShowTotal(TeamScore score, int change, Sequence entrance)
            {
                bags.text = $"BAGS   {score.Bags} / 10";
                for (int i = 0; i < pips.Length; i++)
                    pips[i].color = i < score.Bags ? bags.color : new Color32(7, 17, 37, 180);

                int start = score.Score - change;
                total.text = start.ToString();
                if (change == 0) return;
                entrance.Insert(.16f, DOVirtual.Int(start, score.Score, .52f,
                    value => total.text = value.ToString()).SetEase(Ease.OutCubic));
                entrance.Insert(.64f, total.transform.DOPunchScale(Vector3.one * .12f, .25f, 3));
            }

            public void ShowHand(TeamHandScoreBreakdown hand)
            {
                tricks.text = $"{hand.ContractTricks} / {hand.ContractBid}";
                contract.text = Points(hand.ContractPoints);
                nil.text = Points(hand.NilPoints);
                penalty.text = Points(-hand.BagPenaltyPoints);
                net.text = Points(hand.NetPoints);
                net.color = hand.NetPoints < 0 ? new Color32(255,142,132,255) :
                    hand.NetPoints > 0 ? new Color32(101,247,210,255) : Color.white;
            }

            private static string Points(int value) => value > 0 ? "+" + value : value.ToString();
        }

        [SerializeField] private RectTransform _panel, _details;
        [SerializeField] private Text _title, _lead, _hand, _rules;
        [SerializeField] private Column _us, _them;
        [SerializeField] private Button _previous, _next, _closeButton, _nextHandButton;
        private IReadOnlyList<HandResult> _history;
        private int _index;
        private Action _onNextHand;

        private void Awake()
        {
            _closeButton.onClick.AddListener(Hide);
            _nextHandButton.onClick.AddListener(HandleNextHand);
            _previous.onClick.AddListener(() => SelectHand(_index - 1));
            _next.onClick.AddListener(() => SelectHand(_index + 1));
        }

        private void OnDisable() => _panel.DOKill();

        public void Show(TeamScore team0, TeamScore team1, IReadOnlyList<HandResult> history,
            bool showNextHandButton, Action onNextHand = null, bool quick = false, bool betweenHands = false)
        {
            _onNextHand = onNextHand;
            _history = history;
            bool hasHands = history.Count > 0;
            bool recap = hasHands && (showNextHandButton || betweenHands);
            var latest = hasHands ? history[history.Count - 1] : default;
            _title.text = recap ? $"HAND {latest.HandNumber} COMPLETE" : "MATCH SCORE";
            int margin = team0.Score - team1.Score;
            _lead.text = quick ? "One hand • Highest score wins" : margin == 0 ? "All tied up" :
                margin > 0 ? $"We lead by {margin}" : $"They lead by {-margin}";
            _details.gameObject.SetActive(hasHands);
            _rules.gameObject.SetActive(!hasHands);
            if (hasHands) SelectHand(history.Count - 1);
            else _rules.text = quick
                ? "Make your bid for 10 points per trick bid\nplus 1 per extra trick.\n\nMiss it and lose 10 per trick bid. No Nil."
                : "Follow suit when you can.\nSpades beat other suits.\n\nBid Nil and take no tricks for +100.\nTake a trick and lose 100 instead.";

            _nextHandButton.gameObject.SetActive(showNextHandButton);
            _closeButton.gameObject.SetActive(!showNextHandButton);
            gameObject.SetActive(true);
            _panel.DOKill();
            _panel.localScale = Vector3.one * .9f;
            _us.total.transform.localScale = _them.total.transform.localScale = Vector3.one;
            var entrance = DOTween.Sequence().SetTarget(_panel).SetUpdate(true);
            entrance.Append(_panel.DOScale(1f, .29f).SetEase(Ease.OutBack));
            _us.ShowTotal(team0, recap ? latest.Team0.NetPoints : 0, entrance);
            _them.ShowTotal(team1, recap ? latest.Team1.NetPoints : 0, entrance);
        }

        private void SelectHand(int index)
        {
            _index = index;
            var result = _history[index];
            _hand.text = $"HAND {result.HandNumber}";
            _previous.gameObject.SetActive(index > 0);
            _next.gameObject.SetActive(index < _history.Count - 1);
            _us.ShowHand(result.Team0);
            _them.ShowHand(result.Team1);
        }

        public void Hide() => gameObject.SetActive(false);

        private void HandleNextHand()
        {
            Hide();
            _onNextHand?.Invoke();
        }
    }
}
