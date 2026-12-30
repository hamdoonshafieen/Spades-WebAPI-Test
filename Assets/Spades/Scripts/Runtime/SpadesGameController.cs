using DG.Tweening;
using System;
using System.Collections.Generic;
using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    /// <summary>Wires the scene and coordinates match boundaries and application lifecycle.</summary>
    public sealed class SpadesGameController : MonoBehaviour
    {
        [SerializeField] private UIDocument _document;
        [SerializeField] private CardSpriteLibrary _cardSprites;
        [SerializeField] private SpadesAudio _audio;
        [SerializeField] private SpadesApiClient _apiClient;
        [SerializeField] private GameModeConfig _classic, _quick;
        [SerializeField, Tooltip("Enable only for consenting playtest groups.")]
        private bool _recordPlaytests;

        private readonly PlaytestMetrics _metrics = new PlaytestMetrics();
        private readonly SeatBadgeView[] _seatBadges = new SeatBadgeView[4];
        private VisualElement _tablePanel, _leaveDialog, _safe;
        private Button _menuMute, _tableMute, _stayButton, _backToMenuButton;
        private TableEffects _effects;
        private ProfilePicker _profiles;
        private BidPickerView _bidPicker;
        private ScoreboardView _scoreboard;
        private ResultView _resultView;
        private GameModeConfig _mode;
        private bool _paused, _backgrounded, _confirmingLeave;
        private float _previousScale;
        private Rect _lastSafeArea;
        private Vector2Int _screen;

        private readonly SpadesGameEngine _engine = new SpadesGameEngine();

        private MainMenuPresenter _menu;
        private TableHudPresenter _hud;
        private CardTablePresenter _cards;
        private MatchResultPresenter _results;
        private TurnController _turns;
        private CosmeticsWallet _wallet;
        private CollectionShop _shop;
        private TableInlay _inlay;
        private OnlineLobby _lobby;
        private OnlineSession _online;
        private TurnCountdown _countdown;

        private void Start()
        {
            if (Application.isMobilePlatform)
            {
                Application.targetFrameRate = 60;
                if (!_paused) Time.timeScale = 1f;
                else _previousScale = 1f;
            }

            if (!_document || !_document.panelSettings || !_document.visualTreeAsset ||
                !_classic || !_quick || _classic.Quick || !_quick.Quick || !_audio || !_cardSprites || !_apiClient)
                throw new InvalidOperationException("Assign the UI document, mode configs and services.");

            var root = _document.rootVisualElement;
            _safe = root.Find("safe");
            FitScreen();
            Artwork.Bind(root);
            var home = root.Find("Home");
            _tablePanel = root.Find("Table");
            _leaveDialog = root.Find("Leave");
            _effects = new TableEffects(root.Find("effects"),root.Find("flightTrail"),root.Find("cardLight"));
            new TableInlay(root.Find("felt"),felt:true);
            new TableInlay(home.Find("crest"),crest:true);
            _inlay = new TableInlay(_tablePanel.Find("inlay"));
            _bidPicker = new BidPickerView(root.Find("Bid"));
            _scoreboard = new ScoreboardView(root.Find("Scores"));
            _resultView = new ResultView(root.Find("Results"));
            var leaderboard = new LeaderboardView(root.Find("Rankings"),_apiClient);
            _profiles = new ProfilePicker(home,root.Find("Profiles"),_audio,_effects);
            _countdown = new TurnCountdown(_tablePanel.Text("timer"),_inlay);
            _lobby = new OnlineLobby(home,root.Find("Lobby"),leaderboard);
            _wallet = WalletStore.Load(_cardSprites.Catalog);
            _shop = new CollectionShop(home, root.Find("Shop"), _wallet, _audio, _cardSprites.Catalog, _effects);
            _lobby.Connect += ConnectOnline;
            _lobby.Cancel += ReturnToMenu;
            _lobby.Start += () => _online?.Send("start");
            _menu = new MainMenuPresenter(home,leaderboard,_classic,_quick,_audio,_effects,StartMatch);
            var emotes = new Button[4];
            for(int i=0;i<4;i++)
            {
                _seatBadges[i] = new SeatBadgeView(_tablePanel.Find("seat"+i));
                int emote = i;
                emotes[i] = _tablePanel.Click("emote"+i,()=>_online?.Send("emote",emote));
            }
            _hud = new TableHudPresenter(_engine,_seatBadges,_tablePanel.Text("status"),
                _tablePanel.Text("progress"),_tablePanel.Find("hud").Paint(),_tablePanel.Text("us"),
                _tablePanel.Text("them"),_tablePanel.Text("broken"),_effects,_audio,emotes);
            _cards = new CardTablePresenter(_engine,new CardViewPool(_tablePanel.Find("cards")),
                _cardSprites,_tablePanel,_hud,_scoreboard,_effects,_audio);
            _results = new MatchResultPresenter(_resultView, _apiClient, _engine, _effects, _audio,
                StartMatch, ReturnToMenu);
            _turns = new TurnController(this, _engine, _cards, _hud, _scoreboard, _bidPicker, _countdown,
                _metrics, _audio);
            if (_recordPlaytests && _apiClient != null && _apiClient.IsConfigured)
                _metrics.Enable(_apiClient);

            _engine.OnHandDealt += _turns.Deal;
            _engine.OnBidPlaced += _turns.BidPlaced;
            _engine.OnCardPlayed += _turns.CardPlayed;
            _engine.OnTrickCompleted += HandleTrickCompleted;
            _engine.OnHandCompleted += HandleHandCompleted;
            _engine.OnMatchCompleted += HandleMatchCompleted;

            _audio.OnMuteChanged += UpdateMuteLabels;
            _menuMute = home.Click("sound",ToggleMute);
            _tableMute = _tablePanel.Click("sound",ToggleMute);
            _tablePanel.Click("scores",OpenLiveScoreboard);
            _backToMenuButton = _tablePanel.Click("menu",()=>SetLeaveDialog(true));
            _stayButton = _leaveDialog.Click("stay",()=>SetLeaveDialog(false));
            _leaveDialog.Click("leave",ReturnToMenu);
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
                _leaveDialog.Text("message").text = _online == null
                    ? "Return to the main menu?\nYour match progress will be lost."
                    : "Return to the main menu?\nThe online match continues while you decide.";
            }
            _leaveDialog.Visible(visible);
            _tablePanel.SetEnabled(!visible);
            UpdatePause();
            if (visible) _stayButton.Focus();
            else _backToMenuButton.Focus();
        }

        private void FitScreen()
        {
            var safe = Screen.safeArea;
            var screen = new Vector2Int(Screen.width,Screen.height);
            if (_screen==screen && _lastSafeArea==safe) return;
            if (screen.x<=0 || screen.y<=0) return;
            _screen = screen;
            _lastSafeArea = safe;
            _safe.style.left = Length.Percent(100*safe.xMin/screen.x);
            _safe.style.right = Length.Percent(100-100*safe.xMax/screen.x);
            _safe.style.top = Length.Percent(100-100*safe.yMax/screen.y);
            _safe.style.bottom = Length.Percent(100*safe.yMin/screen.y);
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
            FitScreen();
            if (_paused) return;
            if (_online != null) _online.Tick();
            else _turns.Tick();
        }

        private void OnDisable()
        {
            _menu?.Stop();
            if (_effects != null) _effects.Clear();
        }

        private void OnDestroy()
        {
            _online?.Dispose();
            _cards?.ClearAllCards();
            _scoreboard?.Hide();
            if (_safe != null) _safe.Query<VisualElement>().ForEach(e=>DOTween.Kill(e));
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

        private void ShowMenu()
        {
            _effects.Clear();
            _turns.Stop();
            _cards.ClearAllCards();
            _scoreboard.Hide();
            _results.Hide();
            _shop.RefreshMenu();
            _menu.Show();
            foreach(var seat in _seatBadges) seat.Reset();
            _tablePanel.Visible(false);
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
                _scoreboard,_resultView,_countdown,_audio,_effects,EnterOnline,ReturnToMenu,_wallet.AwardOnline);
            _online.Connect(_apiClient.BaseUrl,_menu.PlayerName,_profiles.Selected,quick,action,code);
        }

        // Freeze the same local appearance for both solo play and network snapshots.
        private void ShowTable(GameModeConfig mode)
        {
            _mode = mode;
            _inlay.SetSkin(_wallet.EquippedTable);
            _cards.UseDeck(_cardSprites.Catalog.Decks[_wallet.EquippedDeck]);
            _effects.Clear();
            _menu.Hide();
            _results.Hide();
            _scoreboard.Hide();
            _tablePanel.Visible(true);
        }

        private void EnterOnline(bool quick)
        {
            _turns.Stop();
            ShowTable(quick ? _quick : _classic);
            var config = MatchConfig.Default(0);
            config.Quick = quick;
            _engine.StartNewMatch(config);
        }

        private void StartMatch(GameModeConfig mode)
        {
            _metrics.Start(mode.Quick);
            _audio.StopAll();
            _audio.Play(SpadesSfx.UiTap);
            _turns.BeginMatch(mode.TurnSeconds);
            ShowTable(mode);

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
            _menuMute.Text("caption").text = _tableMute.Text("caption").text = label;
            _menuMute.Paint().Configure(TableSkin.Style.Speaker,muted ? 1 : 0);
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
            _resultView.ShowReward(_wallet.AwardSolo(_mode.Quick, winningTeam));
        }
    }
}
