using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    // Authored layers separate badge and flight effects, card highlights and celebrations.
    internal sealed class TableEffects
    {
        public CardSkinDefinition Deck { get; set; }
        private enum Cue { Landing, Trump, Win, Capture, Celebration, Confetti, Bid, Glint }
        private static readonly Color32 Gold = new Color32(255, 210, 81, 255);
        private static readonly Color32 Mint = new Color32(68, 255, 210, 255);
        private static readonly Color32 Coral = new Color32(255, 114, 114, 255);
        private static readonly Color32 Violet = new Color32(178, 137, 255, 255);
        private static readonly Color32 White = new Color32(255, 250, 224, 255);
        private readonly Burst[] _bursts = { new Burst(), new Burst(), new Burst(), new Burst(), new Burst() };
        private int _next;

        private sealed class Burst
        {
            public Vector2 Origin;
            public float Progress, Radius, Angle;
            public Color32 Tint;
            public Cue Kind;
            public VisualElement Layer;
            public Tween Animation;
        }

        private readonly VisualElement view, highlights;
        private readonly ArtMesh buffer = new ArtMesh();

        public TableEffects(VisualElement element,VisualElement flightTrail,VisualElement cardLight)
        {
            view = element;
            trail = flightTrail;
            highlights = cardLight;
            trail.generateVisualContent += ribbon.Draw;
            trail.generateVisualContent += Draw;
            highlights.generateVisualContent += Draw;
            view.generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext ctx)
        {
            Populate(buffer,ctx.visualElement);
            buffer.Draw(ctx);
        }

        private Vector2 Local(VisualElement source)
        {
            Vector2 center = source.worldBound.center-highlights.worldBound.center;
            return new Vector2(center.x,-center.y);
        }

        public void Land(VisualElement card, bool trumpBreak)
        {
            Launch(trumpBreak ? Cue.Trump : Cue.Landing, Local(card), trumpBreak ? 186 : 74,
                trumpBreak ? Violet : (Color32)Deck.Accent, trumpBreak ? .68f : .34f, angle: Rotation(card));
        }

        private static float Rotation(VisualElement card) => -card.style.rotate.value.angle.value*Mathf.Deg2Rad;

        public void Bid(VisualElement badge, bool nil) =>
            Launch(Cue.Bid, Local(badge), 146, nil ? Gold : Mint, 0.40f);

        public void Win(VisualElement card, bool ours) =>
            Launch(Cue.Win, Local(card), ours ? 104 : 82, ours ? Gold : Coral, .58f, angle: Rotation(card));

        public void Capture(VisualElement badge, bool ours) =>
            Launch(Cue.Capture, Local(badge), 147, ours ? Mint : Coral, 0.38f);

        public void RevealMenu()
        {
            // Short sweep across the three bevels at the start of each menu cycle.
            float crest = view.layout.height * .218f;
            Launch(Cue.Glint, new Vector2(-141, crest+72), 34, Mint, 0.54f, 0.16f);
            Launch(Cue.Glint, new Vector2(14, crest+120), 44, Gold, 0.64f, 0.28f);
            Launch(Cue.Glint, new Vector2(155, crest-43), 29, White, 0.52f, 0.47f);
        }

        public void Celebrate()
        {
            Clear();
            float x = Mathf.Min(393f, view.layout.width * 0.36f);
            Launch(Cue.Celebration, new Vector2(0, 260), 462, Gold, 1.15f);
            Launch(Cue.Confetti, new Vector2(-x, -240), 810, Mint, 1.85f, 0.08f);
            Launch(Cue.Confetti, new Vector2(x, -240), 810, Gold, 1.9f, 0.16f);
            Launch(Cue.Celebration, new Vector2(-x, 405), 248, Mint, 0.85f, 0.31f);
            Launch(Cue.Celebration, new Vector2(x, 395), 240, Coral, 0.9f, 0.5f);
        }

        private void Launch(Cue kind, Vector2 origin, float radius, Color32 tint, float duration, float delay = 0, float angle = 0)
        {
            Burst b = _bursts[_next];
            _next = (_next + 1) % _bursts.Length;
            b.Animation?.Kill();
            b.Layer = kind switch
            {
                Cue.Bid or Cue.Capture => trail,
                Cue.Landing or Cue.Trump or Cue.Win => highlights,
                _ => view
            };
            b.Kind = kind;
            b.Angle = angle;
            b.Origin = origin;
            b.Radius = radius;
            b.Tint = tint;
            b.Progress = 0;
            b.Animation = DOTween.To(() => b.Progress, t =>
            {
                b.Progress = t;
                b.Layer.MarkDirtyRepaint();
            }, 1f, duration).SetDelay(delay).SetEase(Ease.Linear).SetTarget(this)
                .OnKill(() => { b.Animation = null; b.Layer.MarkDirtyRepaint(); });
        }

        public void Clear()
        {
            if (flying!=null) EndTrail(flying);
            foreach (var b in _bursts) b.Animation?.Kill();
        }

        // The same graduated rounded edge makes a soft penumbra under cards and
        // a luminous border above them. Each strip closes with one shared seam.
        public static ArtMesh BuildShadow()
        {
            var mesh = new ArtMesh();
            var ink = new Color32(0,6,22,255);
            Band(mesh,Vector2.zero,new Vector2(74,105),12,0,0,14,Fade(ink,.35f),Fade(ink,0));
            // Fill the inner contour so a raised card casts a continuous shadow.
            for (int k=2;k<54;k+=2) mesh.AddTriangle(0,k,k+2);
            return mesh;
        }

        private readonly VisualElement trail;
        private readonly ArtMesh ribbon = new ArtMesh();
        private CardView flying;

        public void EndTrail(CardView card)
        {
            if (flying!=card) return;
            flying = null;
            ribbon.Clear();
            trail.MarkDirtyRepaint();
        }

        // Sample the actual throw curve behind the moving card. No second clock
        // or position history, so the taper is independent of device frame rate.
        public void Trail(CardView card,Vector2 start,Vector2 delta,Vector2 bow,float progress)
        {
            flying = card;
            ribbon.Clear();
            float opacity = Mathf.Sin(progress*Mathf.PI);
            var normal = new Vector2(-delta.y,delta.x).normalized;
            for (int strand=-1;strand<=1;strand++)
            {
                bool center = strand==0;
                var color = center ? (Deck.Id==0 ? Mint : (Color32)Deck.Accent) : strand<0 ? Gold : White;
                for (int i=0;i<=12;i++)
                {
                    float f = i/12f;
                    float t = Mathf.Max(0,progress-(1-f)*(strand<0 ? .57f : .49f));
                    var p = CardView.FlightPoint(start,delta,bow,t)+normal*(strand*(32+26*f));
                    var width = normal*(center ? 48 : 4)*f;
                    var tint = Fade(color,f*opacity*(center ? .38f : .96f));
                    int k = ribbon.currentVertCount;
                    ribbon.AddVert(p-width,tint,Vector2.zero);
                    ribbon.AddVert(p+width,tint,Vector2.zero);
                    if (i==0) continue;
                    ribbon.AddTriangle(k-2,k-1,k);
                    ribbon.AddTriangle(k,k-1,k+1);
                }
            }
            trail.MarkDirtyRepaint();
        }

        private static Color32 Fade(Color32 color,float alpha)
        {
            color.a = (byte)(255*Mathf.Clamp01(alpha));
            return color;
        }

        private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        private static Vector2 Turn(Vector2 v,Vector2 axis) =>
            new Vector2(v.x*axis.x-v.y*axis.y,v.x*axis.y+v.y*axis.x);

        private static void Band(ArtMesh mesh,Vector2 center,Vector2 half,float radius,float angle,
            float inner,float outer,Color32 a,Color32 b)
        {
            var axis = Direction(angle);
            int first = mesh.currentVertCount;
            for (int i=0;i<28;i++)
            {
                int corner = i/7;
                var pivot = new Vector2((corner==0 || corner==3 ? 1 : -1)*(half.x-radius),
                    (corner<2 ? 1 : -1)*(half.y-radius));
                var normal = Direction((corner+i%7/6f)*Mathf.PI*.5f);
                mesh.AddVert(center+Turn(pivot+normal*(radius+inner),axis),a,Vector2.zero);
                mesh.AddVert(center+Turn(pivot+normal*(radius+outer),axis),b,Vector2.zero);
            }
            for (int k=first;k<first+56;k+=2)
            {
                int end = k==first+54 ? first : k+2;
                mesh.AddTriangle(k,k+1,end);
                mesh.AddTriangle(end,k+1,end+1);
            }
        }

        private void Populate(ArtMesh mesh,VisualElement layer)
        {
            mesh.Clear();
            foreach (var b in _bursts)
            {
                if (b.Layer != layer || b.Animation == null || b.Progress <= 0 || b.Progress >= 1) continue;
                switch (b.Kind)
                {
                    case Cue.Confetti: Streamers(mesh,b); break;
                    case Cue.Glint:
                        Flare(mesh,b.Origin,b.Radius,b.Tint,Mathf.Sin(b.Progress*Mathf.PI),b.Progress*.65f);
                        break;
                    case Cue.Bid:
                    case Cue.Capture: Badge(mesh,b); break;
                    case Cue.Celebration: Shower(mesh,b); break;
                    default: CardLight(mesh,b,Deck); break;
                }
            }
        }

        // Use the same effect in the preview without changing the equipped deck.
        public static void PreviewLight(VisualElement target,CardSkinDefinition deck,bool unlock)
        {
            var burst = new Burst { Kind=Cue.Landing, Tint=deck.Accent, Radius=unlock ? 175 : 110 };
            var mesh = new ArtMesh();
            void DrawPreview(MeshGenerationContext ctx)
            {
                mesh.Clear();
                CardLight(mesh,burst,deck,1.56f);
                mesh.Draw(ctx);
            }
            DOTween.Kill(target);
            target.generateVisualContent += DrawPreview;
            DOVirtual.Float(0,1,unlock ? .85f : .43f,t=>
            {
                burst.Progress = t;
                target.MarkDirtyRepaint();
            }).SetTarget(target).SetEase(Ease.Linear).OnKill(()=>
            {
                target.generateVisualContent -= DrawPreview;
                target.MarkDirtyRepaint();
            });
        }

        private static void CardLight(ArtMesh mesh,Burst b,CardSkinDefinition deck,float previewScale=0)
        {
            float t = b.Progress;
            bool win = b.Kind==Cue.Win, trump = b.Kind==Cue.Trump;
            float fade = win ? Mathf.Clamp01((1-t)*4) : (1-t)*(1-t);
            float size = win ? .88f+.18f*Mathf.SmoothStep(0,1,t*4) : .88f;
            var half = new Vector2(76,108)*(previewScale>0 ? previewScale : size);
            float angle = b.Angle*(win ? Mathf.Clamp01(1-t*4) : 1);
            float reach = win ? 38 : trump ? 64 : 27;
            Band(mesh,b.Origin,half,13,angle,-2,reach,Fade(b.Tint,.78f*fade),Fade(b.Tint,0));
            Band(mesh,b.Origin,half,13,angle,-2,4,Fade(White,fade),Fade(b.Tint,fade));
            var axis = Direction(angle);
            // Two lights chase one another along opposite edges of the winning card.
            if (win)
            {
                float phase = Mathf.PI*(t-.25f);
                var dir = Direction(phase);
                var edge = dir/Mathf.Max(Mathf.Abs(dir.x)/half.x,Mathf.Abs(dir.y)/half.y);
                var offset = Turn(edge,axis);
                Flare(mesh,b.Origin+offset,39,b.Tint,fade,phase);
                Flare(mesh,b.Origin-offset,29,b.Tint,fade,phase);
            }
            var finish = trump ? DeckFinish.Classic : deck.Finish;
            int count = trump ? 24 : win ? 16 : 10;
            if (finish==DeckFinish.Foil)
            {
                float phase = t*Mathf.PI*2;
                var edge = new Vector2(half.x,Mathf.Lerp(-half.y,half.y,t));
                Flare(mesh,b.Origin+Turn(edge,axis),32,Gold,Mathf.Sin(phase*.5f),phase);
                count += 6;
            }
            for (int i=0;i<count;i++)
            {
                float life = Mathf.Clamp01(t*1.26f-i%5*.065f);
                if (life<=0 || life>=1) continue;
                float pulse = Mathf.Sin(life*Mathf.PI);
                var dir = Direction(i*2.39996f+.45f);
                float start = 1/Mathf.Max(Mathf.Abs(dir.x)/half.x,Mathf.Abs(dir.y)/half.y);
                float distance = b.Radius*(.45f+.55f*(i%7)/6f)*life*(2-life);
                var p = b.Origin+Turn(dir*(start+distance),axis);
                if (win) p.y += 72*life*life;
                if (trump) p.y -= 85*life*life;
                var color = i%3==0 ? White : trump && i%2==0 ? Mint : b.Tint;
                if (finish!=DeckFinish.Classic && i%3!=0) color = deck.Accent;
                if (finish==DeckFinish.Petals && i%2==0)
                {
                    p += new Vector2(24*Mathf.Sin(life*6+i),-106*life*life);
                    Ray(mesh,p,Direction(i+life*4)*14*pulse,8*pulse,color,pulse);
                    continue;
                }
                if (finish==DeckFinish.Embers) p.y += 86*life*life;
                if (finish==DeckFinish.Waves) p.x += 18*Mathf.Sin(life*6+i);
                if (finish==DeckFinish.Ice && i%2==1)
                    Ray(mesh,p,dir*24*pulse,6*pulse,color,pulse);
                else if (i%3==1 || finish==DeckFinish.Stars) Flare(mesh,p,win || trump ? 22 : 12,color,pulse,life*.8f);
                else Ray(mesh,p,Turn(dir,axis)*(win ? 9 : 17)*pulse,2.8f*pulse,color,pulse);
            }
        }

        private static void Badge(ArtMesh mesh,Burst b)
        {
            float t = b.Progress, fade = 1-t;
            var half = new Vector2(153,54);
            float spread = (b.Kind==Cue.Bid ? 12 : 26)*t*(2-t);
            Band(mesh,b.Origin,half,54,0,0,spread+18,Fade(b.Tint,fade*.67f),Fade(b.Tint,0));
            Band(mesh,b.Origin,half,54,0,spread,spread+4,Fade(White,fade),Fade(b.Tint,fade));
            for (int i=-1;i<=1;i+=2)
            {
                var p = b.Origin+new Vector2(i*(220*t-110),i*(54+spread));
                Flare(mesh,p,b.Kind==Cue.Bid ? 20 : 34,b.Tint,Mathf.Sin(t*Mathf.PI),t);
            }
        }

        private static void Shower(ArtMesh mesh,Burst b)
        {
            for (int i=0;i<22;i++)
            {
                float t = Mathf.Clamp01(b.Progress*1.2f-i%5*.05f);
                if (t<=0 || t>=1) continue;
                var dir = Direction(i*2.39996f);
                var p = b.Origin+dir*b.Radius*(.26f+t*(1.55f-t)*(.75f+i%4*.19f));
                p.y -= t*t*130;
                float pulse = Mathf.Sin(t*Mathf.PI);
                if (i%2==0) Flare(mesh,p,18+i%5*4,b.Tint,pulse,t+i);
                else Ray(mesh,p,dir*23*pulse,3*pulse,White,pulse);
            }
        }

        private static void Flare(ArtMesh m,Vector2 p,float radius,Color32 color,float intensity,float angle)
        {
            float size = radius*intensity;
            int first = m.currentVertCount;
            m.AddVert(p,Fade(color,.68f*intensity),Vector2.zero);
            var clear = Fade(color,0);
            for (int i=0;i<16;i++)
            {
                m.AddVert(p+Direction(i*Mathf.PI/8)*size*1.65f,clear,Vector2.zero);
                if (i>0) m.AddTriangle(first,first+i,first+i+1);
            }
            m.AddTriangle(first,first+16,first+1);
            Ray(m,p,Direction(angle)*size,size*.16f,White,intensity);
            Ray(m,p,Direction(angle+Mathf.PI*.5f)*size*1.22f,size*.12f,White,intensity);
        }

        private static void Ray(ArtMesh m,Vector2 p,Vector2 axis,float width,Color32 color,float opacity)
        {
            var side = new Vector2(-axis.y,axis.x).normalized*width;
            int n = m.currentVertCount;
            var tip = Fade(color,opacity*.12f);
            var core = Fade(color,opacity);
            m.AddVert(p-axis,tip,Vector2.zero);
            m.AddVert(p+side,core,Vector2.zero);
            m.AddVert(p+axis,tip,Vector2.zero);
            m.AddVert(p-side,core,Vector2.zero);
            m.AddTriangle(n,n+1,n+3);
            m.AddTriangle(n+1,n+2,n+3);
        }

        private static void Streamers(ArtMesh mesh,Burst b)
        {
            float side = Mathf.Sign(b.Origin.x);
            for (int i=0;i<32;i++)
            {
                float t = Mathf.Clamp01(b.Progress*1.24f-i%7*.04f);
                if (t<=0 || t>=1) continue;
                float spin = i+t*(9+i%9);
                float x = -side*(i%11*75-85)*t+Mathf.Sin(spin)*26;
                float y = b.Radius*t*(3.15f+i%5*.21f-4.05f*t);
                var p = b.Origin+new Vector2(x,y);
                var tint = (i%4) switch { 0 => Coral, 1 => Gold, 2 => Mint, _ => Violet };
                var color = Fade(tint,Mathf.Clamp01((1-t)*4)*Mathf.Min(1,t*12));
                var axis = Direction(spin)*(9+i%5);
                var across = Direction(spin+Mathf.PI*.5f)*(1+5*Mathf.Abs(Mathf.Cos(spin*1.3f)));
                int n = mesh.currentVertCount;
                mesh.AddVert(p-axis-across,color,Vector2.zero);
                mesh.AddVert(p-axis+across,color,Vector2.zero);
                mesh.AddVert(p+axis+across,color,Vector2.zero);
                mesh.AddVert(p+axis-across,color,Vector2.zero);
                mesh.AddTriangle(n,n+1,n+2);
                mesh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
