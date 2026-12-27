using System;
using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class ResultView
    {
        private readonly VisualElement _view, _medal;
        private readonly Label _status;
        private readonly Button _retry;
        private Action _playAgain, _menu, _upload;

        public ResultView(VisualElement view)
        {
            _view = view;
            _medal = view.Find("medal");
            _status = view.Text("status");
            _status.enableRichText = false;
            _retry = view.Click("retry",()=>_upload?.Invoke());
            view.Click("again",()=>_playAgain?.Invoke());
            view.Click("menu",()=>_menu?.Invoke());
        }

        public void Show(bool playerWon,int playerScore,int opponentScore,HandResult last,
            Action onPlayAgain,Action onMenu,Action onRetryUpload)
        {
            _playAgain = onPlayAgain;
            _menu = onMenu;
            _upload = onRetryUpload;
            _view.Open();
            bool draw = last.WinningTeam == MatchConfig.Draw;
            var tint = draw ? Mint : playerWon ? Gold : Coral;
            _medal.Paint().Tint(tint);
            _medal.Paint().Configure(TableSkin.Style.Medal,draw ? 2 : playerWon ? 0 : 1);
            var title = _view.Text("title");
            title.text = draw ? "DRAW" : playerWon ? "VICTORY!" : "DEFEAT";
            title.style.color = (UnityEngine.Color)(tint);
            int gap = Mathf.Abs(playerScore-opponentScore);
            _view.Text("margin").text = draw ? "Level on points" :
                (playerWon ? "You won by " : "Rivals won by ")+gap+(gap==1 ? " point" : " points");
            _view.Text("hand").text = $"FINAL HAND   /   {last.HandNumber}";
            _view.Find("us").Text("value").text = playerScore.ToString();
            _view.Find("them").Text("value").text = opponentScore.ToString();
            ScoreboardView.Breakdown(_view,"us",last.Team0);
            ScoreboardView.Breakdown(_view,"them",last.Team1);
            SetUploadStatus("",false);
            Reveal(title,.08f,playerWon ? .45f : 1.12f);
            DOTween.Kill(_medal);
            DOVirtual.Float(0,2.65f,.45f,x=>_medal.style.scale = new Scale(Vector3.one*x))
                .SetTarget(_medal).SetEase(Ease.OutBack);
        }

        public void ShowReward(int chips)
        {
            var reward = _view.Text("reward");
            reward.text = $"+{chips}";
            Reveal(reward.parent,.25f);
        }
        public void SetUploadStatus(string text,bool showRetry)
        {
            _status.text = text;
            _retry.Visible(showRetry);
        }
        public void Hide()
        {
            DOTween.Kill(_medal);
            _view.Visible(false);
        }
    }
}
