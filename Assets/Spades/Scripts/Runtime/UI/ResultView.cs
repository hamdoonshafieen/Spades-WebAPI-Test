using System;
using Spades.Core;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>
    /// End-of-match result overlay with score summary, upload status, rematch, and menu actions.
    /// </summary>
    public sealed class ResultView : MonoBehaviour
    {
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _scoreText;
        [SerializeField] private Text _statusText;
        [SerializeField] private Button _playAgainButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private Button _retryUploadButton;

        private Action _onPlayAgain;
        private Action _onMenu;
        private Action _onRetryUpload;

        private void Awake()
        {
            _playAgainButton.onClick.AddListener(() => _onPlayAgain?.Invoke());
            _menuButton.onClick.AddListener(() => _onMenu?.Invoke());
            if (_retryUploadButton != null)
                _retryUploadButton.onClick.AddListener(() => _onRetryUpload?.Invoke());
        }

        private void OnDisable() => _panel.DOKill();
        private void OnDestroy() => _panel.DOKill();

        public void Show(
            bool playerWon,
            int playerScore,
            int opponentScore,
            HandResult last,
            Action onPlayAgain,
            Action onMenu,
            Action onRetryUpload)
        {
            _onPlayAgain = onPlayAgain;
            _onMenu = onMenu;
            _onRetryUpload = onRetryUpload;

            _titleText.text = last.WinningTeam == MatchConfig.Draw ? "DRAW" : playerWon ? "VICTORY!" : "DEFEAT";
            _titleText.color = playerWon
                ? new Color(0.95f, 0.78f, 0.25f, 1f)
                : new Color(0.92f, 0.38f, 0.36f, 1f);

            _scoreText.text =
                "<size=23><color=#65F7D2>YOU + PARTNER</color>           <color=#FF938A>WEST + EAST</color></size>\n" +
                $"<size=55><b>{playerScore}   <color=#7792A9> / </color>   {opponentScore}</b></size>\n" +
                $"<size=22>Hand {last.HandNumber}   •   Tricks / bid  |  Contract  |  Nil  |  Bag penalty\n" +
                $"US   {ScoreboardView.Breakdown(last.Team0)}\nTHEM   {ScoreboardView.Breakdown(last.Team1)}</size>";

            SetUploadStatus(string.Empty, false);

            gameObject.SetActive(true);
            _panel.DOKill();
            _panel.localScale = new Vector3(0.88f, 0.78f, 1f);
            var title = _titleText.transform;
            title.localScale = Vector3.one * 0.6f;
            title.localRotation = Quaternion.Euler(0, 0, playerWon ? -7f : 0f);
            _scoreText.transform.localScale = Vector3.one * 0.86f;
            var reveal = DOTween.Sequence().SetTarget(_panel);
            reveal.Append(_panel.DOScale(1f, 0.31f).SetEase(playerWon ? Ease.OutBack : Ease.OutCubic));
            reveal.Insert(0.08f, title.DOScale(1f, 0.34f).SetEase(playerWon ? Ease.OutBack : Ease.OutQuad));
            reveal.Insert(0.08f, title.DOLocalRotate(Vector3.zero, 0.32f).SetEase(Ease.OutCubic));
            reveal.Insert(0.19f, _scoreText.transform.DOScale(1f, 0.24f).SetEase(Ease.OutCubic));
        }

        public void SetUploadStatus(string message, bool showRetry)
        {
            if (_statusText != null)
                _statusText.text = message;
            if (_retryUploadButton != null)
                _retryUploadButton.gameObject.SetActive(showRetry);
        }

        public void Hide()
        {
            _panel.DOKill();
            gameObject.SetActive(false);
        }
    }
}
