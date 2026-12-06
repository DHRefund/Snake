using SnakeApple.Presentation.Store;
using SnakeApple.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    // NO ADS next to the CREDITS button. Hidden until the store offers the product, and once it is owned.
    internal sealed class SettingsRemoveAdsButton
    {
        private readonly RectTransform credits;
        private readonly GameObject button;
        private readonly Text label;

        public SettingsRemoveAdsButton(Transform screenRoot)
        {
            var card = UiLookup.FindOptional<Image>(screenRoot, "SettingsCard");
            credits = UiLookup.FindOptional<RectTransform>(screenRoot, "CreditsButton");
            if (card == null || credits == null) return;

            var font = UiLookup.FontOf(screenRoot, "MusicToggleTitle");
            var created = RuntimeUi.Button(credits.parent, card.sprite, font, "RemoveAdsButton", "NO ADS",
                RuntimeUi.Green, Vector2.zero, new Vector2(500f, 120f), out label);
            created.onClick.AddListener(RemoveAdsStore.Buy);
            button = created.gameObject;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = credits.anchorMin;
            rect.anchoredPosition = new Vector2(230f, credits.anchoredPosition.y);
            button.SetActive(false);
            Refresh();
        }

        // Call every frame: the store answers asynchronously.
        public void Refresh()
        {
            if (button == null) return;
            var show = RemoveAdsStore.CanBuy;
            if (show) label.text = $"NO ADS  {RemoveAdsStore.Backend.PriceLabel}";
            if (button.activeSelf == show) return;
            button.SetActive(show);
            credits.anchoredPosition = new Vector2(show ? -270f : 0f, credits.anchoredPosition.y);
        }
    }
}
