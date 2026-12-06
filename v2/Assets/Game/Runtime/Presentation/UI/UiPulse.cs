using UnityEngine;

namespace SnakeApple.Presentation.UI
{
    // Gentle "breathing" scale for a call-to-action button.
    public sealed class UiPulse : MonoBehaviour
    {
        [SerializeField] private float amount = 0.035f;
        [SerializeField] private float period = 1.6f;

        private Vector3 baseScale = Vector3.one;

        private void Awake() => baseScale = transform.localScale;

        private void Update()
        {
            var s = 1f + amount * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / period));
            transform.localScale = baseScale * s;
        }
    }
}
