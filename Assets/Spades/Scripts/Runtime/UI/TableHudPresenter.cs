using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    internal sealed class TableHudPresenter
    {
        private const int HumanSeat = 0;
        private readonly SpadesGameEngine _engine;
        private readonly SeatBadgeView[] _seatBadges;
        private readonly Label _statusBannerText;
        private readonly Label _handProgress;
        private readonly TableSkin _scoreTracks;
        private readonly Label _teamScoreText;
        private readonly Label _oppScoreText;
        private readonly Label _spadesBrokenText;
        private readonly TableEffects _effects;
        private readonly SpadesAudio _audio;

        public TableHudPresenter(SpadesGameEngine engine, SeatBadgeView[] seatBadges, Label statusBannerText,
                Label handProgress, TableSkin scoreTracks, Label teamScoreText, Label oppScoreText,
                Label spadesBrokenText, TableEffects effects, SpadesAudio audio, Button[] emoteButtons)
        {
            _engine = engine;
            _seatBadges = seatBadges;
            _statusBannerText = statusBannerText;
            _handProgress = handProgress;
            _scoreTracks = scoreTracks;
            _teamScoreText = teamScoreText;
            _oppScoreText = oppScoreText;
            _spadesBrokenText = spadesBrokenText;
            _effects = effects;
            _audio = audio;

            if (emoteButtons != null)
            {
                for (int i = 0; i < emoteButtons.Length && i < 4; i++)
                {
                    EmoteType emote = (EmoteType)i;
                    emoteButtons[i].clicked += () =>
                    {
                        _audio.Play(SpadesSfx.UiTap);
                        _seatBadges[HumanSeat].ShowEmote(emote);
                    };
                }
            }
        }

        public string Status { set => _statusBannerText.text = value; }

        public void Highlight(int seat)
        {
            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
                _seatBadges[i].SetTurnActive(i == seat);
        }

        public void ShowBid(int seat, int bid)
        {
            _audio.Play(SpadesSfx.BidSelect, seat == HumanSeat ? 0.9f : 0.56f);
            _seatBadges[seat].PopBid();
            _effects.Bid(_seatBadges[seat].Root, bid == 0);
            string label = bid == 0 ? "Nil" : bid.ToString();
            _statusBannerText.text = $"{SeatHelper.GetDefaultSeatName(seat)} bid {label}";
            Refresh();
        }

        public void AnnounceWinner(int winnerSeat)
        {
            MatchUI.Reveal(_statusBannerText);
            _statusBannerText.text = winnerSeat == HumanSeat
                ? "You won the trick" : $"{SeatHelper.GetDefaultSeatName(winnerSeat)} won the trick";
        }

        public void Award(int winnerSeat)
        {
            _seatBadges[winnerSeat].PopBid();
            if (_engine.State.Phase == GamePhase.Playing)
                _effects.Capture(_seatBadges[winnerSeat].Root, winnerSeat % 2 == 0);
        }

        private static void UpdateText(Label label, string value)
        {
            if (label.text == value) return;
            label.text = value;
            MatchUI.Reveal(label,0,1.11f);
        }

        public void Refresh()
        {
            var s = _engine.State;
            int tricks = _engine.Config.CardsPerHand;
            bool quick = _engine.Config.Quick;
            int us = quick ? s.TricksWon[0]+s.TricksWon[2] : s.TeamScores[0].Score;
            int them = quick ? s.TricksWon[1]+s.TricksWon[3] : s.TeamScores[1].Score;
            _scoreTracks.SetProgress(us,them,quick ? tricks : s.WinningScore,s.TrickNumber,tricks);
            string ours = quick ? "TRICKS" : $"{s.TeamScores[0].Bags}/10 BAGS";
            string theirs = quick ? "TRICKS" : $"{s.TeamScores[1].Bags}/10 BAGS";
            UpdateText(_teamScoreText,$"<color=#65F7D2><size=43>{us}</size></color>\n<size=18><color=#CEFFF6>US · {ours}</color></size>");
            UpdateText(_oppScoreText,$"<color=#FF938A><size=43>{them}</size></color>\n<size=18><color=#FFE2DE>THEM · {theirs}</color></size>");
            string phase = s.Phase == GamePhase.Bidding ? "BIDDING" :
                s.TrickNumber >= tricks ? "COMPLETE" : $"TRICK {s.TrickNumber + 1} / {tricks}";
            UpdateText(_handProgress,$"<size=20>HAND {s.HandNumber}</size>\n<size=26><color=#FFFFFF>{phase}</color></size>");
            _spadesBrokenText.Visible(s.SpadesBroken);

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                _seatBadges[i].SetBidAndTricks(s.Bids[i], s.TricksWon[i]);
            }
        }
    }
}
