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
        private readonly VisualElement _shadow, _front, _dim, _corner, _symbol;
        private readonly Label _rank;
        private Action<CardView> _click;
        private bool _interactive;
        private Vector2 _position;
        private float _angle, _scale;
        public Card Card { get; private set; }

        public CardView(VisualElement slot,ArtMesh shadow)
        {
            Root = slot;
            _shadow = slot.Find("shadow");
            _shadow.generateVisualContent += shadow.Draw;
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
            Lift(0);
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

        private void Lift(float height)
        {
            _shadow.style.translate = new Translate(3+9*height,5+28*height);
            _shadow.style.scale = new Scale(Vector3.one*(1+.06f*height));
            _shadow.style.opacity = 1-.45f*height;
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
                float travel = 1-(1-t)*(1-t)*(1-t);
                float arc = Mathf.Sin(t*Mathf.PI);
                Lift(arc*.68f);
                if (!revealed && t>=.46f)
                {
                    revealed = true;
                    _button.style.backgroundImage = new StyleBackground(sprites.CardFront);
                    _front.Visible(true);
                }
                Pose(end*travel+new Vector2(-65,45)*arc*(1-t),Mathf.Lerp(-18,angle,travel)-arc*8,
                    Mathf.Lerp(.45f,1,travel)+.075f*arc,Mathf.Max(.035f,Mathf.Abs(Mathf.Sin(Mathf.Clamp((t-.46f)*4.6f,-1.57f,1.57f)))));
            }).SetEase(Ease.Linear).SetDelay(delay).SetTarget(this)
                .OnStart(()=>audio.Play(SpadesSfx.CardDeal,index%3==0 ? .54f : .36f));
        }

        internal static Vector2 FlightPoint(Vector2 start,Vector2 delta,Vector2 bow,float t)
        {
            float lift = Mathf.Sin(t*Mathf.PI);
            return start+delta*(t*t*(3-2*t))+bow*(lift*lift);
        }

        public void ThrowTo(Vector2 end,float angle,TableEffects effects)
        {
            DOTween.Kill(this);
            Root.BringToFront();
            var start = _position;
            Vector2 delta = end-start;
            Vector2 bow = new Vector2(-delta.y,delta.x).normalized * Mathf.Min(62,delta.magnitude*.14f);
            float rotation = _angle, size = _scale;
            DOVirtual.Float(0,1,FlightDuration,t=>
            {
                // Accelerate out of the hand, then drop the last few pixels onto the felt.
                float travel = t*t*(3-2*t);
                float lift = Mathf.Sin(t*Mathf.PI);
                Lift(lift);
                effects.Trail(this,start,delta,bow,t);
                Pose(FlightPoint(start,delta,bow,t),
                    Mathf.LerpAngle(rotation,angle,travel)+lift*(11-16*t),
                    Mathf.Lerp(size,.88f,travel)+lift*.23f,1-.09f*lift);
            }).SetEase(Ease.Linear).SetTarget(this).OnKill(()=>effects.EndTrail(this));
        }

        public void TouchDown(Vector2 point,float angle)
        {
            DOTween.Kill(this);
            Lift(0);
            DOVirtual.Float(0,1,.14f,t=>
            {
                float bounce = Mathf.Sin(t*2*Mathf.PI)*(1-t);
                Pose(point,angle,.88f-.055f*bounce,1+.083f*bounce);
            }).SetEase(Ease.Linear).SetTarget(this);
        }

        public void Collect(Vector2 destination,int order)
        {
            DOTween.Kill(this);
            var start = _position;
            float rotation = _angle, size = _scale;
            var stack = new Vector2(order*3-5,order*2);
            var bow = new Vector2(-destination.y,destination.x).normalized*48;
            DOVirtual.Float(0,1,GatherDuration,t=>
            {
                float gather = Mathf.SmoothStep(0,1,t/.4f);
                float fly = Mathf.Clamp01((t-.4f)/.6f);
                float arc = Mathf.Sin(fly*Mathf.PI);
                float travel = fly*fly;
                Lift(arc);
                Pose(Vector2.Lerp(Vector2.Lerp(start,stack,gather),destination,travel)+bow*arc,
                    Mathf.Lerp(rotation,order*3-6,gather)+fly*22,
                    Mathf.Lerp(Mathf.Lerp(size,.84f,gather),.04f,travel)+.08f*arc);
            }).SetEase(Ease.Linear).SetDelay(order*StackInterval).SetTarget(this);
        }

        public void PlayIllegalShake() => MatchUI.Reveal(_button,0,.87f);
    }
}
