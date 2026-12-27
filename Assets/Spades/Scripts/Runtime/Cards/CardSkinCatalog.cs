using System;
using Spades.Core;
using UnityEngine;

namespace Spades.Runtime
{
    [CreateAssetMenu(menuName="Spades/Card Skin Catalog")]
    public sealed class CardSkinCatalog : ScriptableObject
    {
        public AudioClip UnlockSound;
        public CardSkinDefinition[] Decks;

        public void Validate()
        {
            if (!UnlockSound || Decks == null || Decks.Length != CosmeticsWallet.DeckCount)
                throw new InvalidOperationException("Incomplete deck catalog.");
            for (int i=0;i<Decks.Length;i++)
            {
                var d = Decks[i];
                if (!d || d.Id != i || (i==0 ? d.Price!=0 : d.Price<=0) || !d.Front || !d.Back ||
                    d.Symbols == null || d.Symbols.Length!=4 || Array.Exists(d.Symbols,s=>!s))
                    throw new InvalidOperationException($"Invalid card skin in slot {i}.");
            }
        }
    }
}
