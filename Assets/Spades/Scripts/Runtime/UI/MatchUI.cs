using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    internal static class MatchUI
    {
        public static readonly Color32 Mint = new Color32(101,247,210,255);
        public static readonly Color32 Coral = new Color32(255,148,139,255);
        public static readonly Color32 Gold = new Color32(255,218,128,255);
        public static readonly Color32 Mist = new Color32(183,209,232,255);
        public static readonly Color32 Ink = new Color32(9,24,46,255);

        public static T Require<T>(this VisualElement root,string name) where T : VisualElement =>
            root.Q<T>(name) ?? throw new System.InvalidOperationException($"Missing {typeof(T).Name} '{name}' in {root.name}");
        public static VisualElement Find(this VisualElement root,string name) => root.Require<VisualElement>(name);
        public static Label Text(this VisualElement root,string name) => root.Require<Label>(name);
        public static Button Click(this VisualElement root,string name,System.Action handler)
        {
            var button = root.Require<Button>(name);
            button.clicked += handler;
            return button;
        }
        public static void Visible(this VisualElement item,bool visible) => item.EnableInClassList("hidden",!visible);
        public static bool Shown(this VisualElement item) => !item.ClassListContains("hidden");
        public static void Reveal(VisualElement target,float delay=0,float from=.86f)
        {
            DOTween.Kill(target);
            target.style.scale = new Scale(Vector3.one*from);
            DOVirtual.Float(from,1,.27f,x=>target.style.scale = new Scale(Vector3.one*x))
                .SetEase(Ease.OutBack).SetDelay(delay).SetTarget(target).SetUpdate(true);
        }
        public static void Open(this VisualElement view)
        {
            view.Visible(true);
            Reveal(view.Find("sheet"));
        }
        public static void Portrait(this VisualElement target,int id)
        {
            if ((uint)id >= 36) throw new System.ArgumentOutOfRangeException(nameof(id));
            target.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left,Length.Percent(id%6*20));
            target.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top,Length.Percent(id/6*20));
        }
        public static void Select(this Button button,bool primary)
        {
            button.EnableInClassList("primary",primary);
            button.Paint().Configure(primary ? TableSkin.Style.Primary : TableSkin.Style.Button);
        }
    }
}
