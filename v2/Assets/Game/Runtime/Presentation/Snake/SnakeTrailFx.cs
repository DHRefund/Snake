using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Snake
{
    // Skin trail effects (premium skins). "snow": a few snowflakes puff out of the cell the tail just left and drift
    // down while spinning and fading. Particles are plain UI Images under the snake overlay, behind the segments.
    public sealed class SnakeTrailFx : MonoBehaviour
    {
        public const string Snow = "snow";

        private static Sprite snowflake;

        private Vector2 velocity;
        private float spin;
        private float life;
        private float age;
        private float baseScale;
        private Image image;

        public static void SpawnMoveTrail(string effect, RectTransform parent, Vector2 tailCell, Vector2 headCell, float cellSize)
        {
            if (effect != Snow || parent == null || cellSize <= 0f) return;
            if (snowflake == null) snowflake = Resources.Load<Sprite>("Fx/snowflake");
            if (snowflake == null) return;

            var count = Random.Range(2, 4);
            for (var i = 0; i < count; i++)
            {
                var offset = new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.25f, 0.3f)) * cellSize;
                Spawn(parent, tailCell + offset, cellSize * Random.Range(0.22f, 0.34f),
                    new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(-0.45f, -0.15f)) * cellSize,
                    Random.Range(0.75f, 1.05f));
            }

            // One small glint at the head so the whole snake feels icy, not just its tail.
            if (Random.value < 0.6f)
            {
                var side = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.2f, 0.45f)) * cellSize;
                Spawn(parent, headCell + side, cellSize * 0.18f, new Vector2(0f, 0.12f) * cellSize, 0.55f);
            }
        }

        private static void Spawn(RectTransform parent, Vector2 position, float size, Vector2 velocity, float life)
        {
            var go = new GameObject("SnowFx", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.SetAsFirstSibling(); // behind the snake segments
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.localPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 60f));
            var image = go.GetComponent<Image>();
            image.sprite = snowflake;
            image.raycastTarget = false;
            var fx = go.AddComponent<SnakeTrailFx>();
            fx.image = image;
            fx.velocity = velocity;
            fx.spin = Random.Range(-140f, 140f);
            fx.life = life;
            fx.baseScale = 1f;
            rect.localScale = Vector3.zero;
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            var t = age / life;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            var dt = Time.unscaledDeltaTime;
            transform.localPosition += (Vector3)(velocity * dt);
            velocity *= Mathf.Pow(0.35f, dt); // eases out like a light flake
            transform.Rotate(0f, 0f, spin * dt);
            // Pop in quickly (back-out), then shrink a little while fading.
            var pop = t < 0.18f ? EaseOutBack(t / 0.18f) : Mathf.Lerp(1f, 0.75f, (t - 0.18f) / 0.82f);
            transform.localScale = Vector3.one * (baseScale * pop);
            var c = image.color;
            c.a = t < 0.55f ? 1f : 1f - (t - 0.55f) / 0.45f;
            image.color = c;
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
