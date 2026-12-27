using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    // The table countdown updates once per displayed second, independently of the frame rate.
    internal sealed class TableInlay
    {
        private readonly VisualElement view;
        private readonly bool _felt, _crest;
        private readonly ArtMesh mesh = new ArtMesh();

        public TableInlay(VisualElement element,bool felt=false,bool crest=false)
        {
            view = element;
            _felt = felt;
            _crest = crest;
            view.generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            Populate(mesh);
            mesh.Draw(context);
        }

        private static readonly Color32 Gold = new Color32(252, 202, 119, 255);
        private static readonly Color32 Brass = new Color32(246, 196, 116, 105);
        private static readonly Color32 Ink = new Color32(9, 24, 43, 255);

        private readonly struct Finish
        {
            public readonly Color32 Centre, Edge, Trim;
            public Finish(int centre, int edge, int trim)
            {
                Centre = Rgb(centre);
                Edge = Rgb(edge);
                Trim = Rgb(trim);
            }
            private static Color32 Rgb(int rgb) =>
                new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        private static readonly Finish[] Finishes =
        {
            new Finish(0x078f92,0x002338,0xfcca77),
            new Finish(0x178764,0x023833,0xb1f6bc),
            new Finish(0xb23551,0x460e2c,0xffbf89),
            new Finish(0x206ecc,0x092759,0x85ebff),
            new Finish(0x894fc3,0x281651,0xeabaff),
            new Finish(0xba582b,0x502023,0xffdc8c),
            new Finish(0x39869f,0x102650,0xd5faff),
            new Finish(0xba457e,0x511946,0xffcad6),
            new Finish(0x3f4350,0x090914,0xffce64)
        };

        private int _skin;
        private bool _preview;

        public void SetSkin(int id, bool preview = false)
        {
            _skin = id;
            _preview = preview;
            view.MarkDirtyRepaint();
        }

        private static void Stroke(ArtMesh mesh, Vector2 a, Vector2 b, float width, Color32 tint)
        {
            var delta = b - a;
            Box(mesh, (a+b)*.5f, delta.normalized, delta.magnitude*.5f+1, width, tint);
        }

        // Embroidered motifs use the same geometry on the table and in the shop.
        private void Embroidery(ArtMesh mesh, float width, float height, Color32 trim)
        {
            var thread = trim;
            thread.a = _preview ? (byte)176 : (byte)77;
            int repeats = _skin == 6 ? 6 : _skin == 7 ? 5 : _skin == 5 ? 24 : 8;
            for (int i=0; i<repeats; i++)
            {
                float angle = i * 2 * Mathf.PI / repeats;
                Vector2 d = Direction(angle), cross = new Vector2(-d.y,d.x);
                Vector2 anchor = Vector2.Scale(d,new Vector2(width-57,height-57));
                // Reserve the lower rail for the clock and its two banks of ticks.
                if (_preview || anchor.y > -390 || Mathf.Abs(anchor.x) > 192)
                    Box(mesh,anchor,Direction(angle+.7854f),10,10,trim);
                for (int side=-1; side<=1; side+=2)
                {
                    Vector2 x = cross * side;
                    switch (_skin)
                    {
                        case 1: // Lotus petals
                        case 7: // Layered rose
                            int layers = _skin == 1 ? 1 : 3;
                            for (int layer=0; layer<layers; layer++)
                            {
                                float span = 300-layer*77;
                                Vector2 axis = Direction(angle+layer*.63f);
                                Vector2 lateral = new Vector2(-axis.y,axis.x)*side;
                                Vector2 prev = Vector2.zero;
                                for (int j=1; j<=16; j++)
                                {
                                    float t = j/16f;
                                    float bulge = Mathf.Sin(t*Mathf.PI)*(_skin == 1 ? .23f : .35f);
                                    var next = (axis*t+lateral*bulge)*span;
                                    Stroke(mesh,prev,next,3,thread);
                                    prev = next;
                                }
                            }
                            break;
                        case 2: // Diamond lattice
                            Stroke(mesh,d*310,d*185+x*76,4,thread);
                            Stroke(mesh,d*60,d*185+x*76,4,thread);
                            Box(mesh,d*185,Direction(angle+.7854f),22,22,thread);
                            break;
                        case 3: // Spiral breakers
                            if (side < 0) break;
                            for (int j=0;j<30;j++)
                                Stroke(mesh,Direction(angle+j*.045f)*(58+j*9),
                                    Direction(angle+(j+1)*.045f)*(67+j*9),3+j*.13f,thread);
                            break;
                        case 4: // Faceted jewel
                            Stroke(mesh,d*310,x*138+d*125,3,thread);
                            if (side > 0) Stroke(mesh,d*310,d*80,3,thread);
                            Stroke(mesh,d*80,x*138+d*125,3,thread);
                            break;
                        case 5: // Sunburst
                            if (side > 0) Box(mesh,d*209,d,i%2==0 ? 104 : 65,4,thread);
                            break;
                        case 6: // Snow crystal
                            if (side > 0) Stroke(mesh,Vector2.zero,d*310,4,thread);
                            for (int j=1;j<=3;j++)
                                Stroke(mesh,d*(j*68),d*(j*68+58)+x*62,4,thread);
                            break;
                        case 8: // Stepped Art Deco fans
                            for (int j=0;j<4;j++)
                            {
                                var tip = d*(320-j*46);
                                Stroke(mesh,tip,tip-d*82+x*82,4,thread);
                            }
                            break;
                    }
                }
            }
            Ring(mesh,Vector2.zero,48,48,6,thread);
            Box(mesh,Vector2.zero,Direction(.7854f),19,19,trim);
        }

        private int _seconds;

        private int _duration;

        public void SetCountdown(int seconds, int duration = 20)
        {
            if (_seconds == seconds) return;
            _seconds = seconds;
            _duration = duration;
            view.MarkDirtyRepaint();
        }

        private void Populate(ArtMesh mesh)
        {
            mesh.Clear();
            Vector2 half = view.layout.size * 0.5f;
            if (_felt)
            {
                // Fade the felt into midnight blue at the edge of the portrait canvas.
                mesh.AddVert(Vector2.zero, new Color32(5, 122, 142, 128), Vector2.zero);
                for (int i = 0; i <= 48; i++)
                {
                    Vector2 d = Direction(i * Mathf.PI / 24);
                    Vector2 point = Vector2.Scale(half, d) / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
                    mesh.AddVert(point, new Color32(4, 15, 34, 239), Vector2.zero);
                    if (i > 0) mesh.AddTriangle(0, i + 1, i);
                }
                return;
            }
            if (_crest)
            {
                Vector2 crest = Vector2.zero;
                // A fan of translucent rays and hand-set glints behind the emblem.
                for (int i = 0; i < 26; i++)
                {
                    float a = i * Mathf.PI / 13f;
                    int n = mesh.currentVertCount;
                    float len = i % 2 == 0 ? 463 : 377;
                    mesh.AddVert(crest, new Color32(105, 255, 221, 64), Vector2.zero);
                    mesh.AddVert(crest + Direction(a + 0.067f) * len, new Color32(68, 170, 255, 0), Vector2.zero);
                    mesh.AddVert(crest + Direction(a - 0.067f) * len, new Color32(68, 170, 255, 0), Vector2.zero);
                    mesh.AddTriangle(n, n + 1, n + 2);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Glint(mesh, crest + new Vector2(side * 263, 124), 18);
                    Glint(mesh, crest + new Vector2(side * 326, -95), 11);
                    Glint(mesh, crest + new Vector2(side * 187, 213), 8);
                }
                Ring(mesh, crest, 244, 244, 2, Brass);
                Ring(mesh, crest, 231, 231, 1.5f, Brass);
                for (int i = 0; i < 48; ++i)
                {
                    Vector2 d = Direction(i * Mathf.PI / 24);
                    Box(mesh, crest + d * 238, d, 3, 1, Gold);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 x = Direction(-side * 0.36f);
                    Vector2 pos = crest + new Vector2(side * 119, -22);
                    Card(mesh, pos, x, side < 0 ? new Color32(167, 49, 80, 255) : new Color32(9, 112, 123, 255));
                    Box(mesh, pos + x * (side * 33), Direction(0.7854f - side * 0.36f), 21, 21, Gold);
                    Box(mesh, crest + Vector2.right * (side * 353), Vector2.right, 68, 1, Brass);
                    Box(mesh, crest + Vector2.right * (side * 268), Direction(0.7854f), 6, 6, Gold);
                }
                Card(mesh, crest, Vector2.right, Ink);
                // Three gold points on the face card.
                for (int i = -1; i <= 1; ++i)
                {
                    var p = crest + new Vector2(21 * i, 144);
                    int n = mesh.currentVertCount;
                    mesh.AddVert(p + Vector2.left * 12, Gold, Vector2.zero);
                    mesh.AddVert(p + new Vector2(9 * i, i == 0 ? 35 : 25), Gold, Vector2.zero);
                    mesh.AddVert(p + Vector2.right * 12, Gold, Vector2.zero);
                    mesh.AddTriangle(n, n + 1, n + 2);
                }
                Box(mesh, crest + Vector2.up * 140, Vector2.right, 33, 3, Gold);
                return;
            }
            float radius = Mathf.Min(half.x - 26, 536);
            float height = Mathf.Min(half.y - 120, 490);
            if (radius <= 0 || height <= 0) return;
            // Padded rail, fine gold piping, and a luminous felt centre.
            var finish = Finishes[_skin];
            bool original = _skin == 0 && !_preview;
            var trim = finish.Trim;
            var stitching = trim;
            stitching.a = _skin == 0 ? (byte)105 : (byte)175;
            int centre = mesh.currentVertCount;
            mesh.AddVert(Vector2.zero, original ? new Color32(7, 150, 144, 153) : finish.Centre, Vector2.zero);
            for (int i = 0; i <= 96; i++)
            {
                Vector2 edge = Vector2.Scale(Direction(i * Mathf.PI / 48), new Vector2(radius, height));
                mesh.AddVert(edge, original ? new Color32(0, 35, 56, 150) : finish.Edge, Vector2.zero);
                if (i > 0) mesh.AddTriangle(centre, centre + i + 1, centre + i);
            }
            Ring(mesh, Vector2.zero, radius + 7, height + 7, 29, new Color32(6, 19, 39, 255));
            Ring(mesh, Vector2.zero, radius + 4, height + 4, 3, _skin == 0 ? new Color32(60, 121, 148, 255) : trim);
            Ring(mesh, Vector2.zero, radius - 2, height - 2, 4, new Color32(28, 60, 87, 255));
            Ring(mesh, Vector2.zero, radius - 9, height - 9, 3, stitching);
            Ring(mesh, Vector2.zero, radius - 21, height - 21, 1.6f, stitching);
            for (int i = 0; i < 80; i++)
            {
                Vector2 p = Direction(i * Mathf.PI / 40);
                float size = i % 10 == 0 ? 6 : 2;
                Box(mesh, Vector2.Scale(p, new Vector2(radius - 15, height - 15)),
                    Direction(0.7854f), size, size, i % 10 == 0 ? trim : stitching);
            }
            if (_skin != 0) Embroidery(mesh,radius,height,trim);
            if (_preview) return;
            // Frame the status line below the table, with the timer just above it.
            Vector2 status = new Vector2(0, -534);
            Box(mesh, status, Vector2.right, 349, 34, new Color32(7, 21, 46, 215));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 end = status + Vector2.right * side * 349;
                Box(mesh, end, Direction(0.785398f), 24, 24, Ink);
                Box(mesh, end, Direction(0.785398f), 6, 6, Gold);
            }
            if (_seconds > 0)
            {
                Color32 active = _seconds <= 5 ? new Color32(255, 116, 98, 255) : new Color32(107, 255, 220, 255);
                Box(mesh, status + Vector2.up * 33, Vector2.right, 342, 1.5f, active);
                // Two mirrored banks drain toward the clock, leaving the time readable.
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        Vector2 tick = new Vector2(side * (56 + 13 * i), -423);
                        Box(mesh, tick, Vector2.right, 4, i % 5 == 0 ? 10 : 7,
                            _seconds * 10 > i * _duration ? active : new Color32(8, 40, 60, 220));
                    }
                }
            }
            var thread = new Color32(170, 241, 216, 42);
            Ring(mesh, Vector2.zero, 231, 231, 2, thread);
            Ring(mesh, Vector2.zero, 224, 224, 1.5f, thread);
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = Direction(Mathf.PI * (0.25f + i * 0.5f));
                Box(mesh, dir * 228, Vector2.right, 5, 5, Brass);
            }
        }

        private static void Glint(ArtMesh mesh, Vector2 centre, float size)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2 d = Direction(i * Mathf.PI * 0.5f);
                Vector2 edge = new Vector2(-d.y, d.x) * size * 0.22f;
                int n = mesh.currentVertCount;
                mesh.AddVert(centre + edge, Gold, Vector2.zero);
                mesh.AddVert(centre + d * size, Color.white, Vector2.zero);
                mesh.AddVert(centre - edge, Gold, Vector2.zero);
                mesh.AddTriangle(n, n + 1, n + 2);
            }
        }

        private static void Card(ArtMesh mesh, Vector2 p, Vector2 x, Color32 fill)
        {
            Box(mesh, p + Vector2.down * 10, x, 96, 132, new Color32(0, 8, 20, 100));
            Box(mesh, p, x, 96, 132, Gold);
            Box(mesh, p, x, 92, 128, fill);
            Box(mesh, p, x, 82, 118, Brass);
            Box(mesh, p, x, 80, 116, fill);
        }

        private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        private static void Ring(ArtMesh mesh, Vector2 p, float w, float h, float width, Color32 tint)
        {
            int start = mesh.currentVertCount;
            for (int i = 0; i <= 144; ++i)
            {
                Vector2 d = Direction(i * Mathf.PI / 72);
                Vector2 point = p + Vector2.Scale(d, new Vector2(w, h));
                mesh.AddVert(point, tint, Vector2.zero);
                mesh.AddVert(point - d * width, tint, Vector2.zero);
                if (i == 0) continue;
                int n = start + 2 * i;
                mesh.AddTriangle(n - 2, n - 1, n);
                mesh.AddTriangle(n, n - 1, n + 1);
            }
        }

        private static void Box(ArtMesh mesh, Vector2 p, Vector2 dir, float w, float h, Color32 tint)
        {
            int n = mesh.currentVertCount;
            Vector2 x = dir * w, y = new Vector2(-dir.y, dir.x) * h;
            mesh.AddVert(p - x - y, tint, Vector2.zero);
            mesh.AddVert(p - x + y, tint, Vector2.zero);
            mesh.AddVert(p + x + y, tint, Vector2.zero);
            mesh.AddVert(p + x - y, tint, Vector2.zero);
            mesh.AddTriangle(n, n + 1, n + 2);
            mesh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
