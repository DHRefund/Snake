using SnakeApple.Infrastructure.Save;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Items
{
    // Brings the exit portal to life. Lives on a separate "rays" object drawn just behind the portal disc: a soft burst of
    // light that turns slowly and pulses once the exit is open, while the disc itself keeps swirling (faster when open,
    // almost still while locked). Unlock() plays the wake-up flash when the last apple is eaten; Swallow() spins the portal
    // up while the snake is pulled in. Angles are derived from time, so repaints (which reset the disc) never make it jump.
    [DisallowMultipleComponent]
    public sealed class ExitPortalFx : MonoBehaviour
    {
        private const float UnlockLife = 0.7f;

        private RectTransform disc;
        private Image raysImage;
        private RectTransform rays;
        private float phase;
        private bool open;
        private float unlockAge = 99f;
        private float spinBoostUntil;
        private float cell = 64f;

        public static ExitPortalFx Create(RectTransform parent, Sprite raysSprite)
        {
            var node = new GameObject("ExitRays", typeof(RectTransform), typeof(Image));
            node.transform.SetParent(parent, false);
            var fx = node.AddComponent<ExitPortalFx>();
            fx.rays = (RectTransform)node.transform;
            fx.rays.anchorMin = fx.rays.anchorMax = fx.rays.pivot = new Vector2(0.5f, 0.5f);
            fx.raysImage = node.GetComponent<Image>();
            fx.raysImage.sprite = raysSprite;
            fx.raysImage.raycastTarget = false;
            fx.raysImage.color = new Color(1f, 0.9f, 0.6f, 0f);
            return fx;
        }

        // disc: the portal's own visual (the spiral). position: its centre in the same parent. open: exit available.
        public void Configure(RectTransform spiral, Vector2 position, float cellSize, bool exitOpen, int seed)
        {
            disc = spiral;
            cell = Mathf.Max(8f, cellSize);
            open = exitOpen;
            phase = (seed & 255) * 0.0245f;
            rays.anchoredPosition = position;
            rays.sizeDelta = new Vector2(cell * 2.5f, cell * 2.5f);
            enabled = true;
        }

        // The last apple was eaten: wake the portal with a flash.
        public void Unlock()
        {
            unlockAge = 0f;
        }

        // The snake is being pulled in: spin faster for a moment.
        public void Swallow(float seconds)
        {
            spinBoostUntil = Time.unscaledTime + seconds;
            unlockAge = 0f;
        }

        private void LateUpdate()
        {
            var calm = LocalProfileStore.ReducedMotion;
            var t = Time.unscaledTime + phase;
            var boosted = Time.unscaledTime < spinBoostUntil;

            var spin = calm ? 0f : boosted ? 540f : open ? 38f : 7f;
            var discAngle = calm ? 0f : Mathf.Repeat(t * spin, 360f);
            var pulse = calm ? 1f : 1f + (open ? 0.035f : 0.012f) * Mathf.Sin(t * (open ? 2.4f : 1.2f));

            var flash = 0f;
            if (unlockAge < UnlockLife)
            {
                unlockAge += Time.unscaledDeltaTime;
                var k = Mathf.Clamp01(unlockAge / UnlockLife);
                flash = Mathf.Pow(1f - k, 1.4f);
                pulse *= 1f + 0.22f * Mathf.Sin(Mathf.Clamp01(k / 0.5f) * Mathf.PI) * (1f - k);
            }

            if (disc != null)
            {
                disc.localEulerAngles = new Vector3(0f, 0f, discAngle);
                disc.localScale = Vector3.one * pulse;
            }

            var raysAlpha = (open || boosted ? 0.55f + (calm ? 0f : 0.15f * Mathf.Sin(t * 1.9f)) : 0f) + flash * 0.9f;
            raysImage.color = new Color(1f, 0.9f, 0.6f, Mathf.Clamp01(raysAlpha));
            rays.localEulerAngles = new Vector3(0f, 0f, calm ? 0f : -t * 14f);
            rays.localScale = Vector3.one * (1f + flash * 0.9f + (calm ? 0f : 0.05f * Mathf.Sin(t * 1.4f)));
        }
    }
}
