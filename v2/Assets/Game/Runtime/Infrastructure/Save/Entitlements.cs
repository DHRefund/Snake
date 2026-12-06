using UnityEngine;

namespace SnakeApple.Infrastructure.Save
{
    // Paid unlocks, cached on the device so they also hold offline. The store restores them after a reinstall.
    public static class Entitlements
    {
        private const string AdsRemovedKey = "profile.entitlements.removeAds";

        // "Remove ads" turns off the banner and interstitials. Rewarded ads stay: the player asks for those.
        public static bool AdsRemoved => PlayerPrefs.GetInt(AdsRemovedKey, 0) == 1;

        public static void GrantAdsRemoved()
        {
            PlayerPrefs.SetInt(AdsRemovedKey, 1);
            PlayerPrefs.Save();
        }
    }
}
