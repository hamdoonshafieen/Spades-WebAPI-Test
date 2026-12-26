using System;
using System.Collections.Generic;

namespace Spades.Core
{
    /// <summary>
    /// Pure stateless rules validator for Spades v1.
    /// Allocation-free hot paths for mobile performance.
    /// </summary>
    public static class SpadesRules
    {
        public static bool HasSuit(IReadOnlyList<Card> hand, Suit suit)
        {
            if (hand == null) throw new ArgumentNullException(nameof(hand));

            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i].Suit == suit) return true;
            }
            return false;
        }

        public static bool HasNonSpade(IReadOnlyList<Card> hand)
        {
            if (hand == null) throw new ArgumentNullException(nameof(hand));

            for (int i = 0; i < hand.Count; i++)
            {
                if (!hand[i].IsSpade) return true;
            }
            return false;
        }

        public static bool ContainsCard(IReadOnlyList<Card> hand, Card card)
        {
            if (hand == null) throw new ArgumentNullException(nameof(hand));

            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i] == card) return true;
            }
            return false;
        }

        public static MoveError ValidatePlay(
            IReadOnlyList<Card> hand,
            Card card,
            IReadOnlyList<PlayedCard> currentTrick,
            bool spadesBroken)
        {
            if (hand == null) throw new ArgumentNullException(nameof(hand));
            if (currentTrick == null) throw new ArgumentNullException(nameof(currentTrick));

            if (!ContainsCard(hand, card))
                return MoveError.CardNotInHand;

            // Leading a trick
            if (currentTrick.Count == 0)
            {
                if (card.IsSpade && !spadesBroken && HasNonSpade(hand))
                    return MoveError.SpadesNotBroken;

                return MoveError.None;
            }

            // Following a trick
            Suit leadSuit = currentTrick[0].Card.Suit;
            if (card.Suit != leadSuit && HasSuit(hand, leadSuit))
                return MoveError.MustFollowSuit;

            return MoveError.None;
        }

        public static bool IsLegalPlay(
            IReadOnlyList<Card> hand,
            Card card,
            IReadOnlyList<PlayedCard> currentTrick,
            bool spadesBroken)
        {
            return ValidatePlay(hand, card, currentTrick, spadesBroken) == MoveError.None;
        }

        /// <summary>
        /// Fills <paramref name="buffer"/> with all legal cards from <paramref name="hand"/> without allocating.
        /// </summary>
        public static int GetLegalCards(
            IReadOnlyList<Card> hand,
            IReadOnlyList<PlayedCard> currentTrick,
            bool spadesBroken,
            List<Card> buffer)
        {
            if (hand == null) throw new ArgumentNullException(nameof(hand));
            if (currentTrick == null) throw new ArgumentNullException(nameof(currentTrick));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));

            buffer.Clear();

            if (currentTrick.Count == 0)
            {
                bool allowSpades = spadesBroken || !HasNonSpade(hand);
                for (int i = 0; i < hand.Count; i++)
                {
                    Card c = hand[i];
                    if (allowSpades || !c.IsSpade)
                        buffer.Add(c);
                }
                return buffer.Count;
            }

            Suit leadSuit = currentTrick[0].Card.Suit;
            bool mustFollow = HasSuit(hand, leadSuit);
            for (int i = 0; i < hand.Count; i++)
            {
                Card c = hand[i];
                if (!mustFollow || c.Suit == leadSuit)
                    buffer.Add(c);
            }
            return buffer.Count;
        }

        /// <summary>
        /// Determines whether <paramref name="candidate"/> beats <paramref name="currentBest"/> given the lead suit.
        /// Spades are always trump.
        /// </summary>
        public static bool DoesCardBeat(Card candidate, Card currentBest, Suit leadSuit)
        {
            bool candidateTrump = candidate.IsSpade;
            bool bestTrump = currentBest.IsSpade;

            if (candidateTrump && !bestTrump) return true;
            if (!candidateTrump && bestTrump) return false;

            if (candidateTrump) // both spades
                return candidate.Rank > currentBest.Rank;

            if (candidate.Suit != leadSuit) return false;
            if (currentBest.Suit != leadSuit) return true;

            return candidate.Rank > currentBest.Rank;
        }

        /// <summary>
        /// Returns the winning seat index for a trick containing 1 to 4 played cards.
        /// </summary>
        public static int GetTrickWinnerSeat(IReadOnlyList<PlayedCard> trick)
        {
            if (trick == null) throw new ArgumentNullException(nameof(trick));
            if (trick.Count == 0)
                throw new ArgumentException("Trick must contain at least one played card.", nameof(trick));

            PlayedCard winner = trick[0];
            Suit leadSuit = winner.Card.Suit;

            for (int i = 1; i < trick.Count; i++)
            {
                PlayedCard current = trick[i];
                if (DoesCardBeat(current.Card, winner.Card, leadSuit))
                {
                    winner = current;
                }
            }

            return winner.Seat;
        }
    }
}
