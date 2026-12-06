using System.Collections;
using System.Collections.Generic;
using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.Items;
using SnakeApple.Presentation.Snake;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    /// <summary>
    /// Home screen mini-scene on a one-row "grid strip": an apple drops in, the snake (real Spine head rig +
    /// the game's own body/tail sprites) crawls in cell by cell, opens its mouth when adjacent, eats the apple,
    /// grows by one segment with a swallow bulge running down its body, then crawls off the other side. Loops.
    /// Everything reuses V2 assets: SnakeSpineHead, SnakeSpriteSkin and GameplayItemSkin.
    /// </summary>
    public sealed class HomeSnakeEatsAnimation : MonoBehaviour
    {
        private const string SnakeSkinResource = "SnakeSkins/LegacyV1SnakeSkin";
        private const string ItemSkinResource = "ItemSkins/DefaultItemSkin";

        // Tunables
        public float cellSize = 120f;
        public float stripY = -660f;
        public int appleColumn = 3;          // apple lands this many cells right of centre
        public int startingLength = 4;       // head + body + tail
        public int maxLength = 7;
        public float stepDuration = 0.34f;   // seconds per cell
        public float loopPause = 1.6f;

        private SnakeSpriteSkin skin;
        private GameplayItemSkin items;
        private RectTransform stripRoot;
        private RectTransform apple;
        private Image appleImage;
        private SnakeSpineHead head;
        private readonly List<RectTransform> segments = new List<RectTransform>(); // [0] = head ... [last] = tail
        private readonly List<Image> segmentImages = new List<Image>();
        private int length;
        private float headX;
        private float bulgeTime = 99f;       // time since the swallow started; large = no bulge

        private void Awake()
        {
            if (LocalProfileStore.ReducedMotion) return;
            skin = ResolveSkin();
            items = Resources.Load<GameplayItemSkin>(ItemSkinResource);
            if (skin == null || !skin.IsConfigured || items == null || items.AppleNormal == null)
            {
                Debug.LogWarning("[HomeSnake] Missing snake skin or apple sprite; animation disabled.");
                return;
            }

            BuildStrip();
            StartCoroutine(Loop());
        }

        // Same skin as gameplay: the player's selected skin from the catalog (it carries the neck sprite for the
        // Spine head); falls back to the default skin, the first catalog skin and finally to the legacy V1 skin.
        private static SnakeSpriteSkin ResolveSkin()
        {
            var catalog = SnakeSkinCatalog.Load();
            var chosen = catalog != null ? catalog.ResolveSelectedSkin() : null;
            if (chosen != null && chosen.IsConfigured) return chosen;
            return Resources.Load<SnakeSpriteSkin>(SnakeSkinResource);
        }

        // ---------- construction ----------

        private void BuildStrip()
        {
            var rootGo = new GameObject("SnakeStrip", typeof(RectTransform));
            rootGo.transform.SetParent(transform, false);
            stripRoot = (RectTransform)rootGo.transform;
            stripRoot.anchorMin = stripRoot.anchorMax = stripRoot.pivot = new Vector2(0.5f, 0.5f);
            stripRoot.anchoredPosition = new Vector2(0f, stripY);
            stripRoot.sizeDelta = Vector2.zero;

            // Apple first so every snake segment draws on top of it.
            var appleGo = new GameObject("Apple", typeof(RectTransform), typeof(Image));
            appleGo.transform.SetParent(stripRoot, false);
            apple = (RectTransform)appleGo.transform;
            apple.sizeDelta = new Vector2(cellSize * 0.85f, cellSize * 0.85f);
            appleImage = appleGo.GetComponent<Image>();
            appleImage.sprite = items.AppleNormal;
            appleImage.preserveAspect = true;
            appleImage.raycastTarget = false;
            apple.gameObject.SetActive(false);

            // Segments are created tail-first so the head ends up on top.
            for (var i = maxLength - 1; i >= 0; i--)
            {
                var go = new GameObject(i == 0 ? "Head" : "Segment" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(stripRoot, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(cellSize, cellSize);
                var image = go.GetComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = false;
                segments.Insert(0, rect);
                segmentImages.Insert(0, image);
            }

            // Neck underlay (same as gameplay, ADR-007): the round Spine head does not reach the flat body sprite,
            // so a neck sprite sits behind the head and bridges the gap. It is a child of the head segment and
            // is drawn first (behind the Spine head).
            if (skin.Neck != null)
            {
                var neckGo = new GameObject("SpineNeck", typeof(RectTransform), typeof(Image));
                neckGo.transform.SetParent(segments[0], false);
                var neckRect = (RectTransform)neckGo.transform;
                neckRect.anchorMin = neckRect.anchorMax = neckRect.pivot = new Vector2(0f, 0.5f);
                neckRect.localPosition = new Vector3(-cellSize * 0.5f, 0f, 0f);
                var neckSprite = skin.Neck;
                var neckAspect = neckSprite.rect.height > 0f
                    ? neckSprite.rect.width / neckSprite.rect.height
                    : 146f / 256f;
                neckRect.sizeDelta = new Vector2(cellSize * neckAspect, cellSize);
                var neckImage = neckGo.GetComponent<Image>();
                neckImage.sprite = neckSprite;
                neckImage.preserveAspect = false;
                neckImage.raycastTarget = false;
                neckRect.SetSiblingIndex(0);
            }

            // Spine head, positioned exactly like in gameplay (rig origin at the base of the head).
            var spineGo = new GameObject("SpineHead", typeof(RectTransform));
            spineGo.transform.SetParent(segments[0], false);
            var spineRect = (RectTransform)spineGo.transform;
            SnakeSpineHead.PlaceInSegment(spineRect, new Vector2(cellSize, cellSize), cellSize);
            head = spineGo.AddComponent<SnakeSpineHead>();
            head.Initialize(skin.SkeletonDataAsset, skin.SpineSkinName);
            segmentImages[0].enabled = !head.IsInitialized;
            if (!head.IsInitialized) segmentImages[0].sprite = skin.Head;
        }

        // ---------- scene ----------

        private IEnumerator Loop()
        {
            while (true)
            {
                ResetScene();
                yield return new WaitForSecondsRealtime(0.5f);

                // 1. Apple drops onto its cell.
                yield return DropApple();

                // 2. Snake crawls in until it is adjacent to the apple.
                var appleX = appleColumn * cellSize;
                while (headX < appleX - cellSize - 0.5f) yield return Step();

                // 3. Mouth opens on the last cell before the apple, then it bites.
                head.PlayOpenMouth();
                yield return new WaitForSecondsRealtime(0.28f);
                yield return Step();                       // head moves onto the apple cell
                head.PlayEat();
                StartCoroutine(Swallow());
                yield return new WaitForSecondsRealtime(0.7f);

                // 4. Crawl off to the right.
                var exitX = 540f + length * cellSize;
                while (headX < exitX) yield return Step();

                yield return new WaitForSecondsRealtime(loopPause);
            }
        }

        private void ResetScene()
        {
            length = startingLength;
            headX = -(length + 1) * cellSize - 3f * cellSize;
            bulgeTime = 99f;
            apple.gameObject.SetActive(false);
            head.PlayIdle();
            Layout();
        }

        private IEnumerator DropApple()
        {
            var targetX = appleColumn * cellSize;
            var startY = 780f;
            apple.localScale = Vector3.one;
            apple.localRotation = Quaternion.identity;
            apple.anchoredPosition = new Vector2(targetX, startY);
            apple.gameObject.SetActive(true);

            const float fall = 0.55f;
            var t = 0f;
            while (t < fall)
            {
                t += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(t / fall);
                apple.anchoredPosition = new Vector2(targetX, Mathf.Lerp(startY, 0f, k * k));
                apple.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 200f, k));
                yield return null;
            }

            // Landing squash and a small bounce.
            apple.localRotation = Quaternion.identity;
            var squash = 0f;
            const float settle = 0.4f;
            while (squash < settle)
            {
                squash += Time.unscaledDeltaTime;
                var k = squash / settle;
                var wave = Mathf.Sin(k * Mathf.PI * 3f) * (1f - k);
                apple.localScale = new Vector3(1f + wave * 0.22f, 1f - wave * 0.22f, 1f);
                apple.anchoredPosition = new Vector2(targetX, Mathf.Max(0f, Mathf.Sin(k * Mathf.PI * 2f)) * 28f * (1f - k));
                yield return null;
            }

            apple.localScale = Vector3.one;
            apple.anchoredPosition = new Vector2(targetX, 0f);
        }

        // One grid cell of movement with an ease-in-out, like a move in the real game.
        private IEnumerator Step()
        {
            var from = headX;
            var to = headX + cellSize;
            var t = 0f;
            while (t < stepDuration)
            {
                t += Time.unscaledDeltaTime;
                headX = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / stepDuration)));
                Layout();
                yield return null;
            }

            headX = to;
            Layout();

            // The apple disappears as soon as the head arrives on its cell.
            if (apple.gameObject.activeSelf && Mathf.Abs(headX - apple.anchoredPosition.x) < 1f)
            {
                StartCoroutine(AppleEaten());
            }
        }

        private IEnumerator AppleEaten()
        {
            var t = 0f;
            const float duration = 0.18f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                var k = 1f - Mathf.Clamp01(t / duration);
                apple.localScale = new Vector3(k, k, 1f);
                yield return null;
            }

            apple.gameObject.SetActive(false);
        }

        // Grows the snake by one cell and sends a bulge from head to tail.
        private IEnumerator Swallow()
        {
            if (length < maxLength) length++;
            bulgeTime = 0f;
            while (bulgeTime < length * 0.12f + 0.4f)
            {
                bulgeTime += Time.unscaledDeltaTime;
                yield return null;
            }

            bulgeTime = 99f;
        }

        // ---------- per-frame layout ----------

        private void Layout()
        {
            for (var i = 0; i < segments.Count; i++)
            {
                var rect = segments[i];
                var active = i < length;
                if (rect.gameObject.activeSelf != active) rect.gameObject.SetActive(active);
                if (!active) continue;

                rect.anchoredPosition = new Vector2(headX - i * cellSize, 0f);
                rect.localRotation = Quaternion.identity;

                var bulge = 0f;
                if (i > 0 && bulgeTime < 90f)
                {
                    var local = bulgeTime - i * 0.12f;
                    if (local > 0f && local < 0.3f) bulge = Mathf.Sin(local / 0.3f * Mathf.PI) * 0.22f;
                }

                rect.localScale = new Vector3(1f + bulge * 0.4f, 1f + bulge, 1f);

                if (i == 0) continue; // the Spine head draws itself
                var image = segmentImages[i];
                image.enabled = true;
                image.sprite = i == length - 1 ? skin.TailAt(0, i + 1) : skin.BodyAt(0, i + 1);
            }
        }
    }
}
