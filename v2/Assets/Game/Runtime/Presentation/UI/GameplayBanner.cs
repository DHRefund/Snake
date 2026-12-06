using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.Ads;
using SnakeApple.Presentation.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.UI
{
    // Gameplay's slot for the shared banner (BannerService). The space is reserved from the first frame and stays
    // reserved while the ad is loading or hidden, with a tinted strip behind it so an empty slot never looks broken.
    public sealed class GameplayBanner : MonoBehaviour
    {
        private const float ControlGapDp = 16f;
        private static readonly Color32 StripColor = new Color32(10, 40, 44, 150);

        private SafeAreaPanel safeArea;
        private GameplayScreenController gameplay;
        private Rect screenSafeArea;
        private Vector2Int screenSize;
        private RectTransform strip;
        private GameObject editorLabel;
        private float reservedHeight; // ad height in pixels; only grows while the screen stays the same

        // Awake, not Start: the layout must already be in place on the first rendered frame.
        private void Awake()
        {
            safeArea = GetComponentInChildren<SafeAreaPanel>();
            gameplay = GetComponent<GameplayScreenController>();
            if (safeArea == null || Entitlements.AdsRemoved) { enabled = false; return; }
            BannerService.EnsureStarted();
            CreateStrip();
            UpdateLayout();
        }

        private void Update()
        {
            if (safeArea == null) return;
            if (screenSafeArea != Screen.safeArea || screenSize.x != Screen.width || screenSize.y != Screen.height)
            {
                reservedHeight = 0f;
                UpdateLayout();
            }
            else if (BannerService.ExpectedHeightPixels > reservedHeight + 0.5f)
            {
                UpdateLayout(); // the real ad is taller than expected: make room rather than let it cover controls
            }

            var shouldShow = gameplay != null && !gameplay.IsGameplayOverlayOpen;
            if (editorLabel != null) editorLabel.SetActive(shouldShow);
            BannerService.SetVisible(shouldShow);
        }

        private void UpdateLayout()
        {
            screenSafeArea = Screen.safeArea;
            screenSize = new Vector2Int(Screen.width, Screen.height);
            reservedHeight = Mathf.Max(reservedHeight, BannerService.ExpectedHeightPixels);
            safeArea.SetBottomReservedPixels(reservedHeight + ControlGapDp * BannerService.Density);
            // From the bottom edge of the screen up to the top of the ad.
            strip.anchorMin = Vector2.zero;
            strip.anchorMax = new Vector2(1f, (screenSafeArea.y + reservedHeight) / Screen.height);
            strip.offsetMin = strip.offsetMax = Vector2.zero;
        }

        private void CreateStrip()
        {
            var canvas = safeArea.GetComponentInParent<Canvas>();
            var node = new GameObject("BannerStrip", typeof(RectTransform), typeof(Image));
            strip = (RectTransform)node.transform;
            strip.SetParent(canvas.transform, false);
            // Under the safe area, so popup dim layers cover the strip too.
            strip.SetSiblingIndex(safeArea.transform.GetSiblingIndex());
            var image = node.GetComponent<Image>();
            image.color = StripColor;
            image.raycastTarget = false;
#if UNITY_EDITOR
            editorLabel = new GameObject("Label", typeof(RectTransform), typeof(Text));
            editorLabel.transform.SetParent(strip, false);
            var rect = (RectTransform)editorLabel.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = editorLabel.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = "TEST BANNER";
            text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
#endif
        }

        private void OnDestroy()
        {
            BannerService.SetVisible(false); // keep the ad loaded for the next level
            if (strip != null) Destroy(strip.gameObject);
            if (safeArea != null) safeArea.SetBottomReservedPixels(0f);
        }
    }
}
