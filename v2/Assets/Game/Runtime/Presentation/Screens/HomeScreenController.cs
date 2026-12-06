using System.Collections;
using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.Navigation;
using SnakeApple.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    public sealed class HomeScreenController : MonoBehaviour
    {
        private ScreenNavigator navigator;

        private void Awake()
        {
            navigator = GetComponent<ScreenNavigator>();
            AddChaseAnimation();
            var playButton = UiLookup.Find<Button>(transform, "PlayButton");
            playButton.onClick.AddListener(ContinueGame);
            // The PLAY label is baked into btn_home_play_v2, so no runtime text is drawn over it.
            UiLookup.Find<Button>(transform, "LevelsButton").onClick.AddListener(() => navigator.Load(ScreenNames.LevelSelect));
            UiLookup.Find<Button>(transform, "CosmeticsButton").onClick.AddListener(() => navigator.Load(ScreenNames.Cosmetics));
            UiLookup.Find<Button>(transform, "SettingsButton").onClick.AddListener(() => navigator.Load(ScreenNames.Settings));
            UiLookup.Find<Text>(transform, "CoinText").text = LocalProfileStore.Coins.ToString();
        }

        // Snake-eats-apple mini scene (V2 Spine head rig), drawn behind the buttons just above the background.
        private void AddChaseAnimation()
        {
            var holder = new GameObject("ChaseLayer", typeof(RectTransform));
            var parent = UiLookup.FindOptional<RectTransform>(transform, "MainLogo")?.parent ?? transform;
            holder.transform.SetParent(parent, false);
            var rect = (RectTransform)holder.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            rect.SetAsFirstSibling();
            holder.AddComponent<HomeSnakeEatsAnimation>();
        }

        // ---- Intro + idle animation (code driven, no extra assets) ----
        // Order: top bar slides down, logo drops in with a bounce, subtitle fades, PLAY pops with an
        // elastic overshoot, then LEVELS / SKINS / footer rise from below. After that the logo floats,
        // PLAY breathes and occasionally wiggles so the screen never feels frozen.
        private sealed class Item
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Vector2 BasePos;
            public Vector3 BaseScale;
        }

        private Item logo, subtitle, play, levels, skins, settings, coins, footer;
        private bool introDone;
        private bool reducedMotion;
        private float idleStart;

        private Item Grab(string name)
        {
            var rect = UiLookup.FindOptional<RectTransform>(transform, name);
            if (rect == null) return null;
            var group = rect.GetComponent<CanvasGroup>();
            if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
            return new Item { Rect = rect, Group = group, BasePos = rect.anchoredPosition, BaseScale = rect.localScale };
        }

        private void Start()
        {
            reducedMotion = LocalProfileStore.ReducedMotion;
            logo = Grab("MainLogo");
            subtitle = Grab("HeroSubtitle");
            play = Grab("PlayButton");
            levels = Grab("LevelsButton");
            skins = Grab("CosmeticsButton");
            settings = Grab("SettingsButton");
            coins = Grab("CoinPill");
            footer = Grab("FooterText");
            if (reducedMotion) { introDone = true; return; }
            StartCoroutine(IntroRoutine());
        }

        private IEnumerator IntroRoutine()
        {
            var all = new[] { logo, subtitle, play, levels, skins, settings, coins, footer };
            foreach (var item in all) if (item != null) item.Group.alpha = 0f;
            yield return null; // let layout settle so base positions are final
            if (logo != null) logo.Rect.GetComponent<LogoFx>()?.Replay();
            foreach (var item in all) if (item != null) { item.BasePos = item.Rect.anchoredPosition; }

            StartCoroutine(Enter(settings, new Vector2(0f, 160f), 0.45f, 0.0f, false));
            StartCoroutine(Enter(coins, new Vector2(0f, 160f), 0.45f, 0.08f, false));
            StartCoroutine(Enter(logo, Vector2.zero, 0.2f, 0.15f, false)); // LogoFx drops the letters itself
            StartCoroutine(Enter(subtitle, new Vector2(0f, -30f), 0.5f, 0.75f, false));
            StartCoroutine(Pop(play, 0.95f));
            StartCoroutine(Enter(levels, new Vector2(0f, -260f), 0.5f, 1.25f, true));
            StartCoroutine(Enter(skins, new Vector2(0f, -260f), 0.5f, 1.38f, true));
            StartCoroutine(Enter(footer, new Vector2(0f, -40f), 0.5f, 1.6f, false));

            yield return new WaitForSecondsRealtime(2.2f);
            introDone = true;
            idleStart = Time.unscaledTime;
        }

        // Slides from (base + offset) to base, fading in. 'bounce' adds a settle overshoot.
        private static IEnumerator Enter(Item item, Vector2 offset, float duration, float delay, bool bounce)
        {
            if (item == null) yield break;
            item.Rect.anchoredPosition = item.BasePos + offset;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = bounce ? EaseOutBack(t) : 1f - Mathf.Pow(1f - t, 3f);
                item.Rect.anchoredPosition = item.BasePos + offset * (1f - eased);
                item.Group.alpha = Mathf.Clamp01(t * 3f);
                yield return null;
            }
            item.Rect.anchoredPosition = item.BasePos;
            item.Group.alpha = 1f;
        }

        // Scale from 0 with an elastic overshoot.
        private static IEnumerator Pop(Item item, float delay)
        {
            if (item == null) yield break;
            item.Rect.localScale = Vector3.zero;
            yield return new WaitForSecondsRealtime(delay);
            item.Group.alpha = 1f;
            const float duration = 0.6f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                item.Rect.localScale = item.BaseScale * EaseOutElastic(t);
                yield return null;
            }
            item.Rect.localScale = item.BaseScale;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.9f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        private static float EaseOutElastic(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = 2f * Mathf.PI / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) UnityEngine.Application.Quit();
            if (!introDone || reducedMotion) return;

            var time = Time.unscaledTime - idleStart;
            if (logo != null)
            {
                logo.Rect.anchoredPosition = logo.BasePos + new Vector2(Mathf.Sin(time * 0.9f) * 6f, Mathf.Sin(time * 1.7f) * 10f);
                logo.Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.1f) * 1.2f);
            }

            if (play != null)
            {
                // Slow breathing, plus a quick wiggle every ~5 seconds to invite a tap.
                var breathe = 1f + Mathf.Sin(time * 2.4f) * 0.025f;
                play.Rect.localScale = play.BaseScale * breathe;
                var cycle = time % 5f;
                var wiggle = cycle > 4.2f ? Mathf.Sin((cycle - 4.2f) * 28f) * 3f * (1f - (cycle - 4.2f) / 0.8f) : 0f;
                play.Rect.localRotation = Quaternion.Euler(0f, 0f, wiggle);
            }

            // The two side buttons bob in opposite phase.
            if (levels != null) levels.Rect.anchoredPosition = levels.BasePos + new Vector2(0f, Mathf.Sin(time * 2f) * 4f);
            if (skins != null) skins.Rect.anchoredPosition = skins.BasePos + new Vector2(0f, Mathf.Sin(time * 2f + Mathf.PI) * 4f);
        }

        private static bool HasProgress()
        {
            return LevelProgressStore.SelectedMode != LevelProgressStore.NormalMode ||
                   LevelProgressStore.SelectedLevel > 1 ||
                   LevelProgressStore.IsCompleted(LevelProgressStore.NormalMode, 1);
        }

        private void ContinueGame()
        {
            var mode = LevelProgressStore.SelectedMode;
            var level = LevelProgressStore.SelectedLevel;
            if (!LevelProgressStore.IsModeUnlocked(mode) || !LevelProgressStore.IsUnlocked(mode, level))
            {
                LevelProgressStore.Select(LevelProgressStore.NormalMode, 1);
            }

            navigator.Load(ScreenNames.Gameplay);
        }
    }
}
