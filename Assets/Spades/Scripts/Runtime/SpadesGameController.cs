using DG.Tweening;
using System;
using System.Collections.Generic;
using Spades.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>Wires the scene and coordinates match boundaries and application lifecycle.</summary>
    public sealed class SpadesGameController : MonoBehaviour
    {
        [Header("Core Services")]
        [SerializeField] private TableEffects _effects;
        [SerializeField] private CardSpriteLibrary _cardSprites;
        [SerializeField] private CardViewPool _cardPool;
        [SerializeField] private SpadesAudio _audio;
        [SerializeField] private SpadesApiClient _apiClient;

        [Header("Panels")]
        [SerializeField] private GameObject _menuPanel;
        [SerializeField] private RectTransform _menuCrest;
        [SerializeField] private ProfilePicker _profiles;
        [SerializeField] private GameObject _tablePanel;
        [SerializeField] private BidPickerView _bidPicker;
        [SerializeField] private ScoreboardView _scoreboard;
        [SerializeField] private ResultView _resultView;
        [SerializeField] private LeaderboardView _leaderboard;
        [SerializeField] private Text _modeSummary;
        [SerializeField] private GameModeConfig _classic;
        [SerializeField] private GameModeConfig _quick;
        [SerializeField, Tooltip("Enable only for consenting playtest groups.")]
        private bool _recordPlaytests;
        private GameModeConfig _mode;
        private readonly PlaytestMetrics _metrics = new PlaytestMetrics();
        private bool _paused;
        private bool _backgrounded;
        private bool _confirmingLeave;
        private float _previousScale;
        [Header("Menu Controls")]
        [SerializeField] private InputField _nameInput;
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _quickButton;
        [SerializeField] private Button _leaderboardButton;
        [SerializeField] private Button _menuMuteButton;
        [SerializeField] private Text _menuMuteLabel;

        [Header("Table HUD")]
        [SerializeField] private Text _handProgress;
        [SerializeField] private Text _teamScoreText;
        [SerializeField] private Text _oppScoreText;
        [SerializeField] private TableSkin _scoreTracks;
        [SerializeField] private TableInlay _tableInlay;
        [SerializeField] private Text _statusBannerText;
        [SerializeField] private Text _spadesBrokenText;
        [SerializeField] private Text _timerText;
        [SerializeField] private Button _scoreboardButton;
        [SerializeField] private Button _tableMuteButton;
        [SerializeField] private Text _tableMuteLabel;
        [SerializeField] private Button _backToMenuButton;
        [SerializeField] private GameObject _leaveDialog;
        [SerializeField] private Text _leaveMessage;
        [SerializeField] private Button _stayButton;
        [SerializeField] private Button _leaveButton;
        [SerializeField] private Button[] _emoteButtons; // 4 preset emotes

        [Header("Table Anchors")]
        [SerializeField] private RectTransform _handContainer;
        [SerializeField] private RectTransform _trickContainer;
        [SerializeField] private RectTransform _deckOrigin;
        [SerializeField] private RectTransform[] _seatOrigins; // 0=South, 1=West, 2=North, 3=East
        [SerializeField] private SeatBadgeView[] _seatBadges;

        private readonly SpadesGameEngine _engine = new SpadesGameEngine();

        private MainMenuPresenter _menu;
        private TableHudPresenter _hud;
        private CardTablePresenter _cards;
        private MatchResultPresenter _results;
        private TurnController _turns;
        private OnlineLobby _lobby;
        private OnlineSession _online;
        private TurnCountdown _countdown;

        private void Awake()
        {
            ValidateReferences();
            _countdown = new TurnCountdown(_timerText, _tableInlay);
            _leaderboard.PortraitAtlas = _profiles.PortraitAtlas;
            _lobby = new OnlineLobby(_menuMuteButton,_nameInput,_menuPanel.transform.parent,_leaderboard);
            _lobby.Connect += ConnectOnline;
            _lobby.Cancel += ReturnToMenu;
            _lobby.Start += () => _online?.Send("start");
            _menu = new MainMenuPresenter(_menuPanel, _menuCrest, _profiles, _leaderboard, _modeSummary,
                _classic, _quick, _nameInput, _playButton, _quickButton, _leaderboardButton, _audio, _effects,
                StartMatch);
            _hud = new TableHudPresenter(_engine, _seatBadges, _statusBannerText, _handProgress, _scoreTracks,
                _teamScoreText, _oppScoreText, _spadesBrokenText, _effects, _audio, _emoteButtons);
            _cards = new CardTablePresenter(_engine, _cardPool, _cardSprites, _handContainer, _trickContainer,
                _deckOrigin, _seatOrigins, _hud, _scoreboard, _effects, _audio);
            _results = new MatchResultPresenter(_resultView, _apiClient, _engine, _effects, _audio,
                StartMatch, ReturnToMenu);
            _turns = new TurnController(this, _engine, _cards, _hud, _scoreboard, _bidPicker, _countdown,
                _metrics, _audio);
            if (_recordPlaytests && _apiClient != null && _apiClient.IsConfigured)
                _metrics.Enable(_apiClient);
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;

            _engine.OnHandDealt += _turns.Deal;
            _engine.OnBidPlaced += _turns.BidPlaced;
            _engine.OnCardPlayed += _turns.CardPlayed;
            _engine.OnTrickCompleted += HandleTrickCompleted;
            _engine.OnHandCompleted += HandleHandCompleted;
            _engine.OnMatchCompleted += HandleMatchCompleted;

            for (int i = 0; _emoteButtons != null && i < _emoteButtons.Length; ++i)
            {
                int emote = i;
                _emoteButtons[i].onClick.AddListener(() => _online?.Send("emote",emote));
            }
            _audio.OnMuteChanged += UpdateMuteLabels;

            _menuMuteButton.onClick.AddListener(ToggleMute);
            _tableMuteButton.onClick.AddListener(ToggleMute);
            _scoreboardButton.onClick.AddListener(OpenLiveScoreboard);
            _backToMenuButton.onClick.AddListener(() => SetLeaveDialog(true));
            _stayButton.onClick.AddListener(() => SetLeaveDialog(false));
            _leaveButton.onClick.AddListener(ReturnToMenu);
        }

        private void Start()
        {
            UpdateMuteLabels(_audio.IsMuted);
            ShowMenu();
        }

        private void OnApplicationPause(bool paused)
        {
            _backgrounded = paused;
            UpdatePause();
        }

        private void SetLeaveDialog(bool visible)
        {
            if (_confirmingLeave == visible) return;
            _confirmingLeave = visible;
            if (visible)
            {
                _audio.Play(SpadesSfx.UiTap);
                _leaveMessage.text = _online == null
                    ? "Return to the main menu?\nYour match progress will be lost."
                    : "Return to the main menu?\nThe online match continues while you decide.";
            }
            _leaveDialog.SetActive(visible);
            UpdatePause();
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(
                    visible ? _stayButton.gameObject : _backToMenuButton.gameObject);
        }

        private void UpdatePause()
        {
            bool paused = _backgrounded || (_confirmingLeave && _online == null);
            if (_paused == paused) return;
            _paused = paused;
            if (paused)
            {
                _previousScale = Time.timeScale;
                Time.timeScale = 0;
            }
            else Time.timeScale = _previousScale;
        }

        private void Update()
        {
            if (_paused) return;
            if (_online != null) _online.Tick();
            else _turns.Tick();
        }

        private void OnDisable()
        {
            _menu?.Stop();
            if (_timerText != null) _timerText.transform.DOKill();
            if (_statusBannerText != null) _statusBannerText.transform.DOKill();
            if (_effects != null) _effects.Clear();
        }

        private void OnDestroy()
        {
            _online?.Dispose();
            if (_paused) Time.timeScale = _previousScale;
            if (_turns != null)
            {
                _engine.OnHandDealt -= _turns.Deal;
                _engine.OnBidPlaced -= _turns.BidPlaced;
                _engine.OnCardPlayed -= _turns.CardPlayed;
            }
            _engine.OnTrickCompleted -= HandleTrickCompleted;
            _engine.OnHandCompleted -= HandleHandCompleted;
            _engine.OnMatchCompleted -= HandleMatchCompleted;
            if (_audio != null)
                _audio.OnMuteChanged -= UpdateMuteLabels;
        }

        private void ValidateReferences()
        {
            if (!_timerText || !_modeSummary || !_classic || !_quick || _classic.Quick || !_quick.Quick || !_quickButton)
                throw new InvalidOperationException("Assign Classic and Quick configs and the Quick button.");
            if (_scoreTracks == null || _tableInlay == null || _profiles == null || _menuCrest == null || _handProgress == null || _effects == null || _cardSprites == null || _cardPool == null || _audio == null)
                throw new InvalidOperationException($"{nameof(SpadesGameController)} is missing core service references.");
            if (_seatBadges == null || _seatBadges.Length != SpadesConstants.PlayerCount)
                throw new InvalidOperationException($"{nameof(SpadesGameController)} requires 4 SeatBadgeView references.");
            if (_seatOrigins == null || _seatOrigins.Length != SpadesConstants.PlayerCount)
                throw new InvalidOperationException($"{nameof(SpadesGameController)} requires 4 seat origin RectTransforms.");
        }

        private void ShowMenu()
        {
            _effects.Clear();
            _turns.Stop();
            _cards.ClearAllCards();
            _scoreboard.Hide();
            _results.Hide();
            _menu.Show();
            _tablePanel.SetActive(false);
        }

        private void ReturnToMenu()
        {
            SetLeaveDialog(false);
            _online?.Dispose();
            _online = null;
            _lobby.Hide();
            _metrics.Finish(false);
            _audio.StopAll();
            _audio.Play(SpadesSfx.UiTap);
            ShowMenu();
        }

        private void ConnectOnline(bool quick,string action,string code)
        {
            if (!_apiClient || !_apiClient.IsConfigured)
            {
                _lobby.Status("Online server not configured.");
                return;
            }
            _online = new OnlineSession(this,_engine,_lobby,_cards,_hud,_seatBadges,_bidPicker,
                _scoreboard,_resultView,_countdown,_audio,_effects,EnterOnline,ReturnToMenu);
            _online.Connect(_apiClient.BaseUrl,_menu.PlayerName,_profiles.Selected,quick,action,code);
        }

        private void EnterOnline(bool quick)
        {
            _mode = quick ? _quick : _classic;
            _turns.Stop();
            _effects.Clear();
            _menu.Hide();
            _results.Hide();
            _tablePanel.SetActive(true);
            var config = MatchConfig.Default(0);
            config.Quick = quick;
            _engine.StartNewMatch(config);
        }

        private void StartMatch(GameModeConfig mode)
        {
            _mode = mode;
            _metrics.Start(mode.Quick);
            _audio.StopAll();
            _audio.Play(SpadesSfx.UiTap);
            _effects.Clear();
            _turns.BeginMatch(mode.TurnSeconds);
            _menu.Hide();
            _results.Hide();
            _tablePanel.SetActive(true);
            _scoreboard.Hide();

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
                _seatBadges[i].SetName(SeatHelper.GetDefaultSeatName(i));

            _profiles.AssignSeats(_seatBadges);
            _engine.StartNewMatch(mode.CreateMatch(Environment.TickCount));
            _engine.StartNextHand();
        }

        private void ToggleMute()
        {
            _audio.ToggleMute();
            if (!_audio.IsMuted)
                _audio.Play(SpadesSfx.UiTap);
        }

        private void UpdateMuteLabels(bool muted)
        {
            string label = muted ? "SOUND: OFF" : "SOUND: ON";
            if (_menuMuteLabel != null) _menuMuteLabel.text = label;
            if (_tableMuteLabel != null) _tableMuteLabel.text = label;
        }

        private void OpenLiveScoreboard()
        {
            _audio.Play(SpadesSfx.UiTap);
            _effects.Clear();
            _scoreboard.Show(_engine.State.TeamScores[0], _engine.State.TeamScores[1], _engine.State.HandHistory, false, quick: _mode.Quick);
        }

        private void HandleTrickCompleted(int winnerSeat, IReadOnlyList<PlayedCard> trick)
        {
            _hud.Refresh();
        }

        private void HandleHandCompleted(HandResult result)
        {
            _turns.Stop();
            _hud.Refresh();

            if (result.WinningTeam == -1)
            {
                _scoreboard.Show(
                    _engine.State.TeamScores[0],
                    _engine.State.TeamScores[1],
                    _engine.State.HandHistory,
                    showNextHandButton: true,
                    onNextHand: () => _engine.StartNextHand());
            }
        }

        private void HandleMatchCompleted(int winningTeam)
        {
            _metrics.Finish(true);
            _results.Show(winningTeam, _mode, _menu.PlayerName, _profiles.Selected);
        }
    }
}
