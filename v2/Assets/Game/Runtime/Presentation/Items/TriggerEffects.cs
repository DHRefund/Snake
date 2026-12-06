using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Items
{
    // A thin glowing ring that expands and fades. Used when a pressure button is pressed.
    public sealed class RingPulse : MonoBehaviour
    {
        private Image image;
        private RectTransform rect;
        private Color color;
        private float cell;
        private float duration;
        private float from;
        private float to;
        private float age;

        public static void Spawn(RectTransform parent, Vector2 origin, float cellSize, Color color,
            float duration = 0.45f, float from = 0.4f, float to = 1.7f)
        {
            if (parent == null || SnakeApple.Infrastructure.Save.LocalProfileStore.ReducedMotion) return;
            var node = new GameObject("RingPulse", typeof(RectTransform), typeof(Image));
            node.transform.SetParent(parent, false);
            var pulse = node.AddComponent<RingPulse>();
            pulse.image = node.GetComponent<Image>();
            pulse.image.sprite = VipFxSprites.Ring;
            pulse.image.raycastTarget = false;
            pulse.rect = (RectTransform)node.transform;
            pulse.rect.anchorMin = pulse.rect.anchorMax = pulse.rect.pivot = new Vector2(0.5f, 0.5f);
            pulse.rect.anchoredPosition = origin;
            pulse.color = color;
            pulse.cell = cellSize;
            pulse.duration = duration;
            pulse.from = from;
            pulse.to = to;
            pulse.Apply(0f);
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            var k = Mathf.Clamp01(age / duration);
            Apply(k);
            if (k >= 1f) Destroy(gameObject);
        }

        private void Apply(float k)
        {
            var ease = 1f - (1f - k) * (1f - k);
            var size = cell * Mathf.Lerp(from, to, ease);
            rect.sizeDelta = new Vector2(size, size);
            image.color = new Color(color.r, color.g, color.b, color.a * Mathf.Pow(1f - k, 1.3f));
        }
    }

    // A small glowing orb that flies from one cell to another along a gentle arc, trailing a few fading dots. It shows which
    // button opened which door.
    public sealed class LinkSpark : MonoBehaviour
    {
        private const int Dots = 5;

        private RectTransform[] rects;
        private Image[] images;
        private Vector2 from;
        private Vector2 to;
        private Color color;
        private float cell;
        private float duration;
        private float age;

        public static void Spawn(RectTransform parent, Vector2 from, Vector2 to, float cellSize, Color color, float duration)
        {
            if (parent == null || SnakeApple.Infrastructure.Save.LocalProfileStore.ReducedMotion) return;
            var node = new GameObject("LinkSpark", typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var rootRect = (RectTransform)node.transform;
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            var spark = node.AddComponent<LinkSpark>();
            spark.from = from;
            spark.to = to;
            spark.color = color;
            spark.cell = cellSize;
            spark.duration = Mathf.Max(0.05f, duration);
            spark.rects = new RectTransform[Dots];
            spark.images = new Image[Dots];
            for (var i = 0; i < Dots; i++)
            {
                var dot = new GameObject("Dot" + i, typeof(RectTransform), typeof(Image));
                dot.transform.SetParent(node.transform, false);
                var image = dot.GetComponent<Image>();
                image.sprite = VipFxSprites.SoftDot;
                image.raycastTarget = false;
                var rect = (RectTransform)dot.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                spark.rects[i] = rect;
                spark.images[i] = image;
            }

            spark.Apply(0f);
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            var k = Mathf.Clamp01(age / duration);
            Apply(k);
            if (k >= 1f) Destroy(gameObject);
        }

        private void Apply(float k)
        {
            var direction = to - from;
            var normal = direction.sqrMagnitude > 0.0001f ? new Vector2(-direction.y, direction.x).normalized : Vector2.up;
            for (var i = 0; i < Dots; i++)
            {
                // Dot 0 is the head; the rest trail behind it.
                var local = Mathf.Clamp01(k - i * 0.055f);
                var ease = local * local * (3f - 2f * local);
                var arc = Mathf.Sin(local * Mathf.PI) * 0.35f * cell;
                rects[i].anchoredPosition = Vector2.Lerp(from, to, ease) + normal * arc;
                var size = cell * Mathf.Lerp(0.34f, 0.12f, i / (Dots - 1f));
                rects[i].sizeDelta = new Vector2(size, size);
                var visible = k > i * 0.055f && k < 1f ? 1f : 0f;
                var fade = Mathf.Lerp(1f, 0.25f, i / (Dots - 1f));
                images[i].color = new Color(color.r, color.g, color.b, fade * visible);
            }
        }
    }
}
