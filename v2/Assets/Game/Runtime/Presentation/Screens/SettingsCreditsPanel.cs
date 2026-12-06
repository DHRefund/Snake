using SnakeApple.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    // Credits popup of the Settings screen. Built at runtime from the sprites the scene already uses, so no scene edit is
    // needed: a CREDITS button under the settings card opens a dimmed overlay with the credit lines and a close button.
    internal sealed class SettingsCreditsPanel
    {
        private static readonly Color WarmInk = new Color32(70, 40, 20, 255);
        private static readonly Color Cream = new Color32(255, 249, 226, 255);
        private static readonly Color Outline = new Color32(96, 44, 10, 255);

        private const string CreditsText =
            "SNAKE & APPLE: PUZZLE ADVENTURE\n" +
            "by " + AppLinks.StudioName + "\n" +
            "\n" +
            "MUSIC by Kevin MacLeod (incompetech.com)\n" +
            "Boogie Party\n" +
            "Casa Bossa Nova\n" +
            "Desert City\n" +
            "Enchanted Valley\n" +
            "Aerosol of my Love\n" +
            "Secret of Tiki Island\n" +
            "Desert of Lost Souls\n" +
            "Frost Waltz (Alternate)\n" +
            "Trouble with Tribals\n" +
            "Dance of the Sugar Plum Fairy\n" +
            "Cattails\n" +
            "Minstrel Guild\n" +
            "Ishikari Lore\n" +
            "Licensed under Creative Commons: By Attribution 4.0\n" +
            "creativecommons.org/licenses/by/4.0\n" +
            "\n" +
            "Thank you for playing!";

        private readonly GameObject overlay;

        public SettingsCreditsPanel(Transform screenRoot)
        {
            var cardImage = UiLookup.FindOptional<Image>(screenRoot, "SettingsCard");
            var backImage = UiLookup.FindOptional<Image>(screenRoot, "BackButton");
            if (cardImage == null || backImage == null) return;

            var parent = cardImage.transform.parent;
            var font = UiLookup.FontOf(screenRoot, "MusicToggleTitle");        // display font (LilitaOne)
            var bodyFont = UiLookup.FontOf(screenRoot, "MusicToggleSubtitle"); // body font (Nunito)

            // Dimmed overlay that swallows taps.
            overlay = NewNode("CreditsOverlay", parent);
            var dim = overlay.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.08f, 0.08f, 0.8f);
            Stretch((RectTransform)overlay.transform);
            FullScreenDim.Attach(overlay);

            var card = NewNode("CreditsCard", overlay.transform);
            var cardArt = card.AddComponent<Image>();
            cardArt.sprite = cardImage.sprite;
            cardArt.type = Image.Type.Sliced;
            Place((RectTransform)card.transform, new Vector2(0f, 20f), new Vector2(900, 1280));

            AddText(card.transform, font, "CreditsTitle", "CREDITS", 56, Cream, new Vector2(0, 555), new Vector2(760, 90), true);
            AddText(card.transform, bodyFont, "CreditsBody", CreditsText, 29, WarmInk, new Vector2(0, 35), new Vector2(780, 880), false);

            var close = NewNode("CreditsCloseButton", card.transform);
            var closeArt = close.AddComponent<Image>();
            closeArt.sprite = backImage.sprite;
            closeArt.preserveAspect = true;
            Place((RectTransform)close.transform, new Vector2(0f, -550f), new Vector2(200, 200));
            var closeButton = close.AddComponent<Button>();
            closeButton.targetGraphic = closeArt;
            closeButton.onClick.AddListener(Hide);

            overlay.SetActive(false);

            // Opening button under the settings card.
            var open = NewNode("CreditsButton", parent);
            var openArt = open.AddComponent<Image>();
            openArt.sprite = cardImage.sprite;
            openArt.type = Image.Type.Sliced;
            openArt.color = new Color(1f, 0.78f, 0.35f, 1f);
            var rect = (RectTransform)open.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 190f);
            rect.sizeDelta = new Vector2(420, 120);
            var openButton = open.AddComponent<Button>();
            openButton.targetGraphic = openArt;
            openButton.onClick.AddListener(Show);
            AddText(open.transform, font, "Label", "CREDITS", 44, Cream, Vector2.zero, new Vector2(400, 100), true);
        }

        public bool IsOpen => overlay != null && overlay.activeSelf;

        public void Show()
        {
            if (overlay == null) return;
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (overlay != null) overlay.SetActive(false);
        }

        private static GameObject NewNode(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            return node;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void AddText(Transform parent, Font font, string name, string value, int size, Color color,
            Vector2 position, Vector2 dimensions, bool outlined)
        {
            var node = NewNode(name, parent);
            var text = node.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Place((RectTransform)node.transform, position, dimensions);
            if (!outlined) return;
            var outline = node.AddComponent<Outline>();
            outline.effectColor = Outline;
            outline.effectDistance = new Vector2(3f, -3f);
        }
    }
}
