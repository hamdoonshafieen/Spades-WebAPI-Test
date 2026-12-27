using System;
using DG.Tweening;
using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    // Binds one authored Card.uxml slot. Only transforms and face data change during play.
    internal sealed class CardView
    {
        public const float DealDuration = .36f, FlightDuration = .235f, GatherDuration = .38f, StackInterval = .018f;
        public readonly VisualElement Root;
        private readonly Button _button;
        private readonly VisualElement _front, _dim, _corner, _symbol;
        private readonly Label _rank;
        private Action<CardView> _click;
        private bool _interactive;
        private Vector2 _position;
        private float _angle, _scale;
        public Card Card { get; private set; }

        public CardView(VisualElement slot)
        {
            Root = slot;
            _button = slot.Click("card",()=>{ if (_interactive) _click?.Invoke(this); });
            _front = slot.Find("front");
            _dim = slot.Find("dim");
            _rank = slot.Text("rank");
            _corner = slot.Find("corner");
            _symbol = slot.Find("symbol");
        }

        public void Setup(Card card,CardSpriteLibrary library,Action<CardView> click)
        {
            Card = card;
            _click = click;
            _rank.text = card.GetRankLabel();
            var color = library.GetSuitColor(card.Suit);
            _rank.style.color = color;
            _corner.style.backgroundImage = _symbol.style.backgroundImage = new StyleBackground(library.GetSuitIcon(card.Suit));
            _corner.style.unityBackgroundImageTintColor = _symbol.style.unityBackgroundImageTintColor = color;
            _button.style.backgroundImage = new StyleBackground(library.CardFront);
            _front.Visible(true);
            SetLegal(true);
            SetInteractive(false);
            Root.Visible(true);
            Root.BringToFront();
            Pose(Vector2.zero,0,1);
        }

        public void Release()
        {
            DOTween.Kill(this);
            Root.Visible(false);
            _click = null;
            _interactive = false;
        }

        public void SetInteractive(bool enabled)
        {
            _interactive = enabled;
            _button.focusable = enabled;
        }
        public void SetLegal(bool legal) => _dim.Visible(!legal);

        public void Pose(Vector2 pos,float angle,float scale,float width=1)
        {
            _position = pos;
            _angle = angle;
            _scale = scale;
            Root.style.translate = new Translate(pos.x,-pos.y);
            Root.style.rotate = new Rotate(Angle.Degrees(-angle));
            Root.style.scale = new Scale(new Vector3(scale*width,scale,1));
        }

        public void AnimateTo(Vector2 end,float angle,float scale,float duration,Ease ease,float delay=0)
        {
            DOTween.Kill(this);
            var start = _position;
            float rotation = _angle, size = _scale;
            DOVirtual.Float(0,1,duration,t=>Pose(Vector2.LerpUnclamped(start,end,t),
                Mathf.LerpUnclamped(rotation,angle,t),Mathf.LerpUnclamped(size,scale,t)))
                .SetEase(ease).SetDelay(delay).SetTarget(this);
        }

        public void Deal(Vector2 end,float angle,float delay,CardSpriteLibrary sprites,SpadesAudio audio,int index)
        {
            _front.Visible(false);
            _button.style.backgroundImage = new StyleBackground(sprites.CardBack);
            Pose(Vector2.zero,-18,.45f);
            bool revealed = false;
            DOVirtual.Float(0,1,DealDuration,t=>
            {
                float travel = 1-(1-t)*(1-t);
                float arc = 4*t*(1-t);
                if (!revealed && t>=.46f)
                {
                    revealed = true;
                    _button.style.backgroundImage = new StyleBackground(sprites.CardFront);
                    _front.Visible(true);
                }
                Pose(end*travel+new Vector2(-58,33)*arc,Mathf.Lerp(-18,angle,travel),
                    Mathf.Lerp(.45f,1,travel)+.075f*arc,Mathf.Clamp(Mathf.Abs(t-.46f)*3.4f,.035f,1));
            }).SetEase(Ease.Linear).SetDelay(delay).SetTarget(this)
                .OnStart(()=>audio.Play(SpadesSfx.CardDeal,index%3==0 ? .54f : .36f));
        }

        public void ThrowTo(Vector2 end,float angle)
        {
            DOTween.Kill(this);
            Root.BringToFront();
            var start = _position;
            float spin = start.x>0 ? -10 : 10;
            float rotation = _angle, size = _scale;
            DOVirtual.Float(0,1,FlightDuration,t=>
            {
                float arc = 4*t*(1-t);
                Pose(Vector2.Lerp(start,end,t)+new Vector2(spin*2,48)*arc,
                    Mathf.LerpAngle(rotation,angle,t)+spin*arc,Mathf.Lerp(size,.88f,t)+arc*.2f);
            }).SetEase(Ease.OutQuad).SetTarget(this);
        }

        public void Collect(Vector2 destination,int order)
        {
            DOTween.Kill(this);
            var start = _position;
            float rotation = _angle, size = _scale;
            var stack = new Vector2(order*3-5,order*2);
            DOVirtual.Float(0,1,GatherDuration,t=>
            {
                float gather = Mathf.Clamp01(t/.37f);
                float fly = Mathf.Clamp01((t-.37f)/.63f);
                Pose(Vector2.Lerp(Vector2.Lerp(start,stack,gather),destination,fly*fly),
                    Mathf.Lerp(rotation,order*3-6,gather),Mathf.Lerp(size,.05f,fly));
            }).SetEase(Ease.Linear).SetDelay(order*StackInterval).SetTarget(this);
        }

        public void PlayIllegalShake() => MatchUI.Reveal(_button,0,.87f);
    }
}
