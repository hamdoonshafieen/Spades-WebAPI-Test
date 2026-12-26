using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    // The table countdown updates once per displayed second, independently of the frame rate.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TableInlay : Graphic
    {
        [SerializeField] private bool _menu;
        [SerializeField] private bool _felt;
        [SerializeField] private bool _crest;
        private static readonly Color32 Gold = new Color32(252, 202, 119, 255);
        private static readonly Color32 Brass = new Color32(246, 196, 116, 105);
        private static readonly Color32 Ink = new Color32(9, 24, 43, 255);

        private int _seconds;

        private int _duration;

        public void SetCountdown(int seconds, int duration = 20)
        {
            if (_seconds == seconds) return;
            _seconds = seconds;
            _duration = duration;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 half = rectTransform.rect.size * 0.5f;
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
            if (_menu)
            {
                Box(mesh, new Vector2(0, 15), Vector2.right, 316, 1, Brass);
                Box(mesh, new Vector2(0, 15), Direction(0.7854f), 7, 7, Gold);
                for (int i = -1; i <= 1; ++i)
                    Box(mesh, new Vector2(38 * i, -619), Direction(0.7854f), 6, 6, i == 0 ? Gold : Brass);
                return;
            }

            float radius = Mathf.Min(half.x - 26, 536);
            float height = Mathf.Min(half.y - 120, 490);
            if (radius <= 0 || height <= 0) return;
            // Padded rail, fine gold piping, and a luminous felt centre.
            int centre = mesh.currentVertCount;
            mesh.AddVert(Vector2.zero, new Color32(7, 150, 144, 153), Vector2.zero);
            for (int i = 0; i <= 96; i++)
            {
                Vector2 edge = Vector2.Scale(Direction(i * Mathf.PI / 48), new Vector2(radius, height));
                mesh.AddVert(edge, new Color32(0, 35, 56, 150), Vector2.zero);
                if (i > 0) mesh.AddTriangle(centre, centre + i + 1, centre + i);
            }
            Ring(mesh, Vector2.zero, radius + 7, height + 7, 29, new Color32(6, 19, 39, 255));
            Ring(mesh, Vector2.zero, radius + 4, height + 4, 3, new Color32(60, 121, 148, 255));
            Ring(mesh, Vector2.zero, radius - 2, height - 2, 4, new Color32(28, 60, 87, 255));
            Ring(mesh, Vector2.zero, radius - 9, height - 9, 3, Brass);
            Ring(mesh, Vector2.zero, radius - 21, height - 21, 1.6f, Brass);
            for (int i = 0; i < 80; i++)
            {
                Vector2 p = Direction(i * Mathf.PI / 40);
                float size = i % 10 == 0 ? 6 : 2;
                Box(mesh, Vector2.Scale(p, new Vector2(radius - 15, height - 15)),
                    Direction(0.7854f), size, size, i % 10 == 0 ? Gold : Brass);
            }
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

        private static void Glint(VertexHelper mesh, Vector2 centre, float size)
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

        private static void Card(VertexHelper mesh, Vector2 p, Vector2 x, Color32 fill)
        {
            Box(mesh, p + Vector2.down * 10, x, 96, 132, new Color32(0, 8, 20, 100));
            Box(mesh, p, x, 96, 132, Gold);
            Box(mesh, p, x, 92, 128, fill);
            Box(mesh, p, x, 82, 118, Brass);
            Box(mesh, p, x, 80, 116, fill);
        }

        private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        private static void Ring(VertexHelper mesh, Vector2 p, float w, float h, float width, Color32 tint)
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

        private static void Box(VertexHelper mesh, Vector2 p, Vector2 dir, float w, float h, Color32 tint)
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
