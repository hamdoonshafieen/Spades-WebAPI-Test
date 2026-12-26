using System;
using Spades.Core;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>
    /// uGUI bid picker allowing selection from 0 (Nil) to 13.
    /// </summary>
    public sealed class BidPickerView : MonoBehaviour
    {
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Button[] _bidButtons; // Index 0..13
        [SerializeField] private Text _hintText;

        private Action<int> _onBidSelected;

        private void Awake()
        {
            if (_bidButtons == null || _bidButtons.Length != 14)
                throw new InvalidOperationException($"{nameof(BidPickerView)} requires exactly 14 bid buttons (0..13).");

            for (int i = 0; i < _bidButtons.Length; i++)
            {
                int capturedBid = i;
                _bidButtons[i].onClick.AddListener(() => _onBidSelected?.Invoke(capturedBid));
            }
        }

        private void OnDisable() => _panel.DOKill();
        private void OnDestroy() => _panel.DOKill();

        public void Show(bool quick, int partnerBid, Action<int> onBidSelected)
        {
            _onBidSelected = onBidSelected;
            int limit = quick ? MatchConfig.QuickBidLimit(partnerBid) : 13;
            string partner = partnerBid < 0 ? "Reserve one for partner" : $"Partner bid {partnerBid}";
            _hintText.text = quick ? $"{partner} • 7 tricks" : "Bid how many you can win. Nil means zero.";
            for (int i = 0; i < _bidButtons.Length; i++)
            {
                var tile = (RectTransform)_bidButtons[i].transform;
                tile.gameObject.SetActive(!quick || (i >= 1 && i <= limit));
                if (!tile.gameObject.activeSelf) continue;
                int index = quick ? i - 1 : i;
                int columns = quick ? 4 : 5;
                int row = index / columns;
                int count = Mathf.Min(columns, (quick ? limit : 14) - row * columns);
                tile.anchoredPosition = new Vector2((index % columns - (count - 1) / 2f) * 150,
                    quick ? (limit <= 4 ? -30 : 36 - row * 140) : 78 - row * 116);
            }

            gameObject.SetActive(true);
            _panel.DOKill();
            _panel.localScale = new Vector3(0.91f, 0.8f, 1f);
            var entrance = DOTween.Sequence().SetTarget(_panel);
            entrance.Append(_panel.DOScale(1f, 0.23f).SetEase(Ease.OutBack));
            for (int i = 0; i < _bidButtons.Length; i++)
            {
                var tile = _bidButtons[i].transform;
                if (!tile.gameObject.activeSelf) continue;
                tile.localScale = Vector3.one * 0.74f;
                float delay = 0.034f * (i / 5) + 0.015f * (i % 5);
                entrance.Insert(delay, tile.DOScale(1f, 0.22f).SetEase(Ease.OutBack));
            }
        }

        public void Hide()
        {
            _onBidSelected = null;
            _panel.DOKill();
            gameObject.SetActive(false);
        }
    }
}
