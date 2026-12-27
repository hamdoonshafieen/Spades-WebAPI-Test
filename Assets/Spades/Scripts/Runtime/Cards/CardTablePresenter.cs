using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using Spades.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spades.Runtime
{
    internal sealed class CardTablePresenter
    {
        private const int HumanSeat = 0;
        private const float DealInterval = 0.043f;
        private const float WinnerHoldSeconds = 0.60f;
        private readonly WaitForSeconds Flight = new WaitForSeconds(CardView.FlightDuration);
        private readonly WaitForSeconds WinnerHold = new WaitForSeconds(WinnerHoldSeconds);
        private readonly List<Card> _legalCards = new List<Card>(SpadesConstants.CardsPerHand);
        private readonly List<CardView> _handViews = new List<CardView>(SpadesConstants.CardsPerHand);
        private readonly CardView[] _trickViews = new CardView[SpadesConstants.PlayerCount];
        private readonly SpadesGameEngine _engine;
        private readonly CardViewPool _cardPool;
        private readonly CardSpriteLibrary _cardSprites;
        private CardSkinDefinition _deck;
        private readonly VisualElement _table;
        private static readonly Vector2[] Origins =
        {
            new Vector2(0,-380), new Vector2(-380,10), new Vector2(0,390), new Vector2(380,10)
        };
        private Vector2 HandOffset => new Vector2(0, 292 - _table.parent.layout.height*.57f);

        private readonly TableHudPresenter _hud;
        private readonly ScoreboardView _scoreboard;
        private readonly TableEffects _effects;
        private readonly SpadesAudio _audio;

        public CardTablePresenter(SpadesGameEngine engine, CardViewPool cardPool,
                CardSpriteLibrary cardSprites, VisualElement table, TableHudPresenter hud, ScoreboardView scoreboard,
                TableEffects effects, SpadesAudio audio)
        {
            _engine = engine;
            _cardPool = cardPool;
            _cardSprites = cardSprites;
            _table = table;
            _hud = hud;
            _scoreboard = scoreboard;
            _effects = effects;
            _audio = audio;
        }

        public void UseDeck(CardSkinDefinition deck)
        {
            _deck = deck;
            _effects.Deck = deck;
        }

        public Suit FirstLegalSuit => _legalCards[0].Suit;

        public void Deal(int handNumber, Action<CardView> onClick)
        {
            ClearAllCards();
            _hud.Highlight(-1);
            _hud.Status = $"Hand {handNumber} — Dealing...";
            _hud.Refresh();

            var hand = _engine.State.Hands[HumanSeat];
            for (int i = 0; i < hand.Count; i++)
            {
                CardView cv = _cardPool.Acquire();
                cv.Setup(hand[i], _cardSprites, _deck, onClick);
                _handViews.Add(cv);
            }

            LayoutHumanHand(dealing: true);
        }

        public IEnumerator WaitForDeal()
        {
            int count = _handViews.Count;
            yield return new WaitForSeconds((count - 1) * DealInterval + CardView.DealDuration);
            while (_scoreboard.IsOpen) yield return null;
            _hud.Status = "Place your bids";
        }

        public void Throw(int seat, Card card)
        {
            CardView cardView;
            if (seat == HumanSeat)
            {
                cardView = ExtractHumanCardView(card);
                if (cardView == null)
                    throw new InvalidOperationException($"Played card {card} is missing from the hand.");
                SetHumanCardsInteractive(false, highlightLegal: false);
                cardView.SetInteractive(false);
                cardView.SetLegal(true);
                LayoutHumanHand(dealing: false);
            }
            else
            {
                cardView = _cardPool.Acquire();
                cardView.Setup(card, _cardSprites, _deck, null);
                cardView.Pose(Origins[seat],0,.65f);
            }

            _trickViews[seat] = cardView;
            cardView.ThrowTo(CardLayout.GetTrickSlotOffset(seat), CardLayout.GetTrickSlotRotation(seat), _effects);
        }

        public void RestorePlay(PlayedCard play)
        {
            var view = _cardPool.Acquire();
            view.Setup(play.Card,_cardSprites,_deck,null);
            view.Pose(CardLayout.GetTrickSlotOffset(play.Seat),CardLayout.GetTrickSlotRotation(play.Seat),.88f);
            _trickViews[play.Seat] = view;
        }

        public void Land(int seat,bool broke)
        {
            if (_trickViews[seat] == null) return;
            _trickViews[seat].TouchDown(CardLayout.GetTrickSlotOffset(seat),CardLayout.GetTrickSlotRotation(seat));
            if (!_scoreboard.IsOpen)
                _effects.Land(_trickViews[seat].Root,broke);
        }

        public IEnumerator FinishPlay(int seat, bool brokeSpades)
        {
            yield return Flight;
            _audio.Play(SpadesSfx.CardPlay, brokeSpades ? 0.48f : 0.8f);
            _hud.Refresh();
            Land(seat,brokeSpades);
            if (brokeSpades)
            {
                _audio.Play(SpadesSfx.SpadesBroken, 0.78f);
                _hud.Status = "Spades trump all suits!";
                yield return new WaitForSeconds(_engine.State.HandNumber == 1 ? 0.95f : 0.38f);
            }
            while (_scoreboard.IsOpen) yield return null;
        }

        public IEnumerator CollectTrickRoutine(int winnerSeat)
        {
            _hud.AnnounceWinner(winnerSeat);
            yield return new WaitForSeconds(0.13f);
            bool ourTrick = winnerSeat % 2 == 0;
            if (ourTrick) _audio.Play(SpadesSfx.TrickWin, 0.78f);
            var winner = _trickViews[winnerSeat];
            winner.Root.BringToFront();
            winner.AnimateTo(CardLayout.GetTrickSlotOffset(winnerSeat), 0f, 1.06f, 0.18f, Ease.OutBack);
            if (!_scoreboard.IsOpen)
                _effects.Win(winner.Root, ourTrick);
            _hud.Highlight(winnerSeat);

            yield return WinnerHold;
            while (_scoreboard.IsOpen) yield return null;
            _audio.Play(SpadesSfx.CardCollect, 0.76f);

            Vector2 targetPos = Origins[winnerSeat];
            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                // Keep the winning card on top and let it leave the table last.
                int seat = (winnerSeat + 1 + i) % SpadesConstants.PlayerCount;
                _trickViews[seat].Collect(targetPos, i);
            }

            yield return new WaitForSeconds(CardView.GatherDuration + CardView.StackInterval * (SpadesConstants.PlayerCount - 1));

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                if (_trickViews[i] != null)
                {
                    _cardPool.Release(_trickViews[i]);
                    _trickViews[i] = null;
                }
            }

            while (_scoreboard.IsOpen) yield return null;
        }

        public void SetHumanCardsInteractive(bool interactive, bool highlightLegal)
        {
            if (highlightLegal)
                _engine.GetLegalCardsForSeat(HumanSeat, _legalCards);

            for (int i = 0; i < _handViews.Count; i++)
            {
                CardView cv = _handViews[i];
                bool legal = !highlightLegal || _legalCards.Contains(cv.Card);
                cv.SetLegal(legal);
                cv.SetInteractive(interactive && legal);
                if (interactive && legal)
                {
                    Vector2 rest = CardLayout.HandPosition(i, _handViews.Count, 1044f, out float angle);
                    cv.AnimateTo(HandOffset + rest + Vector2.up * 22f, angle, 1f, .2f, Ease.OutBack, .009f * i);
                }
            }
        }

        private void LayoutHumanHand(bool dealing)
        {
            int count = _handViews.Count;
            if (count == 0) return;

            float width = 1044f;
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = CardLayout.HandPosition(i, count, width, out float rot);
                CardView card = _handViews[i];
                pos += HandOffset;
                if (dealing)
                    card.Deal(pos, rot, i * DealInterval, _audio, i);
                else
                    card.AnimateTo(pos, rot, 1f, 0.21f, Ease.OutCubic);
            }
        }

        private CardView ExtractHumanCardView(Card card)
        {
            for (int i = 0; i < _handViews.Count; i++)
            {
                if (_handViews[i].Card == card)
                {
                    CardView cv = _handViews[i];
                    _handViews.RemoveAt(i);
                    return cv;
                }
            }
            return null;
        }

        public void ClearAllCards()
        {
            for (int i = 0; i < _handViews.Count; i++)
                _cardPool.Release(_handViews[i]);
            _handViews.Clear();
            ClearTrick();
        }

        public void ClearTrick()
        {

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                if (_trickViews[i] != null)
                {
                    _cardPool.Release(_trickViews[i]);
                    _trickViews[i] = null;
                }
            }
        }
    }
}
