using UnityEngine;

namespace SnakeApple.Infrastructure.Save
{
    // Hints: the first few are free, after that each one costs coins or a rewarded ad (not counted in the coin cap).
    public static class HintWallet
    {
        public const int StartingFreeHints = 3;
        public const int CoinPrice = 30;
        private const string FreeKey = "profile.hints.free";

        public static int FreeLeft => Mathf.Max(0, PlayerPrefs.GetInt(FreeKey, StartingFreeHints));

        public static bool TryUseFree()
        {
            var left = FreeLeft;
            if (left <= 0) return false;
            PlayerPrefs.SetInt(FreeKey, left - 1);
            PlayerPrefs.Save();
            return true;
        }

        public static bool TrySpendCoins()
        {
            if (LocalProfileStore.Coins < CoinPrice) return false;
            LocalProfileStore.Coins -= CoinPrice;
            PlayerPrefs.Save();
            return true;
        }
    }
}
