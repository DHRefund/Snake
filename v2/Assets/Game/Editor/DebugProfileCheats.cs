using System.Collections.Generic;
using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.Snake;
using UnityEditor;
using UnityEngine;

namespace SnakeApple.Editor
{
    // Editor-only test helpers for the local profile (PlayerPrefs). Not included in builds.
    public static class DebugProfileCheats
    {
        // Every skin (3550) + block themes (4600) + backgrounds (5250) = 13400, so this buys the whole shop.
        private const int TestCoins = 99999;

        [MenuItem("Snake Apple V2/Debug/Grant 99999 Coins")]
        public static void GrantCoins()
        {
            LocalProfileStore.Coins = TestCoins;
            Debug.Log($"[Snake Apple V2] Coins set to {LocalProfileStore.Coins} (enough to buy every skin, block theme and background).");
        }

        [MenuItem("Snake Apple V2/Debug/Reset Snake Skin Save")]
        public static void ResetSnakeSkinSave()
        {
            var catalog = SnakeSkinCatalog.Load();
            var ids = new List<string>();
            for (var index = 0; catalog != null && index < catalog.Count; index++) ids.Add(catalog[index].id);
            LocalProfileStore.ResetSkinSave(ids);
            Debug.Log($"[Snake Apple V2] Snake skin purchases and selection reset (fresh install: '{LocalProfileStore.DefaultSkinId}').");
        }
    }
}
