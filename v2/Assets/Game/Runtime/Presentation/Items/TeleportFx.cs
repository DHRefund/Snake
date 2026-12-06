using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Items
{
    // Look of one teleporter pair: both ends share a colour and a shape, so pairs can be told apart without colour.
    public static class TeleportStyle
    {
        public const int Blue = 0;
        public const int Green = 1;
        public const int Purple = 2;

        public static Color Tint(int style)
        {
            return style == Purple ? new Color(0.82f, 0.58f, 1f, 1f)
                : style == Green ? new Color(0.62f, 1f, 0.45f, 1f)
                : new Color(0.40f, 0.82f, 1f, 1f);
        }
    }

    // Procedural sprites for the pair badges (circle, triangle, diamond) and the exit arrows.
    public static class TeleportSprites
    {
        private const int Size = 64;
        private static readonly Sprite[] badges = new Sprite[3];
        private static Sprite arrow;

        public static Sprite Badge(int style)
        {
            var index = Mathf.Clamp(style, 0, badges.Length - 1);
            return badges[index] != null ? badges[index] : badges[index] = Build((x, y) => BadgePixel(index, x, y));
        }

        // A chevron pointing right with a dark outline, so it reads on both sky and blocks.
        public static Sprite Arrow => arrow != null ? arrow : arrow = Build(ArrowPixel);

        private static Color BadgePixel(int shape, float x, float y)
        {
            var disc = Coverage(Mathf.Sqrt(x * x + y * y) - 0.96f);
            float distance;
            if (shape == TeleportStyle.Green)
            {
                // Triangle pointing up.
                distance = Mathf.Max(-0.30f - y, (Mathf.Abs(x) * 0.866f + y * 0.5f) - 0.30f);
            }
            else if (shape == TeleportStyle.Purple)
            {
                distance = (Mathf.Abs(x) + Mathf.Abs(y) - 0.62f) * 0.707f;
            }
            else
            {
                distance = Mathf.Sqrt(x * x + y * y) - 0.42f;
            }

            var colour = Color.Lerp(new Color(0.10f, 0.12f, 0.18f), Color.white, Coverage(distance));
            colour.a = disc;
            return colour;
        }

        private static Color ArrowPixel(float x, float y)
        {
            // Distance to the two strokes of ">".
            var p = new Vector2(x, Mathf.Abs(y));
            var a = new Vector2(-0.30f, 0.55f);
            var b = new Vector2(0.30f, 0f);
            var t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            var distance = (p - (a + (b - a) * t)).magnitude;
            var colour = Color.Lerp(new Color(0.10f, 0.12f, 0.18f), Color.white, Coverage(distance - 0.17f));
            colour.a = Coverage(distance - 0.30f);
            return colour;
        }

        // 1 inside a shape (negative distance), 0 outside, with about a pixel of anti-aliasing.
        private static float Coverage(float signedDistance)
        {
            return Mathf.Clamp01(0.5f - signedDistance * Size * 0.5f);
        }

        private static Sprite Build(System.Func<float, float, Color> pixel)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color32[Size * Size];
            var half = Size * 0.5f;
            for (var y = 0; y < Size; y++)
            {
                for (var x = 0; x < Size; x++)
                {
                    pixels[y * Size + x] = pixel((x + 0.5f - half) / half, (y + 0.5f - half) / half);
                }
            }

            texture.SetPixels32(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }

    // Shown while the snake's head waits inside a pocket: the paired portal glows and faint arrows mark the cells the next
    // command can leave to.
    public sealed class TeleportExitHint : MonoBehaviour
    {
        private Image glow;
        private RectTransform[] arrows;
        private Vector2[] origins;
        private Vector2[] directions;
        private Color tint;
        private float cell;
        private float age;

        public static TeleportExitHint Create(RectTransform parent, Vector2 glowOrigin, Vector2[] arrowOrigins,
            Vector2[] arrowDirections, float cellSize, Color color)
        {
            var node = new GameObject("TeleportExitHint", typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;

            var hint = node.AddComponent<TeleportExitHint>();
            hint.cell = cellSize;
            hint.tint = color;
            hint.glow = Piece(rect, "Glow", VipFxSprites.SoftDot, glowOrigin, cellSize * 1.6f);
            hint.origins = arrowOrigins;
            hint.directions = arrowDirections;
            hint.arrows = new RectTransform[arrowOrigins.Length];
            for (var i = 0; i < arrowOrigins.Length; i++)
            {
                var image = Piece(rect, "Arrow", TeleportSprites.Arrow, arrowOrigins[i], cellSize * 0.42f);
                image.color = new Color(1f, 1f, 1f, 0.7f);
                hint.arrows[i] = image.rectTransform;
                hint.arrows[i].localEulerAngles =
                    new Vector3(0f, 0f, Mathf.Atan2(arrowDirections[i].y, arrowDirections[i].x) * Mathf.Rad2Deg);
            }

            hint.Apply();
            return hint;
        }

        private static Image Piece(RectTransform parent, string name, Sprite sprite, Vector2 origin, float size)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = origin;
            rect.sizeDelta = new Vector2(size, size);
            var image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            Apply();
        }

        private void Apply()
        {
            var still = SnakeApple.Infrastructure.Save.LocalProfileStore.ReducedMotion;
            var pulse = still ? 0.5f : 0.5f + 0.5f * Mathf.Sin(age * 5f);
            glow.color = new Color(tint.r, tint.g, tint.b, Mathf.Lerp(0.30f, 0.70f, pulse));
            var scale = Mathf.Lerp(0.9f, 1.1f, pulse);
            glow.rectTransform.localScale = new Vector3(scale, scale, 1f);
            for (var i = 0; i < arrows.Length; i++)
            {
                arrows[i].anchoredPosition = origins[i] + directions[i] * ((pulse - 0.5f) * 0.12f * cell);
            }
        }
    }
}
