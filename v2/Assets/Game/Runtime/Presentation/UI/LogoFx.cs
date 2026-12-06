using SnakeApple.Infrastructure.Save;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.UI
{
    // Animated title logo, one image per letter. The letters drop in one after another, then every few seconds a
    // shine sweeps across them followed by a hop that runs through the word, while the sunburst behind turns and
    // sparkles twinkle. The scene is authored in the resting pose, which is also what reduced motion shows.
    // The hierarchy is built by UiSceneGenerator.
    public sealed class LogoFx : MonoBehaviour
    {
        [SerializeField] private RectTransform[] letters = new RectTransform[0];
        [SerializeField] private RectTransform[] shines = new RectTransform[0];
        [SerializeField] private RectTransform rays;
        [SerializeField] private RectTransform[] sparkles = new RectTransform[0];

        private const float DropStagger = 0.065f;
        private const float DropTime = 0.5f;
        private const float Cycle = 4.2f;
        private const float SweepTime = 0.85f;

        private Vector2[] rest;
        private float[] centreX;
        private float halfWidth;
        private float startTime;
        private bool reducedMotion;

        public void Configure(RectTransform[] letterRects, RectTransform[] shineRects, RectTransform rayRect,
            RectTransform[] sparkleRects)
        {
            letters = letterRects;
            shines = shineRects;
            rays = rayRect;
            sparkles = sparkleRects;
        }

        // Plays the letter drop again, for screens that cover the logo while it first appears.
        public void Replay()
        {
            startTime = Time.unscaledTime;
            if (!reducedMotion && rest != null) Animate(0f);
        }

        private void Awake()
        {
            reducedMotion = LocalProfileStore.ReducedMotion;
            rest = new Vector2[letters.Length];
            centreX = new float[letters.Length];
            for (var i = 0; i < letters.Length; i++)
            {
                rest[i] = letters[i].anchoredPosition;
                centreX[i] = rest[i].x;
                halfWidth = Mathf.Max(halfWidth, Mathf.Abs(centreX[i]) + letters[i].sizeDelta.x * 0.5f);
            }
        }

        private void OnEnable() => Replay();

        private void Update()
        {
            if (!reducedMotion) Animate(Time.unscaledTime - startTime);
        }

        private void Animate(float time)
        {
            var introEnd = letters.Length * DropStagger + DropTime;
            var idle = time - introEnd - 0.15f;
            var cycle = idle < 0f ? -1f : idle % Cycle;

            for (var i = 0; i < letters.Length; i++)
            {
                var letter = letters[i];
                var t = Mathf.Clamp01((time - i * DropStagger) / DropTime);
                var fall = 1f - EaseOutBack(t);
                var position = rest[i] + new Vector2(0f, fall * letter.sizeDelta.y * 0.9f);
                var scale = Vector3.one * (t <= 0f ? 0f : Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(t * 1.8f)));

                // Squash on landing.
                var land = (time - i * DropStagger - DropTime * 0.62f) / 0.28f;
                if (land > 0f && land < 1f)
                {
                    var squash = Mathf.Sin(land * Mathf.PI) * 0.13f;
                    scale = Vector3.Scale(scale, new Vector3(1f + squash, 1f - squash, 1f));
                }

                // Hop wave after the shine.
                var hop = (cycle - SweepTime - 0.1f - i * 0.055f) / 0.38f;
                if (hop > 0f && hop < 1f)
                {
                    var lift = Mathf.Sin(hop * Mathf.PI);
                    position.y += lift * letter.sizeDelta.y * 0.085f;
                    scale = Vector3.Scale(scale, new Vector3(1f - lift * 0.04f, 1f + lift * 0.08f, 1f));
                }

                letter.anchoredPosition = position;
                letter.localScale = scale;
            }

            // One diagonal streak travels across the whole word; each letter shows its own slice of it.
            var sweep = cycle >= 0f && cycle < SweepTime ? cycle / SweepTime : -1f;
            var streakX = Mathf.Lerp(-halfWidth * 1.35f, halfWidth * 1.35f, sweep);
            for (var i = 0; i < shines.Length && i < letters.Length; i++)
            {
                var visible = sweep >= 0f;
                if (shines[i].gameObject.activeSelf != visible) shines[i].gameObject.SetActive(visible);
                if (!visible) continue;
                // The lower line is offset so the streak stays slanted across both lines.
                shines[i].anchoredPosition = new Vector2(streakX + rest[i].y * 0.35f - centreX[i], 0f);
            }

            if (rays != null)
            {
                rays.localRotation = Quaternion.Euler(0f, 0f, -time * 9f);
                rays.localScale = Vector3.one * (Mathf.Clamp01(time / introEnd) * (1f + Mathf.Sin(time * 1.9f) * 0.04f));
            }

            for (var i = 0; i < sparkles.Length; i++)
            {
                var phase = Mathf.Repeat((time - introEnd) / 1.9f + i * 0.381966f, 1f);
                var twinkle = time < introEnd || phase > 0.5f ? 0f : Mathf.Sin(phase * 2f * Mathf.PI);
                sparkles[i].localScale = Vector3.one * twinkle;
                sparkles[i].localRotation = Quaternion.Euler(0f, 0f, phase * 140f);
            }
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.6f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}
