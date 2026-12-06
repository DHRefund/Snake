using System;
using System.Collections;
using SnakeApple.Infrastructure.Levels;
using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.Ads;
using SnakeApple.Presentation.Navigation;
using SnakeApple.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    public sealed class BootScreenController : MonoBehaviour
    {
        private ScreenNavigator navigator;
        private Text status;
        private Image progress;
        private Button retryButton;
        private RectTransform mainLogo;
        private RectTransform appleMascot;
        private Vector2 appleMascotBase;
        private CanvasGroup studioSplash;
        private Text versionText;
        private bool loading;
        private bool splashDone = true;
        private bool reducedMotion;
        private float progressValue;

        private const float SplashFade = 0.35f;
        private const float SplashHold = 0.9f;

        private void Awake()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
            navigator = GetComponent<ScreenNavigator>();
            status = UiLookup.Find<Text>(transform, "StatusText");
            progress = UiLookup.Find<Image>(transform, "ProgressFill");
            retryButton = UiLookup.Find<Button>(transform, "RetryButton");
            mainLogo = UiLookup.FindOptional<RectTransform>(transform, "MainLogo") 
                    ?? UiLookup.FindOptional<RectTransform>(transform, "WormLogo");
            appleMascot = UiLookup.FindOptional<RectTransform>(transform, "AppleMascot");
            if (appleMascot != null) appleMascotBase = appleMascot.anchoredPosition;
            studioSplash = UiLookup.FindOptional<CanvasGroup>(transform, "StudioSplash");
            versionText = UiLookup.FindOptional<Text>(transform, "VersionText");
            if (versionText != null) versionText.text = $"V{UnityEngine.Application.version}";
            reducedMotion = LocalProfileStore.ReducedMotion;
            retryButton.onClick.AddListener(BeginLoad);
            retryButton.gameObject.SetActive(false);
        }

        private void Start()
        {
            // Ask for ad consent (GDPR / US states) while the splash runs; AdMob starts once it is settled, and the
            // gameplay banner is then loaded hidden so it is ready before the first level.
            BannerService.EnsureStarted();
            InterstitialService.EnsureStarted();
            if (studioSplash != null)
            {
                splashDone = false;
                StartCoroutine(SplashRoutine());
            }

            BeginLoad();
        }

        // Studio branding: fade in, hold, fade out. Loading runs underneath and never waits longer than this.
        private IEnumerator SplashRoutine()
        {
            studioSplash.alpha = 0f;
            studioSplash.blocksRaycasts = true;
            yield return Fade(studioSplash, 0f, 1f, SplashFade);
            yield return new WaitForSecondsRealtime(SplashHold);
            yield return Fade(studioSplash, 1f, 0f, SplashFade);
            studioSplash.blocksRaycasts = false;
            studioSplash.gameObject.SetActive(false);
            splashDone = true;
            if (mainLogo != null) mainLogo.GetComponent<LogoFx>()?.Replay();
        }

        private static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
        {
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            group.alpha = to;
        }

        private void Update()
        {
            if (reducedMotion) return;
            if (mainLogo != null)
            {
                var scale = 1f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.02f;
                mainLogo.localScale = new Vector3(scale, scale, 1f);
            }

            if (appleMascot != null)
            {
                var yOffset = Mathf.Sin(Time.unscaledTime * 3.2f) * 7f;
                appleMascot.anchoredPosition = appleMascotBase + new Vector2(0f, yOffset);
            }
        }

        private void BeginLoad()
        {
            if (!loading) StartCoroutine(LoadRoutine());
        }

        private static readonly string[] RequiredModes = { "normal", "hard", "challenge" };

        private IEnumerator LoadRoutine()
        {
            loading = true;

            // Show the studio branding first; the Boot screen (logo + progress bar) appears only after it fades out.
            while (!splashDone) yield return null;
            retryButton.gameObject.SetActive(false);
            SetProgress(0.03f);

            // The real work is near-instant, so the bar is paced in uneven stages (quick start, a few
            // slow spots, a short stall near the end) to read like genuine loading. Total is about 3s.
            status.text = "Starting up...";
            yield return AnimateProgress(0.12f, 0.35f);

            // Stage 1: local profile and settings. A broken save must never block the game.
            status.text = "Loading your profile...";
            yield return AnimateProgress(0.30f, 0.55f);
            try
            {
                LoadProfile();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Snake Apple V2] Profile could not be read, using defaults: {exception.Message}");
                status.text = "Couldn't read your saved data. Using defaults.";
            }

            // Stage 2: level catalog. This one is required to play.
            status.text = "Loading level catalog...";
            yield return AnimateProgress(0.58f, 0.8f);
            try
            {
                LegacyLevelCatalogLoader.ClearCache();
                var catalog = LegacyLevelCatalogLoader.Load();
                foreach (var mode in RequiredModes)
                {
                    if (catalog.Count(mode) <= 0)
                    {
                        throw new InvalidOperationException($"The level catalog has no '{mode}' levels.");
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Snake Apple V2] Boot failed: {exception}");
                status.text = "Couldn't load the level catalog.";
                SetProgress(0f);
                retryButton.gameObject.SetActive(true);
                loading = false;
                yield break;
            }

            status.text = "Preparing the garden...";
            yield return AnimateProgress(0.72f, 0.4f);
            yield return new WaitForSecondsRealtime(0.15f); // small stall, like a real hitch

            status.text = "Polishing apples...";
            yield return AnimateProgress(0.93f, 0.6f);

            status.text = "Ready!";
            yield return AnimateProgress(1.0f, 0.25f);
            yield return new WaitForSecondsRealtime(0.3f);

            navigator.Load(ScreenNames.Home);
        }

        private static void LoadProfile()
        {
            // Touch each value once so bad data surfaces here instead of inside a later screen.
            _ = LocalProfileStore.Coins;
            _ = LocalProfileStore.SelectedSkinId; // also migrates an old index based skin save
            _ = LocalProfileStore.Music;
            _ = LocalProfileStore.Sfx;
            _ = LocalProfileStore.Haptics;
            _ = LocalProfileStore.ReducedMotion;
        }

        // The bar sprites are 3-sliced capsules, so progress is shown by resizing the fill rather than cropping it.
        private void SetProgress(float value)
        {
            progressValue = Mathf.Clamp01(value);
            if (progress.type == Image.Type.Filled)
            {
                progress.fillAmount = progressValue;
                return;
            }

            progress.enabled = progressValue > 0.01f;
            progress.rectTransform.anchorMax = new Vector2(progressValue, 1f);
        }

        private IEnumerator AnimateProgress(float target, float duration)
        {
            var start = progressValue;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                SetProgress(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            SetProgress(target);
        }
    }
}
