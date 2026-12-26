using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    internal sealed class MainMenuPresenter
    {
        private const string PlayerNamePrefKey = "spades_player_name";
        private readonly Vector2 _crestHome;
        private Tween _crestLoop;
        private readonly GameObject _menuPanel;
        private readonly RectTransform _menuCrest;
        private readonly ProfilePicker _profiles;
        private readonly LeaderboardView _leaderboard;
        private readonly InputField _nameInput;
        private readonly Button _playButton;
        private readonly Button _quickButton;
        private readonly TableEffects _effects;

        public MainMenuPresenter(GameObject menuPanel, RectTransform menuCrest, ProfilePicker profiles,
                LeaderboardView leaderboard, Text modeSummary, GameModeConfig classic, GameModeConfig quick,
                InputField nameInput, Button playButton, Button quickButton, Button leaderboardButton,
                SpadesAudio audio, TableEffects effects, Action<GameModeConfig> startMatch)
        {
            _menuPanel = menuPanel;
            _menuCrest = menuCrest;
            _profiles = profiles;
            _leaderboard = leaderboard;
            _nameInput = nameInput;
            _playButton = playButton;
            _quickButton = quickButton;
            _effects = effects;

            modeSummary.text = $"CLASSIC TO {classic.ClassicTarget}   /   QUICK IN 7 TRICKS";
            _profiles.Initialize(audio, _effects);
            _crestHome = _menuCrest.anchoredPosition;
            _nameInput.text = PlayerPrefs.GetString(PlayerNamePrefKey, "Player");
            _nameInput.onValidateInput = ValidateNameCharacter;
            _nameInput.onValueChanged.AddListener(UpdateNameValidity);
            UpdateNameValidity(_nameInput.text);
            _playButton.onClick.AddListener(() => startMatch(classic));
            _quickButton.onClick.AddListener(() => startMatch(quick));
            leaderboardButton.onClick.AddListener(() => { audio.Play(SpadesSfx.UiTap); _effects.Clear(); _leaderboard.Show(); });
        }

        public string PlayerName => _nameInput.text.Trim();

        public void Show()
        {
            _leaderboard.Hide();

            _menuPanel.SetActive(true);
            _effects.RevealMenu();
            _menuPanel.transform.DOKill();
            _menuPanel.transform.localScale = Vector3.one * 0.94f;
            _menuPanel.transform.DOScale(1f, 0.4f).SetEase(Ease.OutCubic);
            StartMenuLoop();
        }

        public void Hide()
        {
            PlayerPrefs.SetString(PlayerNamePrefKey, PlayerName);
            Stop();
            _menuPanel.SetActive(false);
        }

        public void Stop()
        {
            StopMenuLoop();
            if (_menuPanel != null) _menuPanel.transform.DOKill();
        }

        private void StartMenuLoop()
        {
            StopMenuLoop();
            // Two bobs per sway. Both position and velocity match at the loop boundary.
            _crestLoop = DOVirtual.Float(0f, 2f * Mathf.PI, 6.4f, phase =>
            {
                float sway = Mathf.Sin(phase);
                float lift = Mathf.Sin(phase * 2f);
                _menuCrest.anchoredPosition = _crestHome + new Vector2(5f * sway, 14f * lift);
                _menuCrest.localRotation = Quaternion.Euler(0, 0, -2.8f * sway);
                _menuCrest.localScale = Vector3.one * (1f + 0.014f * lift);
            }).SetEase(Ease.Linear).SetLoops(-1).SetTarget(_menuCrest)
              .OnStepComplete(() =>
              {
                  if (!_profiles.gameObject.activeSelf && !_leaderboard.gameObject.activeSelf)
                      _effects.RevealMenu();
              });
        }

        private void StopMenuLoop()
        {
            _crestLoop?.Kill();
            _crestLoop = null;
            if (_menuCrest == null) return;
            _menuCrest.anchoredPosition = _crestHome;
            _menuCrest.localRotation = Quaternion.identity;
            _menuCrest.localScale = Vector3.one;
        }

        private static char ValidateNameCharacter(string text, int index, char c)
        {
            bool allowed = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                           (c >= '0' && c <= '9') || c == ' ' || c == '_' || c == '-';
            return allowed ? c : '\0';
        }

        private void UpdateNameValidity(string value)
        {
            bool valid = value.Trim().Length >= 2;
            _playButton.interactable = valid;
            _quickButton.interactable = valid;
        }
    }
}
