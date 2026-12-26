using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spades.Runtime
{
    /// <summary>
    /// Pre-warmed object pool for <see cref="CardView"/> instances so deals and tricks allocate zero GameObjects.
    /// </summary>
    public sealed class CardViewPool : MonoBehaviour
    {
        [SerializeField] private CardView _cardPrefab;
        [SerializeField] private RectTransform _poolRoot;
        [SerializeField] private int _prewarmCount = 24;

        private readonly Stack<CardView> _available = new Stack<CardView>(32);

        public int AvailableCount => _available.Count;

        private void Awake()
        {
            if (_cardPrefab == null)
                throw new InvalidOperationException($"{nameof(CardViewPool)} requires an assigned CardView prefab.");
            if (_poolRoot == null)
                throw new InvalidOperationException($"{nameof(CardViewPool)} requires an assigned pool root RectTransform.");

            Prewarm(_prewarmCount);
        }

        public void Prewarm(int count)
        {
            for (int i = _available.Count; i < count; i++)
            {
                CardView instance = Instantiate(_cardPrefab, _poolRoot);
                instance.gameObject.SetActive(false);
                _available.Push(instance);
            }
        }

        public CardView Acquire(RectTransform parent)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));

            CardView card = _available.Count > 0
                ? _available.Pop()
                : Instantiate(_cardPrefab, parent);

            card.ResetForPool();
            card.RectTransform.SetParent(parent, false);
            card.gameObject.SetActive(true);
            return card;
        }

        public void Release(CardView card)
        {
            if (card == null) return;

            card.ResetForPool();
            card.gameObject.SetActive(false);
            card.RectTransform.SetParent(_poolRoot, false);
            _available.Push(card);
        }
    }
}
