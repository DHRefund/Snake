using UnityEngine;

namespace SnakeApple.Presentation.Items
{
    // Keeps a board object (the circular saw / spike) turning in place around its centre. The angle is derived from
    // time instead of being accumulated, so repainting the cell (which resets the rotation) never makes the blade jump
    // or stutter. The spin is a gameplay cue (it marks the saw as dangerous), so it ignores "Reduced motion".
    [DisallowMultipleComponent]
    public sealed class SpinningVisual : MonoBehaviour
    {
        private float baseAngle;
        private float degreesPerSecond = -200f;
        private float phase;

        public void Configure(float authoredAngle, float speed, float phaseDegrees)
        {
            baseAngle = authoredAngle;
            degreesPerSecond = speed;
            phase = phaseDegrees;
            enabled = true;

            // Spin around the middle of the blade, not a corner.
            if (transform is RectTransform rect) rect.pivot = new Vector2(0.5f, 0.5f);
            Apply();
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            var angle = baseAngle + phase + Mathf.Repeat(Time.unscaledTime * degreesPerSecond, 360f);
            transform.localEulerAngles = new Vector3(0f, 0f, angle);
        }
    }
}
