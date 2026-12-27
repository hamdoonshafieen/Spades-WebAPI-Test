using System;
using UnityEngine;

using UnityEngine.UIElements;

namespace Spades.Runtime
{
    internal static class Artwork
    {
        public static TableSkin Paint(this VisualElement view) => (TableSkin)view.userData;
        public static void Bind(VisualElement root)
        {
            root.Query<VisualElement>().ForEach(view =>
            {
                if (view is Button && (view.ClassListContains("bare") || view.ClassListContains("card"))) return;
                foreach (string name in view.GetClasses())
                {
                    if (!name.StartsWith("paint-",StringComparison.Ordinal)) continue;
                    view.userData = new TableSkin(view,Enum.Parse<TableSkin.Style>(name.Substring(6)));
                    return;
                }
                if (view is Button)
                    view.userData = new TableSkin(view,view.ClassListContains("primary") ?
                        TableSkin.Style.Primary : TableSkin.Style.Button);
            });
        }
    }

    internal sealed class TableSkin
    {
        public enum Style { Button, Primary, Sheet, Input, Hud, Seat, Play, Quick, Trophy, Turn, Tile, Medal, Wallet, Online, ClassicSolo, QuickSolo, Rankings, Speaker, Collection, Chips }
        private Style _style;
        private int _seat;
        private readonly VisualElement graphic;
        private static readonly Color32 Ink = new Color32(7, 16, 39, 255);
        private static readonly Color32 Gold = new Color32(255, 213, 111, 255);
        private static readonly Color32 Mint = new Color32(80, 244, 202, 255);
        private static readonly Color32 Coral = new Color32(255, 130, 122, 255);
        private static readonly Vector2 UV = new Vector2(0.5f, 0.5f);
        private Color32 tint = Gold;
        private readonly ArtMesh mesh = new ArtMesh();
        public TableSkin(VisualElement view,Style style)
        {
            graphic = view;
            _style = style;
            if (style == Style.Tile) tint = view.ClassListContains("mint") ? Mint :
                view.ClassListContains("coral") ? Coral : Ink;
            view.generateVisualContent += Draw;
        }
        public void Configure(Style style,int seat=0)
        {
            _style = style;
            _seat = seat;
            graphic.MarkDirtyRepaint();
        }
        public void Tint(Color32 color)
        {
            tint = color;
            graphic.MarkDirtyRepaint();
        }
        private void Draw(MeshGenerationContext ctx)
        {
            Populate();
            mesh.Draw(ctx);
        }
        private void Populate()
        {
            mesh.Clear();
            Rect r = new Rect(-graphic.layout.size*.5f,graphic.layout.size);
            Vector2 p = r.center;
            Vector2 h = r.size * 0.5f;
            if (h.x < 8 || h.y < 8) return;
            if (_style == Style.Chips)
            {
                ChipStack(mesh,p,Mathf.Min(h.x,h.y));
                return;
            }
            if (_style == Style.Tile)
            {

                float curve = Mathf.Min(19, Mathf.Min(h.x,h.y));
                Rounded(mesh,p,h,curve,Color.Lerp(Ink,tint,.12f),Color.Lerp(Ink,tint,.27f));
                Outline(mesh,p,h,curve,1.5f,new Color32(tint.r,tint.g,tint.b,110));
                return;
            }
            if (_style == Style.Medal)
            {
                MenuIconBadge(mesh,p,tint);
                if (_seat == 0) TrophyIcon(mesh,p);
                else if (_seat == 1)
                {
                    // A split heart for a lost match.
                    Disc(mesh,p + new Vector2(-7,5),8,Coral);
                    Disc(mesh,p + new Vector2(7,5),8,Coral);
                    Polygon(mesh,new[] {p+new Vector2(-14,2),p+new Vector2(14,2),p+Vector2.down*14},Coral);
                    Polygon(mesh,new[] {p+Vector2.up*10,p+new Vector2(-4,-1),p+new Vector2(3,1)},Ink);
                    Polygon(mesh,new[] {p+new Vector2(-4,-1),p+new Vector2(3,1),p+Vector2.down*12},Ink);
                }
                else for (int i=-1;i<=1;i+=2)
                    Rounded(mesh,p+Vector2.up*i*5,new Vector2(12,2),2,Mint);
                return;
            }
            bool gold = _style == Style.Online || _style == Style.Primary || _style == Style.Play;
            bool sheet = _style == Style.Sheet;
            bool seat = _style == Style.Seat;
            float radius = Mathf.Min(h.y, sheet ? 40 : seat || _style == Style.Turn ? 54 : 26);
            Color32 accent = _seat % 2 == 0 ? Mint : Coral;
            if (_style == Style.Turn)
            {
                // Side markers remain clear of the portrait, name and emote bubble.
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 marker = p + Vector2.right * side * (h.x + 12);
                    TurnGem(mesh, marker);
                }
                Outline(mesh, p, h, radius, 5, Gold);
                Outline(mesh, p, h + Vector2.one * 5, radius + 5, 5, new Color32(255, 189, 60, 76));
                return;
            }
            bool recessed = _style == Style.Input || _style == Style.Wallet || _style == Style.Rankings ||
                _style == Style.Collection || _style == Style.Speaker;
            Color32 top = gold ? new Color32(255, 230, 129, 255) : new Color32(52, 104, 139, 255);
            Color32 bottom = gold ? new Color32(255, 157, 38, 255) : new Color32(25, 54, 97, 255);
            Color32 edge = gold ? new Color32(255, 247, 181, 255) : new Color32(97, 164, 194, 255);
            if (sheet || seat || recessed || _style == Style.Hud)
            {
                top = recessed ? Ink : new Color32(24, 56, 88, 255);
                bottom = recessed ? new Color32(18, 43, 63, 255) : Ink;
                edge = seat ? accent : sheet ? Gold : new Color32(56, 120, 143, 255);
            }
            if (_style == Style.ClassicSolo || _style == Style.QuickSolo)
            {
                bool classic = _style == Style.ClassicSolo;
                top = classic ? new Color32(23,142,138,255) : new Color32(104,85,188,255);
                bottom = classic ? new Color32(7,64,83,255) : new Color32(46,37,108,255);
                edge = classic ? Mint : new Color32(189,166,255,255);
            }
            float depth = gold ? 9 : 5;
            // Edge strips avoid painting two hidden full-size layers behind every sheet.
            Outline(mesh, p + Vector2.down * (depth + 4), h, radius, depth + 4, new Color32(1, 7, 23, 105));
            Outline(mesh, p + Vector2.down * depth, h, radius, depth, gold ? new Color32(166, 73, 21, 255) : Ink);
            Rounded(mesh, p, h, radius, bottom, top);
            Outline(mesh, p, h, radius, sheet || seat ? 3 : 2, edge);
            HomeIcon(mesh,p);
            if (sheet)
            {
                Outline(mesh, p, h - Vector2.one * 10, radius - 10, 1.6f, new Color32(255, 213, 111, 80));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 q = p + new Vector2(side * (h.x - 59), h.y - 55);
                    Diamond(mesh, q, 10, Gold);
                    Diamond(mesh, q + Vector2.right * side * 20, 4, Mint);
                }
            }
            if (_style == Style.Hud)
            {
                Vector2 left = new Vector2(r.xMin, p.y);
                TeamTrack(mesh, left + Vector2.right * 110, _us, Mint);
                TeamTrack(mesh, left + Vector2.right * 530, _them, Coral);
                Rounded(mesh, left + Vector2.right * 215, new Vector2(1, 41), 1, edge);
                Rounded(mesh, left + Vector2.right * 425, new Vector2(1, 41), 1, edge);
                for (int i = 0; i < _tricks; i++)
                {
                    Vector2 pip = left + new Vector2(320 + (i - _tricks / 2) * 14, -48);
                    ScorePip(mesh, pip, i < _completed);
                }
            }
            if (seat) PortraitFrame(mesh, p + Vector2.left * (h.x - 53), accent);
            if (_style == Style.Play)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var q = p + Vector2.right * side * (h.x - 67);
                    Diamond(mesh, q, 11, Ink);
                    Diamond(mesh, q + Vector2.left * side * 24, 5, Ink);
                }
            }
            if (_style == Style.Quick || _style == Style.Trophy)
            {
                var q = p + Vector2.left * (h.x - 49);
                MenuIconBadge(mesh, q, _style == Style.Quick ? Mint : Gold);
                if (_style == Style.Quick) QuickIcon(mesh, q);
                else TrophyIcon(mesh, q);
            }
        }

        // Three casino chips drawn in the same UI batch as the button bevels.
        private static void ChipStack(ArtMesh m, Vector2 p, float radius)
        {
            const int segments = 48;
            var ivory = new Color32(255,246,208,255);
            var red = new Color32(221,42,62,255);
            var amber = new Color32(255,174,31,255);
            var shadow = new Color32(105,21,38,255);
            var thickness = Vector2.up*(radius*.31f);
            var top = p + thickness*1.5f;
            var axis = new Vector2(radius,radius*.53f);
            for (int i=0;i<segments;i++)
            {
                float angle = Mathf.PI*2/segments;
                var a = Vector2.Scale(axis,new Vector2(Mathf.Cos(i*angle), Mathf.Sin(i*angle)));
                var b = Vector2.Scale(axis,new Vector2(Mathf.Cos((i+1)*angle), Mathf.Sin((i+1)*angle)));
                bool stripe = (i+1)%6 < 2;
                if (i>=segments/2)
                {
                    for (int j=0;j<3;j++)
                    {
                        var c = top-thickness*j;
                        var side = j==1 ? amber : red;
                        if ((i+1+j*2)%6 < 2) side = ivory;
                        int n = m.currentVertCount;
                        m.AddVert(c+a,side,UV);
                        m.AddVert(c+b,side,UV);
                        m.AddVert(c+a-thickness,shadow,UV);
                        m.AddVert(c+b-thickness,shadow,UV);
                        m.AddTriangle(n,n+1,n+2);
                        m.AddTriangle(n+2,n+1,n+3);
                    }
                }
                int start = m.currentVertCount;
                var rim = stripe ? ivory : red;
                m.AddVert(top+a,rim,UV);
                m.AddVert(top+b,rim,UV);
                m.AddVert(top+a*.69f,rim,UV);
                m.AddVert(top+b*.69f,rim,UV);
                m.AddTriangle(start,start+2,start+1);
                m.AddTriangle(start+1,start+2,start+3);
                m.AddVert(top+a*.7f,Gold,UV);
                m.AddVert(top+b*.7f,Gold,UV);
                m.AddVert(top,ivory,UV);
                m.AddTriangle(start+4,start+6,start+5);
            }
            Diamond(m,top,radius*.31f,Ink);
        }

        private void HomeIcon(ArtMesh m, Vector2 p)
        {
            if (_style == Style.Wallet)
            {
                ChipStack(m,p+Vector2.left*86,47);
                return;
            }
            if (_style == Style.Online)
            {
                var tip = p + Vector2.right*405;
                for (int side=-1;side<=1;side+=2)
                    Polygon(m,new[]{tip+new Vector2(-17,side*23),tip+new Vector2(-4,side*23),
                        tip+new Vector2(19,0),tip+new Vector2(6,0)},Ink);
                return;
            }
            if (_style == Style.ClassicSolo || _style == Style.QuickSolo)
            {
                var q = p + Vector2.up*54;
                var accent = _style == Style.ClassicSolo ? Mint : Gold;
                for (int i=-1;i<=1;i+=2)
                {
                    Diamond(m,q+Vector2.right*i*79,7,accent);
                    Diamond(m,q+Vector2.right*i*104,3,accent);
                }
                if (_style == Style.ClassicSolo)
                {
                    Rounded(m,q+new Vector2(-15,5),new Vector2(23,31),6,Mint);
                    Rounded(m,q+new Vector2(11,-4),new Vector2(26,34),7,Ink);
                    Rounded(m,q+new Vector2(11,-4),new Vector2(23,31),6,Color.white);
                    Diamond(m,q+new Vector2(11,-4),14,new Color32(208,51,76,255));
                }
                else
                {
                    Polygon(m,new[]{q+new Vector2(13,37),q+new Vector2(-30,-6),q+new Vector2(3,-6)},Gold);
                    Polygon(m,new[]{q+new Vector2(-13,-37),q+new Vector2(30,6),q+new Vector2(-3,6)},Gold);
                }
                return;
            }
            var icon = p+Vector2.up*30;
            if (_style == Style.Rankings)
            {
                int start = m.currentVertCount;
                TrophyIcon(m,icon);
                m.Enlarge(start,icon,1.94f);
            }
            else if (_style == Style.Speaker)
            {
                var tint = _seat == 0 ? Mint : Coral;
                var a = icon+Vector2.left*8;
                Rounded(m,a+Vector2.left*16,new Vector2(11,13),4,tint);
                Polygon(m,new[]{a+new Vector2(-15,10),a+new Vector2(10,30),
                    a+new Vector2(10,-30),a+new Vector2(-15,-10)},tint);
                if (_seat == 0)
                    for (int i=0;i<3;i++)
                        Rounded(m,icon+Vector2.right*(13+i*10),new Vector2(3,9+6*i),3,tint);
                else Rounded(m,icon+Vector2.right*24,new Vector2(13,3),3,tint);
            }
        }

        private float _us, _them;
        private int _completed;

        private int _tricks = 13;

        public void SetProgress(int us, int them, int target, int completed, int tricks)
        {
            float a = Mathf.Clamp01(us / (float)target);
            float b = Mathf.Clamp01(them / (float)target);
            if (_us == a && _them == b && _completed == completed && _tricks == tricks) return;
            _tricks = tricks;
            _us = a;
            _them = b;
            _completed = completed;
            graphic.MarkDirtyRepaint();
        }

        private static void TeamTrack(ArtMesh mesh, Vector2 center, float progress, Color32 tint)
        {
            Rounded(mesh, center, new Vector2(98, 64), 21,
                new Color32(tint.r, tint.g, tint.b, 5), new Color32(tint.r, tint.g, tint.b, 70));
            Vector2 track = center + Vector2.down * 48;
            Rounded(mesh, track, new Vector2(84, 5), 5, Ink);
            if (progress <= 0) return;
            float width = 84 * progress;
            Rounded(mesh, track + Vector2.left * (84 - width), new Vector2(width, 4), 4, tint);
            Disc(mesh, track + Vector2.right * (2 * width - 84), 5, Color.white);
        }

        private static void PortraitFrame(ArtMesh m, Vector2 p, Color32 accent)
        {
            Disc(m, p, 43, accent);
            Disc(m, p, 40, Ink);
        }

        private static void MenuIconBadge(ArtMesh m, Vector2 p, Color32 accent)
        {
            // Layered enamel and a fine double rim make the small symbol feel like a game token.
            Disc(m, p + Vector2.down * 2.2f, 29, new Color32(1, 8, 24, 150));
            Disc(m, p, 28, new Color32(accent.r, accent.g, accent.b, 80));
            Disc(m, p, 25, new Color32(6, 19, 36, 255));
            Disc(m, p, 22, new Color32(19, 48, 69, 255));
            Outline(m, p, new Vector2(24, 24), 24, 1.2f,
                new Color32(accent.r, accent.g, accent.b, 210));
            Outline(m, p, new Vector2(20, 20), 20, 0.8f,
                new Color32(255, 255, 255, 34));
            // Four tiny orbit studs give the badge a crafted, collectible feel.
            Disc(m, p + new Vector2(-17, 17), 1.35f, accent);
            Disc(m, p + new Vector2(17, 17), 1.35f, accent);
            Diamond(m, p + new Vector2(-17, -17), 1.6f,
                new Color32(accent.r, accent.g, accent.b, 210));
            Diamond(m, p + new Vector2(17, -17), 1.6f,
                new Color32(accent.r, accent.g, accent.b, 210));
            Rounded(m, p + new Vector2(-4, 17), new Vector2(8, 0.8f), 0.8f,
                new Color32(255, 255, 255, 100));
        }

        private static void QuickIcon(ArtMesh m, Vector2 p)
        {
            Vector2 high = p + new Vector2(7, 19);
            Vector2 low = p + new Vector2(-6, -19);
            Polygon(m, new[] { high, p + new Vector2(-14, -3), p + new Vector2(1, -3) }, Mint);
            Polygon(m, new[] { low, p + new Vector2(14, 3), p + new Vector2(-1, 3) }, Gold);
            Diamond(m, p + new Vector2(-14, 12), 3, Color.white);
        }

        private static void TrophyIcon(ArtMesh m, Vector2 p)
        {
            Color32 shadow = new Color32(180, 103, 30, 255);
            Color32 gold = new Color32(255, 213, 111, 255);
            Color32 shine = new Color32(255, 246, 190, 255);
            // Curved handles and a tapered bowl give the trophy a recognizable silhouette.
            Outline(m, p + new Vector2(-12, 8), new Vector2(7, 8), 6, 2.2f, shadow);
            Outline(m, p + new Vector2(12, 8), new Vector2(7, 8), 6, 2.2f, shadow);
            Outline(m, p + new Vector2(-12, 8), new Vector2(6, 7), 5, 1.7f, gold);
            Outline(m, p + new Vector2(12, 8), new Vector2(6, 7), 5, 1.7f, gold);
            Polygon(m, new[]
            {
                p + new Vector2(-11, 17), p + new Vector2(11, 17),
                p + new Vector2(8, -1), p + new Vector2(3, -5), p + new Vector2(-3, -5),
                p + new Vector2(-8, -1)
            }, shadow);
            Polygon(m, new[]
            {
                p + new Vector2(-9, 16), p + new Vector2(9, 16),
                p + new Vector2(6.5f, 0), p + new Vector2(2.5f, -3),
                p + new Vector2(-2.5f, -3), p + new Vector2(-6.5f, 0)
            }, gold);
            Polygon(m, new[]
            {
                p + new Vector2(-6, 14), p + new Vector2(-2, 14),
                p + new Vector2(-1, 2), p + new Vector2(-4, 1)
            }, new Color32(255, 246, 190, 190));
            Rounded(m, p + Vector2.down * 8, new Vector2(3, 6), 2, gold);
            Rounded(m, p + Vector2.down * 15, new Vector2(10, 2.6f), 2.6f, shadow);
            Rounded(m, p + Vector2.down * 14, new Vector2(9, 2.2f), 2.2f, gold);
            // Star-shaped award mark, with laurel leaves as small side accents.
            Star(m, p + new Vector2(0, 7), 5.1f, 2.3f, shine);
            Diamond(m, p + new Vector2(-14, -12), 2.1f, gold);
            Diamond(m, p + new Vector2(14, -12), 2.1f, gold);
        }

        private static void Star(ArtMesh m, Vector2 p, float outer, float inner, Color32 c)
        {
            Vector2[] points = new Vector2[10];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = (90f - i * 36f) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? outer : inner;
                points[i] = p + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            Polygon(m, points, c);
        }

        private static void Polygon(ArtMesh m, Vector2[] points, Color32 c)
        {
            if (points == null || points.Length < 3) return;
            int first = m.currentVertCount;
            m.AddVert(points[0], c, UV);
            for (int i = 1; i < points.Length; i++) m.AddVert(points[i], c, UV);
            for (int i = 1; i < points.Length - 1; i++) m.AddTriangle(first, first + i, first + i + 1);
        }

        private static void TurnGem(ArtMesh m, Vector2 p)
        {
            // A cut-gem turn marker pops from the table without covering the seat portrait.
            Diamond(m, p + Vector2.down * 2, 12, new Color32(1, 8, 24, 190));
            Diamond(m, p, 10.5f, new Color32(255, 190, 65, 255));
            Diamond(m, p, 8, new Color32(255, 226, 120, 255));
            Diamond(m, p + new Vector2(0, -0.3f), 4.2f, new Color32(20, 57, 77, 255));
            Diamond(m, p + new Vector2(-2.3f, 2.5f), 1.6f, new Color32(255, 255, 230, 245));
            Disc(m, p + new Vector2(0, -12.5f), 1.4f, new Color32(255, 244, 180, 210));
        }

        private static void ScorePip(ArtMesh m, Vector2 p, bool completed)
        {
            if (!completed)
            {
                Diamond(m, p, 4.5f, new Color32(44, 82, 108, 255));
                Diamond(m, p + new Vector2(0, 0.3f), 2.5f, new Color32(75, 121, 143, 255));
                return;
            }

            Diamond(m, p + Vector2.down * 1.3f, 5.2f, new Color32(126, 62, 27, 255));
            Diamond(m, p, 4.8f, new Color32(255, 181, 53, 255));
            Diamond(m, p + Vector2.up * 0.3f, 3.4f, new Color32(255, 223, 111, 255));
            Diamond(m, p + new Vector2(-1.1f, 1.1f), 1.25f, new Color32(255, 255, 225, 245));
        }

        private static void Diamond(ArtMesh m, Vector2 p, float r, Color32 c)
        {
            int n = m.currentVertCount;
            m.AddVert(p + Vector2.up * r, c, UV);
            m.AddVert(p + Vector2.right * r, c, UV);
            m.AddVert(p + Vector2.down * r, c, UV);
            m.AddVert(p + Vector2.left * r, c, UV);
            m.AddTriangle(n, n + 1, n + 2);
            m.AddTriangle(n, n + 2, n + 3);
        }

        private static void Disc(ArtMesh m, Vector2 p, float r, Color32 c) =>
            Rounded(m, p, Vector2.one * r, r, c);

        private static void Rounded(ArtMesh m, Vector2 p, Vector2 h, float r, Color32 c) =>
            Rounded(m, p, h, r, c, c);

        private static void Outline(ArtMesh m, Vector2 p, Vector2 h, float r, float width, Color32 c) =>
            Rounded(m, p, h, r, c, c, width);

        private static void Rounded(ArtMesh m, Vector2 p, Vector2 h, float radius,
            Color32 low, Color32 high, float stroke = 0)
        {
            float r = Mathf.Min(radius, Mathf.Min(h.x, h.y));
            int n = m.currentVertCount;
            if (stroke == 0) m.AddVert(p, Color32.Lerp(low, high, 0.5f), UV);
            int steps = r > 20 ? 8 : 4;
            int total = (steps + 1) * 4;
            for (int i = 0; i <= total; i++)
            {
                int corner = i % total / (steps + 1);
                float a = (corner + i % (steps + 1) / (float)steps) * Mathf.PI * 0.5f;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 v = new Vector2((corner == 0 || corner == 3 ? 1 : -1) * (h.x - r),
                    (corner < 2 ? 1 : -1) * (h.y - r)) + d * r;
                var tint = Color32.Lerp(low, high, 0.5f + v.y / (2 * h.y));
                m.AddVert(p + v, tint, UV);
                if (stroke > 0) m.AddVert(p + v - d * stroke, tint, UV);
                if (i == 0) continue;
                if (stroke == 0) m.AddTriangle(n, n + i + 1, n + i);
                else
                {
                    int j = n + i * 2;
                    m.AddTriangle(j - 2, j - 1, j);
                    m.AddTriangle(j, j - 1, j + 1);
                }
            }
        }
    }
}
