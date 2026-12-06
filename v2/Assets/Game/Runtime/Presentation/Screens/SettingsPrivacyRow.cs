using SnakeApple.Presentation.Ads;
using SnakeApple.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    // Privacy row at the bottom of the settings card, built at runtime (like SettingsCreditsPanel) in place of the
    // scene's PrivacyText placeholder:
    // - PRIVACY POLICY opens AppLinks.PrivacyPolicyUrl (hidden while the URL is not set);
    // - AD PRIVACY reopens Google's consent form; it is shown only when UMP says the player must be offered it.
    internal sealed class SettingsPrivacyRow
    {
        private static readonly Color Cream = new Color32(255, 249, 226, 255);
        private static readonly Color Outline = new Color32(96, 44, 10, 255);
        private static readonly Color ButtonTint = new Color(0.55f, 0.82f, 0.45f, 1f);

        private readonly GameObject policyButton;
        private readonly GameObject adPrivacyButton;

        public SettingsPrivacyRow(Transform screenRoot)
        {
            var placeholder = UiLookup.FindOptional<Text>(screenRoot, "PrivacyText");
            var cardImage = UiLookup.FindOptional<Image>(screenRoot, "SettingsCard");
            if (placeholder == null || cardImage == null) return;

            placeholder.gameObject.SetActive(false);
            var parent = placeholder.transform.parent;
            var y = ((RectTransform)placeholder.transform).anchoredPosition.y;
            var font = UiLookup.FontOf(screenRoot, "MusicToggleTitle");

            if (!string.IsNullOrEmpty(AppLinks.PrivacyPolicyUrl))
            {
                policyButton = CreateButton(parent, cardImage.sprite, font, "PrivacyPolicyButton", "PRIVACY POLICY", y);
                policyButton.GetComponent<Button>().onClick.AddListener(() => UnityEngine.Application.OpenURL(AppLinks.PrivacyPolicyUrl));
            }

            adPrivacyButton = CreateButton(parent, cardImage.sprite, font, "AdPrivacyButton", "AD PRIVACY", y);
            adPrivacyButton.GetComponent<Button>().onClick.AddListener(() => AdsService.ShowPrivacyOptions());
            Layout();
        }

        // Call every frame: consent status arrives asynchronously after launch.
        public void Refresh()
        {
            if (adPrivacyButton == null) return;
            if (adPrivacyButton.activeSelf != AdsService.PrivacyOptionsRequired) Layout();
        }

        private void Layout()
        {
            var showAd = AdsService.PrivacyOptionsRequired;
            if (adPrivacyButton != null) adPrivacyButton.SetActive(showAd);
            var both = showAd && policyButton != null;
            SetX(policyButton, both ? -210f : 0f);
            SetX(adPrivacyButton, both ? 210f : 0f);
        }

        private static void SetX(GameObject button, float x)
        {
            if (button == null) return;
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        private static GameObject CreateButton(Transform parent, Sprite sprite, Font font, string name, string label, float y)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var art = node.AddComponent<Image>();
            art.sprite = sprite;
            art.type = Image.Type.Sliced;
            art.color = ButtonTint;
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(380, 96);
            var button = node.AddComponent<Button>();
            button.targetGraphic = art;

            var textNode = new GameObject("Label", typeof(RectTransform));
            textNode.transform.SetParent(node.transform, false);
            var text = textNode.AddComponent<Text>();
            text.font = font;
            text.text = label;
            text.fontSize = 32;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Cream;
            text.raycastTarget = false;
            var textRect = (RectTransform)textNode.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            var outline = textNode.AddComponent<Outline>();
            outline.effectColor = Outline;
            outline.effectDistance = new Vector2(2f, -2f);
            return node;
        }
    }
}
