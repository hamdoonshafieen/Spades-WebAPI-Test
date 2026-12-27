using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    internal sealed class CardViewPool
    {
        private readonly Stack<CardView> _free = new Stack<CardView>(18);
        public CardViewPool(VisualElement root)
        {
            var shadow = TableEffects.BuildShadow();
            for(int i=0;i<18;i++) _free.Push(new CardView(root.Find("card"+i),shadow));
        }

        public CardView Acquire() => _free.Pop();
        public void Release(CardView card)
        {
            card.Release();
            _free.Push(card);
        }
    }
}
