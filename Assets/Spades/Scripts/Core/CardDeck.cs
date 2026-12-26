using System;

namespace Spades.Core
{
    /// <summary>
    /// Standard 52-card deck with allocation-free Fisher-Yates shuffle using SeededRng.
    /// </summary>
    public sealed class CardDeck
    {
        private readonly Card[] _cards = new Card[SpadesConstants.DeckSize];

        public CardDeck()
        {
            Reset();
        }

        public void Reset()
        {
            for (int i = 0; i < SpadesConstants.DeckSize; i++)
            {
                _cards[i] = Card.FromIndex(i);
            }
        }

        public void Shuffle(SeededRng rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            for (int i = _cards.Length - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                Card tmp = _cards[i];
                _cards[i] = _cards[j];
                _cards[j] = tmp;
            }
        }

        public Card this[int index] => _cards[index];

        public void CopyTo(Card[] destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (destination.Length < SpadesConstants.DeckSize)
                throw new ArgumentException("Destination array must hold at least 52 cards.", nameof(destination));

            Array.Copy(_cards, destination, SpadesConstants.DeckSize);
        }
    }
}
