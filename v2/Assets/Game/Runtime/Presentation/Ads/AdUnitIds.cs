using UnityEngine;

namespace SnakeApple.Presentation.Ads
{
    // AdMob ad unit IDs. Development builds always use Google's sample units so the account is never
    // charged with invalid traffic from our own test devices; only non-development (release) builds use real units.
    public static class AdUnitIds
    {
        private const string AndroidBannerTest = "ca-app-pub-3940256099942544/9214589741";
        private const string IosBannerTest = "ca-app-pub-3940256099942544/2435281174";
        private const string AndroidRewardedTest = "ca-app-pub-3940256099942544/5224354917";
        private const string IosRewardedTest = "ca-app-pub-3940256099942544/1712485313";

        private const string AndroidInterstitialTest = "ca-app-pub-3940256099942544/1033173712";
        private const string IosInterstitialTest = "ca-app-pub-3940256099942544/4411468910";

        private const string AndroidBannerLive = "ca-app-pub-6842452156338072/3459011546";
        private const string AndroidRewardedLive = "ca-app-pub-6842452156338072/4085697500";

        private const string AndroidInterstitialLive = "ca-app-pub-6842452156338072/5308764354";

        private static bool IsIos => UnityEngine.Application.platform == RuntimePlatform.IPhonePlayer;
        private static bool UseLive => !Debug.isDebugBuild;

        public static string Banner => IsIos ? IosBannerTest : Pick(AndroidBannerLive, AndroidBannerTest);

        public static string Rewarded => IsIos ? IosRewardedTest : Pick(AndroidRewardedLive, AndroidRewardedTest);

        // Empty means "no interstitial": a release build must not fall back to the sample unit.
        public static string Interstitial => UseLive
            ? (IsIos ? "" : AndroidInterstitialLive)
            : (IsIos ? IosInterstitialTest : AndroidInterstitialTest);

        private static string Pick(string live, string test) => UseLive && !string.IsNullOrEmpty(live) ? live : test;
    }
}
