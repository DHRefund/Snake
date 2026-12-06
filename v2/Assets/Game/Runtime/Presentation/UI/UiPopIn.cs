using UnityEngine;

namespace SnakeApple.Presentation.UI
{
    // Pops a popup card in each time it is enabled: scale 0.8 -> 1 with a small overshoot (unscaled time).
    public sealed class UiPopIn : MonoBehaviour
    {
        [SerializeField] private float duration = 0.28f;

        private float elapsed;

        private void OnEnable()
        {
            elapsed = 0f;
            transform.localScale = Vector3.one * 0.8f;
        }

        private void Update()
        {
            if (elapsed >= duration) return;
            elapsed += Time.unscaledDeltaTime;
            var t = Mathf.Clamp01(elapsed / duration);
            // easeOutBack
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            var eased = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, eased);
        }
    }
}
