using UnityEngine;

namespace SnakeApple.Presentation.UI
{
    // Slowly rotates a UI element (e.g. the light rays behind the win badge). Uses unscaled time so it keeps
    // turning while gameplay is paused.
    public sealed class UiSpin : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 18f;

        private void Update()
        {
            transform.Rotate(0f, 0f, -degreesPerSecond * Time.unscaledDeltaTime);
        }
    }
}
