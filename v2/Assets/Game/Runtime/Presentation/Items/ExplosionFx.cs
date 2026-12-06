using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Items
{
    // A bomb going off: a white-hot flash, an orange fireball, an expanding shockwave ring, sparks flying outwards (with a
    // little gravity) and a few smoke puffs drifting up. Self-destroying; built from the shared soft dot / ring sprites.
    public sealed class ExplosionFx : MonoBehaviour
    {
        private const float Life = 0.75f;
        private const int SparkCount = 16;
        private const int SmokeCount = 6;

        private RectTransform flash;
        private Image flashImage;
        private RectTransform fire;
        private Image fireImage;
        private RectTransform ring;
        private Image ringImage;
        private RectTransform[] sparks;
        private Image[] sparkImages;
        private Vector2[] sparkVelocity;
        private RectTransform[] smoke;
        private Image[] smokeImages;
        private Vector2[] smokeDrift;
        private Vector2 origin;
        private float cell;
        private float age;

        // origin is in the parent's local space.
        public static void Spawn(RectTransform parent, Vector2 origin, float cellSize, int seed)
        {
            if (parent == null) return;
            var node = new GameObject("Explosion", typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var rootRect = (RectTransform)node.transform;
            rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.sizeDelta = Vector2.zero;
            var fx = node.AddComponent<ExplosionFx>();
            fx.Build(origin, cellSize, seed);
        }

        private void Build(Vector2 spawnOrigin, float cellSize, int seed)
        {
            origin = spawnOrigin;
            cell = cellSize;
            ring = Make("Ring", VipFxSprites.Ring, out ringImage);
            smoke = new RectTransform[SmokeCount];
            smokeImages = new Image[SmokeCount];
            smokeDrift = new Vector2[SmokeCount];
            for (var i = 0; i < SmokeCount; i++)
            {
                smoke[i] = Make("Smoke" + i, VipFxSprites.SoftDot, out smokeImages[i]);
                var a = Rand(seed, i, 1) * Mathf.PI * 2f;
                smokeDrift[i] = new Vector2(Mathf.Cos(a) * 0.45f, 0.15f + Rand(seed, i, 2) * 0.35f) * cell;
            }

            fire = Make("Fire", VipFxSprites.SoftDot, out fireImage);
            flash = Make("Flash", VipFxSprites.SoftDot, out flashImage);
            sparks = new RectTransform[SparkCount];
            sparkImages = new Image[SparkCount];
            sparkVelocity = new Vector2[SparkCount];
            for (var i = 0; i < SparkCount; i++)
            {
                sparks[i] = Make("Spark" + i, VipFxSprites.SoftDot, out sparkImages[i]);
                var angle = (i / (float)SparkCount + Rand(seed, i, 3) * 0.06f) * Mathf.PI * 2f;
                var speed = (0.9f + Rand(seed, i, 4) * 1.6f) * cell;
                sparkVelocity[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            }

            Apply(0f);
        }

        private RectTransform Make(string objectName, Sprite sprite, out Image image)
        {
            var node = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(transform, false);
            image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private static float Rand(int seed, int index, int salt)
        {
            var v = Mathf.Sin(seed * 12.9898f + index * 78.233f + salt * 37.719f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            var k = Mathf.Clamp01(age / Life);
            Apply(k);
            if (k >= 1f) Destroy(gameObject);
        }

        private void Apply(float k)
        {
            var easeOut = 1f - (1f - k) * (1f - k);

            // White-hot flash, over almost immediately.
            var flashK = Mathf.Clamp01(k / 0.35f);
            SetBlob(flash, flashImage, origin, cell * Mathf.Lerp(0.8f, 4.4f, 1f - (1f - flashK) * (1f - flashK)),
                new Color(1f, 0.96f, 0.78f, Mathf.Pow(1f - flashK, 1.6f)));

            // Orange fireball.
            var fireK = Mathf.Clamp01(k / 0.7f);
            SetBlob(fire, fireImage, origin, cell * Mathf.Lerp(0.6f, 2.7f, 1f - (1f - fireK) * (1f - fireK)),
                new Color(1f, 0.5f + 0.2f * (1f - fireK), 0.08f, 0.95f * (1f - fireK)));

            // Shockwave ring.
            var ringSize = cell * Mathf.Lerp(0.6f, 3.6f, easeOut);
            ring.anchoredPosition = origin;
            ring.sizeDelta = new Vector2(ringSize, ringSize);
            ringImage.color = new Color(1f, 0.82f, 0.5f, Mathf.Pow(1f - k, 1.2f) * 0.9f);

            // Sparks: outward with a bit of gravity.
            for (var i = 0; i < sparks.Length; i++)
            {
                var travel = easeOut * 0.7f;
                var position = origin + sparkVelocity[i] * travel + new Vector2(0f, -1.4f * cell * k * k);
                var size = cell * 0.16f * (1f - k * 0.7f);
                SetBlob(sparks[i], sparkImages[i], position, size,
                    new Color(1f, Mathf.Lerp(0.95f, 0.4f, k), Mathf.Lerp(0.5f, 0.1f, k), 1f - k));
            }

            // Smoke: grows and drifts up, fading in and out.
            for (var i = 0; i < smoke.Length; i++)
            {
                var position = origin + smokeDrift[i] * easeOut;
                var size = cell * Mathf.Lerp(0.5f, 1.5f, easeOut);
                SetBlob(smoke[i], smokeImages[i], position, size,
                    new Color(0.22f, 0.2f, 0.2f, Mathf.Sin(Mathf.Clamp01((k - 0.1f) / 0.9f) * Mathf.PI) * 0.45f));
            }
        }

        private static void SetBlob(RectTransform rect, Image image, Vector2 position, float size, Color color)
        {
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
            image.color = color;
        }
    }
}
