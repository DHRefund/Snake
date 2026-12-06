using UnityEngine;

namespace SnakeApple.Presentation.UI
{
    // Scales a fixed-size RectTransform uniformly so it fits inside its parent's rect (centred). Used for the
    // gameplay board: cells are laid out in the board's design size, and only the scale follows the space left
    // between the HUD and the controls (screen aspect, safe area, banner reserve), so nothing has to be rebuilt.
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FitToParent : MonoBehaviour
    {
        [SerializeField] private Vector2 designSize = new Vector2(1040f, 940f);
        [SerializeField] private float maxScale = 1f;

        public void Configure(Vector2 size, float max)
        {
            designSize = size;
            maxScale = max;
            Apply();
        }

        private void OnEnable() => Apply();

        private void LateUpdate() => Apply();

        private void Apply()
        {
            var parent = transform.parent as RectTransform;
            if (parent == null || designSize.x <= 0f || designSize.y <= 0f) return;
            var area = parent.rect.size;
            if (area.x <= 0f || area.y <= 0f) return;
            var scale = Mathf.Min(maxScale, area.x / designSize.x, area.y / designSize.y);
            if (Mathf.Abs(transform.localScale.x - scale) > 0.0005f)
            {
                transform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
