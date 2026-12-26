using System.Collections;
using Spades.Core;
using UnityEngine;

namespace Spades.Runtime
{
    internal sealed class TurnController
    {
        private const int HumanSeat = 0;
        private const float BotThinkDelaySeconds = 0.58f;
        private readonly WaitForSeconds BidDelay = new WaitForSeconds(BotThinkDelaySeconds);
        private readonly WaitForSeconds PlayDelay = new WaitForSeconds(BotThinkDelaySeconds - CardView.FlightDuration);
        private readonly SpadesBot _bot = new SpadesBot();
        private readonly PlayerView _botView = new PlayerView();
        private Coroutine _turnCoroutine;
        private int _turnSeconds;
        private readonly MonoBehaviour _host;
        private readonly SpadesGameEngine _engine;
        private readonly CardTablePresenter _cards;
        private readonly TableHudPresenter _hud;
        private readonly ScoreboardView _scoreboard;
        private readonly BidPickerView _bidPicker;
        private readonly TurnCountdown _countdown;
        private readonly PlaytestMetrics _metrics;
        private readonly SpadesAudio _audio;

        public TurnController(MonoBehaviour host, SpadesGameEngine engine, CardTablePresenter cards,
                TableHudPresenter hud, ScoreboardView scoreboard, BidPickerView bidPicker,
                TurnCountdown countdown, PlaytestMetrics metrics, SpadesAudio audio)
        {
            _host = host;
            _engine = engine;
            _cards = cards;
            _hud = hud;
            _scoreboard = scoreboard;
            _bidPicker = bidPicker;
            _countdown = countdown;
            _metrics = metrics;
            _audio = audio;
        }

        public void BeginMatch(int turnSeconds)
        {
            Stop();
            _turnSeconds = turnSeconds;
        }

        public void Stop()
        {
            StopTurnRoutine();
            _countdown.Stop();
            _bidPicker.Hide();
        }

        public void Tick()
        {
            if (!_scoreboard.gameObject.activeSelf && _countdown.Tick(Time.deltaTime))
            {
                _metrics.Timeout();
                AutoPlayForHuman();
            }
        }

        public void Deal(int handNumber)
        {
            Stop();
            _cards.Deal(handNumber, OnHumanCardClicked);
            _turnCoroutine = _host.StartCoroutine(FinishDeal());
        }

        private IEnumerator FinishDeal()
        {
            yield return _cards.WaitForDeal();
            _turnCoroutine = null;
            AdvanceTurn();
        }

        public void BidPlaced(int seat, int bid)
        {
            _hud.ShowBid(seat, bid);
            AdvanceTurn();
        }

        public void CardPlayed(int seat, Card card, bool brokeSpades)
        {
            _countdown.Stop();
            StopTurnRoutine();
            _cards.Throw(seat, card);
            _turnCoroutine = _host.StartCoroutine(FinishPlay(seat, brokeSpades));
        }

        private IEnumerator FinishPlay(int seat, bool brokeSpades)
        {
            yield return _cards.FinishPlay(seat, brokeSpades);
            if (_engine.State.Phase == GamePhase.TrickComplete)
            {
                int winner = _engine.State.LastTrickWinnerSeat;
                yield return _cards.CollectTrickRoutine(winner);
                // Resolution can synchronously end the hand and stop this turn.
                _turnCoroutine = null;
                _engine.ResolveCompletedTrick();
                _hud.Award(winner);
                if (_engine.State.Phase != GamePhase.Playing) yield break;
            }
            _turnCoroutine = null;
            AdvanceTurn();
        }

        private void AdvanceTurn()
        {
            StopTurnRoutine();
            _countdown.Stop();

            GamePhase phase = _engine.State.Phase;
            if (phase != GamePhase.Bidding && phase != GamePhase.Playing)
                return;

            int seat = _engine.State.CurrentTurnSeat;
            _hud.Highlight(seat);

            if (seat == HumanSeat)
            {
                _countdown.Start(_turnSeconds);
                if (phase == GamePhase.Bidding)
                {
                    _hud.Status = _engine.Config.Quick ? "7 tricks • One hand" : "Your turn to bid";
                    _cards.SetHumanCardsInteractive(false, highlightLegal: false);
                    _bidPicker.Show(_engine.Config.Quick, _engine.State.Bids[SeatHelper.GetPartner(HumanSeat)], bid =>
                    {
                        _bidPicker.Hide();
                        _metrics.Bid(_countdown.Elapsed);
                        _engine.PlaceBid(HumanSeat, bid);
                    });
                }
                else
                {
                    _cards.SetHumanCardsInteractive(true, highlightLegal: true);
                    var trick = _engine.State.CurrentTrick;
                    string prompt = trick.Count == 0 ? "Lead a card" :
                        _cards.FirstLegalSuit == trick[0].Card.Suit ? $"Follow {trick[0].Card.Suit}" : "Play any suit";
                    _hud.Status = $"<color=#78FFDC>YOUR TURN</color>   /   {prompt}";
                }
            }
            else
            {
                _bidPicker.Hide();
                _cards.SetHumanCardsInteractive(false, highlightLegal: false);
                if (phase == GamePhase.Playing)
                    _hud.Status = $"{SeatHelper.GetDefaultSeatName(seat)} to play";
                _turnCoroutine = _host.StartCoroutine(BotTurnRoutine(seat, phase));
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
                int bid = _bot.ChooseBid(_botView, _engine.Config.Quick);
                _engine.PlaceBid(seat, bid);
            }
            else if (phase == GamePhase.Playing)
            {
                Card card = _bot.ChooseCard(_botView, _engine.Config.Quick);
                _engine.PlayCard(seat, card, autoResolveTrick: false);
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
                _hud.Status = result.Error switch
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
                _engine.PlaceBid(HumanSeat, _bot.ChooseBid(_botView, _engine.Config.Quick));
            }
            else if (_engine.State.Phase == GamePhase.Playing)
            {
                Card autoCard = _engine.GetFirstLegalCard(HumanSeat);
                _engine.PlayCard(HumanSeat, autoCard, autoResolveTrick: false);
            }
        }

        private void StopTurnRoutine()
        {
            if (_turnCoroutine != null)
            {
                _host.StopCoroutine(_turnCoroutine);
                _turnCoroutine = null;
            }
        }
    }
}
