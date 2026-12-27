using Spades.Core;
using static Spades.Runtime.MatchUI;
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    internal sealed class OnlineLobby
    {
        private readonly VisualElement _overlay, _options, _modes, _waitingPanel;
        private readonly Label _title, _detail;
        private readonly Button _fast, _classic, _start;
        private readonly Label[] _seats = new Label[4];
        private readonly TextField _code;
        private bool _quick = true;
        private float _deadline;
        private string _waiting;
        private int _seconds;
        public event Action<bool,string,string> Connect;
        public event Action Start, Cancel;

        public OnlineLobby(VisualElement home,VisualElement view,LeaderboardView leaderboard)
        {
            _overlay = view;
            _options = view.Find("options");
            _waitingPanel = view.Find("waiting");
            _modes = view.Find("modes");
            _title = view.Text("title");
            _detail = view.Text("detail");
            _code = view.Require<TextField>("code");
            _code.textEdition.placeholder = "8-character code";
            home.Click("online",Open);
            _fast = view.Click("fast",()=>Mode(true));
            _classic = view.Click("classic",()=>Mode(false));
            view.Click("find",()=>Connect?.Invoke(_quick,"find",""));
            view.Click("create",()=>Connect?.Invoke(_quick,"create",""));
            view.Click("rankings",()=>leaderboard.ShowOnline(_quick));
            view.Click("back",()=>Cancel?.Invoke());
            _start = view.Click("start",()=>Start?.Invoke());
            var join = view.Click("join",()=>Connect?.Invoke(_quick,"join",_code.value));
            join.SetEnabled(false);
            _code.RegisterValueChangedCallback(e=>
            {
                var value = System.Text.RegularExpressions.Regex.Replace(e.newValue,"[^a-fA-F0-9]","").ToUpperInvariant();
                _code.SetValueWithoutNotify(value);
                join.SetEnabled(value.Length==8);
            });
            for(int i=0;i<4;i++) _seats[i] = view.Find("seat"+i).Text("state");
        }

        private void Mode(bool quick)
        {
            _quick = quick;
            _fast.Select(quick);
            _classic.Select(!quick);
            Reveal(_detail);
            _detail.text = quick ? "Seven tricks • One hand • 10s turns" : "First to 250 • 20s turns";
        }

        private void Open()
        {
            _overlay.Open();
            _title.text = "PLAY ONLINE";
            _options.Visible(true);
            _modes.Visible(true);
            _waitingPanel.Visible(false);
            _code.value = "";
            Mode(_quick);
        }

        public void Hide()
        {
            _waiting = null;
            _overlay.Visible(false);
        }

        public void Status(string text)
        {
            _waiting = null;
            _overlay.Visible(true);
            _options.Visible(false);
            _modes.Visible(false);
            _waitingPanel.Visible(false);
            _title.text = "ONLINE";
            _detail.text = text;
        }

        public void Waiting(OnlineSnapshot state)
        {
            Status("");
            _waitingPanel.Visible(true);
            _title.text = state.invite ? "ROOM   " + state.room : "FINDING PLAYERS";
            _start.Visible(state.invite && state.host == state.seat);
            int count = 0;
            foreach (var player in state.players) if(player.online) count++;
            for(int i=0;i<4;i++)
            {
                var seat = _seats[i];
                seat.parent.Paint().Tint(i<count ? Mint : Mist);
                seat.text = i<count ? "IN" : "OPEN";
                seat.style.color = (UnityEngine.Color)(i<count ? Mint : Mist);
                Reveal(seat,i*.06f);
            }
            _waiting = (state.quick ? "QUICK" : "CLASSIC") + $"   /   {count} of 4 players\nBots fill empty seats in ";
            _deadline = Time.unscaledTime + state.remaining / 1000f;
            _seconds = -1;
            Tick();
        }

        public void Tick()
        {
            if (_waiting == null) return;
            int left = Mathf.Max(0,Mathf.CeilToInt(_deadline - Time.unscaledTime));
            if (left == _seconds) return;
            _seconds = left;
            _detail.text = _waiting + left + "s";
        }

    }
}
