using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    internal static class MatchUI
    {
        public static readonly Color32 Mint = new Color32(101,247,210,255);
        public static readonly Color32 Coral = new Color32(255,148,139,255);
        public static readonly Color32 Gold = new Color32(255,218,128,255);
        public static readonly Color32 Mist = new Color32(183,209,232,255);
        public static readonly Color32 Ink = new Color32(9,24,46,255);

        public static void Place(Component item, float x, float y, float w, float h)
        {
            var rect = (RectTransform)item.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.sizeDelta = new Vector2(w,h);
            rect.anchoredPosition = new Vector2(x,y);
        }

        public static RectTransform Tile(Transform parent, string name, float x, float y,
            float w, float h, Color color, TableSkin.Style style = TableSkin.Style.Tile)
        {
            var image = new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);
            Place(image,x,y,w,h);
            image.raycastTarget = false;
            image.color = color;
            image.gameObject.AddComponent<TableSkin>().Configure(style);
            return image.rectTransform;
        }

        public static Text Label(Text source, Transform parent, string value, float x, float y,
            float width, int size, Color color)
        {
            var t = new GameObject("Label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent,false);
            Place(t,x,y,width,size*1.6f);
            t.font = source.font;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = t.fontSize = size;
            t.text = value;
            return t;
        }

        public static void Reveal(Transform target, float delay = 0, float from = .84f)
        {
            target.DOKill();
            target.localScale = Vector3.one * from;
            target.DOScale(1,.32f).SetEase(Ease.OutBack).SetDelay(delay)
                .SetLink(target.gameObject,LinkBehaviour.KillOnDisable);
        }
    }
}
