using System.Collections.Generic;
using SnakeApple.Infrastructure.Save;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Snake
{
    // The lose popup's little show, built on top of PopupMascot (play mode only, unscaled time):
    //  1. the worm drops in from above with a shocked face, lands with a squash and a "bonk" (hit_wall) that
    //     wobbles the card, then starts crying (end_lose_new, looping);
    //  2. a sad storm cloud puffs in over its head and rains on it: drops fall and splash on its head and beside it;
    //  3. every few seconds the cloud flashes and a lightning bolt flickers under it.
    // Reduced motion skips the drop, the wobble and the lightning; the cloud and rain stay.
    [RequireComponent(typeof(PopupMascot))]
    public sealed class LosePopupFx : MonoBehaviour
    {
        private const float DropHeight = 360f;
        private const float FallTime = 0.36f;
        private const float CloudDelay = 0.3f;   // after landing
        private const float RainDelay = 0.25f;   // after the cloud
        private const float HeadHalfWidth = 118f;

        private struct Drop
        {
            public RectTransform Rect;
            public Image Image;
            public float Speed;
            public float StopY;
            public bool OnHead;
        }

        private struct Splash
        {
            public RectTransform Rect;
            public Image Image;
            public float Age;
        }

        private PopupMascot mascot;
        private RectTransform mascotRect;
        private Vector2 mascotRest;
        private Vector3 mascotScale;
        private bool hasRest;

        private RectTransform fxLayer;
        private RectTransform cloud;
        private Image cloudImage;
        private RectTransform bolt;
        private Image boltImage;
        private Sprite dropSprite;
        private Sprite splashSprite;

        private readonly List<Drop> drops = new List<Drop>();
        private readonly List<Splash> splashes = new List<Splash>();
        private readonly Stack<GameObject> pool = new Stack<GameObject>();

        private float age;
        private bool started;
        private bool landed;
        private bool reduced;
        private float nextDrop;
        private float nextBolt;
        private float boltAge = -1f;

        private float LandTime => reduced ? 0f : FallTime;
        private Vector2 MascotBottom => hasRest ? mascotRest : Vector2.zero;
        private float HeadTop => MascotBottom.y + 228f;

        private void OnEnable()
        {
            if (!UnityEngine.Application.isPlaying) return;
            age = 0f;
            started = false;
            landed = false;
            boltAge = -1f;
            reduced = LocalProfileStore.ReducedMotion;
        }

        private void OnDisable()
        {
            transform.localRotation = Quaternion.identity;
            if (mascotRect != null && hasRest)
            {
                mascotRect.anchoredPosition = mascotRest;
                mascotRect.localScale = mascotScale;
            }

            for (var i = 0; i < drops.Count; i++) Recycle(drops[i].Rect.gameObject);
            for (var i = 0; i < splashes.Count; i++) Recycle(splashes[i].Rect.gameObject);
            drops.Clear();
            splashes.Clear();
            if (cloud != null) cloud.gameObject.SetActive(false);
            if (bolt != null) bolt.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!started && !TryStart()) return;
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            age += dt;

            AnimateMascot();
            AnimateCard();
            AnimateCloud(dt);
            AnimateRain(dt);
        }

        private bool TryStart()
        {
            if (mascot == null) mascot = GetComponent<PopupMascot>();
            var head = mascot != null ? mascot.Head : null;
            if (head == null || !head.IsInitialized) return false;

            mascotRect = (RectTransform)head.transform;
            if (!hasRest)
            {
                mascotRest = mascotRect.anchoredPosition;
                mascotScale = mascotRect.localScale;
                hasRest = true;
            }

            BuildFx();
            started = true;
            if (reduced)
            {
                Land(head);
            }
            else
            {
                head.PlayAnimation("die", false); // wide shocked eyes while falling
                mascotRect.anchoredPosition = mascotRest + new Vector2(0f, DropHeight);
            }

            nextDrop = LandTime + CloudDelay + RainDelay;
            nextBolt = LandTime + CloudDelay + 1.3f;
            return true;
        }

        private void Land(SnakeSpineHead head)
        {
            landed = true;
            head.PlayAnimation("hit_wall", false);
            head.AddAnimation("end_lose_new", true, 0f);
        }

        // ---- worm: fall, squash on landing ----
        private void AnimateMascot()
        {
            if (reduced) return;
            if (age < FallTime)
            {
                var t = age / FallTime;
                mascotRect.anchoredPosition = mascotRest + new Vector2(0f, DropHeight * (1f - t * t));
                // a little stretch while falling fast
                mascotRect.localScale = Vector3.Scale(mascotScale, new Vector3(1f - 0.08f * t, 1f + 0.1f * t, 1f));
                return;
            }

            if (!landed) Land(mascot.Head);
            var s = age - FallTime;
            var k = Mathf.Exp(-7f * s) * Mathf.Cos(19f * s);
            mascotRect.localScale = Vector3.Scale(mascotScale, new Vector3(1f + 0.16f * k, 1f - 0.2f * k, 1f));
            // tiny rebound hop
            var hop = s < 0.32f ? Mathf.Sin(s / 0.32f * Mathf.PI) * 22f * (s > 0.08f ? 1f : 0f) : 0f;
            mascotRect.anchoredPosition = mascotRest + new Vector2(0f, hop);
        }

        // ---- card: wobble on the bonk, tiny shake on thunder ----
        private void AnimateCard()
        {
            if (reduced) return;
            var angle = 0f;
            if (age >= FallTime)
            {
                var s = age - FallTime;
                angle += 3.2f * Mathf.Exp(-5.5f * s) * Mathf.Sin(26f * s);
            }

            if (boltAge >= 0f && boltAge < 0.35f) angle += 0.7f * Mathf.Sin(boltAge * 70f) * (1f - boltAge / 0.35f);
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // ---- storm cloud ----
        private void AnimateCloud(float dt)
        {
            var since = age - LandTime - CloudDelay;
            if (since < 0f)
            {
                cloud.gameObject.SetActive(false);
                return;
            }

            cloud.gameObject.SetActive(true);
            var pop = since < 0.4f ? EaseOutBack(since / 0.4f) : 1f;
            var breathe = 1f + 0.025f * Mathf.Sin(since * 3.1f);
            cloud.localScale = new Vector3(pop * breathe, pop * (2f - breathe), 1f);
            cloud.anchoredPosition = new Vector2(Mathf.Sin(since * 1.3f) * 10f,
                HeadTop + 150f + Mathf.Sin(since * 2.2f) * 6f + (1f - Mathf.Min(1f, since / 0.4f)) * 30f);
            var alpha = Mathf.Clamp01(since / 0.2f);

            // lightning
            if (!reduced && age >= nextBolt && boltAge < 0f)
            {
                boltAge = 0f;
                nextBolt = age + Random.Range(2.6f, 4.2f);
                bolt.localScale = new Vector3(Random.value < 0.5f ? -1f : 1f, 1f, 1f);
                bolt.anchoredPosition = new Vector2(Random.Range(-60f, 60f), -128f);
            }

            var flash = 0f;
            if (boltAge >= 0f)
            {
                boltAge += dt;
                // on - off - on flicker, then gone
                var on = boltAge < 0.07f || (boltAge > 0.11f && boltAge < 0.26f);
                bolt.gameObject.SetActive(on);
                flash = on ? 1f : 0.3f;
                if (boltAge > 0.45f)
                {
                    boltAge = -1f;
                    bolt.gameObject.SetActive(false);
                }
            }
            else
            {
                bolt.gameObject.SetActive(false);
            }

            cloudImage.color = Color.Lerp(new Color(1f, 1f, 1f, alpha), new Color(1.6f, 1.6f, 1.3f, alpha), flash);
        }

        // ---- rain + splashes ----
        private void AnimateRain(float dt)
        {
            if (cloud.gameObject.activeSelf && age >= nextDrop)
            {
                nextDrop = age + Random.Range(0.05f, 0.11f);
                SpawnDrop();
            }

            for (var i = drops.Count - 1; i >= 0; i--)
            {
                var drop = drops[i];
                drop.Speed += 1400f * dt;
                var p = drop.Rect.anchoredPosition;
                p.y -= drop.Speed * dt;
                if (p.y <= drop.StopY)
                {
                    SpawnSplash(new Vector2(p.x, drop.StopY), drop.OnHead);
                    Recycle(drop.Rect.gameObject);
                    drops.RemoveAt(i);
                    continue;
                }

                drop.Rect.anchoredPosition = p;
                drops[i] = drop;
            }

            for (var i = splashes.Count - 1; i >= 0; i--)
            {
                var splash = splashes[i];
                splash.Age += dt;
                const float life = 0.3f;
                if (splash.Age >= life)
                {
                    Recycle(splash.Rect.gameObject);
                    splashes.RemoveAt(i);
                    continue;
                }

                var t = splash.Age / life;
                splash.Rect.localScale = new Vector3(0.5f + 0.7f * t, 0.6f + 0.5f * Mathf.Sin(t * Mathf.PI), 1f);
                splash.Image.color = new Color(1f, 1f, 1f, 1f - t * t);
                splashes[i] = splash;
            }
        }

        private void SpawnDrop()
        {
            var x = cloud.anchoredPosition.x + Random.Range(-115f, 115f);
            var onHead = Mathf.Abs(x) < HeadHalfWidth * 0.92f;
            // The head's crown is roughly an ellipse: drops land on it, the rest fall past its sides.
            var stopY = onHead
                ? MascotBottom.y + 228f * Mathf.Sqrt(Mathf.Max(0f, 1f - (x / HeadHalfWidth) * (x / HeadHalfWidth))) + 10f
                : MascotBottom.y + 10f;
            stopY = Mathf.Max(stopY, MascotBottom.y + 10f);
            var go = Take("RainDrop", dropSprite, new Vector2(15f, 25f));
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = new Vector2(x, cloud.anchoredPosition.y - 55f);
            rect.localScale = Vector3.one * Random.Range(0.8f, 1.15f);
            var image = go.GetComponent<Image>();
            image.color = Color.white;
            drops.Add(new Drop { Rect = rect, Image = image, Speed = Random.Range(260f, 380f), StopY = stopY, OnHead = onHead });
        }

        private void SpawnSplash(Vector2 at, bool onHead)
        {
            var go = Take("RainSplash", splashSprite, new Vector2(44f, 26f));
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = at + new Vector2(0f, 6f);
            rect.localScale = Vector3.one * 0.5f;
            splashes.Add(new Splash { Rect = rect, Image = go.GetComponent<Image>(), Age = 0f });
        }

        // ---- objects ----
        private void BuildFx()
        {
            if (fxLayer != null) return;
            dropSprite = Resources.Load<Sprite>("Fx/raindrop");
            splashSprite = Resources.Load<Sprite>("Fx/rain_splash");

            // Rain draws over the worm (it falls on its head); the cloud draws over the rain.
            fxLayer = NewRect("LoseRainFx", transform, Vector2.zero);
            fxLayer.SetSiblingIndex(mascotRect.GetSiblingIndex() + 1);
            fxLayer.anchorMin = fxLayer.anchorMax = fxLayer.pivot = new Vector2(0.5f, 0.5f);

            cloud = NewRect("LoseCloud", transform, new Vector2(300f, 190f));
            cloud.SetSiblingIndex(fxLayer.GetSiblingIndex() + 1);
            cloudImage = cloud.gameObject.AddComponent<Image>();
            cloudImage.sprite = Resources.Load<Sprite>("Fx/rain_cloud");
            cloudImage.raycastTarget = false;

            // The bolt hangs under the cloud and behind it: a holder sibling (just before the rain) follows the
            // cloud in LateUpdate, since a child of the cloud would draw over it.
            cloudFollower = NewRect("LoseBoltHolder", transform, Vector2.zero);
            cloudFollower.SetSiblingIndex(fxLayer.GetSiblingIndex());
            bolt = NewRect("LoseBolt", cloudFollower, new Vector2(84f, 140f));
            boltImage = bolt.gameObject.AddComponent<Image>();
            boltImage.sprite = Resources.Load<Sprite>("Fx/lightning");
            boltImage.raycastTarget = false;
            bolt.gameObject.SetActive(false);
            cloud.gameObject.SetActive(false);
        }

        private RectTransform cloudFollower;

        private void LateUpdate()
        {
            if (cloudFollower == null || cloud == null) return;
            cloudFollower.anchoredPosition = cloud.anchoredPosition;
            cloudFollower.gameObject.SetActive(cloud.gameObject.activeSelf);
        }

        private GameObject Take(string name, Sprite sprite, Vector2 size)
        {
            GameObject go;
            if (pool.Count > 0)
            {
                go = pool.Pop();
                go.SetActive(true);
            }
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(fxLayer, false);
                go.GetComponent<Image>().raycastTarget = false;
            }

            go.name = name;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = size;
            go.GetComponent<Image>().sprite = sprite;
            return go;
        }

        private void Recycle(GameObject go)
        {
            go.SetActive(false);
            pool.Push(go);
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

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
