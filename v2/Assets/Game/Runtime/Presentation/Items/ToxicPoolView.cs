using SnakeApple.Infrastructure.Save;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Items
{
    // A pool of toxic slime covering a horizontal run of acid cells. The 1024 x 345 art (a green body with a wavy top edge) is
    // stretched over the whole run. A second, mirrored copy drifts over it so the surface ripples, a green glow pulses behind
    // it, and bubbles rise and pop inside. With "Reduced motion" only the still body is drawn.
    public sealed class ToxicPoolView : MonoBehaviour
    {
        private const int BubblesPerCell = 3;
        private static readonly Color GlowTint = new Color(0.62f, 1f, 0.2f, 1f);
        private static readonly Color BubbleTint = new Color(0.86f, 1f, 0.66f, 1f);

        private RectTransform root;
        private RectTransform glow;
        private Image glowImage;
        private RectTransform body;
        private RectTransform wave;
        private Image waveImage;
        private RectTransform[] bubbles;
        private Image[] bubbleImages;
        private float[] bubbleLane;   // 0..1 across the pool
        private float[] bubblePeriod;
        private float[] bubbleSize;
        private float cell = 64f;
        private int widthInCells = 1;
        private float seed;
        private bool reducedMotion;

        public static ToxicPoolView Create(RectTransform parent, Sprite sprite, int seedValue)
        {
            var node = new GameObject("ToxicPool", typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var view = node.AddComponent<ToxicPoolView>();
            view.Build(sprite, seedValue);
            return view;
        }

        private void Build(Sprite sprite, int seedValue)
        {
            seed = (seedValue & 255) * 0.43f;
            reducedMotion = LocalProfileStore.ReducedMotion;
            root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);

            glow = MakeImage("Glow", VipFxSprites.SoftDot, out glowImage);
            glowImage.color = new Color(GlowTint.r, GlowTint.g, GlowTint.b, 0f);
            body = MakeImage("Body", sprite, out var bodyImage);
            bodyImage.preserveAspect = false;
            wave = MakeImage("Wave", sprite, out waveImage);
            waveImage.preserveAspect = false;
            waveImage.color = new Color(1f, 1f, 1f, 0.5f);
            wave.localScale = new Vector3(-1f, 1f, 1f); // mirrored, so its crests sit between the body's
        }

        private RectTransform MakeImage(string objectName, Sprite sprite, out Image image)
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

        // center: the middle of the whole run in the parent's local space.
        public void Place(Vector2 center, float cellSize, int cellsWide)
        {
            root.anchoredPosition = center;
            root.sizeDelta = Vector2.zero;
            if (Mathf.Approximately(cell, cellSize) && widthInCells == cellsWide && bubbles != null) return;
            cell = Mathf.Max(8f, cellSize);
            widthInCells = Mathf.Max(1, cellsWide);

            if (bubbles != null)
            {
                for (var i = 0; i < bubbles.Length; i++) Destroy(bubbles[i].gameObject);
            }

            var count = widthInCells * BubblesPerCell;
            bubbles = new RectTransform[count];
            bubbleImages = new Image[count];
            bubbleLane = new float[count];
            bubblePeriod = new float[count];
            bubbleSize = new float[count];
            for (var i = 0; i < count; i++)
            {
                bubbles[i] = MakeImage("Bubble" + i, VipFxSprites.Ring, out bubbleImages[i]);
                bubbleImages[i].color = new Color(BubbleTint.r, BubbleTint.g, BubbleTint.b, 0f);
                bubbleLane[i] = Hash(i, 1);
                bubblePeriod[i] = 1.7f + Hash(i, 2) * 1.6f;
                bubbleSize[i] = 0.10f + Hash(i, 3) * 0.10f;
            }
        }

        private float Hash(int index, int salt)
        {
            var v = Mathf.Sin(seed * 12.9898f + index * 78.233f + salt * 37.719f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private void Update()
        {
            if (bubbles == null) return;
            var width = widthInCells * cell;
            var t = Time.unscaledTime + seed;
            var calm = reducedMotion;

            glow.sizeDelta = new Vector2(width + 0.8f * cell, 1.9f * cell);
            glow.anchoredPosition = new Vector2(0f, 0.25f * cell);
            glowImage.color = new Color(GlowTint.r, GlowTint.g, GlowTint.b, calm ? 0.12f : 0.14f + 0.07f * Mathf.Sin(t * 1.6f));

            body.sizeDelta = new Vector2(width, cell);
            body.anchoredPosition = Vector2.zero;

            wave.sizeDelta = new Vector2(width * 1.04f, cell);
            wave.anchoredPosition = calm
                ? Vector2.zero
                : new Vector2(Mathf.Sin(t * 0.9f) * 0.07f * cell, -0.025f * cell + Mathf.Sin(t * 1.7f) * 0.018f * cell);

            for (var i = 0; i < bubbles.Length; i++)
            {
                if (calm)
                {
                    bubbleImages[i].color = new Color(BubbleTint.r, BubbleTint.g, BubbleTint.b, 0f);
                    continue;
                }

                var u = Mathf.Repeat(t / bubblePeriod[i] + Hash(i, 4), 1f);
                var x = (bubbleLane[i] - 0.5f) * (width - 0.3f * cell) + Mathf.Sin(u * 9f + i) * 0.03f * cell;
                var y = Mathf.Lerp(-0.38f, 0.30f, u) * cell;
                var pop = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.82f) / 0.18f)); // 0 -> 1 over the last stretch
                var size = bubbleSize[i] * cell * (0.6f + 0.5f * u + 0.9f * pop);
                bubbles[i].anchoredPosition = new Vector2(x, y);
                bubbles[i].sizeDelta = new Vector2(size, size);
                var alpha = Mathf.Sin(Mathf.Clamp01(u / 0.2f) * Mathf.PI * 0.5f) * (1f - pop) * 0.75f;
                bubbleImages[i].color = new Color(BubbleTint.r, BubbleTint.g, BubbleTint.b, alpha);
            }
        }
    }
}
