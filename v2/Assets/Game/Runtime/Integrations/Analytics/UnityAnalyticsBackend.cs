using System;
using System.Collections;
using System.Collections.Generic;
using SnakeApple.Infrastructure.Analytics;
using SnakeApple.Presentation.Ads;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UnityConsent;

[assembly: AlwaysLinkAssembly]

namespace SnakeApple.Integrations
{
    // Sends GameAnalytics events to Unity Analytics. Needs the project linked to Unity Cloud (Project Settings >
    // Services). Collects only on devices where UMP reports that no consent is required; elsewhere (EEA, UK, ...)
    // nothing is sent, because the game has no analytics consent prompt of its own. Never sends from the editor.
    [Preserve]
    internal sealed class UnityAnalyticsBackend : MonoBehaviour, IAnalyticsSink
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (string.IsNullOrEmpty(UnityEngine.Application.cloudProjectId)) return;
            var host = new GameObject("UnityAnalyticsBackend");
            DontDestroyOnLoad(host);
            host.AddComponent<UnityAnalyticsBackend>();
#endif
        }

        private IEnumerator Start()
        {
            while (!AdsService.ConsentNotRequired) yield return new WaitForSecondsRealtime(1f);
            Begin();
        }

        private async void Begin()
        {
            try
            {
                await UnityServices.InitializeAsync();
                var consent = EndUserConsent.GetConsentState();
                consent.AnalyticsIntent = ConsentStatus.Granted;
                EndUserConsent.SetConsentState(consent);
                GameAnalytics.Sink = this;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Analytics] Unavailable: {exception.Message}");
            }
        }

        public void Record(string name, IReadOnlyDictionary<string, object> parameters)
        {
            var record = new CustomEvent(name);
            foreach (var pair in parameters) record.Add(pair.Key, pair.Value);
            AnalyticsService.Instance.RecordEvent(record);
        }
    }
}
