using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    internal sealed class TableHudPresenter
    {
        private const int HumanSeat = 0;
        private readonly SpadesGameEngine _engine;
        private readonly SeatBadgeView[] _seatBadges;
        private readonly Text _statusBannerText;
        private readonly Text _handProgress;
        private readonly TableSkin _scoreTracks;
        private readonly Text _teamScoreText;
        private readonly Text _oppScoreText;
        private readonly Text _spadesBrokenText;
        private readonly TableEffects _effects;
        private readonly SpadesAudio _audio;

        public TableHudPresenter(SpadesGameEngine engine, SeatBadgeView[] seatBadges, Text statusBannerText,
                Text handProgress, TableSkin scoreTracks, Text teamScoreText, Text oppScoreText,
                Text spadesBrokenText, TableEffects effects, SpadesAudio audio, Button[] emoteButtons)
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
                    emoteButtons[i].onClick.AddListener(() =>
                    {
                        _audio.Play(SpadesSfx.UiTap);
                        _seatBadges[HumanSeat].ShowEmote(emote);
                    });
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
            _effects.Bid(_seatBadges[seat].transform, bid == 0);
            string label = bid == 0 ? "Nil" : bid.ToString();
            _statusBannerText.text = $"{SeatHelper.GetDefaultSeatName(seat)} bid {label}";
            Refresh();
        }

        public void AnnounceWinner(int winnerSeat)
        {
            var banner = _statusBannerText.transform;
            banner.DOKill();
            banner.localScale = Vector3.one * .84f;
            banner.DOScale(1f, .31f).SetEase(Ease.OutBack);
            _statusBannerText.text = winnerSeat == HumanSeat
                ? "You won the trick" : $"{SeatHelper.GetDefaultSeatName(winnerSeat)} won the trick";
        }

        public void Award(int winnerSeat)
        {
            _seatBadges[winnerSeat].PopBid();
            if (_engine.State.Phase == GamePhase.Playing)
                _effects.Capture(_seatBadges[winnerSeat].transform, winnerSeat % 2 == 0);
        }

        public void Refresh()
        {
            var s = _engine.State;
            int tricks = _engine.Config.CardsPerHand;
            if (_engine.Config.Quick)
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
    }
}
