using SnakeApple.Infrastructure.Save;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Items
{
    // One laser beam: a glowing sliced bar from the gun muzzle to wherever it stops, with a pulsing core, light pulses
    // running along it and sparks at the impact point. The bar grows / shrinks smoothly when the length changes, like V1's
    // UpdateVisual (lastSizeX -> destinationSizeX).
    public sealed class LaserBeamView : MonoBehaviour
    {
        private const int Pulses = 3;
        private const int Sparks = 4;
        private const float GrowSpeed = 14f; // cells per second
        private static readonly Color BeamTint = new Color(1f, 1f, 1f, 1f);
        private static readonly Color SparkTint = new Color(1f, 0.62f, 0.3f, 1f);
        private static readonly Color PulseTint = new Color(1f, 0.92f, 0.85f, 1f);

        private RectTransform root;
        private RectTransform body;
        private Image bodyImage;
        private RectTransform tip;
        private Image tipImage;
        private RectTransform[] pulses;
        private Image[] pulseImages;
        private RectTransform[] sparks;
        private Image[] sparkImages;
        private float cell = 64f;
        private float seed;
        private float targetLength;   // in cells
        private float shownLength;    // in cells
        private bool sparksActive;
        private bool reducedMotion;

        public static LaserBeamView Create(RectTransform parent, Sprite bodySprite, float cellSize, int seedValue)
        {
            var node = new GameObject("LaserBeam", typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var view = node.AddComponent<LaserBeamView>();
            view.Build(bodySprite, cellSize, seedValue);
            return view;
        }

        private void Build(Sprite bodySprite, float cellSize, int seedValue)
        {
            cell = Mathf.Max(8f, cellSize);
            seed = (seedValue & 255) * 0.31f;
            reducedMotion = LocalProfileStore.ReducedMotion;
            root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            // Zero-sized and centred on its pivot: children anchor to the centre of this rect, so any size or pivot offset
            // here would slide the whole beam along its direction.
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;

            // The art has its right end at the pivot and runs leftwards; mirrored, it runs along +x from the muzzle.
            var bodyNode = new GameObject("Body", typeof(RectTransform), typeof(Image));
            bodyNode.transform.SetParent(transform, false);
            body = (RectTransform)bodyNode.transform;
            body.anchorMin = body.anchorMax = new Vector2(0.5f, 0.5f);
            body.pivot = new Vector2(1f, 0.5f);
            body.localScale = new Vector3(-1f, 1f, 1f);
            bodyImage = bodyNode.GetComponent<Image>();
            bodyImage.sprite = bodySprite;
            bodyImage.type = Image.Type.Sliced;
            bodyImage.preserveAspect = false;
            bodyImage.raycastTarget = false;
            bodyImage.color = BeamTint;
            // Caps keep their native proportions: the 191 px tall art is drawn one cell tall.
            var reference = bodyImage.canvas != null ? bodyImage.canvas.referencePixelsPerUnit : 100f;
            bodyImage.pixelsPerUnitMultiplier = Mathf.Max(0.01f, 191f * reference / (100f * cell));

            tip = MakeDot("Tip", out tipImage);
            tipImage.color = new Color(SparkTint.r, SparkTint.g, SparkTint.b, 0f);

            pulses = new RectTransform[Pulses];
            pulseImages = new Image[Pulses];
            for (var i = 0; i < Pulses; i++)
            {
                pulses[i] = MakeDot("Pulse" + i, out pulseImages[i]);
                pulseImages[i].color = new Color(PulseTint.r, PulseTint.g, PulseTint.b, 0f);
            }

            sparks = new RectTransform[Sparks];
            sparkImages = new Image[Sparks];
            for (var i = 0; i < Sparks; i++)
            {
                sparks[i] = MakeDot("Spark" + i, out sparkImages[i]);
                sparkImages[i].color = new Color(SparkTint.r, SparkTint.g, SparkTint.b, 0f);
            }
        }

        private RectTransform MakeDot(string objectName, out Image image)
        {
            var node = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(transform, false);
            image = node.GetComponent<Image>();
            image.sprite = VipFxSprites.SoftDot;
            image.raycastTarget = false;
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        // origin: the muzzle in the parent's local space; angle: emission direction in degrees; length: beam length in
        // cells; withSparks: the beam ends on something solid (a wall, rock or the snake).
        public void Place(Vector2 origin, float angle, float lengthInCells, bool withSparks, bool instant)
        {
            root.anchoredPosition = origin;
            root.localEulerAngles = new Vector3(0f, 0f, angle);
            targetLength = Mathf.Max(0f, lengthInCells);
            sparksActive = withSparks;
            if (instant) shownLength = targetLength;
        }

        private void Update()
        {
            shownLength = Mathf.MoveTowards(shownLength, targetLength, GrowSpeed * Time.unscaledDeltaTime);
            var t = Time.unscaledTime + seed;
            var length = shownLength * cell;
            var calm = reducedMotion;

            var thickness = cell * (calm ? 1f : 1f + 0.05f * Mathf.Sin(t * 22f) + 0.03f * Mathf.Sin(t * 9f));
            body.sizeDelta = new Vector2(Mathf.Max(0.001f, length), thickness);
            body.anchoredPosition = Vector2.zero; // pivot = the art's gun end, mirrored so the bar runs along +x
            bodyImage.color = new Color(1f, 1f, 1f, calm ? 1f : 0.9f + 0.1f * Mathf.Sin(t * 17f));

            // Light pulses sliding from the gun to the end of the beam.
            for (var i = 0; i < pulses.Length; i++)
            {
                if (calm || length < cell * 0.6f)
                {
                    pulseImages[i].color = new Color(PulseTint.r, PulseTint.g, PulseTint.b, 0f);
                    continue;
                }

                var u = Mathf.Repeat(t * 1.1f + i / (float)pulses.Length, 1f);
                pulses[i].anchoredPosition = new Vector2(u * length, 0f);
                var size = cell * 0.26f * (0.7f + 0.3f * Mathf.Sin(u * Mathf.PI));
                pulses[i].sizeDelta = new Vector2(size, size);
                pulseImages[i].color = new Color(PulseTint.r, PulseTint.g, PulseTint.b, Mathf.Sin(u * Mathf.PI) * 0.8f);
            }

            // Impact: a glowing tip and sparks flying off in the beam's half-plane.
            var showEnd = sparksActive && length > cell * 0.3f && Mathf.Abs(shownLength - targetLength) < 0.05f;
            tip.anchoredPosition = new Vector2(length, 0f);
            var tipSize = cell * (0.55f + (calm ? 0f : 0.12f * Mathf.Sin(t * 25f)));
            tip.sizeDelta = new Vector2(tipSize, tipSize);
            tipImage.color = new Color(SparkTint.r, SparkTint.g, SparkTint.b, showEnd ? 0.85f : 0f);

            for (var i = 0; i < sparks.Length; i++)
            {
                if (calm || !showEnd)
                {
                    sparkImages[i].color = new Color(SparkTint.r, SparkTint.g, SparkTint.b, 0f);
                    continue;
                }

                var period = 0.35f + i * 0.09f;
                var u = Mathf.Repeat(t / period + i * 0.37f, 1f);
                var cycle = Mathf.Floor(t / period + i * 0.37f);
                var spread = Mathf.Sin(cycle * 12.9898f + i * 78.233f) * 43758.5453f;
                spread -= Mathf.Floor(spread); // pseudo random 0..1 per cycle
                var angle = Mathf.Lerp(110f, 250f, spread) * Mathf.Deg2Rad; // back towards the gun, fanned out
                var distance = cell * 0.5f * u;
                sparks[i].anchoredPosition = new Vector2(length, 0f) + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                var size = cell * 0.13f * (1f - u * 0.6f);
                sparks[i].sizeDelta = new Vector2(size, size);
                sparkImages[i].color = new Color(SparkTint.r, SparkTint.g, SparkTint.b, 1f - u);
            }
        }
    }
}
