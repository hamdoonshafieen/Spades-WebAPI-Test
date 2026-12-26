using System;
using Spades.Core;
using UnityEngine;

namespace Spades.Runtime
{
    /// <summary>
    /// Explicit asset reference holder for playing card sprites and suit palette.
    /// </summary>
    [CreateAssetMenu(menuName = "Spades/Card Sprite Library", fileName = "CardSpriteLibrary")]
    public sealed class CardSpriteLibrary : ScriptableObject
    {
        public Sprite CardFront;
        public Sprite CardBack;
        public Sprite ClubsIcon;
        public Sprite DiamondsIcon;
        public Sprite HeartsIcon;
        public Sprite SpadesIcon;

        public Color RedSuitColor = new Color(0.79f, 0.14f, 0.17f, 1f);
        public Color BlackSuitColor = new Color(0.11f, 0.13f, 0.17f, 1f);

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

        public Color GetSuitColor(Suit suit)
        {
            return (suit == Suit.Hearts || suit == Suit.Diamonds) ? RedSuitColor : BlackSuitColor;
        }
    }
}
