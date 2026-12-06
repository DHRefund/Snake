using System.Collections.Generic;
using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.Audio;
using SnakeApple.Presentation.UI;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Snake
{
    // V2's own win celebration ("coronation"), replacing the V1-style looping mascot (play mode, unscaled time):
    //  1. the card drops in and lands with a squash, the title slams onto it;
    //  2. the player's selected worm springs up from the card's top edge, buttons pop in one after another;
    //  3. three apples are tossed at it; it snaps each one up, juice flies and it grows a bit fatter;
    //  4. a crown falls on its head: flash, two confetti cannons, and the reward coins pour into the reward chip
    //     while the amount counts up. Afterwards confetti keeps drifting and the crown sparkles.
    // Reduced motion shows the final pose (worm with crown) without any movement of the layout.
    // GameplayScreenController calls Prepare() just before activating WinOverlay.
    public sealed class WinPopupFx : MonoBehaviour
    {
        private const float HeadHeight = 235f;
        private const float HeadBottomY = 405f;
        private const float CardDrop = 0.34f;
        private const float WormUp = 0.42f;
        private const float FirstApple = 0.85f;
        private const float AppleGap = 0.42f;
        private const float AppleFlight = 0.46f;
        private const float CrownStart = FirstApple + AppleGap * 2 + AppleFlight + 0.3f;
        private const float CrownFall = 0.34f;
        private const float CrownLand = CrownStart + CrownFall;
        private const float CoinFlight = 0.55f;
        private const int CoinCount = 9;

        // Rig numbers shared with PopupMascot.
        private const float RigBottom = 2.17f;
        private const float RigHeight = 487f;
        private const float RigCentreX = 31.3f;

        private static readonly Color[] ConfettiColours =
        {
            new Color32(255, 82, 120, 255), new Color32(255, 200, 40, 255), new Color32(80, 205, 255, 255),
            new Color32(120, 225, 70, 255), new Color32(185, 120, 255, 255), new Color32(255, 140, 50, 255)
        };

        private enum Kind { Confetti, Juice, Sparkle }

        private struct Particle
        {
            public RectTransform Rect;
            public Image Image;
            public Kind Kind;
            public Vector2 Position;
            public Vector2 Velocity;
            public Color Colour;
            public float Age;
            public float Life;
            public float Spin;
            public float Phase;
        }

        private struct Pop
        {
            public Transform Target;
            public float At;
        }

        private SkeletonDataAsset skeletonData;
        private string skinName = "skin_default";
        private Sprite appleSprite;
        private int reward;

        private RectTransform card;
        private Vector2 cardRest;
        private Image dim;
        private float dimAlpha;
        private Transform title;
        private Text rewardText;
        private Sprite coinSprite;
        private RectTransform rewardCoin;

        private RectTransform worm;      // pivot = bottom centre of the head
        private SnakeSpineHead head;
        private RectTransform fxLayer;
        private RectTransform crown;
        private RectTransform flash;
        private Image flashImage;
        private readonly RectTransform[] apples = new RectTransform[3];
        private readonly RectTransform[] coins = new RectTransform[CoinCount];
        private readonly List<Particle> particles = new List<Particle>();
        private readonly Stack<Image> pool = new Stack<Image>();
        private readonly List<Pop> pops = new List<Pop>();

        private Sprite dotSprite;
        private Sprite sparkleSprite;

        private float age;
        private bool reduced;
        private bool built;
        private bool wormShown;
        private int thrown;
        private int eaten;
        private bool crowned;
        private bool settled;
        private float eatAge = 10f;
        private float nextDrift;
        private float nextSparkle;
        private float nextHop;
        private float hopAge = 10f;
        private int coinsLanded;
        private string writtenReward;

        public static void Prepare(GameObject winOverlay, SkeletonDataAsset data, string skin, Sprite apple, int coinsWon)
        {
            if (winOverlay == null || !UnityEngine.Application.isPlaying) return;
            var cardTransform = winOverlay.transform.Find("ModalCard");
            if (cardTransform == null) cardTransform = FindDeep(winOverlay.transform, "ModalCard");
            if (cardTransform == null) return;

            // This show replaces the plain pop-in and the V1-style mascot.
            var popIn = cardTransform.GetComponent<UiPopIn>();
            if (popIn != null) popIn.enabled = false;
            var mascot = cardTransform.GetComponent<PopupMascot>();
            if (mascot != null) mascot.enabled = false;

            var fx = cardTransform.GetComponent<WinPopupFx>();
            if (fx == null) fx = cardTransform.gameObject.AddComponent<WinPopupFx>();
            fx.skeletonData = data;
            fx.skinName = string.IsNullOrEmpty(skin) ? "skin_default" : skin;
            fx.appleSprite = apple;
            fx.reward = Mathf.Max(0, coinsWon);
        }

        private void OnEnable()
        {
            age = 0f;
            thrown = eaten = coinsLanded = 0;
            wormShown = crowned = settled = false;
            eatAge = hopAge = 10f;
            writtenReward = null;
            reduced = LocalProfileStore.ReducedMotion;
        }

        // Everything animates in LateUpdate: by then the children (e.g. UiPressScale) have run Awake and recorded
        // their real scale.
        private void LateUpdate()
        {
            if (!built)
            {
                Build();
                if (!built) return;
            }

            if (age <= 0f) Begin();
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            age += Mathf.Max(dt, 0.0001f);

            if (reduced)
            {
                ShowFinalPose();
                return;
            }

            AnimateCard();
            AnimateTitleAndPops();
            AnimateApples(dt);
            AnimateWorm(dt);
            AnimateCrown();
            AnimateCoins();
            AnimateParticles(dt);
        }

        private void OnDisable()
        {
            if (!built) return;
            card.anchoredPosition = cardRest;
            card.localScale = Vector3.one;
            card.localRotation = Quaternion.identity;
            if (dim != null) SetAlpha(dim, dimAlpha);
            if (title != null) title.localScale = Vector3.one;
            if (rewardCoin != null) rewardCoin.localScale = Vector3.one;
            for (var i = 0; i < pops.Count; i++)
            {
                if (pops[i].Target != null) pops[i].Target.localScale = Vector3.one;
            }

            for (var i = particles.Count - 1; i >= 0; i--) Recycle(particles[i].Image);
            particles.Clear();
            HideProps();
        }

        // ---- setup ----
        private void Build()
        {
            card = (RectTransform)transform;
            cardRest = card.anchoredPosition;
            dim = card.parent != null ? card.parent.GetComponent<Image>() : null;
            if (dim != null) dimAlpha = dim.color.a;
            title = card.Find("PopupTitle");
            var rewardTransform = FindDeep(card, "WinRewardText");
            rewardText = rewardTransform != null ? rewardTransform.GetComponent<Text>() : null;
            var coinTransform = FindDeep(card, "RewardCoin");
            if (coinTransform != null)
            {
                rewardCoin = (RectTransform)coinTransform;
                coinSprite = coinTransform.GetComponent<Image>().sprite;
            }

            AddPop("WinMoveChip", 0.55f);
            AddPop("WinRewardChip", 0.66f);
            AddPop("WinNextButton", 0.78f);
            AddPop("WinWatchAdButton", 0.9f);
            AddPop("WinLevelsButton", 1.0f);
            AddPop("WinHomeButton", 1.06f);

            dotSprite = Resources.Load<Sprite>("Fx/win_dot");
            sparkleSprite = Resources.Load<Sprite>("Fx/win_sparkle");

            worm = NewRect("WinWorm", card, Vector2.zero);
            var badge = card.Find("PopupBadge");
            if (badge != null) worm.SetSiblingIndex(badge.GetSiblingIndex() + 1);
            var headRect = NewRect("WinWormHead", worm, new Vector2(HeadHeight, HeadHeight));
            var scale = HeadHeight / RigHeight;
            headRect.localScale = new Vector3(scale, scale, 1f);
            headRect.anchoredPosition = new Vector2(-RigCentreX * scale, -RigBottom * scale);
            head = headRect.gameObject.AddComponent<SnakeSpineHead>();

            flash = NewImage("WinFlash", card, sparkleSprite, new Vector2(520f, 520f), out flashImage);
            flash.SetSiblingIndex(worm.GetSiblingIndex());

            fxLayer = NewRect("WinFxLayer", card, Vector2.zero);
            fxLayer.SetAsLastSibling();
            crown = NewImage("WinCrown", fxLayer, Resources.Load<Sprite>("Fx/win_crown"), new Vector2(132f, 103f), out _);
            crown.pivot = new Vector2(0.5f, 0.1f);
            for (var i = 0; i < apples.Length; i++)
                apples[i] = NewImage("WinApple", fxLayer, appleSprite, new Vector2(112f, 112f), out _);
            for (var i = 0; i < coins.Length; i++)
                coins[i] = NewImage("WinCoin", fxLayer, coinSprite, new Vector2(52f, 52f), out _);
            built = true;
        }

        private void Begin()
        {
            head.Initialize(skeletonData, skinName);
            if (head.SkeletonGraphic != null)
            {
                head.SkeletonGraphic.raycastTarget = false;
                head.SkeletonGraphic.UnscaledTime = true;
                head.SkeletonGraphic.Skeleton?.SetToSetupPose();
            }

            // The star badge and V1 mascot make way for the player's own worm.
            var badge = card.Find("PopupBadge");
            if (badge != null) badge.gameObject.SetActive(!head.IsInitialized);
            var oldMascot = card.Find("PopupMascot");
            if (oldMascot != null) oldMascot.gameObject.SetActive(false);

            HideProps();
            worm.gameObject.SetActive(true);
            worm.anchoredPosition = new Vector2(0f, HeadBottomY);
            worm.localScale = reduced ? Vector3.one : Vector3.zero;
            nextDrift = CrownLand + 0.5f;
            nextSparkle = CrownLand + 0.2f;
            nextHop = CrownLand + 2.4f;
        }

        private void HideProps()
        {
            if (crown != null) crown.gameObject.SetActive(false);
            if (flash != null) flash.gameObject.SetActive(false);
            foreach (var apple in apples)
                if (apple != null) apple.gameObject.SetActive(false);
            foreach (var coin in coins)
                if (coin != null) coin.gameObject.SetActive(false);
        }

        private void ShowFinalPose()
        {
            worm.localScale = Vector3.one;
            crown.gameObject.SetActive(true);
            PlaceCrown(0f);
        }

        // ---- card, title, buttons ----
        private void AnimateCard()
        {
            if (dim != null) SetAlpha(dim, dimAlpha * Mathf.Clamp01(age / 0.3f));
            var offset = 0f;
            var squash = 0f;
            var angle = 0f;
            if (age < CardDrop)
            {
                var t = age / CardDrop;
                offset = 1700f * (1f - t * t);
                squash = -0.06f * t;
            }
            else
            {
                squash = Spring(age - CardDrop, 0.1f, 8f, 20f);
                angle += Spring(age - CardDrop - 0.22f, 1.6f, 7f, 38f);   // title slam
            }

            squash += Spring(eatAge, 0.028f, 11f, 28f);
            if (crowned)
            {
                squash += Spring(age - CrownLand, 0.07f, 7f, 22f);
                angle += Spring(age - CrownLand, 2.2f, 6f, 30f);
            }

            card.anchoredPosition = cardRest + new Vector2(0f, offset);
            card.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            card.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void AnimateTitleAndPops()
        {
            if (title != null)
            {
                const float start = CardDrop;
                const float length = 0.22f;
                float s;
                if (age < start) s = 0f;
                else if (age < start + length) s = Mathf.Lerp(2.5f, 1f, Mathf.Pow((age - start) / length, 2f));
                else s = 1f + Spring(age - start - length, -0.14f, 9f, 24f);
                title.localScale = Vector3.one * s;
            }

            for (var i = 0; i < pops.Count; i++)
            {
                var t = Mathf.Clamp01((age - pops[i].At) / 0.3f);
                if (pops[i].Target == null || age > pops[i].At + 0.45f) continue;
                pops[i].Target.localScale = Vector3.one * (t <= 0f ? 0f : EaseOutBack(t));
            }
        }

        // ---- apples ----
        private float ThrowTime(int index) => FirstApple + AppleGap * index;

        private float Fatness => 1f + 0.07f * eaten;

        private void AnimateApples(float dt)
        {
            if (appleSprite == null) return;
            while (thrown < apples.Length && age >= ThrowTime(thrown)) thrown++;

            for (var i = eaten; i < thrown; i++)
            {
                var t = (age - ThrowTime(i)) / AppleFlight;
                var apple = apples[i];
                if (t >= 1f)
                {
                    apple.gameObject.SetActive(false);
                    eaten = i + 1;
                    eatAge = 0f;
                    head.PlayEat();
                    AudioManager.Play(SfxCue.AppleEat);
                    Burst(Mouth, 14);
                    continue;
                }

                var from = i == 0 ? new Vector2(-520f, 330f) : i == 1 ? new Vector2(520f, 300f) : new Vector2(-380f, 790f);
                var lift = i == 2 ? 140f : 330f;
                var p = Vector2.Lerp(from, Mouth, t);
                p.y += lift * 4f * t * (1f - t);
                apple.gameObject.SetActive(true);
                apple.anchoredPosition = p;
                apple.localRotation = Quaternion.Euler(0f, 0f, (i == 1 ? 1f : -1f) * 540f * t);
                apple.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, t * t);

                // open wide just before it arrives
                var wasBefore = (age - dt - ThrowTime(i)) / AppleFlight;
                if (t >= 0.45f && wasBefore < 0.45f) head.PlayOpenMouth();
            }
        }

        private Vector2 Mouth => new Vector2(0f, HeadBottomY + HeadHeight * 0.27f * Fatness);

        // ---- worm ----
        private void AnimateWorm(float dt)
        {
            eatAge += dt;
            hopAge += dt;
            if (age < WormUp)
            {
                worm.localScale = Vector3.zero;
                return;
            }

            if (!wormShown)
            {
                wormShown = true;
                head.PlayStart();
            }

            var since = age - WormUp;
            var rise = since < 0.36f ? EaseOutBack(since / 0.36f) : 1f;
            var wobble = Spring(since - 0.2f, 0.13f, 7f, 21f) + Spring(eatAge, 0.2f, 9f, 22f);
            if (crowned) wobble += Spring(age - CrownLand, 0.24f, 6.5f, 19f);
            wobble += Spring(hopAge - 0.4f, 0.14f, 8f, 22f);
            var breathe = 0.018f * Mathf.Sin(age * 3.4f);

            var x = Fatness * (1f + wobble - breathe);
            var y = Fatness * rise * (1f - wobble + breathe);
            worm.localScale = new Vector3(x * Mathf.Min(1f, rise * 1.4f), y, 1f);

            if (crowned && age >= nextHop)
            {
                nextHop = age + Random.Range(2.6f, 3.6f);
                hopAge = 0f;
                head.PlayAnimation("win", false);
                head.AddAnimation("idle_1", true, 0.35f);
            }

            var hop = hopAge < 0.4f ? Mathf.Sin(hopAge / 0.4f * Mathf.PI) * 46f : 0f;
            worm.anchoredPosition = new Vector2(0f, HeadBottomY + hop);
        }

        // ---- crown ----
        private void PlaceCrown(float height)
        {
            var top = worm.anchoredPosition.y + HeadHeight * 0.9f * worm.localScale.y;
            crown.anchoredPosition = new Vector2(8f, top + height);
        }

        private void AnimateCrown()
        {
            if (age < CrownStart) return;
            crown.gameObject.SetActive(true);
            if (age < CrownLand)
            {
                var t = (age - CrownStart) / CrownFall;
                PlaceCrown(620f * (1f - t * t));
                crown.localRotation = Quaternion.Euler(0f, 0f, -360f * (1f - t) - 9f);
                crown.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, t);
                return;
            }

            if (!crowned)
            {
                crowned = true;
                head.PlayAnimation("win", true);
                head.AddAnimation("idle_1", true, 1.9f);
                AudioManager.Play(SfxCue.Firework);
                if (reward > 0) AudioManager.Play(SfxCue.CoinReward);
                Cannon(new Vector2(-430f, -470f), 68f);
                Cannon(new Vector2(430f, -470f), 112f);
            }

            var since = age - CrownLand;
            PlaceCrown(0f);
            crown.localRotation = Quaternion.Euler(0f, 0f, -9f + Spring(since, 20f, 5f, 17f));
            var s = Spring(since, 0.22f, 8f, 24f);
            crown.localScale = new Vector3(1f + s, 1f - s, 1f);

            var alpha = Mathf.Clamp01(1f - since / 0.7f);
            flash.gameObject.SetActive(alpha > 0f);
            flash.anchoredPosition = crown.anchoredPosition + new Vector2(0f, 30f);
            flash.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.7f, Mathf.Sqrt(Mathf.Clamp01(since / 0.7f)));
            flash.localRotation = Quaternion.Euler(0f, 0f, since * 90f);
            flashImage.color = new Color(1f, 0.93f, 0.55f, alpha);

            if (age >= nextSparkle)
            {
                nextSparkle = age + Random.Range(0.18f, 0.42f);
                Spawn(Kind.Sparkle, crown.anchoredPosition + new Vector2(Random.Range(-100f, 100f), Random.Range(-20f, 100f)),
                    Vector2.zero, new Color(1f, 0.96f, 0.68f), Vector2.one * Random.Range(28f, 58f), 0.6f);
            }

            if (age >= nextDrift)
            {
                nextDrift = age + Random.Range(0.12f, 0.24f);
                SpawnConfetti(new Vector2(Random.Range(-450f, 450f), 850f),
                    new Vector2(Random.Range(-60f, 60f), Random.Range(-160f, -60f)), 6f);
            }
        }

        // ---- reward coins ----
        private void AnimateCoins()
        {
            if (reward <= 0 || rewardText == null || rewardCoin == null || coinSprite == null || settled) return;

            var target = (Vector2)card.InverseTransformPoint(rewardCoin.TransformPoint(rewardCoin.rect.center));
            var landed = 0;
            for (var i = 0; i < coins.Length; i++)
            {
                var t = (age - CrownLand - 0.1f - i * 0.065f) / CoinFlight;
                var visible = t > 0f && t < 1f;
                coins[i].gameObject.SetActive(visible);
                if (t >= 1f) landed++;
                if (!visible) continue;
                var from = new Vector2(0f, HeadBottomY + 120f);
                var side = (i % 2 == 0 ? 1f : -1f) * (140f + 33f * i);
                var control = from + new Vector2(side, 170f);
                var e = t * t * (3f - 2f * t);
                coins[i].anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, control, e), Vector2.Lerp(control, target, e), e);
                coins[i].localScale = new Vector3(Mathf.Max(0.18f, Mathf.Abs(Mathf.Cos(t * 14f + i))), 1f, 1f) *
                                      Mathf.Lerp(1.25f, 0.85f, t);
            }

            if (landed > coinsLanded)
            {
                coinsLanded = landed;
                Spawn(Kind.Sparkle, target, Vector2.zero, Color.white, Vector2.one * 70f, 0.3f);
            }

            // Count up in the chip. If someone else rewrote the text (rewarded ad), leave it alone.
            if (writtenReward != null && rewardText.text != writtenReward)
            {
                settled = true;
                return;
            }

            var amount = Mathf.RoundToInt(reward * (coinsLanded / (float)CoinCount));
            writtenReward = $"FIRST CLEAR  •  +{amount} COINS";
            rewardText.text = writtenReward;
            if (coinsLanded >= CoinCount) settled = true;
            rewardCoin.localScale = Vector3.one * (settled ? 1f : 1f + 0.12f * Mathf.Abs(Mathf.Sin(age * 24f)));
        }

        // ---- particles ----
        private void Burst(Vector2 at, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = Random.Range(0f, Mathf.PI * 2f);
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(220f, 560f);
                velocity.y += 120f;
                var colour = Random.value < 0.7f ? new Color32(236, 52, 70, 255) : new Color32(255, 226, 150, 255);
                Spawn(Kind.Juice, at, velocity, colour, Vector2.one * Random.Range(13f, 30f), Random.Range(0.35f, 0.65f));
            }
        }

        private void Cannon(Vector2 at, float degrees)
        {
            for (var i = 0; i < 55; i++)
            {
                var angle = (degrees + Random.Range(-17f, 17f)) * Mathf.Deg2Rad;
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(1300f, 3100f);
                SpawnConfetti(at, velocity, Random.Range(2.2f, 3.8f));
            }
        }

        private void SpawnConfetti(Vector2 at, Vector2 velocity, float life)
        {
            Spawn(Kind.Confetti, at, velocity, ConfettiColours[Random.Range(0, ConfettiColours.Length)],
                new Vector2(Random.Range(14f, 24f), Random.Range(20f, 34f)), life);
        }

        private void Spawn(Kind kind, Vector2 at, Vector2 velocity, Color colour, Vector2 size, float life)
        {
            Image image;
            if (pool.Count > 0)
            {
                image = pool.Pop();
                image.gameObject.SetActive(true);
            }
            else
            {
                NewImage("WinParticle", fxLayer, null, size, out image);
                image.gameObject.SetActive(true);
            }

            image.sprite = kind == Kind.Juice ? dotSprite : kind == Kind.Sparkle ? sparkleSprite : null;
            image.color = colour;
            var rect = image.rectTransform;
            rect.sizeDelta = size;
            rect.anchoredPosition = at;
            rect.localScale = kind == Kind.Sparkle ? Vector3.zero : Vector3.one;
            rect.localRotation = Quaternion.identity;
            particles.Add(new Particle
            {
                Rect = rect, Image = image, Kind = kind, Position = at, Velocity = velocity, Colour = colour,
                Life = life, Spin = Random.Range(-420f, 420f), Phase = Random.Range(0f, 6.28f)
            });
        }

        private void AnimateParticles(float dt)
        {
            for (var i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.Age += dt;
                if (p.Age >= p.Life || p.Position.y < -1100f)
                {
                    Recycle(p.Image);
                    particles.RemoveAt(i);
                    continue;
                }

                var t = p.Age / p.Life;
                var colour = p.Colour;
                if (p.Kind == Kind.Confetti)
                {
                    p.Velocity *= Mathf.Exp(-2.4f * dt);
                    p.Velocity.y -= 780f * dt;
                    p.Position += p.Velocity * dt;
                    p.Position.x += Mathf.Sin(p.Age * 4.5f + p.Phase) * 70f * dt;
                    var flip = Mathf.Cos(p.Age * 11f + p.Phase);
                    p.Rect.localScale = new Vector3(1f, Mathf.Max(0.12f, Mathf.Abs(flip)), 1f);
                    p.Rect.localRotation = Quaternion.Euler(0f, 0f, p.Spin * p.Age);
                    if (flip < 0f) colour *= new Color(0.72f, 0.72f, 0.72f, 1f);
                    colour.a = Mathf.Clamp01((1f - t) * 4f);
                }
                else if (p.Kind == Kind.Juice)
                {
                    p.Velocity.y -= 1500f * dt;
                    p.Position += p.Velocity * dt;
                    p.Rect.localScale = Vector3.one * (1f - t * 0.8f);
                    colour.a = 1f - t * t;
                }
                else
                {
                    p.Rect.localScale = Vector3.one * Mathf.Sin(t * Mathf.PI);
                    p.Rect.localRotation = Quaternion.Euler(0f, 0f, t * 70f);
                }

                p.Rect.anchoredPosition = p.Position;
                p.Image.color = colour;
                particles[i] = p;
            }
        }

        private void Recycle(Image image)
        {
            if (image == null) return;
            image.gameObject.SetActive(false);
            pool.Push(image);
        }

        // ---- helpers ----
        private void AddPop(string name, float at)
        {
            var target = card.Find(name);
            if (target != null) pops.Add(new Pop { Target = target, At = at });
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }

            return null;
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform NewImage(string name, Transform parent, Sprite sprite, Vector2 size, out Image image)
        {
            var rect = NewRect(name, parent, size);
            image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.raycastTarget = false;
            rect.gameObject.SetActive(false);
            return rect;
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            var colour = graphic.color;
            colour.a = alpha;
            graphic.color = colour;
        }

        // Damped wobble that starts at `time` = 0 (zero before that).
        private static float Spring(float time, float amount, float damping, float frequency)
        {
            if (time < 0f || time > 2f) return 0f;
            return amount * Mathf.Exp(-damping * time) * Mathf.Sin(frequency * time);
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.9f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
