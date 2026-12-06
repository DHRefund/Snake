using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace SnakeApple.Presentation.Ads
{
    // The one entry point to the ads SDK. On every launch it asks Google's User Messaging Platform (UMP) whether
    // consent is needed (GDPR in the EEA / UK, US state privacy laws), shows Google's consent form when it is, and
    // only then initializes AdMob, once. Ad placements call EnsureStarted() and must not request an ad before
    // IsSdkReady. SDK callbacks can arrive off the main thread, so they only set flags that Update handles.
    // The editor and other platforms have no real ads: nothing is started there.
    public sealed class AdsService : MonoBehaviour
    {
        private static AdsService instance;
        private static volatile bool sdkReady;

        private volatile bool infoUpdated;
        private volatile bool consentFormDone;
        private volatile bool privacyFormDone;
        private volatile string infoError;
        private volatile string formError;
        private bool initializeStarted;
        private Action onPrivacyFormClosed;

        public static bool IsSdkReady => sdkReady;

        // True once UMP has answered that no consent law applies to this player. Analytics only collects then.
        // Relies on the GDPR / US-state messages being set up in AdMob.
        public static bool ConsentNotRequired { get; private set; }

        // True when the player must be offered a way to change their consent (Settings shows the button then).
        public static bool PrivacyOptionsRequired { get; private set; }

        public static event Action PrivacyOptionsChanged;

        public static void EnsureStarted()
        {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (instance != null) return;
            var host = new GameObject("AdsService");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<AdsService>();
#endif
        }

        // Opens Google's privacy options form (only meaningful while PrivacyOptionsRequired).
        public static void ShowPrivacyOptions(Action closed = null)
        {
            if (instance == null)
            {
                closed?.Invoke();
                return;
            }

            instance.onPrivacyFormClosed = closed;
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                instance.formError = error?.Message;
                instance.privacyFormDone = true;
            });
        }

        private void Start()
        {
            // Consent given in an earlier session still holds: start the SDK at once so the first ads are not delayed.
            TryInitialize();
            ConsentInformation.Update(new ConsentRequestParameters(), error =>
            {
                infoError = error?.Message;
                infoUpdated = true;
            });
        }

        private void Update()
        {
            if (infoUpdated)
            {
                infoUpdated = false;
                if (infoError != null)
                {
                    // Offline or misconfigured: the consent saved last time (if any) still decides.
                    Debug.LogWarning($"[Ads] Consent info update failed: {infoError}");
                    RefreshPrivacyOptions();
                    TryInitialize();
                }
                else
                {
                    ConsentForm.LoadAndShowConsentFormIfRequired(error =>
                    {
                        formError = error?.Message;
                        consentFormDone = true;
                    });
                }
            }

            if (consentFormDone)
            {
                consentFormDone = false;
                if (formError != null) Debug.LogWarning($"[Ads] Consent form failed: {formError}");
                RefreshPrivacyOptions();
                TryInitialize();
            }

            if (privacyFormDone)
            {
                privacyFormDone = false;
                if (formError != null) Debug.LogWarning($"[Ads] Privacy options form failed: {formError}");
                RefreshPrivacyOptions();
                TryInitialize();
                var callback = onPrivacyFormClosed;
                onPrivacyFormClosed = null;
                callback?.Invoke();
            }
        }

        private void TryInitialize()
        {
            if (initializeStarted || !ConsentInformation.CanRequestAds()) return;
            initializeStarted = true;
            MobileAds.Initialize(_ => sdkReady = true);
        }

        private static void RefreshPrivacyOptions()
        {
            ConsentNotRequired = ConsentInformation.ConsentStatus == ConsentStatus.NotRequired;
            var required = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
            if (required == PrivacyOptionsRequired) return;
            PrivacyOptionsRequired = required;
            PrivacyOptionsChanged?.Invoke();
        }
    }
}
