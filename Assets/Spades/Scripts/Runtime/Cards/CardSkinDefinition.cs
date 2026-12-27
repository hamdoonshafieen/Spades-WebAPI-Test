using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    public enum DeckRarity { Default, Uncommon, Rare, Epic, Legendary }
    public enum DeckFinish { Classic, Jade, Ruby, Waves, Stars, Embers, Ice, Petals, Foil }

    [CreateAssetMenu(menuName="Spades/Card Skin")]
    public sealed class CardSkinDefinition : ScriptableObject
    {
        public int Id, Price;
        public string Title;
        public DeckRarity Rarity;
        public DeckFinish Finish;
        public Sprite Front, Back;
        public Sprite[] Symbols;
        public Color Red, Black, Accent;

        public Color Ink(Suit suit) => suit == Suit.Hearts || suit == Suit.Diamonds ? Red : Black;

        internal void Bind(VisualElement face,Label rank,VisualElement symbol,Card card)
        {
            face.style.backgroundImage = new StyleBackground(Front);
            rank.text = card.GetRankLabel();
            rank.style.color = Ink(card.Suit);
            symbol.style.backgroundImage = new StyleBackground(Symbols[(int)card.Suit]);
            symbol.style.unityBackgroundImageTintColor = Id == 0 ? Ink(card.Suit) : Color.white;
        }
    }
}
