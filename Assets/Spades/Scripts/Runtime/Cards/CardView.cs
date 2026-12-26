using System;
using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Spades.Runtime
{
    /// <summary>
    /// Pooled uGUI playing card view with crisp suit sprites, legal/illegal feedback, and DOTween helpers.
    /// </summary>
    public sealed class CardView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform _rectTransform;
        [SerializeField] private Button _button;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private GameObject _frontRoot;
        [SerializeField] private Text _cornerRankText;
        [SerializeField] private Image _cornerSuitImage;
        [SerializeField] private Image _centerSuitImage;
        [SerializeField] private Text _centerRankText;
        [SerializeField] private Image _dimOverlay;

        private Action<CardView> _onClicked;
        private Sequence _activeTween;
        private bool _isLegal = true;
        private bool _faceUp = true;

        public Card Card { get; private set; }
        public RectTransform RectTransform => _rectTransform;
        public bool IsLegal => _isLegal;

        private void Awake()
        {
            if (_rectTransform == null || _button == null)
                throw new InvalidOperationException("CardView requires its RectTransform and Button.");
            _button.onClick.AddListener(HandleClick);
        }

        private void OnDisable() => KillTweens();
        private void OnDestroy() => KillTweens();

        public void Setup(Card card, CardSpriteLibrary library, bool faceUp, bool interactive, Action<CardView> onClicked)
        {
            if (library == null)
                throw new InvalidOperationException($"{nameof(CardView)} requires a {nameof(CardSpriteLibrary)}.");

            Card = card;
            _faceUp = faceUp;
            _onClicked = onClicked;
            _button.interactable = interactive;

            if (faceUp)
            {
                _backgroundImage.sprite = library.CardFront;
                _backgroundImage.color = Color.white;
                _frontRoot.SetActive(true);

                Color suitColor = library.GetSuitColor(card.Suit);
                Sprite suitSprite = library.GetSuitIcon(card.Suit);
                string rankLabel = card.GetRankLabel();

                _cornerRankText.text = rankLabel;
                _cornerRankText.color = suitColor;
                _cornerSuitImage.sprite = suitSprite;
                _cornerSuitImage.color = suitColor;

                _centerSuitImage.sprite = suitSprite;
                _centerSuitImage.color = suitColor;
                _centerRankText.text = card.Rank >= Rank.Jack ? rankLabel : string.Empty;
                _centerRankText.color = suitColor;
            }
            else
            {
                _backgroundImage.sprite = library.CardBack;
                _backgroundImage.color = Color.white;
                _frontRoot.SetActive(false);
            }

            SetLegal(true);
        }

        public void OnPointerDown(PointerEventData pointer)
        {
            if (!_button.interactable || !_isLegal || pointer.button != PointerEventData.InputButton.Left) return;
            transform.DOKill();
            transform.DOScale(1.085f, 0.085f).SetEase(Ease.OutQuad);
        }

        public void OnPointerUp(PointerEventData pointer)
        {
            if (!_button.interactable || pointer.button != PointerEventData.InputButton.Left) return;
            transform.DOKill();
            transform.DOScale(1f, 0.12f).SetEase(Ease.OutQuad);
        }

        public void SetInteractive(bool interactive)
        {
            _button.interactable = interactive;
        }

        public void SetLegal(bool legal)
        {
            _isLegal = legal;
            if (_dimOverlay != null)
            {
                _dimOverlay.gameObject.SetActive(_faceUp && !legal);
            }
        }

        public void KillTweens()
        {
            if (_activeTween != null && _activeTween.IsActive())
            {
                _activeTween.Kill();
                _activeTween = null;
            }
            transform.DOKill();
        }

        public void AnimateTo(Vector2 anchoredPosition, float rotationZ, float scale, float duration, Ease ease = Ease.OutCubic, float delay = 0f)
        {
            KillTweens();
            _activeTween = DOTween.Sequence();
            if (delay > 0f)
                _activeTween.AppendInterval(delay);

            _activeTween.Append(DOTween.To(
                () => _rectTransform.anchoredPosition,
                v => _rectTransform.anchoredPosition = v,
                anchoredPosition,
                duration).SetEase(ease));

            _activeTween.Join(transform.DOLocalRotate(new Vector3(0f, 0f, rotationZ), duration).SetEase(ease));
            _activeTween.Join(transform.DOScale(scale, duration).SetEase(ease));
            _activeTween.SetTarget(this);
        }

        // A single progress tween keeps travel, the edge-on reveal and the landing in sync.
        public void Deal(Vector2 target, float angle, float delay, CardSpriteLibrary sprites,
            SpadesAudio audio, int index)
        {
            KillTweens();
            Vector2 start = _rectTransform.anchoredPosition;
            _frontRoot.SetActive(false);
            _backgroundImage.sprite = sprites.CardBack;
            transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            float progress = 0f;
            bool revealed = false;
            _activeTween = DOTween.Sequence().SetTarget(this);
            _activeTween.AppendInterval(delay);
            _activeTween.AppendCallback(() => audio.Play(SpadesSfx.CardDeal, index % 3 == 0 ? 0.54f : 0.36f));
            _activeTween.Append(DOTween.To(() => progress, t =>
            {
                progress = t;
                float travel = 1f - (1f - t) * (1f - t);
                float arc = 4f * t * (1f - t);
                _rectTransform.anchoredPosition = Vector2.LerpUnclamped(start, target, travel)
                    + new Vector2(-58f * arc, 33f * arc);
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-18f, angle, travel));
                if (!revealed && t >= 0.46f)
                {
                    revealed = true;
                    _backgroundImage.sprite = sprites.CardFront;
                    _frontRoot.SetActive(true);
                }
                float width = Mathf.Clamp(Mathf.Abs(t - 0.46f) * 3.4f, 0.035f, 1f);
                float scale = Mathf.Lerp(0.45f, 1f, travel) + 0.075f * arc;
                transform.localScale = new Vector3(width * scale, scale, 1f);
            }, 1f, DealDuration).SetEase(Ease.Linear));
        }

        public const float DealDuration = 0.36f;
        public const float FlightDuration = 0.235f;
        public const float GatherDuration = 0.38f;
        public const float StackInterval = 0.018f;

        public void ThrowTo(Vector2 target, float angle)
        {
            KillTweens();
            Vector2 start = _rectTransform.anchoredPosition;
            float startScale = transform.localScale.x;
            float startAngle = transform.localEulerAngles.z;
            float spin = start.x > 0 ? -10f : 10f;
            float progress = 0f;
            _activeTween = DOTween.Sequence().SetTarget(this);
            _activeTween.Append(DOTween.To(() => progress, t =>
            {
                progress = t;
                float arc = 4f * t * (1f - t);
                _rectTransform.anchoredPosition = Vector2.Lerp(start, target, t)
                    + new Vector2(spin * 2f, 48f) * arc;
                float rotation = Mathf.LerpAngle(startAngle, angle, t) + spin * arc;
                transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
                transform.localScale = Vector3.one * (Mathf.Lerp(startScale, 0.88f, t) + arc * 0.20f);
            }, 1f, FlightDuration).SetEase(Ease.OutQuad));
            _activeTween.Append(transform.DOScale(0.83f, 0.035f));
            _activeTween.Append(transform.DOScale(0.88f, 0.085f).SetEase(Ease.OutBack));
        }

        public void Collect(Vector2 destination, int order)
        {
            KillTweens();
            _activeTween = DOTween.Sequence().SetTarget(this);
            _activeTween.AppendInterval(order * StackInterval);
            Vector2 stack = new Vector2(order * 3f - 5f, order * 2f);
            _activeTween.Append(DOTween.To(() => _rectTransform.anchoredPosition,
                v => _rectTransform.anchoredPosition = v, stack, 0.14f).SetEase(Ease.OutCubic));
            _activeTween.Join(transform.DOLocalRotate(Vector3.forward * (order * 3f - 6f), 0.14f));
            _activeTween.Join(transform.DOScale(0.81f, 0.14f));
            _activeTween.Append(DOTween.To(() => _rectTransform.anchoredPosition,
                v => _rectTransform.anchoredPosition = v, destination, GatherDuration - 0.14f).SetEase(Ease.InCubic));
            _activeTween.Join(transform.DOScale(0.08f, GatherDuration - 0.14f).SetEase(Ease.InQuad));
        }

        public void PlayIllegalShake()
        {
            KillTweens();
            Vector2 basePos = _rectTransform.anchoredPosition;
            _activeTween = DOTween.Sequence();
            _activeTween.Append(DOTween.To(() => _rectTransform.anchoredPosition, v => _rectTransform.anchoredPosition = v, basePos + new Vector2(-10f, 0f), 0.045f));
            _activeTween.Append(DOTween.To(() => _rectTransform.anchoredPosition, v => _rectTransform.anchoredPosition = v, basePos + new Vector2(10f, 0f), 0.045f));
            _activeTween.Append(DOTween.To(() => _rectTransform.anchoredPosition, v => _rectTransform.anchoredPosition = v, basePos + new Vector2(-6f, 0f), 0.04f));
            _activeTween.Append(DOTween.To(() => _rectTransform.anchoredPosition, v => _rectTransform.anchoredPosition = v, basePos, 0.04f));
            _activeTween.SetTarget(this);
        }

        public void ResetForPool()
        {
            KillTweens();
            _onClicked = null;
            _button.interactable = false;
            if (_dimOverlay != null)
                _dimOverlay.gameObject.SetActive(false);
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }

        private void HandleClick()
        {
            _onClicked?.Invoke(this);
        }
    }
}
