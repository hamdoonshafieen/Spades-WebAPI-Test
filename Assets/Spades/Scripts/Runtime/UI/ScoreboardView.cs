using System;
using System.Collections.Generic;
using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class ScoreboardView
    {
        private readonly VisualElement _view;
        private IReadOnlyList<HandResult> _history;
        private Action _onNext;
        private int _index;
        public bool IsOpen => _view.Shown();

        public ScoreboardView(VisualElement view)
        {
            _view = view;
            view.Click("previous",()=>SelectHand(_index-1));
            view.Click("next",()=>SelectHand(_index+1));
            view.Click("close",Hide);
            view.Click("deal",()=>{ Hide(); _onNext?.Invoke(); });
        }

        public void Show(TeamScore team0,TeamScore team1,IReadOnlyList<HandResult> history,
            bool showNextHandButton,Action onNextHand=null,bool quick=false,bool betweenHands=false)
        {
            _onNext = onNextHand;
            _history = history;
            bool hasHands = history.Count>0;
            bool recap = hasHands && (showNextHandButton || betweenHands);
            var latest = hasHands ? history[history.Count-1] : default;
            _view.Text("title").text = recap ? $"HAND {latest.HandNumber} COMPLETE" : "MATCH SCORE";
            int margin = team0.Score-team1.Score;
            _view.Text("lead").text = quick ? "One hand • Highest score wins" : margin==0 ? "All tied up" :
                margin>0 ? $"We lead by {margin}" : $"They lead by {-margin}";
            _view.Find("history").Visible(hasHands);
            var rules = _view.Text("rules");
            rules.Visible(!hasHands);
            if(hasHands) SelectHand(history.Count-1);
            else rules.text = quick ? "Make your bid for 10 points per trick bid plus 1 per extra trick.\n\nMiss it and lose 10 per trick bid. No Nil."
                : "Follow suit when you can. Spades beat other suits.\n\nBid Nil and take no tricks for +100.\nTake a trick and lose 100 instead.";
            _view.Find("close").Visible(!showNextHandButton);
            _view.Find("deal").Visible(showNextHandButton);
            _view.Open();
            DOTween.Kill(this);
            Total(_view.Find("us"),team0,recap ? latest.Team0.NetPoints : 0);
            Total(_view.Find("them"),team1,recap ? latest.Team1.NetPoints : 0);
        }

        private void Total(VisualElement team,TeamScore score,int change)
        {
            team.Text("bags").text = $"BAGS   {score.Bags} / 10";
            int index = 0;
            team.Query(className:"pip").ForEach(p=>p.EnableInClassList("filled",index++<score.Bags));
            var label = team.Text("value");
            label.text = (score.Score-change).ToString();
            if (change!=0)
                DOVirtual.Int(score.Score-change,score.Score,.52f,n=>label.text=n.ToString())
                    .SetDelay(.16f).SetEase(Ease.OutCubic).SetTarget(this).OnComplete(()=>Reveal(label,0,1.14f));
        }

        internal static void Breakdown(VisualElement view,string side,TeamHandScoreBreakdown hand)
        {
            view.Text(side+"0").text = $"{hand.ContractTricks} / {hand.ContractBid}";
            view.Text(side+"1").text = hand.ContractPoints.ToString("+0;-0;0");
            view.Text(side+"2").text = hand.NilPoints.ToString("+0;-0;0");
            view.Text(side+"3").text = (-hand.BagPenaltyPoints).ToString();
            var net = view.Text(side+"4");
            net.text = hand.NetPoints.ToString("+0;-0;0");
            net.style.color = (UnityEngine.Color)(hand.NetPoints<0 ? Coral : hand.NetPoints>0 ? Mint : Color.white);
        }

        private void SelectHand(int index)
        {
            _index = index;
            var hand = _history[index];
            _view.Text("hand").text = $"HAND {hand.HandNumber}";
            _view.Find("previous").style.visibility = index>0 ? Visibility.Visible : Visibility.Hidden;
            _view.Find("next").style.visibility = index<_history.Count-1 ? Visibility.Visible : Visibility.Hidden;
            Breakdown(_view,"us",hand.Team0);
            Breakdown(_view,"them",hand.Team1);
        }

        public void Hide()
        {
            DOTween.Kill(this);
            _view.Visible(false);
        }
    }
}
