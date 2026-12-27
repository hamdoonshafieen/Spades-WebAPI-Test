using System;
using Spades.Core;
using UnityEngine;

namespace Spades.Runtime
{
    /// <summary>
    /// Deck catalog and shared high-contrast corner symbols for overlapping cards.
    /// </summary>
    [CreateAssetMenu(menuName = "Spades/Card Sprite Library", fileName = "CardSpriteLibrary")]
    public sealed class CardSpriteLibrary : ScriptableObject
    {
        public CardSkinCatalog Catalog;
        public Sprite ClubsIcon;
        public Sprite DiamondsIcon;
        public Sprite HeartsIcon;
        public Sprite SpadesIcon;

        public Sprite GetSuitIcon(Suit suit)
        {
            return suit switch
            {
                Suit.Clubs => ClubsIcon,
                Suit.Diamonds => DiamondsIcon,
                Suit.Hearts => HeartsIcon,
                Suit.Spades => SpadesIcon,
                _ => throw new ArgumentOutOfRangeException(nameof(suit), suit, "Invalid suit.")
            };
        }
    }
}
