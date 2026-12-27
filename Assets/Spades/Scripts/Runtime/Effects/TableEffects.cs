using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    // All particles share one non-interactive mesh. Coordinates are in canvas units.
    internal sealed class TableEffects
    {
        private enum Cue { Landing, Trump, Win, Capture, Celebration, Confetti, Bid, Glint }
        private enum Shape { Star, Glow, Ring, Ribbon, Spark }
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
            public float Progress, Radius;
            public Color32 Tint;
            public Cue Kind;
            public Tween Animation;
        }

        private readonly VisualElement view;
        private readonly ArtMesh buffer = new ArtMesh();

        public TableEffects(VisualElement element)
        {
            view = element;
            view.generateVisualContent += ctx =>
            {
                Populate(buffer);
                buffer.Draw(ctx);
            };
        }

        private Vector2 Local(VisualElement source)
        {
            Vector2 center = source.worldBound.center-view.worldBound.center;
            return new Vector2(center.x,-center.y);
        }

        public void Land(VisualElement card, bool trumpBreak)
        {
            if (trumpBreak)
            {
                Launch(Cue.Trump, Local(card), 306, Violet, 0.78f);
                Launch(Cue.Landing, Local(card), 185, Mint, 0.36f);
            }
            else Launch(Cue.Landing, Local(card), 124, White, 0.24f);
        }

        public void Bid(VisualElement badge, bool nil) =>
            Launch(Cue.Bid, Local(badge), 146, nil ? Gold : Mint, 0.40f);

        public void Win(VisualElement card, bool ours) =>
            Launch(Cue.Win, Local(card), ours ? 192 : 142, ours ? Gold : Coral, 0.56f);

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

        private void Launch(Cue kind, Vector2 origin, float radius, Color32 tint, float duration, float delay = 0)
        {
            Burst b = _bursts[_next];
            _next = (_next + 1) % _bursts.Length;
            b.Animation?.Kill();
            b.Kind = kind;
            b.Origin = origin;
            b.Radius = radius;
            b.Tint = tint;
            b.Progress = 0;
            b.Animation = DOTween.To(() => b.Progress, t =>
            {
                b.Progress = t;
                view.MarkDirtyRepaint();
            }, 1f, duration).SetDelay(delay).SetEase(Ease.Linear).SetTarget(this)
                .OnKill(() => { b.Animation = null; view.MarkDirtyRepaint(); });
        }

        public void Clear()
        {
            foreach (var b in _bursts) b.Animation?.Kill();
        }

        private void Populate(ArtMesh mesh)
        {
            mesh.Clear();
            foreach (var b in _bursts)
            {
                if (b.Animation == null || b.Progress <= 0 || b.Progress >= 1) continue;
                if (b.Kind == Cue.Confetti) Streamers(mesh, b);
                else if (b.Kind == Cue.Glint)
                {
                    float brightness = Mathf.Sin(b.Progress * Mathf.PI);
                    float size = b.Radius * brightness;
                    float rotation = b.Progress * 0.8f;
                    Quad(mesh, Shape.Glow, b.Origin, 0, size * 2, size * 2, b.Tint, brightness * 0.55f);
                    Quad(mesh, Shape.Spark, b.Origin, rotation, size, size * 0.14f, White, brightness);
                    Quad(mesh, Shape.Spark, b.Origin, rotation + Mathf.PI / 2, size, size * 0.14f, White, brightness);
                }
                else Impact(mesh, b);
            }
        }

        private static void Impact(ArtMesh mesh, Burst b)
        {
            float t = b.Progress;
            float fade = (1 - t) * (1 - t);
            bool small = b.Kind == Cue.Landing || b.Kind == Cue.Bid || b.Kind == Cue.Capture;
            bool badge = b.Kind == Cue.Bid || b.Kind == Cue.Capture;
            bool trump = b.Kind == Cue.Trump;
            float radius = b.Radius * (1 - 0.65f * fade);
            float height = badge ? 0.48f : 1f;
            // Keep the centre legible. Strong flashes live only on the expanding rim.
            Quad(mesh, Shape.Glow, b.Origin, 0, radius, radius * height, b.Tint, fade * (small ? 0.22f : 0.42f));
            Quad(mesh, Shape.Ring, b.Origin, 0, radius, radius * height, b.Tint, fade * (small ? 0.55f : 0.95f));
            if (trump)
                Quad(mesh, Shape.Ring, b.Origin, 0, radius * 0.78f, radius * 0.78f, Mint, fade);
            int count = small ? 8 : trump ? 24 : b.Kind == Cue.Celebration ? 32 : 16;
            for (int i = 0; i < count; ++i)
            {
                float life = Mathf.Clamp01(t * 1.16f - (i % 5) * 0.04f);
                if (life <= 0 || life >= 1) continue;
                float wave = Mathf.Sin(life * Mathf.PI);
                float angle = i * 2.399963f + (trump ? life * 1.55f : 0);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * height);
                float travel = 1 - (1 - life) * (1 - life);
                float distance = b.Radius * (0.43f + (0.41f + i % 4 * 0.09f) * travel);
                Vector2 p = b.Origin + dir * distance;
                if (!small) p.y -= life * life * b.Radius * 0.26f;
                Color32 tint = i % 3 == 0 ? White : trump && i % 2 == 0 ? Mint : b.Tint;
                if (small || i % 3 == 1)
                {
                    float length = wave * (small ? 13 : 36);
                    Quad(mesh, Shape.Spark, p, angle, length, small ? 2.6f : 4.5f, tint, wave);
                }
                else
                {
                    float size = (11 + i % 4 * 4) * wave;
                    Quad(mesh, Shape.Star, p, angle + life * 3, size, size, tint, wave);
                    if (i % 4 == 0)
                        Quad(mesh, Shape.Glow, p, 0, size * 2, size * 2, tint, wave * 0.38f);
                }
            }
        }

        private static void Streamers(ArtMesh mesh, Burst b)
        {
            float side = Mathf.Sign(b.Origin.x);
            for (int i = 0; i < 34; i++)
            {
                float t = Mathf.Clamp01(b.Progress * 1.15f - (i % 6) * 0.03f);
                if (t <= 0 || t >= 1) continue;
                float spin = t * (8 + i % 7) + i;
                float x = -side * t * (i % 11 * 73 - 96) + Mathf.Sin(spin) * 20;
                float y = b.Radius * t * (3.35f + i % 5 * 0.17f - 4.1f * t);
                Color32 c = (i % 4) switch { 0 => Coral, 1 => Gold, 2 => Mint, _ => Violet };
                Quad(mesh, Shape.Ribbon, b.Origin + new Vector2(x, y), spin, 10 + i % 4 * 2,
                    1 + 5 * Mathf.Abs(Mathf.Cos(spin * 1.3f)), c, Mathf.Clamp01((1 - t) * 4f));
            }
        }

        private static void Quad(ArtMesh mesh, Shape shape, Vector2 p, float angle,
            float w, float h, Color32 tint, float alpha)
        {
            int n = mesh.currentVertCount;
            Vector2 d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 x = d * w, y = new Vector2(-d.y, d.x) * h;
            tint.a = (byte)(Mathf.Clamp01(alpha) * 255);
            if (shape == Shape.Glow || shape == Shape.Ring || shape == Shape.Star)
            {
                bool star = shape == Shape.Star;
                int segments = star ? 10 : 32;
                for (int i=0;i<=segments;i++)
                {
                    float t = i * Mathf.PI * 2 / segments;
                    Vector2 edge = (x*Mathf.Cos(t)+y*Mathf.Sin(t))*(star && i%2==1 ? .42f : 1f);
                    mesh.AddVert(p+edge,shape == Shape.Glow ? new Color32(tint.r,tint.g,tint.b,0) : tint,Vector2.zero);
                    mesh.AddVert(p+edge*(shape == Shape.Ring ? .978f : 0),tint,Vector2.zero);
                    if (i==0) continue;
                    int k = n+2*i;
                    mesh.AddTriangle(k-2,k-1,k);
                    if (shape == Shape.Ring) mesh.AddTriangle(k,k-1,k+1);
                }
                return;
            }
            mesh.AddVert(p-x-y,tint,Vector2.zero);
            mesh.AddVert(p-x+y,tint,Vector2.zero);
            mesh.AddVert(p+x+y,tint,Vector2.zero);
            mesh.AddVert(p+x-y,tint,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n,n+2,n+3);
        }
    }
}
