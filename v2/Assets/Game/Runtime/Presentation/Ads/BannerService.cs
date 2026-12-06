using GoogleMobileAds.Api;
using SnakeApple.Infrastructure.Save;
using UnityEngine;

namespace SnakeApple.Presentation.Ads
{
    // The app's single banner. It outlives scene loads: it is requested hidden as soon as the SDK is ready (from Boot
    // on), and gameplay only shows or hides it, so entering a level never waits for a new ad. The editor has no real
    // ad, but the height helpers work there too so the layout can be previewed.
    public sealed class BannerService : MonoBehaviour
    {
        private const string HeightKey = "ads.bannerHeightPx.";
        private const float RetrySeconds = 30f;

        private static BannerService instance;
        private static bool wanted;
        private static float loadedHeight; // pixels; 0 until an ad has loaded

        private BannerView banner;
        private Rect screenSafeArea;
        private Vector2Int screenSize;
        private volatile bool loadedSignal;
        private volatile bool failedSignal;
        private bool loaded;
        private bool visible;
        private float retryAt;

        public static float Density => UnityEngine.Application.isEditor
            ? Mathf.Max(1f, Screen.width / 360f)
            : Mathf.Max(1f, MobileAds.Utils.GetDeviceScale());

        // How tall the banner is, or is expected to be: the loaded ad, else the height seen last time on this screen,
        // else an estimate of the anchored adaptive size (width / 6.4, within 50-90 dp).
        public static float ExpectedHeightPixels
        {
            get
            {
                if (loadedHeight > 0f) return loadedHeight;
                var saved = PlayerPrefs.GetFloat(HeightKey + Screen.width, 0f);
                if (saved > 0f) return saved;
                var widthDp = Screen.safeArea.width / Density;
                return Mathf.Clamp(widthDp / 6.4f, 50f, 90f) * Density;
            }
        }

        public static void EnsureStarted()
        {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            AdsService.EnsureStarted(); // consent first, then the SDK
            if (instance != null) return;
            var host = new GameObject("BannerService");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<BannerService>();
#endif
        }

        public static void SetVisible(bool value)
        {
            wanted = value;
            if (instance != null) instance.ApplyVisibility();
        }

        private void Update()
        {
            if (Entitlements.AdsRemoved)
            {
                if (banner != null) DestroyBanner();
                return;
            }

            if (screenSize.x != Screen.width || screenSize.y != Screen.height)
            {
                DestroyBanner(); // the adaptive size depends on the screen
                screenSize = new Vector2Int(Screen.width, Screen.height);
                screenSafeArea = Screen.safeArea;
                retryAt = 0f;
            }
            else if (screenSafeArea != Screen.safeArea)
            {
                screenSafeArea = Screen.safeArea;
                if (loaded) Position();
            }

            if (AdsService.IsSdkReady && banner == null && Time.unscaledTime >= retryAt) Load();

            if (loadedSignal)
            {
                loadedSignal = failedSignal = false;
                loaded = true;
                loadedHeight = banner.GetHeightInPixels();
                if (loadedHeight > 0f) PlayerPrefs.SetFloat(HeightKey + Screen.width, loadedHeight);
                Position();
                if (!visible) banner.Hide();
                ApplyVisibility();
            }
            else if (failedSignal)
            {
                failedSignal = false;
                if (loaded) return; // a failed refresh keeps the ad already on screen
                DestroyBanner();
                retryAt = Time.unscaledTime + RetrySeconds;
            }
        }

        private void Load()
        {
            var width = MobileAds.Utils.GetDeviceSafeWidth();
            var size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(width);
            banner = new BannerView(AdUnitIds.Banner, size, AdPosition.Bottom);
            var requested = banner;
            banner.OnBannerAdLoaded += () =>
            {
                if (banner == requested) loadedSignal = true;
            };
            banner.OnBannerAdLoadFailed += error =>
            {
                if (banner == requested) failedSignal = true;
            };
            banner.Hide();
            banner.LoadAd(new AdRequest());
        }

        private void Position()
        {
            var x = screenSafeArea.x + (screenSafeArea.width - banner.GetWidthInPixels()) * 0.5f;
            var y = Screen.height - screenSafeArea.y - banner.GetHeightInPixels();
            banner.SetPosition(Mathf.RoundToInt(x / Density), Mathf.RoundToInt(y / Density));
        }

        private void ApplyVisibility()
        {
            if (banner == null || !loaded || visible == wanted) return;
            if (wanted) banner.Show(); else banner.Hide();
            visible = wanted;
        }

        private void DestroyBanner()
        {
            var previous = banner;
            banner = null;
            loaded = visible = loadedSignal = failedSignal = false;
            loadedHeight = 0f;
            previous?.Destroy();
        }

        private void OnDestroy()
        {
            DestroyBanner();
            if (instance == this) instance = null;
        }
    }
}
