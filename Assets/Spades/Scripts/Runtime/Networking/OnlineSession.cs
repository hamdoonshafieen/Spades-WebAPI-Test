using System;
using System.Collections;
using Spades.Core;
using UnityEngine;

namespace Spades.Runtime
{
    // Only the online session owns the display state while connected. It never
    // calls PlaceBid, PlayCard or ResolveCompletedTrick on the local engine.
    internal sealed class OnlineSession : IDisposable
    {
        private readonly MonoBehaviour _host;
        private readonly SpadesGameEngine _engine;
        private readonly OnlineLobby _lobby;
        private readonly CardTablePresenter _cards;
        private readonly TableHudPresenter _hud;
        private readonly SeatBadgeView[] _seats;
        private readonly BidPickerView _picker;
        private readonly ScoreboardView _scores;
        private readonly ResultView _results;
        private readonly TurnCountdown _timer;
        private readonly SpadesAudio _audio;
        private readonly TableEffects _effects;
        private readonly Action<bool> _enter;
        private readonly Action _exit;
        private readonly Func<bool, int, string, int> _awardOnline;
        private readonly OnlineConnection _socket = new OnlineConnection();
        private OnlineSnapshot _state;
        private Coroutine _animation;
        private bool _resync;

        public OnlineSession(MonoBehaviour host, SpadesGameEngine engine, OnlineLobby lobby,
            CardTablePresenter cards, TableHudPresenter hud, SeatBadgeView[] seats, BidPickerView picker,
            ScoreboardView scores, ResultView results, TurnCountdown timer, SpadesAudio audio,
            TableEffects effects, Action<bool> enter, Action exit, Func<bool, int, string, int> awardOnline)
        {
            _host = host;
            _engine = engine;
            _lobby = lobby;
            _cards = cards;
            _hud = hud;
            _seats = seats;
            _picker = picker;
            _scores = scores;
            _results = results;
            _timer = timer;
            _audio = audio;
            _effects = effects;
            _enter = enter;
            _exit = exit;
            _awardOnline = awardOnline;
            _socket.Received += Receive;
            _socket.Status += Status;
        }

        public void Connect(string origin, string name, int avatar, bool quick, string action, string code)
        {
            _lobby.Status("Connecting…");
            _ = _socket.Run(origin, name, avatar, quick, action, code);
        }

        public void Tick()
        {
            _socket.Tick();
            _lobby.Tick();
            _timer.Tick(Time.deltaTime); // Display only. The room enforces its own clock.
        }

        private void Status(string text)
        {
            _resync = true;
            _timer.Stop();
            _picker.Hide();
            _scores.Hide();
            _cards.SetHumanCardsInteractive(false, false);
            if (_state == null || _state.phase == "lobby") _lobby.Status(text);
            else if (_state.phase == "done") _results.SetUploadStatus(text, false);
            else _hud.Status = text;
        }

        public void Send(string kind, int value = 0)
        {
            if (_state != null && _socket.Ready) _socket.Send(kind, _state.version, value);
        }

        private void Receive(OnlineSnapshot next)
        {
            if (next.type == "emote")
            {
                if (_state != null && next.seat != _state.seat)
                    _seats[_state.Local(next.seat)].ShowEmote((EmoteType)next.value);
                return;
            }
            var previous = _state;
            var change = next.ChangeFrom(previous, _resync);
            if (change == SnapshotChange.Stale) return;
            _state = next;
            if (change == SnapshotChange.Lobby)
            {
                _lobby.Waiting(next);
                return;
            }

            _resync = false;
            if (change == SnapshotChange.NewMatch)
            {
                _lobby.Hide();
                _enter(next.quick);
            }

            RefreshSeats(next);
            next.Project(_engine.State);
            bool restore = change == SnapshotChange.NewMatch || change == SnapshotChange.RestoreTable;
            if (change != SnapshotChange.Refresh)
            {
                CancelAnimation();
                _picker.Hide();
                _scores.Hide();
                if (restore) RestoreTable(next);
                else AnimateMove(previous, next);
            }
            RefreshPhase(next, restore || previous.phase != next.phase);
        }

        private void RefreshSeats(OnlineSnapshot next)
        {
            for (int i = 0; i < 4; i++)
            {
                var player = next.players[i];
                var badge = _seats[next.Local(i)];
                string name = player.name.Length > 10 ? player.name.Substring(0, 9) + "…" : player.name;
                badge.SetName(player.bot ? player.name : player.online ? name : "Bot • " + name);
                badge.ShowAvatar(player.avatar);
            }
        }

        private void RestoreTable(OnlineSnapshot next)
        {
            var state = _engine.State;
            _cards.Deal(next.handNumber, Click);
            foreach (var card in state.CurrentTrick) _cards.RestorePlay(card);
            if (next.phase == "collect")
                _animation = _host.StartCoroutine(_cards.CollectTrickRoutine(state.CurrentTurnSeat));
        }

        private void AnimateMove(OnlineSnapshot old, OnlineSnapshot next)
        {
            var state = _engine.State;
            switch (old.phase)
            {
                case "bid":
                    _hud.ShowBid(next.Local(old.turn), next.bids[old.turn]);
                    break;
                case "play" when next.trick.Length > 0:
                    var play = state.CurrentTrick[state.CurrentTrick.Count - 1];
                    bool brokeSpades = next.broken && !old.broken;
                    _cards.Throw(play.Seat, play.Card);
                    _audio.Play(SpadesSfx.CardPlay);
                    if (brokeSpades) _audio.Play(SpadesSfx.SpadesBroken);
                    _animation = _host.StartCoroutine(Animate(play.Seat, brokeSpades));
                    break;
                case "collect":
                    _cards.ClearTrick();
                    _hud.Award(next.Local(old.turn));
                    break;
            }
        }

        private void RefreshPhase(OnlineSnapshot next, bool enteringPhase)
        {
            _hud.Refresh();
            _timer.Stop();
            var state = _engine.State;
            switch (next.phase)
            {
                case "done":
                    if (enteringPhase) ShowResults();
                    _results.SetUploadStatus(!next.saved ? "Saving online result…" :
                        next.voted ? "Waiting for other players…" : "Online result saved", false);
                    return;
                case "between":
                    _hud.Status = "Next hand starting soon";
                    _scores.Show(state.TeamScores[0], state.TeamScores[1], state.HandHistory, false, betweenHands: true);
                    return;
                default:
                    RefreshTurn(next);
                    return;
            }
        }

        private void RefreshTurn(OnlineSnapshot next)
        {
            _hud.Highlight(_engine.State.CurrentTurnSeat);
            bool mine = next.turn == next.seat;
            bool canPlay = mine && next.phase == "play";
            _cards.SetHumanCardsInteractive(canPlay, canPlay);
            if (next.phase == "collect") return;

            string action = next.phase == "bid" ? "bid" : "play";
            _hud.Status = mine ? $"Your turn to {action}" : $"{next.players[next.turn].name} to {action}";
            if (!mine) return;

            _timer.Start(Mathf.Max(1, Mathf.CeilToInt(next.remaining / 1000f)));
            if (next.phase == "bid")
                _picker.Show(next.quick, _engine.State.Bids[2], SubmitBid);
        }

        private void SubmitBid(int bid)
        {
            _picker.Hide();
            Send("bid", bid);
        }

        private void Click(CardView view)
        {
            if (_state.phase != "play" || _state.turn != _state.seat || !_socket.Ready) return;
            _cards.SetHumanCardsInteractive(false, false);
            Send("play", view.Card.Index);
        }

        private IEnumerator Animate(int seat, bool broke)
        {
            yield return new WaitForSeconds(CardView.FlightDuration);
            _cards.Land(seat, broke);
            if (_state.phase == "collect")
                yield return _cards.CollectTrickRoutine(_engine.State.CurrentTurnSeat);
            _animation = null;
        }

        private void ShowResults()
        {
            var s = _engine.State;
            bool won = s.WinningTeam == 0;
            if (s.WinningTeam != MatchConfig.Draw) _audio.Play(won ? SpadesSfx.MatchWin : SpadesSfx.MatchLose);
            if (won) _effects.Celebrate();
            _results.Show(won, s.TeamScores[0].Score, s.TeamScores[1].Score,
                s.HandHistory[s.HandHistory.Count - 1],() => Send("again"), _exit, null);
            _results.ShowReward(_awardOnline(_state.quick, s.WinningTeam, _state.match));
        }

        private void CancelAnimation()
        {
            if (_animation != null) _host.StopCoroutine(_animation);
            _animation = null;
        }

        public void Dispose()
        {
            CancelAnimation();
            _socket.Received -= Receive;
            _socket.Status -= Status;
            _socket.Dispose();
        }
    }
}
