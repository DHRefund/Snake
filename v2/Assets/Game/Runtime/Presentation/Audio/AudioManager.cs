using System.Collections.Generic;
using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.Cosmetics;
using SnakeApple.Presentation.Navigation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Audio
{
    /// <summary>
    /// Presentation-only audio. Reads Sfx/Music toggles from LocalProfileStore at play time,
    /// so Settings changes apply immediately without touching gameplay state.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const int VoiceCount = 10;
        private const string BankPath = "Audio/SoundBank";

        private static AudioManager instance;

        private readonly Dictionary<SfxCue, SoundBank.Entry> entries = new Dictionary<SfxCue, SoundBank.Entry>();
        private readonly Dictionary<SfxCue, float> lastPlayed = new Dictionary<SfxCue, float>();
        private readonly HashSet<int> hookedWidgets = new HashSet<int>();
        private AudioSource[] voices;
        private AudioSource musicSource;      // currently audible track
        private AudioSource musicFadeSource;   // incoming track during a crossfade
        private AudioClip desiredMusic;
        private float fadeElapsed = -1f;
        private const float MusicFade = 0.8f;
        private SoundBank bank;
        private int nextVoice;

        public static void Play(SfxCue cue)
        {
            if (instance != null) instance.PlayInternal(cue);
        }

        /// <summary>Hooks click sounds onto buttons/toggles created after scene load.</summary>
        public static void RescanWidgets()
        {
            if (instance != null) instance.HookWidgets();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            // Unity plays nothing without an AudioListener and the UI-only scenes have none.
            if (GetComponent<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

            bank = Resources.Load<SoundBank>(BankPath);
            if (bank == null)
            {
                Debug.LogWarning($"AudioManager: missing Resources/{BankPath}. Audio disabled.");
                return;
            }

            foreach (var entry in bank.Entries)
            {
                if (entry.clip != null) entries[entry.cue] = entry;
            }

            voices = new AudioSource[VoiceCount];
            for (var i = 0; i < VoiceCount; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicFadeSource = gameObject.AddComponent<AudioSource>();
            musicFadeSource.playOnAwake = false;
            musicFadeSource.loop = true;
            desiredMusic = ResolveMusic(SceneManager.GetActiveScene().name);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }

        private void Update()
        {
            if (bank == null || musicSource == null) return;
            var want = LocalProfileStore.Music;
            var volume = bank.MusicVolume;

            if (!want)
            {
                if (musicSource.isPlaying) musicSource.Pause();
                if (musicFadeSource.isPlaying) musicFadeSource.Pause();
                return;
            }

            // Start a crossfade when the wanted track differs from the audible one.
            if (desiredMusic != null && fadeElapsed < 0f && musicSource.clip != desiredMusic)
            {
                if (musicSource.clip == null)
                {
                    musicSource.clip = desiredMusic;
                    musicSource.volume = volume;
                    musicSource.Play();
                }
                else
                {
                    musicFadeSource.clip = desiredMusic;
                    musicFadeSource.volume = 0f;
                    musicFadeSource.Play();
                    fadeElapsed = 0f;
                }
            }

            if (fadeElapsed >= 0f)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(fadeElapsed / MusicFade);
                musicSource.volume = volume * (1f - t);
                musicFadeSource.volume = volume * t;
                if (t >= 1f)
                {
                    musicSource.Stop();
                    (musicSource, musicFadeSource) = (musicFadeSource, musicSource);
                    musicFadeSource.clip = null;
                    fadeElapsed = -1f;
                }
                return;
            }

            if (musicSource.clip != null)
            {
                musicSource.volume = volume;
                if (!musicSource.isPlaying) musicSource.UnPause();
                if (!musicSource.isPlaying) musicSource.Play();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            HookWidgets();
            desiredMusic = ResolveMusic(scene.name);
        }

        // Menu screens share one track so it keeps playing across them; in gameplay the selected backdrop brings its own.
        private AudioClip ResolveMusic(string sceneName)
        {
            if (bank == null) return null;
            if (sceneName != ScreenNames.Gameplay) return bank.MenuMusic;

            var themes = ThemeCatalog.Load();
            var selected = LocalProfileStore.SelectedBackground;
            var background = themes != null && LocalProfileStore.IsBackgroundUnlocked(selected)
                ? themes.FindBackground(selected)
                : themes != null ? themes.FindBackground(0) : null;
            return background != null && background.music != null ? background.music : bank.GameplayMusic;
        }

        private void HookWidgets()
        {
            foreach (var button in FindObjectsOfType<Button>(true))
            {
                if (!hookedWidgets.Add(button.GetInstanceID())) continue;
                var buttonName = button.name;
                // D-pad buttons already produce Move/Blocked cues.
                if (buttonName.StartsWith("Move")) continue;
                var cue = buttonName.Contains("Back") || buttonName.Contains("Stay") || buttonName.Contains("Resume")
                    ? SfxCue.UiBack
                    : SfxCue.UiClick;
                button.onClick.AddListener(() => Play(cue));
            }

            foreach (var toggle in FindObjectsOfType<Toggle>(true))
            {
                if (!hookedWidgets.Add(toggle.GetInstanceID())) continue;
                toggle.onValueChanged.AddListener(_ => Play(SfxCue.UiClick));
            }
        }

        private void PlayInternal(SfxCue cue)
        {
            if (voices == null || !LocalProfileStore.Sfx) return;
            if (!entries.TryGetValue(cue, out var entry)) return;

            var now = Time.unscaledTime;
            if (entry.cooldown > 0f && lastPlayed.TryGetValue(cue, out var last) && now - last < entry.cooldown) return;
            lastPlayed[cue] = now;

            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.pitch = 1f + Random.Range(-entry.pitchJitter, entry.pitchJitter);
            voice.PlayOneShot(entry.clip, entry.volume <= 0f ? 1f : entry.volume);
        }
    }
}
