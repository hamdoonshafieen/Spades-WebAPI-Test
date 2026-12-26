using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>Local cosmetic preference. Match results and deterministic deals never depend on it.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ProfilePicker : Graphic, IPointerClickHandler
    {
        private const string Preference = "Spades.Profile";
        [SerializeField] private AvatarGraphic _preview;
        [SerializeField] private AvatarGraphic _grid;
        private SpadesAudio _audio;
        private TableEffects _effects;
        private int _selected;
        internal Texture2D PortraitAtlas => _preview.Atlas;
        public int Selected => _selected;
        private readonly int[] _pool = new int[AvatarGraphic.Count];

        public void Initialize(SpadesAudio audio, TableEffects effects)
        {
            _audio = audio;
            _effects = effects;
            _selected = Mathf.Clamp(PlayerPrefs.GetInt(Preference), 0, AvatarGraphic.Count - 1);
            _preview.Show(_selected);
            _grid.Show(_selected);
            _preview.Clicked += Open;
        }

        private void Open()
        {
            _effects.Clear();
            _audio.Play(SpadesSfx.UiTap);
            gameObject.SetActive(true);
            SetVerticesDirty();
        }

        public void OnPointerClick(PointerEventData data)
        {
            RectTransform grid = _grid.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(grid, data.position,
                data.pressEventCamera, out Vector2 point)) return;
            float step = grid.rect.width / AvatarGraphic.Side;
            int col = Mathf.FloorToInt((point.x - grid.rect.xMin) / step);
            int row = Mathf.FloorToInt((grid.rect.yMax - point.y) / step);
            // The backdrop dismisses the picker without changing the preference.
            if (col >= 0 && col < AvatarGraphic.Side && row >= 0 && row < AvatarGraphic.Side)
            {
                _selected = row * AvatarGraphic.Side + col;
                PlayerPrefs.SetInt(Preference, _selected);
                PlayerPrefs.Save();
                _preview.Show(_selected);
                _preview.transform.DOKill();
                _preview.transform.localScale = Vector3.one * .8f;
                _preview.transform.DOScale(1f, .32f).SetEase(Ease.OutBack).SetLink(_preview.gameObject);
            }
            _audio.Play(SpadesSfx.UiTap);
            gameObject.SetActive(false);
        }

        public void AssignSeats(SeatBadgeView[] seats)
        {
            seats[0].ShowAvatar(_selected);
            // Sample without replacement, excluding the human's portrait.
            int remaining = 0;
            for (int i = 0; i < AvatarGraphic.Count; i++)
                if (i != _selected) _pool[remaining++] = i;
            for (int i = 1; i < seats.Length; i++)
            {
                int pick = Random.Range(0, remaining);
                seats[i].ShowAvatar(_pool[pick]);
                _pool[pick] = _pool[--remaining];
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = rectTransform.rect;
            mesh.AddVert(bounds.min, color, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMin, bounds.yMax), color, Vector2.zero);
            mesh.AddVert(bounds.max, color, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMax, bounds.yMin), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);

            // Gold selection ring behind the non-interactive portrait grid.
            const float mid = (AvatarGraphic.Side - 1) * .5f;
            float step = _grid.rectTransform.rect.width / AvatarGraphic.Side;
            Vector2 center = _grid.rectTransform.anchoredPosition + step *
                new Vector2(_selected % AvatarGraphic.Side - mid, mid - _selected / AvatarGraphic.Side);
            int start = mesh.currentVertCount;
            Color32 gold = new Color32(255, 207, 108, 255);
            mesh.AddVert(center, gold, Vector2.zero);
            for (int i = 0; i < 48; i++)
            {
                float angle = i * Mathf.PI / 24f;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (.48f * step),
                    gold, Vector2.zero);
                mesh.AddTriangle(start, start + 1 + (i + 1) % 48, start + 1 + i);
            }
        }
    }
}
