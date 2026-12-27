using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    internal sealed class TurnCountdown
    {
        private readonly Label _timerText;
        private readonly TableInlay _tableInlay;
        private int _duration;
        private float _remaining;
        private int _displayedSeconds;
        private bool _active;

        public float Elapsed => _duration - _remaining;

        public TurnCountdown(Label timerText, TableInlay inlay)
        {
            _timerText = timerText;
            _tableInlay = inlay;
        }

        public void Start(int seconds)
        {
            _displayedSeconds = -1;
            _duration = seconds;
            _remaining = seconds;
            _active = true;
        }

        public void Stop()
        {
            _active = false;
            _tableInlay.SetCountdown(0);
            DOTween.Kill(_timerText);
            _timerText.style.scale = new Scale(Vector3.one);
            _timerText.Visible(false);
        }

        // Report expiration once, even if the controller waits for a transition.
        public bool Tick(float delta)
        {
            if (!_active) return false;
            _remaining -= delta;
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, _remaining));
            if (seconds != _displayedSeconds)
            {
                _displayedSeconds = seconds;
                _tableInlay.SetCountdown(seconds, _duration);
                _timerText.style.color = (UnityEngine.Color)(seconds <= 5 ? new Color32(255, 131, 114, 255) : new Color32(121, 255, 220, 255));
                _timerText.Visible(true);
                _timerText.text = $"{seconds}s";
                if (seconds > 0 && seconds <= 5)
                {
                    MatchUI.Reveal(_timerText,0,1.24f);
                }
            }

            if (_remaining > 0) return false;
            Stop();
            return true;
        }
    }
}
