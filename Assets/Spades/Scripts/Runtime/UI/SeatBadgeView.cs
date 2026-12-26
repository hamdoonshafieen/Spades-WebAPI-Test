using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>
    /// Displays a seat's name, live bid/tricks badge, turn highlight, and preset emote popup.
    /// </summary>
    public sealed class SeatBadgeView : MonoBehaviour
    {
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _bidTricksText;
        [SerializeField] private Image _turnHighlight;
        [SerializeField] private RectTransform _emoteBubble;
        [SerializeField] private Text _emoteText;

        [SerializeField] private AvatarGraphic _avatar;
        private Sequence _emoteTween;
        private int _lastBid = int.MinValue;
        private int _lastTricks = int.MinValue;

        public void ShowAvatar(int index) => _avatar.Show(index);

        private void OnDisable()
        {
            KillTweens();
            _bidTricksText.transform.DOKill();
            _bidTricksText.transform.localScale = Vector3.one;
            _turnHighlight.transform.DOKill();
            _turnHighlight.gameObject.SetActive(false);
            _emoteBubble.gameObject.SetActive(false);
        }
        private void OnDestroy() => KillTweens();

        public void SetName(string displayName)
        {
            if (_nameText != null)
                _nameText.text = displayName;
        }

        public void SetBidAndTricks(int bid, int tricks)
        {
            if (_lastBid == bid && _lastTricks == tricks) return;
            _lastBid = bid;
            _lastTricks = tricks;

            // These are individual counts. The partnership contract is settled at hand end.
            bool nil = bid == SpadesConstants.NilBid;
            _bidTricksText.color = nil && tricks > 0 ? new Color32(255, 148, 139, 255)
                : bid > 0 && tricks >= bid ? new Color32(103, 250, 212, 255)
                : new Color32(255, 218, 136, 255);
            _bidTricksText.text = bid < 0 ? "BID  –" : nil ? $"NIL  ·  {tricks}" : $"{tricks} / {bid}";
        }

        public void PopBid()
        {
            var label = _bidTricksText.transform;
            label.DOKill();
            label.localScale = Vector3.one;
            label.DOPunchScale(Vector3.one * 0.25f, 0.3f, 4, 0.55f);
        }

        public void SetTurnActive(bool active)
        {
            if (_turnHighlight.gameObject.activeSelf == active) return;
            var glow = _turnHighlight.transform;
            glow.DOKill();
            _turnHighlight.gameObject.SetActive(active);
            if (!active) return;
            glow.localScale = Vector3.one * 0.92f;
            glow.DOScale(1f, 0.24f).SetEase(Ease.OutBack).OnComplete(() =>
            {
                glow.DOScale(1.035f, .72f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
            });
        }

        public void ShowEmote(EmoteType emote)
        {
            if (_emoteBubble == null || _emoteText == null) return;

            _emoteText.text = emote switch
            {
                EmoteType.GoodLuck => "GL!",
                EmoteType.NicePlay => "Nice!",
                EmoteType.Oops => "Oops!",
                EmoteType.WellPlayed => "GG!",
                _ => "..."
            };

            KillTweens();
            _emoteBubble.gameObject.SetActive(true);
            _emoteBubble.localScale = Vector3.zero;
            _emoteTween = DOTween.Sequence();
            _emoteTween.Append(_emoteBubble.DOScale(1f, 0.2f).SetEase(Ease.OutBack));
            _emoteTween.AppendInterval(1.4f);
            _emoteTween.Append(_emoteBubble.DOScale(0f, 0.18f).SetEase(Ease.InBack));
            _emoteTween.OnComplete(() =>
            {
                if (_emoteBubble != null)
                    _emoteBubble.gameObject.SetActive(false);
            });
            _emoteTween.SetTarget(this);
        }

        public void KillTweens()
        {
            if (_emoteTween != null && _emoteTween.IsActive())
            {
                _emoteTween.Kill();
                _emoteTween = null;
            }
        }
    }
}
