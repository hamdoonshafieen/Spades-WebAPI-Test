using System;
using System.Collections.Generic;

namespace Spades.Core
{
    /// <summary>
    /// Heuristic Spades bot that strictly reads ONLY <see cref="PlayerView"/>
    /// (its own hand, played cards, current trick, bids, and tricks won).
    /// </summary>
    public sealed class SpadesBot
    {
        private readonly List<Card> _legalBuffer = new List<Card>(SpadesConstants.CardsPerHand);

        public int ChooseBid(PlayerView view, bool quick = false)
        {
            if (view == null) throw new ArgumentNullException(nameof(view));

            float expected = 0f;
            int spadeCount = 0;
            bool hasSpadeAce = false;
            bool hasSpadeKing = false;
            bool hasSpadeQueen = false;
            bool hasHighOffSuit = false;

            Span<int> suitCounts = stackalloc int[4];
            suitCounts.Clear();
            for (int i = 0; i < view.Hand.Count; i++)
            {
                Card c = view.Hand[i];
                suitCounts[(int)c.Suit]++;
                if (c.IsSpade)
                {
                    spadeCount++;
                    if (c.Rank == Rank.Ace) hasSpadeAce = true;
                    else if (c.Rank == Rank.King) hasSpadeKing = true;
                    else if (c.Rank == Rank.Queen) hasSpadeQueen = true;
                }
                else if (c.Rank >= Rank.King)
                {
                    hasHighOffSuit = true;
                }
            }

            // Evaluate high cards per suit
            for (int i = 0; i < view.Hand.Count; i++)
            {
                Card c = view.Hand[i];
                if (c.IsSpade)
                {
                    if (c.Rank == Rank.Ace) expected += 1.0f;
                    else if (c.Rank == Rank.King) expected += spadeCount >= 2 ? 0.9f : 0.65f;
                    else if (c.Rank == Rank.Queen) expected += spadeCount >= 3 ? 0.65f : 0.35f;
                    else if (c.Rank == Rank.Jack && spadeCount >= 4) expected += 0.35f;
                }
                else
                {
                    int len = suitCounts[(int)c.Suit];
                    if (c.Rank == Rank.Ace) expected += 0.95f;
                    else if (c.Rank == Rank.King) expected += len >= 2 ? 0.65f : 0.35f;
                    else if (c.Rank == Rank.Queen && len >= 3) expected += 0.25f;
                }
            }

            // Extra spade length & short-suit trump potential
            if (spadeCount >= 4)
                expected += (spadeCount - 3) * 0.55f;

            for (int s = 0; s < 3; s++)
            {
                if (suitCounts[s] == 0 && spadeCount >= 2) expected += 0.7f;
                else if (suitCounts[s] == 1 && spadeCount >= 2) expected += 0.35f;
            }

            // In the short deck, opponents run out of side suits earlier.
            if (quick)
            {
                float estimate = expected * 0.74f + 0.15f * spadeCount;
                return Math.Max(1, Math.Min(MatchConfig.QuickBidLimit(view.PartnerBid), (int)Math.Floor(estimate + 0.35f)));
            }

            // Consider Nil when hand is genuinely weak and short in spades
            int rounded = (int)Math.Floor(expected + 0.35f);
            bool partnerAlreadyNil = view.PartnerBid == SpadesConstants.NilBid;
            if (!partnerAlreadyNil && !hasSpadeAce && !hasSpadeKing && !hasSpadeQueen && !hasHighOffSuit && spadeCount <= 2 && rounded == 0)
            {
                return SpadesConstants.NilBid;
            }

            if (rounded < 1) rounded = 1;
            if (rounded > 13) rounded = 13;
            return rounded;
        }

        public Card ChooseCard(PlayerView view, bool quick = false)
        {
            if (view == null) throw new ArgumentNullException(nameof(view));

            int count = SpadesRules.GetLegalCards(view.Hand, view.CurrentTrick, view.SpadesBroken, _legalBuffer);
            if (count == 0)
                throw new InvalidOperationException($"Bot at seat {view.Seat} has no legal cards.");

            if (count == 1)
                return _legalBuffer[0];

            bool iAmNil = view.MyBid == SpadesConstants.NilBid;
            if (iAmNil)
            {
                return ChooseNilCard(view);
            }

            bool partnerIsNil = view.PartnerBid == SpadesConstants.NilBid;
            int teamBid = (view.MyBid > 0 ? view.MyBid : 0) + (view.PartnerBid > 0 ? view.PartnerBid : 0);
            int teamTricks = (view.MyBid > 0 ? view.MyTricks : 0) + (view.PartnerBid > 0 ? view.PartnerTricks : 0);
            // Quick ends before bags can accumulate a penalty.
            bool needTricks = quick || teamTricks < teamBid;

            // Leading a trick
            if (view.CurrentTrick.Count == 0)
            {
                return ChooseLeadCard(view, needTricks, partnerIsNil);
            }

            // Following a trick
            return ChooseFollowCard(view, needTricks, partnerIsNil);
        }

        private Card ChooseNilCard(PlayerView view)
        {
            if (view.CurrentTrick.Count == 0)
            {
                // Lead lowest non-spade if available, otherwise lowest card overall.
                return PickLowest(_legalBuffer, preferNonSpade: true);
            }

            PlayedCard currentWinner = GetCurrentWinner(view.CurrentTrick);
            Suit leadSuit = view.CurrentTrick[0].Card.Suit;

            // Try to play the highest card that still LOSES to currentWinner (saves lower duck cards for later).
            bool foundLosing = false;
            Card bestLosing = default;
            for (int i = 0; i < _legalBuffer.Count; i++)
            {
                Card c = _legalBuffer[i];
                if (!SpadesRules.DoesCardBeat(c, currentWinner.Card, leadSuit))
                {
                    if (!foundLosing || CompareCardStrength(c, bestLosing) > 0)
                    {
                        foundLosing = true;
                        bestLosing = c;
                    }
                }
            }

            if (foundLosing)
                return bestLosing;

            // Forced to win: play the lowest winning card to minimize damage.
            return PickLowest(_legalBuffer, preferNonSpade: true);
        }

        private Card ChooseLeadCard(PlayerView view, bool needTricks, bool partnerIsNil)
        {
            if (partnerIsNil || needTricks)
            {
                // Lead highest non-spade ace/king, otherwise lowest safe card.
                Card highestNonSpade = PickHighest(_legalBuffer, preferNonSpade: true);
                if (!highestNonSpade.IsSpade && highestNonSpade.Rank >= Rank.King)
                    return highestNonSpade;

                if (needTricks)
                {
                    Card highestAny = PickHighest(_legalBuffer, preferNonSpade: false);
                    if (highestAny.Rank >= Rank.Ace)
                        return highestAny;
                }
            }

            return PickLowest(_legalBuffer, preferNonSpade: true);
        }

        private Card ChooseFollowCard(PlayerView view, bool needTricks, bool partnerIsNil)
        {
            PlayedCard currentWinner = GetCurrentWinner(view.CurrentTrick);
            Suit leadSuit = view.CurrentTrick[0].Card.Suit;
            bool partnerWinning = currentWinner.Seat == view.PartnerSeat;
            bool isLastToPlay = view.CurrentTrick.Count == SpadesConstants.PlayerCount - 1;

            // If partner is Nil and currently winning, overtake them to save their Nil!
            if (partnerIsNil && partnerWinning)
            {
                if (TryPickLowestWinning(currentWinner.Card, leadSuit, out Card rescue))
                    return rescue;
                return PickLowest(_legalBuffer, preferNonSpade: true);
            }

            // If partner is already winning safely, duck to preserve high cards and avoid unnecessary bags.
            if (partnerWinning && (!isLastToPlay || currentWinner.Card.Rank >= Rank.Queen || currentWinner.Card.IsSpade))
            {
                return PickLowest(_legalBuffer, preferNonSpade: true);
            }

            if (needTricks)
            {
                if (TryPickLowestWinning(currentWinner.Card, leadSuit, out Card winningCard))
                    return winningCard;

                return PickLowest(_legalBuffer, preferNonSpade: true);
            }

            // Contract already met: dump highest losing card to avoid taking extra bags.
            bool foundLosing = false;
            Card bestLosing = default;
            for (int i = 0; i < _legalBuffer.Count; i++)
            {
                Card c = _legalBuffer[i];
                if (!SpadesRules.DoesCardBeat(c, currentWinner.Card, leadSuit))
                {
                    if (!foundLosing || CompareCardStrength(c, bestLosing) > 0)
                    {
                        foundLosing = true;
                        bestLosing = c;
                    }
                }
            }
            return foundLosing ? bestLosing : PickLowest(_legalBuffer, preferNonSpade: true);
        }

        private bool TryPickLowestWinning(Card currentBest, Suit leadSuit, out Card chosen)
        {
            bool found = false;
            chosen = default;
            for (int i = 0; i < _legalBuffer.Count; i++)
            {
                Card c = _legalBuffer[i];
                if (SpadesRules.DoesCardBeat(c, currentBest, leadSuit))
                {
                    if (!found || CompareCardStrength(c, chosen) < 0)
                    {
                        found = true;
                        chosen = c;
                    }
                }
            }
            return found;
        }

        private static PlayedCard GetCurrentWinner(IReadOnlyList<PlayedCard> trick)
        {
            PlayedCard best = trick[0];
            Suit leadSuit = best.Card.Suit;
            for (int i = 1; i < trick.Count; i++)
            {
                if (SpadesRules.DoesCardBeat(trick[i].Card, best.Card, leadSuit))
                    best = trick[i];
            }
            return best;
        }

        private static Card PickLowest(List<Card> cards, bool preferNonSpade)
        {
            Card best = cards[0];
            for (int i = 1; i < cards.Count; i++)
            {
                Card c = cards[i];
                if (preferNonSpade && best.IsSpade && !c.IsSpade)
                {
                    best = c;
                    continue;
                }
                if (preferNonSpade && !best.IsSpade && c.IsSpade)
                {
                    continue;
                }
                if (CompareCardStrength(c, best) < 0)
                    best = c;
            }
            return best;
        }

        private static Card PickHighest(List<Card> cards, bool preferNonSpade)
        {
            Card best = cards[0];
            for (int i = 1; i < cards.Count; i++)
            {
                Card c = cards[i];
                if (preferNonSpade && best.IsSpade && !c.IsSpade)
                {
                    best = c;
                    continue;
                }
                if (preferNonSpade && !best.IsSpade && c.IsSpade)
                {
                    continue;
                }
                if (CompareCardStrength(c, best) > 0)
                    best = c;
            }
            return best;
        }

        private static int CompareCardStrength(Card a, Card b)
        {
            if (a.IsSpade != b.IsSpade)
                return a.IsSpade ? 1 : -1;
            return ((int)a.Rank).CompareTo((int)b.Rank);
        }
    }
}
