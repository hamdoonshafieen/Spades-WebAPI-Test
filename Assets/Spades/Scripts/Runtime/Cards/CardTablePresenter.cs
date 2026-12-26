using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using Spades.Core;
using UnityEngine;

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
        private readonly RectTransform _handContainer;
        private readonly RectTransform _trickContainer;
        private readonly RectTransform _deckOrigin;
        private readonly RectTransform[] _seatOrigins;
        private readonly TableHudPresenter _hud;
        private readonly ScoreboardView _scoreboard;
        private readonly TableEffects _effects;
        private readonly SpadesAudio _audio;

        public CardTablePresenter(SpadesGameEngine engine, CardViewPool cardPool,
                CardSpriteLibrary cardSprites, RectTransform handContainer, RectTransform trickContainer,
                RectTransform deckOrigin, RectTransform[] seatOrigins, TableHudPresenter hud, ScoreboardView scoreboard,
                TableEffects effects, SpadesAudio audio)
        {
            _engine = engine;
            _cardPool = cardPool;
            _cardSprites = cardSprites;
            _handContainer = handContainer;
            _trickContainer = trickContainer;
            _deckOrigin = deckOrigin;
            _seatOrigins = seatOrigins;
            _hud = hud;
            _scoreboard = scoreboard;
            _effects = effects;
            _audio = audio;
        }

        public Suit FirstLegalSuit => _legalCards[0].Suit;

        public void Deal(int handNumber, Action<CardView> onClick)
        {
            ClearAllCards();
            _hud.Highlight(-1);
            _hud.Status = $"Hand {handNumber} — Dealing...";
            _hud.Refresh();

            Canvas.ForceUpdateCanvases();
            var hand = _engine.State.Hands[HumanSeat];
            for (int i = 0; i < hand.Count; i++)
            {
                CardView cv = _cardPool.Acquire(_handContainer);
                cv.Setup(hand[i], _cardSprites, faceUp: true, interactive: false, onClick);
                cv.RectTransform.position = _deckOrigin.position;
                cv.transform.localScale = Vector3.one * 0.45f;
                _handViews.Add(cv);
            }

            LayoutHumanHand(dealing: true);
        }

        public IEnumerator WaitForDeal()
        {
            int count = _handViews.Count;
            yield return new WaitForSeconds((count - 1) * DealInterval + CardView.DealDuration);
            while (_scoreboard.gameObject.activeSelf) yield return null;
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
                cardView.RectTransform.SetParent(_trickContainer, true);
                LayoutHumanHand(dealing: false);
            }
            else
            {
                cardView = _cardPool.Acquire(_trickContainer);
                cardView.Setup(card, _cardSprites, faceUp: true, interactive: false, null);
                cardView.RectTransform.anchoredPosition = _seatOrigins[seat].anchoredPosition;
                cardView.transform.localScale = Vector3.one * 0.65f;
            }

            _trickViews[seat] = cardView;
            cardView.ThrowTo(CardLayout.GetTrickSlotOffset(seat), CardLayout.GetTrickSlotRotation(seat));
        }

        public void RestorePlay(PlayedCard play)
        {
            var view = _cardPool.Acquire(_trickContainer);
            view.Setup(play.Card,_cardSprites,true,false,null);
            view.RectTransform.anchoredPosition = CardLayout.GetTrickSlotOffset(play.Seat);
            view.RectTransform.localRotation = Quaternion.Euler(0,0,CardLayout.GetTrickSlotRotation(play.Seat));
            _trickViews[play.Seat] = view;
        }

        public void Land(int seat,bool broke)
        {
            if (!_scoreboard.gameObject.activeSelf && _trickViews[seat] != null)
                _effects.Land(_trickViews[seat].RectTransform,broke);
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
            while (_scoreboard.gameObject.activeSelf) yield return null;
        }

        public IEnumerator CollectTrickRoutine(int winnerSeat)
        {
            _hud.AnnounceWinner(winnerSeat);
            yield return new WaitForSeconds(0.13f);
            bool ourTrick = winnerSeat % 2 == 0;
            if (ourTrick) _audio.Play(SpadesSfx.TrickWin, 0.78f);
            var winner = _trickViews[winnerSeat];
            winner.transform.SetAsLastSibling();
            winner.AnimateTo(CardLayout.GetTrickSlotOffset(winnerSeat), 0f, 1.06f, 0.18f, Ease.OutBack);
            if (!_scoreboard.gameObject.activeSelf)
                _effects.Win(winner.RectTransform, ourTrick);
            _hud.Highlight(winnerSeat);

            yield return WinnerHold;
            while (_scoreboard.gameObject.activeSelf) yield return null;
            _audio.Play(SpadesSfx.CardCollect, 0.76f);

            Vector2 targetPos = _seatOrigins[winnerSeat].anchoredPosition;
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

            while (_scoreboard.gameObject.activeSelf) yield return null;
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
                    Vector2 rest = CardLayout.HandPosition(i, _handViews.Count, _handContainer.rect.width, out float angle);
                    cv.AnimateTo(rest + Vector2.up * 22f, angle, 1f, .2f, Ease.OutBack, .009f * i);
                }
            }
        }

        private void LayoutHumanHand(bool dealing)
        {
            int count = _handViews.Count;
            if (count == 0) return;

            float width = _handContainer.rect.width;
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = CardLayout.HandPosition(i, count, width, out float rot);
                CardView card = _handViews[i];
                card.transform.SetSiblingIndex(i);
                if (dealing)
                    card.Deal(pos, rot, i * DealInterval, _cardSprites, _audio, i);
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
