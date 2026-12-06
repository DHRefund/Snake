using SnakeApple.Infrastructure.Save;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Items
{
    // One apple on the board. It lives in the item overlay (above walls, below the snake) so wall tiles that
    // spill into the neighbouring cell never cover it. Handles placement, idle motion, spawn and eat effects.
    // Apples resting on a wall get a contact shadow and stay still; floating apples bob and cast no shadow.
    public sealed class BoardAppleView : MonoBehaviour
    {
        private enum Phase
        {
            Idle,
            Appearing,
            Eating
        }

        // Layout constants, all in cell-size units measured from the cell centre.
        private const float BodyFrame = 0.92f;          // sprite frame size (art fills ~94% of the frame)
        private const float GroundedBase = -0.34f;      // frame bottom: on the 25% top face of the wall below, lifted like other items
        private const float FloatingBase = -0.40f;      // frame centred in the cell, lifted slightly
        private const float RightBlockedShift = -0.06f; // keep clear of the left face of a wall on the right
        private const float BobAmplitude = 0.03f;
        private const float AppearDuration = 0.28f;
        private const float EatDuration = 0.30f;
        private const int ParticleCount = 6;
        private const int RiserCount = 6;
        private const float ShineCycle = 3.2f;
        private const float RingCycle = 2.6f;

        private static readonly Color NormalBurst = new Color(1f, 0.45f, 0.35f, 1f);
        private static readonly Color VipBurst = new Color(1f, 0.86f, 0.32f, 1f);
        private static readonly Color VipRays = new Color(1f, 0.80f, 0.25f, 1f);
        private static readonly Color VipHalo = new Color(1f, 0.62f, 0.10f, 1f);
        private static readonly Color VipStar = new Color(1f, 0.97f, 0.78f, 1f);

        private RectTransform root;
        private RectTransform body;
        private Image bodyImage;
        private RectTransform shadow;
        private Image shadowImage;
        private RectTransform glow;
        private Image glowImage;
        private RectTransform[] sparkles;
        private Image[] sparkleImages;
        private RectTransform[] particles;
        private Image[] particleImages;
        private Sprite sparkleSprite;

        // VIP only: light rays, expanding rings, a shine sweep clipped to the apple, rising stars and an eat flash.
        private RectTransform rays;
        private Image raysImage;
        private RectTransform[] rings;
        private Image[] ringImages;
        private RectTransform shine;
        private Image shineImage;
        private RectTransform[] risers;
        private Image[] riserImages;
        private RectTransform flash;
        private Image flashImage;
        private bool vip;
        private bool grounded;
        private bool reducedMotion;
        private float cell = 64f;
        private float phaseOffset;
        private float phaseTime;
        private Phase phase = Phase.Idle;

        public static BoardAppleView Create(Transform parent, int seed, Sprite apple, bool isVip, GameplayItemSkin skin)
        {
            var node = new GameObject(isVip ? "VipApple" : "Apple", typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var view = node.AddComponent<BoardAppleView>();
            view.Build(seed, apple, isVip, skin);
            return view;
        }

        private void Build(int seed, Sprite apple, bool isVip, GameplayItemSkin skin)
        {
            vip = isVip;
            phaseOffset = (seed & 255) * 0.0245f;
            reducedMotion = LocalProfileStore.ReducedMotion;
            sparkleSprite = skin != null ? skin.Sparkle : null;

            root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);

            shadow = MakeImage("Shadow", skin != null ? skin.AppleShadow : null, new Vector2(0.5f, 0.5f), out shadowImage);
            glow = MakeImage("Glow", skin != null ? skin.Glow : null, new Vector2(0.5f, 0.5f), out glowImage);
            glowImage.color = new Color(VipHalo.r, VipHalo.g, VipHalo.b, 0f);
            glow.gameObject.SetActive(vip && skin != null && skin.Glow != null);

            if (vip)
            {
                // Behind the apple: slowly turning light rays and two expanding halo rings.
                rays = MakeImage("Rays", VipFxSprites.Rays, new Vector2(0.5f, 0.5f), out raysImage);
                raysImage.color = new Color(VipRays.r, VipRays.g, VipRays.b, 0f);
                rings = new RectTransform[2];
                ringImages = new Image[2];
                for (var i = 0; i < 2; i++)
                {
                    rings[i] = MakeImage("Ring" + i, VipFxSprites.Ring, new Vector2(0.5f, 0.5f), out ringImages[i]);
                    ringImages[i].color = new Color(VipHalo.r, VipHalo.g, VipHalo.b, 0f);
                }
            }

            body = MakeImage("Body", apple, new Vector2(0.5f, 0f), out bodyImage);
            bodyImage.preserveAspect = true;

            if (vip)
            {
                // The apple's own silhouette clips the shine bar, so the sweep only lights up the fruit.
                if (apple != null) body.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var shineNode = new GameObject("Shine", typeof(RectTransform), typeof(Image));
                shineNode.transform.SetParent(body, false);
                shineImage = shineNode.GetComponent<Image>();
                shineImage.sprite = VipFxSprites.ShineBar;
                shineImage.raycastTarget = false;
                shineImage.color = new Color(1f, 1f, 1f, 0f);
                shine = (RectTransform)shineNode.transform;
                shine.anchorMin = shine.anchorMax = new Vector2(0.5f, 0.5f);
                shine.pivot = new Vector2(0.5f, 0.5f);
                shine.localEulerAngles = new Vector3(0f, 0f, -18f);
                flash = MakeImage("Flash", VipFxSprites.Ring, new Vector2(0.5f, 0.5f), out flashImage);
                flashImage.color = new Color(1f, 0.95f, 0.6f, 0f);
            }

            if (vip && sparkleSprite != null)
            {
                sparkles = new RectTransform[4];
                sparkleImages = new Image[4];
                for (var i = 0; i < sparkles.Length; i++)
                {
                    sparkles[i] = MakeImage("Sparkle" + i, sparkleSprite, new Vector2(0.5f, 0.5f), out sparkleImages[i]);
                    sparkleImages[i].color = new Color(VipStar.r, VipStar.g, VipStar.b, 0f);
                }

                risers = new RectTransform[RiserCount];
                riserImages = new Image[RiserCount];
                for (var i = 0; i < RiserCount; i++)
                {
                    risers[i] = MakeImage("Riser" + i, sparkleSprite, new Vector2(0.5f, 0.5f), out riserImages[i]);
                    riserImages[i].color = new Color(VipStar.r, VipStar.g, VipStar.b, 0f);
                }
            }
        }

        private RectTransform MakeImage(string objectName, Sprite sprite, Vector2 pivot, out Image image)
        {
            var node = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            node.transform.SetParent(transform, false);
            image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.enabled = sprite != null;
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = pivot;
            return rect;
        }

        // localCenter is the cell centre in the item overlay's local space.
        public void Place(Vector3 localCenter, float cellSize, bool restsOnWall, bool wallOnRight)
        {
            cell = Mathf.Max(8f, cellSize);
            grounded = restsOnWall;
            root.localPosition = localCenter + new Vector3(wallOnRight ? RightBlockedShift * cell : 0f, 0f, 0f);
            root.sizeDelta = new Vector2(cell, cell);

            body.sizeDelta = new Vector2(cell * BodyFrame, cell * BodyFrame);
            var baseY = (grounded ? GroundedBase : FloatingBase) * cell;
            body.anchoredPosition = new Vector2(0f, baseY);

            shadow.sizeDelta = new Vector2(cell * 0.66f, cell * 0.17f);
            shadow.anchoredPosition = new Vector2(0f, baseY + cell * 0.035f);
            shadow.gameObject.SetActive(grounded);

            glow.sizeDelta = new Vector2(cell * 1.45f, cell * 1.45f);
            glow.anchoredPosition = new Vector2(0f, baseY + cell * 0.45f);

            if (vip)
            {
                var centre = new Vector2(0f, baseY + cell * 0.45f);
                rays.sizeDelta = new Vector2(cell * 2.1f, cell * 2.1f);
                rays.anchoredPosition = centre;
                for (var i = 0; i < rings.Length; i++)
                {
                    rings[i].sizeDelta = new Vector2(cell * 1.2f, cell * 1.2f);
                    rings[i].anchoredPosition = centre;
                }

                flash.sizeDelta = new Vector2(cell * 1.2f, cell * 1.2f);
                flash.anchoredPosition = centre;
                shine.sizeDelta = new Vector2(cell * 0.3f, cell * 1.4f);
            }

            if (sparkles == null) return;
            PlaceSparkle(0, new Vector2(-0.34f, 0.30f), 0.30f, baseY);
            PlaceSparkle(1, new Vector2(0.36f, 0.14f), 0.24f, baseY);
            PlaceSparkle(2, new Vector2(0.06f, 0.50f), 0.20f, baseY);
            PlaceSparkle(3, new Vector2(-0.22f, -0.20f), 0.16f, baseY);
        }

        private void PlaceSparkle(int index, Vector2 offset, float size, float baseY)
        {
            sparkles[index].sizeDelta = new Vector2(cell * size, cell * size);
            // offset is relative to the apple centre, which sits 0.46 cell above the frame bottom.
            sparkles[index].anchoredPosition = new Vector2(offset.x * cell, baseY + (0.46f + offset.y) * cell);
        }

        public void PlayAppear()
        {
            if (reducedMotion) return;
            phase = Phase.Appearing;
            phaseTime = 0f;
        }

        // Pops the apple and detaches nothing: the view destroys itself when the effect ends.
        public void PlayEat()
        {
            if (phase == Phase.Eating) return;
            if (reducedMotion)
            {
                Destroy(gameObject);
                return;
            }

            phase = Phase.Eating;
            phaseTime = 0f;
            if (sparkleSprite == null) return;

            var count = vip ? ParticleCount * 2 : ParticleCount;
            particles = new RectTransform[count];
            particleImages = new Image[count];
            for (var i = 0; i < count; i++)
            {
                particles[i] = MakeImage("Particle" + i, sparkleSprite, new Vector2(0.5f, 0.5f), out particleImages[i]);
                particleImages[i].color = vip ? VipBurst : NormalBurst;
                particles[i].sizeDelta = new Vector2(cell * (vip ? 0.26f : 0.2f), cell * (vip ? 0.26f : 0.2f));
                particles[i].anchoredPosition = body.anchoredPosition + new Vector2(0f, cell * 0.42f);
            }
        }

        private void Update()
        {
            var t = Time.unscaledTime + phaseOffset;
            var stateScale = 1f;
            var stateAlpha = 1f;

            if (phase == Phase.Appearing)
            {
                phaseTime += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(phaseTime / AppearDuration);
                stateScale = EaseOutBack(k);
                stateAlpha = Mathf.Clamp01(k * 3f);
                if (k >= 1f) phase = Phase.Idle;
            }
            else if (phase == Phase.Eating)
            {
                phaseTime += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(phaseTime / EatDuration);
                stateScale = k < 0.3f ? 1f + 0.25f * (k / 0.3f) : 1.25f * (1f - (k - 0.3f) / 0.7f);
                stateAlpha = k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f;
                UpdateParticles(k);
                if (vip && flash != null)
                {
                    flash.localScale = Vector3.one * Mathf.Lerp(0.5f, 2.1f, 1f - Mathf.Pow(1f - k, 2f));
                    flashImage.color = new Color(1f, 0.95f, 0.6f, (1f - k) * 0.9f);
                }

                if (k >= 1f)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            var bob = 0f;
            var squash = 0f;
            if (!reducedMotion && phase != Phase.Eating)
            {
                var wave = Mathf.Sin(t * 2.4f);
                bob = grounded ? 0f : wave * BobAmplitude * cell;
                squash = (grounded ? 0.012f : 0.02f) * wave;
            }

            var baseY = (grounded ? GroundedBase : FloatingBase) * cell;
            body.anchoredPosition = new Vector2(0f, baseY + bob);
            body.localScale = new Vector3((1f - squash) * stateScale, (1f + squash) * stateScale, 1f);
            bodyImage.color = new Color(1f, 1f, 1f, stateAlpha);

            if (grounded)
            {
                shadow.localScale = new Vector3(stateScale * (1f + squash), stateScale, 1f);
                shadowImage.color = new Color(1f, 1f, 1f, stateAlpha);
            }

            if (vip) UpdateVip(t, stateScale, stateAlpha);
        }

        private void UpdateVip(float t, float stateScale, float stateAlpha)
        {
            var baseY = (grounded ? GroundedBase : FloatingBase) * cell;
            var eating = phase == Phase.Eating;
            var calm = reducedMotion;

            if (glow.gameObject.activeSelf)
            {
                var pulse = calm ? 0f : Mathf.Sin(t * 2f);
                glow.localScale = Vector3.one * (stateScale * (1f + 0.08f * pulse));
                glowImage.color = new Color(VipHalo.r, VipHalo.g, VipHalo.b, (0.55f + 0.15f * pulse) * stateAlpha);
            }

            // Light rays slowly turning behind the apple.
            raysImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, calm ? 0f : t * 14f);
            raysImage.rectTransform.localScale = Vector3.one * (stateScale * (calm ? 1f : 1f + 0.05f * Mathf.Sin(t * 1.7f)));
            raysImage.color = new Color(VipRays.r, VipRays.g, VipRays.b, (calm ? 0.40f : 0.42f + 0.12f * Mathf.Sin(t * 1.3f)) * stateAlpha);

            // Two halo rings expanding outwards, half a cycle apart.
            for (var i = 0; i < rings.Length; i++)
            {
                if (calm || eating)
                {
                    ringImages[i].color = new Color(VipHalo.r, VipHalo.g, VipHalo.b, 0f);
                    continue;
                }

                var k = Mathf.Repeat(t / RingCycle + i * 0.5f, 1f);
                rings[i].localScale = Vector3.one * (stateScale * Mathf.Lerp(0.55f, 1.5f, k));
                ringImages[i].color = new Color(VipHalo.r, VipHalo.g, VipHalo.b, Mathf.Pow(1f - k, 1.5f) * 0.55f * stateAlpha);
            }

            // A diagonal shine sweeps over the fruit every few seconds.
            var shineAlpha = 0f;
            if (!calm && !eating)
            {
                var u = Mathf.Repeat(t / ShineCycle, 1f);
                if (u < 0.22f)
                {
                    var s = u / 0.22f;
                    shine.anchoredPosition = new Vector2(Mathf.Lerp(-0.70f, 0.70f, s) * cell * BodyFrame, 0f); // anchored at the body's centre
                    shineAlpha = Mathf.Sin(s * Mathf.PI) * 0.85f;
                }
            }

            shineImage.color = new Color(1f, 1f, 1f, shineAlpha * stateAlpha);

            if (sparkles == null) return;
            for (var i = 0; i < sparkles.Length; i++)
            {
                var twinkle = calm ? 0.6f : Mathf.Max(0f, Mathf.Sin(t * 2.8f + i * 1.9f));
                sparkles[i].localScale = Vector3.one * (twinkle * stateScale);
                sparkles[i].localEulerAngles = new Vector3(0f, 0f, calm ? 0f : t * 30f * (i % 2 == 0 ? 1f : -1f));
                sparkleImages[i].color = new Color(VipStar.r, VipStar.g, VipStar.b, Mathf.Min(1f, twinkle * 1.3f) * stateAlpha);
            }

            // Small stars drifting upwards off the apple, each on its own loop.
            for (var i = 0; i < risers.Length; i++)
            {
                if (calm || eating)
                {
                    riserImages[i].color = new Color(VipStar.r, VipStar.g, VipStar.b, 0f);
                    continue;
                }

                var period = 1.9f + i * 0.37f;
                var u = Mathf.Repeat(t / period + i * 0.31f, 1f);
                var lane = (i - (risers.Length - 1) * 0.5f) / (risers.Length - 1f); // -0.5 .. 0.5
                var x = lane * 0.7f + Mathf.Sin(u * Mathf.PI * 2f + i) * 0.05f;
                var y = 0.30f + u * 0.85f;
                var size = 0.09f + 0.09f * (1f - Mathf.Abs(2f * u - 1f));
                risers[i].anchoredPosition = new Vector2(x * cell, baseY + y * cell);
                risers[i].sizeDelta = new Vector2(cell * size, cell * size);
                risers[i].localEulerAngles = new Vector3(0f, 0f, u * 240f);
                riserImages[i].color = new Color(VipStar.r, VipStar.g, VipStar.b, Mathf.Sin(u * Mathf.PI) * 0.95f * stateAlpha);
            }
        }

        private void UpdateParticles(float k)
        {
            if (particles == null) return;
            var origin = body.anchoredPosition + new Vector2(0f, cell * 0.42f);
            for (var i = 0; i < particles.Length; i++)
            {
                var angle = (i / (float)particles.Length) * Mathf.PI * 2f + 0.4f;
                var distance = cell * 0.62f * (1f - Mathf.Pow(1f - k, 2f));
                particles[i].anchoredPosition = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                particles[i].localScale = Vector3.one * (1f - k * 0.6f);
                particles[i].localEulerAngles = new Vector3(0f, 0f, k * 180f);
                var color = particleImages[i].color;
                color.a = 1f - k;
                particleImages[i].color = color;
            }
        }

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            var x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}

namespace SnakeApple.Presentation.Items
{
    // White procedural sprites for the VIP apple effects (the runtime tints them), built once and cached.
    internal static class VipFxSprites
    {
        private static Sprite rays;
        private static Sprite ring;
        private static Sprite shineBar;
        private static Sprite softDot;

        public static Sprite Rays => rays != null ? rays : rays = BuildRays(256, 12);
        public static Sprite Ring => ring != null ? ring : ring = BuildRing(128);
        public static Sprite ShineBar => shineBar != null ? shineBar : shineBar = BuildShineBar(64);
        // Soft round blob, also used for the dust puffs when rocks are pushed or land.
        public static Sprite SoftDot => softDot != null ? softDot : softDot = BuildSoftDot(64);

        private static Sprite Make(Texture2D texture)
        {
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Soft wedges that fade out towards the edge, with a clear hole in the middle for the apple.
        private static Sprite BuildRays(int size, int wedges)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f - half) / half;
                    var dy = (y + 0.5f - half) / half;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = 0f;
                    if (r <= 1f)
                    {
                        var wedge = 0.5f + 0.5f * Mathf.Cos(Mathf.Atan2(dy, dx) * wedges);
                        var ray = Mathf.SmoothStep(0.45f, 0.95f, wedge);
                        var radial = Mathf.Pow(1f - r, 1.3f) * Mathf.SmoothStep(0.10f, 0.30f, r);
                        alpha = ray * radial;
                    }

                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            return Make(texture);
        }

        // A thin soft ring used for the expanding halo and the eat flash.
        private static Sprite BuildRing(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f - half) / half;
                    var dy = (y + 0.5f - half) / half;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var d = (r - 0.82f) / 0.09f;
                    var alpha = r <= 1f ? Mathf.Exp(-d * d) : 0f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            return Make(texture);
        }

        private static Sprite BuildSoftDot(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var half = size * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x + 0.5f - half) / half;
                    var dy = (y + 0.5f - half) / half;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = r >= 1f ? 0f : Mathf.Pow(1f - r, 1.4f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            return Make(texture);
        }

        // Horizontal soft bar (bright in the middle, transparent at the sides), stretched to a tall thin shine.
        private static Sprite BuildShineBar(int width)
        {
            var texture = new Texture2D(width, 4, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * 4];
            for (var x = 0; x < width; x++)
            {
                var d = ((x + 0.5f) / width - 0.5f) / 0.22f;
                var alpha = Mathf.Exp(-d * d);
                for (var y = 0; y < 4; y++)
                {
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            return Make(texture);
        }
    }
}
