using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.UI
{
    // Sprite pair for a tab button: the screen calls Apply with the tab's state.
    public sealed class TabVisual : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private Sprite selectedSprite;
        [SerializeField] private Sprite normalSprite;

        public void Configure(Image target, Sprite selected, Sprite normal)
        {
            image = target;
            selectedSprite = selected;
            normalSprite = normal;
        }

        public void Apply(bool selected, bool unlocked)
        {
            if (image == null) return;
            var sprite = selected ? selectedSprite : normalSprite;
            if (sprite != null) image.sprite = sprite;
            image.color = unlocked ? Color.white : new Color(0.62f, 0.64f, 0.68f, 1f);
        }
    }
}
