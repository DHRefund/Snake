using SnakeApple.Infrastructure.Save;
using UnityEngine;

namespace SnakeApple.Presentation.Items
{
    // Gives a spider web a life of its own: it sways and breathes a little all the time, and wobbles like a struck trampoline
    // when something (the snake, a rock, a bomb) lands in it. Angles and scales are derived from time on every frame, so
    // repainting the cell (which resets the transform) never makes it jump. With "Reduced motion" it stays still.
    [DisallowMultipleComponent]
    public sealed class SpiderWebSway : MonoBehaviour
    {
        private const float PokeLife = 0.8f;

        private float phase;
        private float pokeAge = 99f;

        public void Configure(int seed)
        {
            phase = (seed & 255) * 0.0245f;
            enabled = true;
        }

        // Something just got caught in the web.
        public void Poke()
        {
            pokeAge = 0f;
        }

        private void LateUpdate()
        {
            if (LocalProfileStore.ReducedMotion)
            {
                transform.localScale = Vector3.one;
                transform.localEulerAngles = Vector3.zero;
                return;
            }

            var t = Time.unscaledTime + phase;
            var rotation = Mathf.Sin(t * 1.3f) * 1.8f;
            var breathe = 1f + 0.015f * Mathf.Sin(t * 2.1f);
            var sx = breathe;
            var sy = breathe;

            if (pokeAge < PokeLife)
            {
                pokeAge += Time.unscaledDeltaTime;
                var decay = Mathf.Exp(-pokeAge * 5f);
                var wobble = Mathf.Sin(pokeAge * 34f) * decay;
                sx *= 1f + 0.16f * wobble;
                sy *= 1f - 0.16f * wobble;
                rotation += wobble * 4f;
            }

            transform.localScale = new Vector3(sx, sy, 1f);
            transform.localEulerAngles = new Vector3(0f, 0f, rotation);
        }
    }
}
