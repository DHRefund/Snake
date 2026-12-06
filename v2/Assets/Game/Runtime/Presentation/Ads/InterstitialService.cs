using System;
using GoogleMobileAds.Api;
using SnakeApple.Infrastructure.Analytics;
using SnakeApple.Infrastructure.Save;
using UnityEngine;

namespace SnakeApple.Presentation.Ads
{
    // Full-screen ads between levels. Preloaded across scenes; shown only when InterstitialPacing says it is due and
    // an ad is ready, so the player never waits for one. The editor only logs where it would appear.
    public sealed class InterstitialService : MonoBehaviour
    {
        private const float RetrySeconds = 60f;
        private const float AdLifetimeSeconds = 55f * 60f; // AdMob ads expire after an hour

        private static InterstitialService instance;

        public static InterstitialPacing Pacing { get; } = new InterstitialPacing();

        private InterstitialAd ad;
        private bool loading;
        private volatile InterstitialAd arrived;
        private volatile bool loadFailed;
        private volatile bool closed;
        private float retryAt;
        private float expiresAt;
        private Action onClosed;

        public static void EnsureStarted()
        {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (instance != null || string.IsNullOrEmpty(AdUnitIds.Interstitial)) return;
            AdsService.EnsureStarted();
            var host = new GameObject("InterstitialService");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<InterstitialService>();
#endif
        }

        // Returns true when an ad is now showing; done is then raised after it closes. Otherwise carry on at once.
        public static bool TryShow(string mode, int level, Action done)
        {
            var now = (double)Time.realtimeSinceStartup;
            if (Entitlements.AdsRemoved || !Pacing.IsDue(mode, level, now)) return false;
#if UNITY_EDITOR
            Debug.Log("[Ads] An interstitial would show here.");
            Pacing.RecordShown(now);
            return false;
#else
            if (instance == null || instance.ad == null || instance.onClosed != null || !instance.ad.CanShowAd())
                return false;
            Pacing.RecordShown(now);
            instance.onClosed = done;
            instance.ad.Show();
            GameAnalytics.Level("ad_interstitial", mode, level);
            return true;
#endif
        }

        private void Update()
        {
            if (arrived != null)
            {
                ad = arrived;
                arrived = null;
                loading = false;
                expiresAt = Time.unscaledTime + AdLifetimeSeconds;
            }

            if (loadFailed)
            {
                loadFailed = loading = false;
                retryAt = Time.unscaledTime + RetrySeconds;
            }

            if (closed)
            {
                closed = false;
                Release();
                var callback = onClosed;
                onClosed = null;
                callback?.Invoke();
            }

            if (ad != null && onClosed == null && (Entitlements.AdsRemoved || Time.unscaledTime >= expiresAt)) Release();
            if (ad == null && !loading && !Entitlements.AdsRemoved && AdsService.IsSdkReady &&
                Time.unscaledTime >= retryAt) Load();
        }

        private void Load()
        {
            loading = true;
            InterstitialAd.Load(AdUnitIds.Interstitial, new AdRequest(), (loaded, error) =>
            {
                if (error != null || loaded == null)
                {
                    loadFailed = true;
                    return;
                }

                loaded.OnAdFullScreenContentClosed += () => closed = true;
                loaded.OnAdFullScreenContentFailed += _ => closed = true;
                arrived = loaded;
            });
        }

        private void Release()
        {
            ad?.Destroy();
            ad = null;
        }

        private void OnDestroy() => Release();
    }
}
