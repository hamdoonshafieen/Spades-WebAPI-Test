using System;
using Spades.Core;
using UnityEngine;

namespace Spades.Runtime
{
    internal static class WalletStore
    {
        private const string Key = "Spades.CosmeticsWallet.v2";
        private const string LegacyKey = "Spades.TableWallet.v1";

        public static CosmeticsWallet Load(CardSkinCatalog catalog)
        {
            catalog.Validate();
            var prices = Array.ConvertAll(catalog.Decks, deck => deck.Price);
            if (PlayerPrefs.HasKey(Key))
                return new CosmeticsWallet(Read(Key), prices, Save);

            if (!PlayerPrefs.HasKey(LegacyKey))
                return new CosmeticsWallet(WalletSave.Starter, prices, Save);

            // Validate before writing v2. Keep the original key intact for rollback.
            var migrated = WalletSave.FromTables(Read(LegacyKey));
            var wallet = new CosmeticsWallet(migrated, prices, Save);
            Save(migrated);
            return wallet;
        }

        private static WalletSave Read(string key) =>
            JsonUtility.FromJson<WalletSave>(PlayerPrefs.GetString(key));

        private static void Save(WalletSave state)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }
}
