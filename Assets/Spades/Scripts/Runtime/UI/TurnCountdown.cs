using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    internal sealed class TurnCountdown
    {
        private readonly Text _timerText;
        private readonly TableInlay _tableInlay;
        private int _duration;
        private float _remaining;
        private int _displayedSeconds;
        private bool _active;

        public float Elapsed => _duration - _remaining;

        public TurnCountdown(Text timerText, TableInlay inlay)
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
            _timerText.transform.DOKill();
            _timerText.transform.localScale = Vector3.one;
            _timerText.gameObject.SetActive(false);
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
                _timerText.color = seconds <= 5 ? new Color32(255, 131, 114, 255) : new Color32(121, 255, 220, 255);
                _timerText.gameObject.SetActive(true);
                _timerText.text = $"{seconds}s";
                if (seconds > 0 && seconds <= 5)
                {
                    var timer = _timerText.transform;
                    timer.DOKill();
                    timer.localScale = Vector3.one;
                    timer.DOPunchScale(Vector3.one * 0.22f, 0.28f, 3, 0.5f);
                }
            }

            if (_remaining > 0) return false;
            Stop();
            return true;
        }
    }
}
