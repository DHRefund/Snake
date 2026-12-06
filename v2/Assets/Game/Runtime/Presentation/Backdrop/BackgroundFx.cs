using System.Collections.Generic;
using SnakeApple.Infrastructure.Save;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Backdrop
{
    // Ambient motion on top of the static background art: snow, aurora, fireflies, drifting leaves...
    // Attaches itself to every "BackgroundArt" image when a scene loads (no scene rebuild needed) and picks the
    // effect set from the sprite name. Positions are fractions of the art (x from the left, y from the TOP, as
    // measured on the picture), so glows stay on the painted sun / moon / crystals at any screen aspect.
    // Hidden while Reduced Motion is on.
    public sealed class BackgroundFx : MonoBehaviour
    {
        private const string ArtName = "BackgroundArt";
        private const float DesignWidth = 1080f; // particle sizes and speeds are authored for this art width

        private enum Motion { Fall, Wander, Wind, Twinkle, Pulse }

        private sealed class Particle
        {
            public RectTransform Rect;
            public Image Image;
            public Motion Motion;
            public Color Color;
            public Vector2 Home;      // fraction of the art, y from the top
            public Vector2 Position;
            public Vector2 Velocity;  // design units per second, +y is down
            public Vector2 Size;
            public float Phase;
            public float Rate;
            public float Sway;
            public float Spin;
            public float Angle;
            public Vector2 AreaMin;
            public Vector2 AreaMax;
        }

        private static Sprite glow, flake, leaf, sparkle, streak, beam, bubble, fish;

        private readonly List<Particle> particles = new List<Particle>();
        private Image art;
        private RectTransform layer;
        private Sprite builtFor;
        private float clock;
        private float nextSettingsCheck;
        private bool calm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        private static void Attach(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    if (image.name == ArtName && image.GetComponent<BackgroundFx>() == null)
                    {
                        image.gameObject.AddComponent<BackgroundFx>();
                    }
                }
            }
        }

        private void Awake()
        {
            art = GetComponent<Image>();
        }

        private void Update()
        {
            if (art == null) return;
            if (art.sprite != builtFor) Rebuild();
            if (layer == null) return;

            if (Time.unscaledTime >= nextSettingsCheck)
            {
                nextSettingsCheck = Time.unscaledTime + 0.25f;
                calm = LocalProfileStore.ReducedMotion;
                if (layer.gameObject.activeSelf == calm) layer.gameObject.SetActive(!calm);
            }

            if (calm) return;
            var delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            clock += delta;
            var size = art.rectTransform.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            var scale = size.x / DesignWidth;
            foreach (var particle in particles) Step(particle, delta, size, scale);
        }

        private void Step(Particle p, float delta, Vector2 size, float scale)
        {
            var wave = Mathf.Sin(clock * p.Rate + p.Phase);
            var alpha = p.Color.a;
            var stretch = 1f;
            var offset = Vector2.zero; // design units, +y is down
            switch (p.Motion)
            {
                case Motion.Fall:
                    p.Position += new Vector2(p.Velocity.x * scale / size.x, p.Velocity.y * scale / size.y) * delta;
                    offset.x = wave * p.Sway;
                    if (p.Position.y > p.AreaMax.y || p.Position.y < p.AreaMin.y) // bubbles leave through the top
                    {
                        var entry = p.Velocity.y < 0f ? p.AreaMax.y : p.AreaMin.y;
                        p.Position = new Vector2(Random.Range(p.AreaMin.x, p.AreaMax.x), entry);
                    }

                    p.Position.x = Wrap(p.Position.x, p.AreaMin.x, p.AreaMax.x);
                    p.Angle += p.Spin * delta;
                    break;
                case Motion.Wander:
                    offset.x = wave * p.Sway + Mathf.Sin(clock * p.Rate * 2.3f + p.Phase * 3f) * p.Sway * 0.35f;
                    offset.y = Mathf.Cos(clock * p.Rate * 0.8f + p.Phase * 2f) * p.Sway * 0.7f;
                    p.Position.y -= p.Velocity.y * scale / size.y * delta;
                    if (p.Position.y < p.AreaMin.y) p.Position.y = p.AreaMax.y;
                    var blink = 0.5f + 0.5f * Mathf.Sin(clock * p.Rate * 3.1f + p.Phase * 5f);
                    alpha *= 0.2f + 0.8f * blink * blink;
                    break;
                case Motion.Wind:
                    p.Position.x += p.Velocity.x * scale / size.x * delta;
                    offset.y = wave * p.Sway;
                    if (p.Position.x > p.AreaMax.x || p.Position.x < p.AreaMin.x)
                    {
                        var entry = p.Velocity.x < 0f ? p.AreaMax.x : p.AreaMin.x;
                        p.Position = new Vector2(entry, Random.Range(p.AreaMin.y, p.AreaMax.y));
                    }

                    // Fade in and out across the screen so gusts never pop.
                    alpha *= Mathf.Sin(Mathf.InverseLerp(p.AreaMin.x, p.AreaMax.x, p.Position.x) * Mathf.PI);
                    break;
                case Motion.Twinkle:
                    var cycle = clock * p.Rate + p.Phase;
                    if (cycle >= 1f)
                    {
                        p.Phase -= Mathf.Floor(cycle);
                        cycle -= Mathf.Floor(cycle);
                        p.Position = RandomIn(p.AreaMin, p.AreaMax);
                    }

                    var flash = cycle < 0.3f ? Mathf.Sin(cycle / 0.3f * Mathf.PI) : 0f;
                    alpha *= flash;
                    stretch = 0.4f + 0.6f * flash;
                    p.Angle += p.Spin * delta;
                    break;
                case Motion.Pulse:
                    alpha *= 0.65f + 0.35f * wave;
                    stretch = 1f + 0.07f * wave;
                    offset.x = Mathf.Sin(clock * p.Rate * 0.47f + p.Phase * 2f) * p.Sway;
                    break;
            }

            var at = new Vector2(p.Position.x * size.x, -p.Position.y * size.y);
            p.Rect.anchoredPosition = at + new Vector2(offset.x, -offset.y) * scale;
            p.Rect.sizeDelta = p.Size * (scale * stretch);
            p.Rect.localRotation = Quaternion.Euler(0f, 0f, p.Angle);
            var color = p.Color;
            color.a = alpha;
            p.Image.color = color;
        }

        private void Rebuild()
        {
            builtFor = art.sprite;
            particles.Clear();
            if (layer != null) Destroy(layer.gameObject);
            layer = null;
            if (builtFor == null) return;

            BuildSprites();
            var node = new GameObject("BackgroundFxLayer", typeof(RectTransform), typeof(Canvas));
            node.layer = gameObject.layer;
            layer = (RectTransform)node.transform;
            layer.SetParent(transform, false);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            // The nested canvas keeps the per-frame particle updates from re-batching the rest of the UI.
            nextSettingsCheck = 0f;

            switch (builtFor.name)
            {
                case "bg_ice": BuildIce(); break;
                case "bg_desert": BuildDesert(); break;
                case "bg_forest": BuildForest(); break;
                case "bg_night": BuildNight(); break;
                case "bg_ocean": BuildOcean(); break;
                case "bg_sandstone": BuildSandstone(); break;
                case "bg_snow": BuildSnow(); break;
                case "bg_lava": BuildLava(); break;
                case "bg_candy": BuildCandy(); break;
                case "bg_wooden": BuildWooden(); break;
                case "bg_castle": BuildCastle(); break;
                case "bg_sakura": BuildSakura(); break;
                case "bg_home": BuildMeadow(); break;
                case "bg_boot": BuildSky(); break;
            }
        }

        // ---- Themes ----------------------------------------------------------------------------------------

        private void BuildIce()
        {
            var aurora = new[] { Rgb(90, 255, 190, 0.34f), Rgb(80, 220, 255, 0.28f), Rgb(170, 130, 255, 0.26f) };
            Halo(0.22f, 0.045f, new Vector2(560, 190), aurora[0], 0.55f, 70f, -14f);
            Halo(0.55f, 0.085f, new Vector2(620, 160), aurora[1], 0.4f, 90f, 9f);
            Halo(0.84f, 0.035f, new Vector2(480, 200), aurora[2], 0.7f, 60f, 18f);
            Snow(34, 7f, 13f, 45f, 80f, 0.75f);   // far
            Snow(14, 16f, 27f, 90f, 145f, 0.95f); // near
            Sparkles(5, new Vector2(0.02f, 0.80f), new Vector2(0.24f, 0.97f), Color.white, 62f);
            Sparkles(5, new Vector2(0.76f, 0.80f), new Vector2(0.98f, 0.97f), Color.white, 62f);
            Sparkles(5, new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.62f), Rgb(235, 250, 255, 0.9f), 36f);
        }

        private void BuildDesert()
        {
            Halo(0.58f, 0.372f, new Vector2(620, 620), Rgb(255, 230, 140, 0.34f), 0.9f, 0f, 0f);
            Halo(0.58f, 0.372f, new Vector2(280, 280), Rgb(255, 250, 210, 0.38f), 1.4f, 0f, 0f);
            for (var i = 0; i < 16; i++) // sand blown low over the dunes
            {
                var p = Add(streak, Motion.Wind, Rgb(255, 238, 190, Random.Range(0.3f, 0.6f)),
                    new Vector2(Random.Range(130f, 330f), Random.Range(7f, 15f)));
                Area(p, new Vector2(-0.2f, 0.52f), new Vector2(1.2f, 0.98f));
                p.Velocity.x = Random.Range(190f, 400f);
                p.Sway = Random.Range(6f, 22f);
                p.Rate = Random.Range(1.2f, 2.6f);
            }

            for (var i = 0; i < 26; i++)
            {
                var p = Add(glow, Motion.Wind, Rgb(255, 214, 150, Random.Range(0.55f, 0.9f)), Square(7f, 15f));
                Area(p, new Vector2(-0.1f, 0.38f), new Vector2(1.1f, 0.99f));
                p.Velocity.x = Random.Range(80f, 210f);
                p.Sway = Random.Range(15f, 50f);
                p.Rate = Random.Range(0.8f, 2f);
            }
        }

        private void BuildForest()
        {
            // Sun shafts slanting down from the upper right, as painted.
            Shaft(0.62f, 0.23f, 120f, 760f, -28f, 0.20f, 0.65f);
            Shaft(0.72f, 0.25f, 75f, 700f, -31f, 0.24f, 0.95f);
            Shaft(0.50f, 0.22f, 55f, 640f, -26f, 0.18f, 1.25f);
            Fireflies(24, new Vector2(0.04f, 0.28f), new Vector2(0.96f, 0.96f), Rgb(255, 246, 130, 1f), 10f);
            var greens = new[] { Rgb(143, 214, 52, 0.95f), Rgb(190, 228, 60, 0.95f), Rgb(86, 176, 58, 0.95f) };
            Leaves(11, greens, 30f, 52f);
        }

        private void BuildNight()
        {
            Halo(0.72f, 0.062f, new Vector2(300, 300), Rgb(150, 190, 255, 0.34f), 0.7f, 0f, 0f);
            var violet = Rgb(176, 110, 255, 0.42f);
            var cyan = Rgb(80, 205, 255, 0.40f);
            var pink = Rgb(255, 130, 235, 0.36f);
            Crystal(0.085f, 0.265f, 270f, cyan, 1.3f);
            Crystal(0.90f, 0.315f, 250f, violet, 1.05f);
            Crystal(0.095f, 0.37f, 200f, pink, 1.7f);
            Crystal(0.10f, 0.84f, 340f, violet, 1.15f);
            Crystal(0.90f, 0.845f, 310f, pink, 1.5f);
            Crystal(0.84f, 0.93f, 270f, cyan, 0.95f);
            Crystal(0.17f, 0.95f, 220f, pink, 1.35f);
            Fireflies(18, new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.98f), Rgb(130, 225, 255, 1f), 22f);
            Fireflies(14, new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.98f), Rgb(205, 145, 255, 1f), 16f);
            Sparkles(4, new Vector2(0.45f, 0.02f), new Vector2(0.92f, 0.17f), Rgb(220, 235, 255, 1f), 34f);
            Sparkles(3, new Vector2(0.02f, 0.78f), new Vector2(0.22f, 0.93f), Rgb(225, 200, 255, 1f), 56f);
            Sparkles(3, new Vector2(0.78f, 0.78f), new Vector2(0.98f, 0.95f), Rgb(190, 240, 255, 1f), 56f);
        }

        private void BuildOcean()
        {
            Shaft(0.24f, 0.17f, 100f, 900f, 16f, 0.22f, 0.6f);
            Shaft(0.50f, 0.18f, 170f, 940f, 18f, 0.16f, 0.45f);
            Shaft(0.66f, 0.16f, 70f, 860f, 17f, 0.24f, 0.85f);
            Shaft(0.90f, 0.19f, 110f, 880f, 19f, 0.18f, 0.7f);
            Fish(5, 0.12f, 0.20f, 62f);
            Fish(4, 0.24f, 0.31f, -48f);
            Bubbles(9, 0.01f, 0.20f);
            Bubbles(9, 0.80f, 0.99f);
            Bubbles(6, 0.20f, 0.80f);
            Fireflies(16, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), Rgb(215, 255, 245, 0.75f), 8f);
        }

        private void BuildSandstone()
        {
            Halo(0.30f, 0.115f, new Vector2(520, 520), Rgb(255, 244, 180, 0.34f), 0.8f, 0f, 0f);
            for (var i = 0; i < 9; i++)
            {
                var p = Add(streak, Motion.Wind, Rgb(255, 244, 205, Random.Range(0.35f, 0.6f)),
                    new Vector2(Random.Range(120f, 280f), Random.Range(7f, 13f)));
                Area(p, new Vector2(-0.2f, 0.48f), new Vector2(1.2f, 0.98f));
                p.Velocity.x = Random.Range(130f, 280f);
                p.Sway = Random.Range(6f, 20f);
                p.Rate = Random.Range(1f, 2.2f);
            }

            Fireflies(22, new Vector2(0.03f, 0.30f), new Vector2(0.97f, 0.96f), Rgb(255, 232, 170, 0.85f), 10f);
            Sparkles(4, new Vector2(0.02f, 0.25f), new Vector2(0.20f, 0.46f), Rgb(255, 250, 220, 1f), 40f);
        }

        private void BuildSnow()
        {
            Halo(0.078f, 0.437f, new Vector2(170, 170), Rgb(255, 196, 96, 0.42f), 1.9f, 0f, 0f);
            Halo(0.183f, 0.437f, new Vector2(170, 170), Rgb(255, 196, 96, 0.42f), 2.4f, 0f, 0f);
            Snow(36, 7f, 13f, 40f, 72f, 0.8f);
            Snow(13, 16f, 26f, 80f, 130f, 0.95f);
            Sparkles(6, new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.95f), Color.white, 34f);
        }

        private void BuildLava()
        {
            Halo(0.502f, 0.197f, new Vector2(430, 300), Rgb(255, 170, 60, 0.50f), 2.1f, 0f, 0f);
            Halo(0.34f, 0.40f, new Vector2(260, 160), Rgb(255, 120, 40, 0.36f), 1.4f, 0f, 0f);
            Halo(0.69f, 0.40f, new Vector2(240, 150), Rgb(255, 120, 40, 0.36f), 1.7f, 0f, 0f);
            Halo(0.05f, 0.97f, new Vector2(520, 360), Rgb(255, 104, 30, 0.34f), 1.1f, 0f, 0f);
            Halo(0.96f, 0.96f, new Vector2(520, 360), Rgb(255, 104, 30, 0.34f), 0.9f, 0f, 0f);
            Embers(34, new Vector2(-0.03f, -0.03f), new Vector2(1.03f, 1.03f), 7f, 17f);
            Embers(12, new Vector2(0.40f, 0.02f), new Vector2(0.60f, 0.20f), 8f, 20f); // spat out of the crater
        }

        private void BuildCandy()
        {
            var colors = new[]
            {
                Rgb(255, 110, 160, 0.95f), Rgb(120, 190, 255, 0.95f), Rgb(255, 200, 70, 0.95f),
                Rgb(140, 214, 130, 0.95f), Rgb(184, 140, 244, 0.95f)
            };
            for (var i = 0; i < 22; i++) // falling sprinkles
            {
                var p = Add(flake, Motion.Fall, colors[i % colors.Length], new Vector2(Random.Range(24f, 34f), 11f));
                Area(p, new Vector2(-0.05f, -0.03f), new Vector2(1.05f, 1.03f));
                p.Velocity = new Vector2(Random.Range(-20f, 20f), Random.Range(60f, 110f));
                p.Sway = Random.Range(8f, 26f);
                p.Rate = Random.Range(0.8f, 1.8f);
                p.Spin = Random.Range(40f, 130f) * (Random.value < 0.5f ? -1f : 1f);
                p.Angle = Random.Range(0f, 360f);
            }

            Sparkles(12, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), Color.white, 50f);
        }

        private void BuildWooden()
        {
            Halo(0.62f, 0.315f, new Vector2(460, 460), Rgb(255, 224, 140, 0.30f), 0.8f, 0f, 0f);
            Crystal(0.035f, 0.336f, 230f, Rgb(255, 184, 80, 0.46f), 2.2f);
            Crystal(0.965f, 0.328f, 230f, Rgb(255, 184, 80, 0.46f), 1.8f);
            Crystal(0.915f, 0.862f, 280f, Rgb(255, 184, 80, 0.44f), 2.0f);
            Sparkles(12, new Vector2(0.36f, 0.397f), new Vector2(0.86f, 0.448f), Rgb(255, 246, 200, 1f), 34f);
            Fireflies(18, new Vector2(0.03f, 0.22f), new Vector2(0.97f, 0.95f), Rgb(255, 232, 130, 1f), 12f);
            Leaves(6, new[] { Rgb(150, 190, 80, 0.95f), Rgb(222, 160, 66, 0.95f) }, 26f, 42f);
        }

        private void BuildCastle()
        {
            var torches = new[] { new Vector2(0.105f, 0.36f), new Vector2(0.895f, 0.36f), new Vector2(0.085f, 0.797f), new Vector2(0.915f, 0.797f) };
            foreach (var torch in torches)
            {
                Halo(torch.x, torch.y, new Vector2(250, 250), Rgb(255, 160, 60, 0.46f), Random.Range(5f, 7f), 3f, 0f);
                Halo(torch.x, torch.y, new Vector2(90, 120), Rgb(255, 224, 120, 0.60f), Random.Range(8f, 11f), 4f, 0f);
                Embers(4, new Vector2(torch.x - 0.025f, torch.y - 0.11f), new Vector2(torch.x + 0.025f, torch.y), 5f, 10f);
            }

            Sparkles(7, new Vector2(0.03f, 0.01f), new Vector2(0.97f, 0.12f), Rgb(255, 244, 225, 1f), 30f);
            Fireflies(10, new Vector2(0.03f, 0.40f), new Vector2(0.97f, 0.96f), Rgb(255, 214, 140, 0.8f), 12f);
        }

        private void BuildSakura()
        {
            Halo(0.17f, 0.425f, new Vector2(170, 170), Rgb(255, 200, 110, 0.40f), 1.6f, 0f, 0f);
            Halo(0.885f, 0.861f, new Vector2(260, 260), Rgb(255, 200, 110, 0.42f), 1.3f, 0f, 0f);
            var petals = new[] { Rgb(255, 160, 200, 0.95f), Rgb(255, 205, 225, 0.95f), Rgb(246, 132, 180, 0.95f) };
            Leaves(26, petals, 18f, 34f);
            Fireflies(8, new Vector2(0.04f, 0.45f), new Vector2(0.96f, 0.95f), Rgb(255, 240, 220, 0.8f), 12f);
        }

        // Sparks drifting upwards inside the given area.
        private void Embers(int count, Vector2 min, Vector2 max, float minSize, float maxSize)
        {
            for (var i = 0; i < count; i++)
            {
                var color = i % 3 == 0 ? Rgb(255, 224, 110, 1f) : Rgb(255, 130, 46, 1f);
                var p = Add(glow, Motion.Fall, color, Square(minSize * 1.5f, maxSize * 1.5f));
                Area(p, min, max);
                p.Velocity = new Vector2(Random.Range(-18f, 18f), -Random.Range(45f, 120f));
                p.Sway = Random.Range(8f, 26f);
                p.Rate = Random.Range(1.4f, 3.2f);
            }
        }

        private void BuildMeadow()
        {
            var petals = new[] { Rgb(255, 255, 255, 0.95f), Rgb(255, 170, 205, 0.95f), Rgb(255, 215, 230, 0.95f) };
            Leaves(10, petals, 20f, 34f);
            Fireflies(14, new Vector2(0.04f, 0.5f), new Vector2(0.96f, 0.98f), Rgb(255, 252, 200, 0.85f), 14f);
        }

        private void BuildSky()
        {
            Halo(0.42f, 0.91f, new Vector2(560, 420), Rgb(255, 236, 160, 0.38f), 0.9f, 0f, 0f);
            Fireflies(16, new Vector2(0.04f, 0.45f), new Vector2(0.96f, 0.98f), Rgb(255, 250, 215, 0.9f), 26f);
            Sparkles(8, new Vector2(0.04f, 0.15f), new Vector2(0.96f, 0.85f), Color.white, 44f);
        }

        // ---- Builders --------------------------------------------------------------------------------------

        private void Halo(float x, float y, Vector2 size, Color color, float rate, float sway, float angle)
        {
            var p = Add(glow, Motion.Pulse, color, size);
            p.Position = new Vector2(x, y);
            p.Rate = rate;
            p.Sway = sway;
            p.Angle = angle;
        }

        private void Crystal(float x, float y, float diameter, Color color, float rate)
        {
            Halo(x, y, new Vector2(diameter, diameter), color, rate, 0f, 0f);
        }

        private void Shaft(float x, float y, float width, float length, float angle, float alpha, float rate)
        {
            var p = Add(beam, Motion.Pulse, Rgb(255, 255, 205, alpha), new Vector2(width, length));
            p.Position = new Vector2(x, y);
            p.Rate = rate;
            p.Sway = 24f;
            p.Angle = angle;
        }

        private void Snow(int count, float minSize, float maxSize, float minSpeed, float maxSpeed, float alpha)
        {
            for (var i = 0; i < count; i++)
            {
                var p = Add(flake, Motion.Fall, new Color(1f, 1f, 1f, alpha), Square(minSize, maxSize));
                Area(p, new Vector2(-0.05f, -0.03f), new Vector2(1.05f, 1.03f));
                p.Velocity = new Vector2(Random.Range(-28f, -6f), Random.Range(minSpeed, maxSpeed));
                p.Sway = Random.Range(10f, 34f);
                p.Rate = Random.Range(0.6f, 1.6f);
            }
        }

        private void Bubbles(int count, float left, float right)
        {
            for (var i = 0; i < count; i++)
            {
                var p = Add(bubble, Motion.Fall, Rgb(225, 252, 255, Random.Range(0.55f, 0.9f)), Square(13f, 36f));
                Area(p, new Vector2(left, -0.03f), new Vector2(right, 1.03f));
                p.Velocity.y = -Random.Range(55f, 130f);
                p.Sway = Random.Range(6f, 22f);
                p.Rate = Random.Range(1.2f, 2.8f);
            }
        }

        // A loose school crossing the open water; a negative speed swims to the left.
        private void Fish(int count, float top, float bottom, float speed)
        {
            for (var i = 0; i < count; i++)
            {
                var length = Random.Range(34f, 62f);
                var p = Add(fish, Motion.Wind, Rgb(14, 74, 140, 0.8f), new Vector2(length, length * 0.55f));
                Area(p, new Vector2(-0.15f, top), new Vector2(1.15f, bottom));
                p.Velocity.x = speed * Random.Range(0.85f, 1.2f);
                p.Angle = speed < 0f ? 180f : 0f;
                p.Sway = Random.Range(5f, 14f);
                p.Rate = Random.Range(1f, 2f);
            }
        }

        private void Leaves(int count, Color[] palette, float minSize, float maxSize)
        {
            for (var i = 0; i < count; i++)
            {
                var length = Random.Range(minSize, maxSize);
                var p = Add(leaf, Motion.Fall, palette[i % palette.Length], new Vector2(length, length * 0.62f));
                Area(p, new Vector2(-0.05f, -0.03f), new Vector2(1.05f, 1.03f));
                p.Velocity = new Vector2(Random.Range(-45f, 30f), Random.Range(55f, 105f));
                p.Sway = Random.Range(35f, 80f);
                p.Rate = Random.Range(0.8f, 1.7f);
                p.Spin = Random.Range(25f, 90f) * (Random.value < 0.5f ? -1f : 1f);
                p.Angle = Random.Range(0f, 360f);
            }
        }

        private void Fireflies(int count, Vector2 min, Vector2 max, Color color, float rise)
        {
            for (var i = 0; i < count; i++)
            {
                var p = Add(glow, Motion.Wander, color, Square(18f, 38f));
                Area(p, min, max);
                p.Velocity.y = rise * Random.Range(0.5f, 1.5f);
                p.Sway = Random.Range(16f, 52f);
                p.Rate = Random.Range(0.35f, 0.9f);
            }
        }

        private void Sparkles(int count, Vector2 min, Vector2 max, Color color, float maxSize)
        {
            for (var i = 0; i < count; i++)
            {
                var p = Add(sparkle, Motion.Twinkle, color, Square(maxSize * 0.55f, maxSize));
                Area(p, min, max);
                p.Rate = Random.Range(0.22f, 0.45f);
                p.Spin = 30f;
            }
        }

        private Particle Add(Sprite sprite, Motion motion, Color color, Vector2 size)
        {
            var node = new GameObject(motion.ToString(), typeof(RectTransform), typeof(Image));
            node.layer = gameObject.layer;
            var rect = (RectTransform)node.transform;
            rect.SetParent(layer, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            var image = node.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.color = Color.clear;
            var particle = new Particle
            {
                Rect = rect,
                Image = image,
                Motion = motion,
                Color = color,
                Size = size,
                Phase = Random.Range(0f, Mathf.PI * 2f),
                Rate = 1f
            };
            particles.Add(particle);
            return particle;
        }

        private static void Area(Particle particle, Vector2 min, Vector2 max)
        {
            particle.AreaMin = min;
            particle.AreaMax = max;
            particle.Position = particle.Home = RandomIn(min, max);
        }

        private static Vector2 RandomIn(Vector2 min, Vector2 max)
        {
            return new Vector2(Random.Range(min.x, max.x), Random.Range(min.y, max.y));
        }

        private static Vector2 Square(float min, float max)
        {
            var side = Random.Range(min, max);
            return new Vector2(side, side);
        }

        private static float Wrap(float value, float min, float max)
        {
            return min + Mathf.Repeat(value - min, max - min);
        }

        private static Color Rgb(int r, int g, int b, float a)
        {
            return new Color(r / 255f, g / 255f, b / 255f, a);
        }

        // ---- Sprites (generated once, white, tinted per particle) ------------------------------------------

        private static void BuildSprites()
        {
            if (glow != null) return;
            glow = Paint(64, 64, (x, y) =>
            {
                var fall = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                return fall * fall;
            });
            flake = Paint(32, 32, (x, y) => Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) * 2.2f));
            leaf = Paint(48, 32, (x, y) =>
            {
                var half = 0.9f * (1f - x * x);
                var body = Mathf.Clamp01((half - Mathf.Abs(y)) * 9f);
                return Mathf.Abs(y) < 0.07f ? body * 0.65f : body; // midrib
            });
            sparkle = Paint(64, 64, (x, y) =>
            {
                var rays = Mathf.Clamp01(1f - (Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y)))) * 2.4f;
                var core = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y) * 2.6f);
                return Mathf.Clamp01(rays + core);
            });
            streak = Paint(64, 16, (x, y) => Mathf.Clamp01(1f - x * x) * Mathf.Clamp01(1f - y * y));
            bubble = Paint(48, 48, (x, y) =>
            {
                var radius = Mathf.Sqrt(x * x + y * y);
                var inside = Mathf.Clamp01((0.95f - radius) * 12f);
                var rim = Mathf.Clamp01(1f - Mathf.Abs(radius - 0.82f) * 8f);
                var shine = Mathf.Clamp01(1f - Mathf.Sqrt((x + 0.34f) * (x + 0.34f) + (y - 0.36f) * (y - 0.36f)) * 4.5f);
                return inside * Mathf.Clamp01(0.18f + rim * 0.8f + shine * 2f);
            });
            fish = Paint(64, 36, (x, y) =>
            {
                var body = (1f - (x - 0.2f) * (x - 0.2f) / 0.55f - y * y / 0.42f) * 6f;
                var tail = x < -0.35f ? ((-x - 0.35f) * 1.25f + 0.08f - Mathf.Abs(y)) * 10f : 0f;
                return Mathf.Max(body, tail);
            });
            beam = Paint(32, 64, (x, y) =>
            {
                var across = Mathf.Clamp01(1f - x * x);
                var along = Mathf.Clamp01(1f - y * y);
                return across * across * along;
            });
        }

        private delegate float Shape(float x, float y);

        private static Sprite Paint(int width, int height, Shape shape)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[width * height];
            for (var row = 0; row < height; row++)
            {
                for (var column = 0; column < width; column++)
                {
                    var x = (column + 0.5f) / width * 2f - 1f;
                    var y = (row + 0.5f) / height * 2f - 1f;
                    pixels[row * width + column] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(shape(x, y)) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
