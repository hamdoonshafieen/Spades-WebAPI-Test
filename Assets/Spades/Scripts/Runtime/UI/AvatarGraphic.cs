using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>One circular portrait or the entire picker, sharing one atlas and no runtime sprites.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AvatarGraphic : Graphic, IPointerClickHandler
    {
        public const int Side = 6;
        public const int Count = Side * Side;
        [SerializeField] private Texture2D _atlas;
        [SerializeField] private bool _grid;
        private int _index;
        internal Texture2D Atlas => _atlas;
        public override Texture mainTexture => _atlas;
        public event System.Action Clicked;

        public void OnPointerClick(PointerEventData data) => Clicked?.Invoke();

        internal void Show(Texture2D atlas, int index)
        {
            _atlas = atlas;
            SetMaterialDirty();
            Show(index);
        }

        public void Show(int index)
        {
            if (!_atlas) throw new System.InvalidOperationException("Assign the profile atlas.");
            _index = index;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float step = rect.width / (_grid ? Side : 1);
            for (int i = 0; i < (_grid ? Count : 1); i++)
            {
                int id = _grid ? i : _index;
                Vector2 center = new Vector2(rect.xMin + (i % Side + .5f) * step,
                    rect.yMax - (i / Side + .5f) * step);
                // Atlas indices run left to right from the top. Unity UVs start at bottom left.
                Vector2 uv = new Vector2((id % Side + .5f) / Side, 1f - (id / Side + .5f) / Side);
                float radius = step * (_grid ? .433f : .5f);
                int start = mesh.currentVertCount;
                mesh.AddVert(center, Color.white, uv);
                const int segments = 48;
                for (int j = 0; j < segments; j++)
                {
                    float angle = j * (2f * Mathf.PI / segments);
                    Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    mesh.AddVert(center + direction * radius, Color.white, uv + direction * (.475f / Side));
                    mesh.AddTriangle(start, start + 1 + (j + 1) % segments, start + 1 + j);
                }
            }
        }
    }
}
