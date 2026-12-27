using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class MainMenuPresenter
    {
        private const string NameKey = "spades_player_name";
        private readonly VisualElement _home, _crest;
        private readonly TextField _name;
        private readonly Button _classic, _quick, _online;
        private readonly Label _hint;
        private readonly TableEffects _effects;
        private Tween _loop;

        public MainMenuPresenter(VisualElement home, LeaderboardView rankings, GameModeConfig classic,
            GameModeConfig quick, SpadesAudio audio, TableEffects effects, Action<GameModeConfig> startMatch)
        {
            _home = home;
            _effects = effects;
            _crest = home.Find("crest");
            _name = home.Require<TextField>("name");
            _hint = home.Text("nameHint");
            _classic = home.Click("classic",()=>startMatch(classic));
            _quick = home.Click("quick",()=>startMatch(quick));
            _online = home.Require<Button>("online");
            home.Text("target").text = $"First to {classic.ClassicTarget}";
            home.Click("rankings",()=> { audio.Play(SpadesSfx.UiTap); effects.Clear(); rankings.Show(); });
            _name.RegisterValueChangedCallback(e=>Validate(e.newValue));
            _name.RegisterCallback<FocusOutEvent>(_=>SaveName());
            Validate(PlayerPrefs.GetString(NameKey,"Player"));
        }

        public string PlayerName => _name.value.Trim();

        private void Validate(string value)
        {
            string clean = System.Text.RegularExpressions.Regex.Replace(value,"[^A-Za-z0-9 _-]","");
            _name.SetValueWithoutNotify(clean);
            bool valid = clean.Trim().Length >= 2;
            _hint.text = valid ? "PLAYER NAME" : "USE 2–20 CHARACTERS";
            _hint.style.color = (UnityEngine.Color)(valid ? Gold : Coral);
            _classic.SetEnabled(valid);
            _quick.SetEnabled(valid);
            _online.SetEnabled(valid);
        }

        private void SaveName()
        {
            if (PlayerName.Length>=2) PlayerPrefs.SetString(NameKey,PlayerName);
        }

        public void Show()
        {
            Stop();
            _home.Visible(true);
            _effects.RevealMenu();
            Reveal(_online,.06f);
            Reveal(_classic,.12f);
            Reveal(_quick,.17f);
            _loop = DOVirtual.Float(0,Mathf.PI*2,6.4f,t=>
            {
                _crest.style.translate = new Translate(5*Mathf.Sin(t),12*Mathf.Sin(2*t));
                _crest.style.rotate = new Rotate(Angle.Degrees(2.8f*Mathf.Sin(t)));
            }).SetEase(Ease.Linear).SetLoops(-1).SetTarget(_crest);
        }

        public void Hide()
        {
            SaveName();
            Stop();
            _home.Visible(false);
        }

        public void Stop() => _loop?.Kill();
    }
}
