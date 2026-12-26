using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>
    /// Main presentation controller bridging the pure C# <see cref="SpadesGameEngine"/>
    /// with pooled uGUI cards, DOTween animations, bots, audio, optional turn timer, emotes, and Web API.
    /// </summary>
    public sealed class SpadesGameController : MonoBehaviour
    {
        private const int HumanSeat = 0;
        private const float BotThinkDelaySeconds = 0.58f;
        private const float DealInterval = 0.043f;
        private const float WinnerHoldSeconds = 0.60f;
        private readonly WaitForSeconds BidDelay = new WaitForSeconds(BotThinkDelaySeconds);
        private readonly WaitForSeconds PlayDelay = new WaitForSeconds(BotThinkDelaySeconds - CardView.FlightDuration);
        private readonly WaitForSeconds Flight = new WaitForSeconds(CardView.FlightDuration);
        private readonly WaitForSeconds WinnerHold = new WaitForSeconds(WinnerHoldSeconds);
        private const string PlayerNamePrefKey = "spades_player_name";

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
        private Vector2 _crestHome;
        private Tween _crestLoop;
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
        [SerializeField] private Button[] _emoteButtons; // 4 preset emotes

        [Header("Table Anchors")]
        [SerializeField] private RectTransform _handContainer;
        [SerializeField] private RectTransform _trickContainer;
        [SerializeField] private RectTransform _deckOrigin;
        [SerializeField] private RectTransform[] _seatOrigins; // 0=South, 1=West, 2=North, 3=East
        [SerializeField] private SeatBadgeView[] _seatBadges;

        private readonly SpadesGameEngine _engine = new SpadesGameEngine();
        private readonly SpadesBot _bot = new SpadesBot();
        private readonly PlayerView _botView = new PlayerView();
        private readonly List<Card> _legalCards = new List<Card>(SpadesConstants.CardsPerHand);
        private readonly List<CardView> _handViews = new List<CardView>(SpadesConstants.CardsPerHand);
        private readonly CardView[] _trickViews = new CardView[SpadesConstants.PlayerCount];

        private Coroutine _turnCoroutine;
        private TurnCountdown _countdown;
        private int _currentSeed;
        private string _playerName;
        private MatchSubmissionService _submission;

        private void Awake()
        {
            ValidateReferences();
            _countdown = new TurnCountdown(_timerText, _tableInlay);
            _modeSummary.text = $"CLASSIC TO {_classic.ClassicTarget}   /   QUICK IN 7 TRICKS";
            _submission = new MatchSubmissionService(_apiClient, _resultView);
            if (_recordPlaytests && _apiClient != null && _apiClient.IsConfigured)
                _metrics.Enable(_apiClient);
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;
            _profiles.Initialize(_audio, _effects);
            _crestHome = _menuCrest.anchoredPosition;
            _playerName = PlayerPrefs.GetString(PlayerNamePrefKey, "Player");
            _nameInput.text = _playerName;
            _nameInput.onValidateInput = ValidateNameCharacter;
            _nameInput.onValueChanged.AddListener(UpdateNameValidity);
            UpdateNameValidity(_nameInput.text);

            _engine.OnHandDealt += HandleHandDealt;
            _engine.OnBidPlaced += HandleBidPlaced;
            _engine.OnCardPlayed += HandleCardPlayed;
            _engine.OnTrickCompleted += HandleTrickCompleted;
            _engine.OnHandCompleted += HandleHandCompleted;
            _engine.OnMatchCompleted += HandleMatchCompleted;

            _audio.OnMuteChanged += UpdateMuteLabels;

            _playButton.onClick.AddListener(() => StartMatch(_classic));
            _quickButton.onClick.AddListener(() => StartMatch(_quick));
            _leaderboardButton.onClick.AddListener(() => { _audio.Play(SpadesSfx.UiTap); _effects.Clear(); _leaderboard.Show(); });
            _menuMuteButton.onClick.AddListener(ToggleMute);
            _tableMuteButton.onClick.AddListener(ToggleMute);
            _scoreboardButton.onClick.AddListener(OpenLiveScoreboard);
            _backToMenuButton.onClick.AddListener(ReturnToMenu);

            if (_emoteButtons != null)
            {
                for (int i = 0; i < _emoteButtons.Length && i < 4; i++)
                {
                    EmoteType emote = (EmoteType)i;
                    _emoteButtons[i].onClick.AddListener(() =>
                    {
                        _audio.Play(SpadesSfx.UiTap);
                        _seatBadges[HumanSeat].ShowEmote(emote);
                    });
                }
            }
        }

        private void Start()
        {
            UpdateMuteLabels(_audio.IsMuted);
            ShowMenu();
        }

        private void OnApplicationPause(bool paused)
        {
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
            if (!_scoreboard.gameObject.activeSelf && _countdown.Tick(Time.deltaTime))
            {
                _metrics.Timeout();
                AutoPlayForHuman();
            }
        }

        private void OnDisable()
        {
            StopMenuLoop();
            if (_menuPanel != null) _menuPanel.transform.DOKill();
            if (_timerText != null) _timerText.transform.DOKill();
            if (_statusBannerText != null) _statusBannerText.transform.DOKill();
            if (_effects != null) _effects.Clear();
        }

        private void OnDestroy()
        {
            if (_paused) Time.timeScale = _previousScale;
            _engine.OnHandDealt -= HandleHandDealt;
            _engine.OnBidPlaced -= HandleBidPlaced;
            _engine.OnCardPlayed -= HandleCardPlayed;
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
            _submission.Clear();
            _countdown.Stop();
            StopTurnRoutine();
            ClearAllCards();
            _bidPicker.Hide();
            _scoreboard.Hide();
            _resultView.Hide();
            _leaderboard.Hide();

            _menuPanel.SetActive(true);
            _effects.RevealMenu();
            _menuPanel.transform.DOKill();
            _menuPanel.transform.localScale = Vector3.one * 0.94f;
            _menuPanel.transform.DOScale(1f, 0.4f).SetEase(Ease.OutCubic);
            StartMenuLoop();
            _tablePanel.SetActive(false);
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

        private void ReturnToMenu()
        {
            _metrics.Finish(false);
            _audio.StopAll();
            _audio.Play(SpadesSfx.UiTap);
            ShowMenu();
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

        private void StartMatch(GameModeConfig mode)
        {
            _mode = mode;
            _metrics.Start(mode.Quick);
            _audio.StopAll();
            _audio.Play(SpadesSfx.UiTap);
            _effects.Clear();
            _submission.Clear();
            _playerName = _nameInput.text.Trim();
            PlayerPrefs.SetString(PlayerNamePrefKey, _playerName);
            StopMenuLoop();
            _menuPanel.transform.DOKill();
            _menuPanel.SetActive(false);
            _tablePanel.SetActive(true);
            _resultView.Hide();
            _scoreboard.Hide();
            _bidPicker.Hide();

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
                _seatBadges[i].SetName(SeatHelper.GetDefaultSeatName(i));

            _profiles.AssignSeats(_seatBadges);
            _currentSeed = Environment.TickCount;
            _engine.StartNewMatch(mode.CreateMatch(_currentSeed));
            UpdateHud();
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

        private void HandleHandDealt(int handNumber)
        {
            ClearAllCards();
            for (int i = 0; i < _seatBadges.Length; ++i)
                _seatBadges[i].SetTurnActive(false);
            _statusBannerText.text = $"Hand {handNumber} — Dealing...";
            UpdateHud();

            Canvas.ForceUpdateCanvases();
            var hand = _engine.State.Hands[HumanSeat];
            for (int i = 0; i < hand.Count; i++)
            {
                CardView cv = _cardPool.Acquire(_handContainer);
                cv.Setup(hand[i], _cardSprites, faceUp: true, interactive: false, OnHumanCardClicked);
                cv.RectTransform.position = _deckOrigin.position;
                cv.transform.localScale = Vector3.one * 0.45f;
                _handViews.Add(cv);
            }

            LayoutHumanHand(dealing: true);
            StopTurnRoutine();
            _turnCoroutine = StartCoroutine(FinishDeal(hand.Count));
        }

        private IEnumerator FinishDeal(int count)
        {
            yield return new WaitForSeconds((count - 1) * DealInterval + CardView.DealDuration);
            while (_scoreboard.gameObject.activeSelf) yield return null;
            _turnCoroutine = null;
            _statusBannerText.text = "Place your bids";
            AdvanceTurn();
        }

        private void HandleBidPlaced(int seat, int bid)
        {
            _audio.Play(SpadesSfx.BidSelect, seat == HumanSeat ? 0.9f : 0.56f);
            _seatBadges[seat].PopBid();
            _effects.Bid(_seatBadges[seat].transform, bid == 0);
            string label = bid == 0 ? "Nil" : bid.ToString();
            _statusBannerText.text = $"{SeatHelper.GetDefaultSeatName(seat)} bid {label}";
            UpdateHud();
            AdvanceTurn();
        }

        private void HandleCardPlayed(int seat, Card card, bool justBrokeSpades)
        {
            CardView cardView;
            if (seat == HumanSeat)
            {
                cardView = ExtractHumanCardView(card);
                if (cardView == null)
                    throw new InvalidOperationException($"Played card {card} is missing from the hand.");
                _countdown.Stop();
                SetHumanCardsInteractive(false, highlightLegal: false);
                cardView.SetInteractive(false);
                cardView.SetLegal(true);
                cardView.RectTransform.SetParent(_trickContainer, true);
                LayoutHumanHand(dealing: false);
            }
            else
            {
                cardView = _cardPool.Acquire(_trickContainer);
                cardView.Setup(card, _cardSprites, faceUp: true, interactive: false, null);
                cardView.RectTransform.anchoredPosition = _seatOrigins[seat].anchoredPosition;
                cardView.transform.localScale = Vector3.one * 0.65f;
            }

            _trickViews[seat] = cardView;
            cardView.ThrowTo(CardLayout.GetTrickSlotOffset(seat), CardLayout.GetTrickSlotRotation(seat));
            StopTurnRoutine();
            _turnCoroutine = StartCoroutine(FinishPlay(seat, justBrokeSpades));
        }

        private IEnumerator FinishPlay(int seat, bool brokeSpades)
        {
            yield return Flight;
            _audio.Play(SpadesSfx.CardPlay, brokeSpades ? 0.48f : 0.8f);
            UpdateHud();
            if (!_scoreboard.gameObject.activeSelf)
                _effects.Land(_trickViews[seat].RectTransform, brokeSpades);
            if (brokeSpades)
            {
                _audio.Play(SpadesSfx.SpadesBroken, 0.78f);
                _statusBannerText.text = "Spades trump all suits!";
                yield return new WaitForSeconds(_engine.State.HandNumber == 1 ? 0.95f : 0.38f);
            }
            while (_scoreboard.gameObject.activeSelf) yield return null;
            if (_engine.State.Phase == GamePhase.TrickComplete)
            {
                yield return CollectTrickRoutine(_engine.State.LastTrickWinnerSeat);
            }
            else
            {
                _turnCoroutine = null;
                AdvanceTurn();
            }
        }

        private void HandleTrickCompleted(int winnerSeat, IReadOnlyList<PlayedCard> trick)
        {
            UpdateHud();
        }

        private void HandleHandCompleted(HandResult result)
        {
            StopTurnRoutine();
            _countdown.Stop();
            UpdateHud();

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
            StopTurnRoutine();
            bool playerWon = winningTeam == 0;
            if (winningTeam != MatchConfig.Draw) _audio.Play(playerWon ? SpadesSfx.MatchWin : SpadesSfx.MatchLose);

            int myScore = _engine.State.TeamScores[0].Score;
            int oppScore = _engine.State.TeamScores[1].Score;
            int hands = _engine.State.HandNumber;

            _metrics.Finish(true);
            var last = _engine.State.HandHistory[hands - 1];
            bool ranked = !_mode.Quick && _mode.ClassicTarget == SpadesConstants.DefaultWinningScore;
            if (ranked)
                _submission.Prepare(_playerName, _currentSeed, myScore, oppScore, hands, playerWon);

            _resultView.Show(
                playerWon,
                myScore,
                oppScore,
                last,
                onPlayAgain: () => StartMatch(_mode),
                onMenu: ReturnToMenu,
                onRetryUpload: _submission.Submit);

            if (playerWon)
                _effects.Celebrate();
            if (!ranked)
                _resultView.SetUploadStatus(_mode.Quick ? "Quick Spades   /   Unranked" : "Custom target   /   Unranked", false);
            else
                _submission.Submit();
        }

        private void AdvanceTurn()
        {
            StopTurnRoutine();
            _countdown.Stop();

            GamePhase phase = _engine.State.Phase;
            if (phase != GamePhase.Bidding && phase != GamePhase.Playing)
                return;

            int seat = _engine.State.CurrentTurnSeat;
            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
                _seatBadges[i].SetTurnActive(i == seat);

            if (seat == HumanSeat)
            {
                _countdown.Start(_mode.TurnSeconds);
                if (phase == GamePhase.Bidding)
                {
                    _statusBannerText.text = _mode.Quick ? "7 tricks • One hand" : "Your turn to bid";
                    SetHumanCardsInteractive(false, highlightLegal: false);
                    _bidPicker.Show(_mode.Quick, _engine.State.Bids[SeatHelper.GetPartner(HumanSeat)], bid =>
                    {
                        _bidPicker.Hide();
                        _metrics.Bid(_countdown.Elapsed);
                        _engine.PlaceBid(HumanSeat, bid);
                    });
                }
                else
                {
                    SetHumanCardsInteractive(true, highlightLegal: true);
                    var trick = _engine.State.CurrentTrick;
                    string prompt = trick.Count == 0 ? "Lead a card" :
                        _legalCards[0].Suit == trick[0].Card.Suit ? $"Follow {trick[0].Card.Suit}" : "Play any suit";
                    _statusBannerText.text = $"<color=#78FFDC>YOUR TURN</color>   /   {prompt}";
                }
            }
            else
            {
                _bidPicker.Hide();
                SetHumanCardsInteractive(false, highlightLegal: false);
                if (phase == GamePhase.Playing)
                    _statusBannerText.text = $"{SeatHelper.GetDefaultSeatName(seat)} to play";
                _turnCoroutine = StartCoroutine(BotTurnRoutine(seat, phase));
            }
        }

        private IEnumerator BotTurnRoutine(int seat, GamePhase phase)
        {
            yield return phase == GamePhase.Playing ? PlayDelay : BidDelay;
            while (_scoreboard.gameObject.activeSelf) yield return null;

            _turnCoroutine = null;
            _engine.State.FillPlayerView(seat, _botView);
            if (phase == GamePhase.Bidding)
            {
                int bid = _bot.ChooseBid(_botView, _mode.Quick);
                _engine.PlaceBid(seat, bid);
            }
            else if (phase == GamePhase.Playing)
            {
                Card card = _bot.ChooseCard(_botView, _mode.Quick);
                _engine.PlayCard(seat, card, autoResolveTrick: false);
            }
        }

        private IEnumerator CollectTrickRoutine(int winnerSeat)
        {
            var banner = _statusBannerText.transform;
            banner.DOKill();
            banner.localScale = Vector3.one * .84f;
            banner.DOScale(1f, .31f).SetEase(Ease.OutBack);
            _statusBannerText.text = winnerSeat == HumanSeat
                ? "You won the trick" : $"{SeatHelper.GetDefaultSeatName(winnerSeat)} won the trick";
            yield return new WaitForSeconds(0.13f);
            bool ourTrick = winnerSeat % 2 == 0;
            if (ourTrick) _audio.Play(SpadesSfx.TrickWin, 0.78f);
            var winner = _trickViews[winnerSeat];
            winner.transform.SetAsLastSibling();
            winner.AnimateTo(CardLayout.GetTrickSlotOffset(winnerSeat), 0f, 1.06f, 0.18f, Ease.OutBack);
            if (!_scoreboard.gameObject.activeSelf)
                _effects.Win(winner.RectTransform, ourTrick);
            for (int i = 0; i < _seatBadges.Length; i++)
                _seatBadges[i].SetTurnActive(i == winnerSeat);

            yield return WinnerHold;
            while (_scoreboard.gameObject.activeSelf) yield return null;
            _audio.Play(SpadesSfx.CardCollect, 0.76f);

            Vector2 targetPos = _seatOrigins[winnerSeat].anchoredPosition;
            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                // Keep the winning card on top and let it leave the table last.
                int seat = (winnerSeat + 1 + i) % SpadesConstants.PlayerCount;
                _trickViews[seat].Collect(targetPos, i);
            }

            yield return new WaitForSeconds(CardView.GatherDuration + CardView.StackInterval * (SpadesConstants.PlayerCount - 1));

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                if (_trickViews[i] != null)
                {
                    _cardPool.Release(_trickViews[i]);
                    _trickViews[i] = null;
                }
            }

            while (_scoreboard.gameObject.activeSelf) yield return null;
            _turnCoroutine = null;
            // Resolution can synchronously end the hand and open the results screen.
            _engine.ResolveCompletedTrick();
            _seatBadges[winnerSeat].PopBid();
            if (_engine.State.Phase == GamePhase.Playing)
            {
                _effects.Capture(_seatBadges[winnerSeat].transform, ourTrick);
                AdvanceTurn();
            }
        }

        private void OnHumanCardClicked(CardView cardView)
        {
            if (_engine.State.Phase != GamePhase.Playing || _engine.State.CurrentTurnSeat != HumanSeat)
                return;

            MoveResult result = _engine.PlayCard(HumanSeat, cardView.Card, autoResolveTrick: false);
            if (result.Success) _metrics.Card();
            else
            {
                _audio.Play(SpadesSfx.IllegalTap);
                cardView.PlayIllegalShake();
                _statusBannerText.text = result.Error switch
                {
                    MoveError.MustFollowSuit => "Must follow lead suit!",
                    MoveError.SpadesNotBroken => "Spades not broken yet!",
                    _ => result.Message
                };
            }
        }

        private void AutoPlayForHuman()
        {
            if (_engine.State.CurrentTurnSeat != HumanSeat) return;

            if (_engine.State.Phase == GamePhase.Bidding)
            {
                _bidPicker.Hide();
                _engine.State.FillPlayerView(HumanSeat, _botView);
                _engine.PlaceBid(HumanSeat, _bot.ChooseBid(_botView, _mode.Quick));
            }
            else if (_engine.State.Phase == GamePhase.Playing)
            {
                Card autoCard = _engine.GetFirstLegalCard(HumanSeat);
                _engine.PlayCard(HumanSeat, autoCard, autoResolveTrick: false);
            }
        }

        private void SetHumanCardsInteractive(bool interactive, bool highlightLegal)
        {
            if (highlightLegal)
                _engine.GetLegalCardsForSeat(HumanSeat, _legalCards);

            for (int i = 0; i < _handViews.Count; i++)
            {
                CardView cv = _handViews[i];
                bool legal = !highlightLegal || _legalCards.Contains(cv.Card);
                cv.SetLegal(legal);
                cv.SetInteractive(interactive && legal);
                if (interactive && legal)
                {
                    Vector2 rest = CardLayout.HandPosition(i, _handViews.Count, _handContainer.rect.width, out float angle);
                    cv.AnimateTo(rest + Vector2.up * 22f, angle, 1f, .2f, Ease.OutBack, .009f * i);
                }
            }
        }

        private void LayoutHumanHand(bool dealing)
        {
            int count = _handViews.Count;
            if (count == 0) return;

            float width = _handContainer.rect.width;
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = CardLayout.HandPosition(i, count, width, out float rot);
                CardView card = _handViews[i];
                card.transform.SetSiblingIndex(i);
                if (dealing)
                    card.Deal(pos, rot, i * DealInterval, _cardSprites, _audio, i);
                else
                    card.AnimateTo(pos, rot, 1f, 0.21f, Ease.OutCubic);
            }
        }

        private CardView ExtractHumanCardView(Card card)
        {
            for (int i = 0; i < _handViews.Count; i++)
            {
                if (_handViews[i].Card == card)
                {
                    CardView cv = _handViews[i];
                    _handViews.RemoveAt(i);
                    return cv;
                }
            }
            return null;
        }

        private void UpdateHud()
        {
            var s = _engine.State;
            int tricks = _engine.Config.CardsPerHand;
            if (_mode.Quick)
            {
                int us = s.TricksWon[0] + s.TricksWon[2];
                int them = s.TricksWon[1] + s.TricksWon[3];
                _scoreTracks.SetProgress(us, them, tricks, s.TrickNumber, tricks);
                _teamScoreText.text = $"<color=#65F7D2>US   {us}</color>\n<size=21>TRICKS</size>";
                _oppScoreText.text = $"<color=#FF938A>THEM   {them}</color>\n<size=21>TRICKS</size>";
            }
            else
            {
                _scoreTracks.SetProgress(s.TeamScores[0].Score, s.TeamScores[1].Score, s.WinningScore, s.TrickNumber, tricks);
                _teamScoreText.text = $"<color=#65F7D2>US   <size=36>{s.TeamScores[0].Score}</size></color>\n<size=21>{s.TeamScores[0].Bags} / 10 bags</size>";
                _oppScoreText.text = $"<color=#FF938A>THEM   <size=36>{s.TeamScores[1].Score}</size></color>\n<size=21>{s.TeamScores[1].Bags} / 10 bags</size>";
            }
            string phase = s.Phase == GamePhase.Bidding ? "BIDDING" :
                s.TrickNumber >= tricks ? "COMPLETE" : $"TRICK {s.TrickNumber + 1} / {tricks}";
            _handProgress.text = $"HAND {s.HandNumber}\n<color=#D2EBFF>{phase}</color>";
            _spadesBrokenText.gameObject.SetActive(s.SpadesBroken);

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                _seatBadges[i].SetBidAndTricks(s.Bids[i], s.TricksWon[i]);
            }
        }

        private void ClearAllCards()
        {
            for (int i = 0; i < _handViews.Count; i++)
                _cardPool.Release(_handViews[i]);
            _handViews.Clear();

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                if (_trickViews[i] != null)
                {
                    _cardPool.Release(_trickViews[i]);
                    _trickViews[i] = null;
                }
            }
        }

        private void StopTurnRoutine()
        {
            if (_turnCoroutine != null)
            {
                StopCoroutine(_turnCoroutine);
                _turnCoroutine = null;
            }
        }
    }
}
