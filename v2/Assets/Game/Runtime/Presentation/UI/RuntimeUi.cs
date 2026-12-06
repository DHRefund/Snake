using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.UI
{
    // Small builders for UI made at runtime (so the generated scenes need no rebuild).
    internal static class RuntimeUi
    {
        public static readonly Color Cream = new Color32(255, 249, 226, 255);
        public static readonly Color Ink = new Color32(120, 82, 40, 255);
        public static readonly Color Outline = new Color32(96, 44, 10, 255);
        public static readonly Color Green = new Color(0.55f, 0.82f, 0.45f, 1f);
        public static readonly Color Orange = new Color(1f, 0.72f, 0.3f, 1f);
        public static readonly Color Red = new Color(0.95f, 0.55f, 0.45f, 1f);

        public static RectTransform Node(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image Sliced(RectTransform rect, Sprite sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        public static Text Label(Transform parent, Font font, string name, string value, int size, Color color,
            Vector2 position, Vector2 dimensions, bool outlined)
        {
            var rect = Node(parent, name, position, dimensions);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            if (!outlined) return text;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = Outline;
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        public static Button Button(Transform parent, Sprite sprite, Font font, string name, string label, Color tint,
            Vector2 position, Vector2 size, out Text text)
        {
            var rect = Node(parent, name, position, size);
            var art = Sliced(rect, sprite, tint);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = art;
            text = Label(rect, font, "Label", label, 38, Cream, Vector2.zero, size, true);
            return button;
        }
    }
}
