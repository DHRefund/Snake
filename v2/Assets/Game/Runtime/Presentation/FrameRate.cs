using UnityEngine;

namespace SnakeApple.Presentation
{
    // Phones default to 30 fps unless a target is set.
    internal static class FrameRate
    {
        private const int Target = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            UnityEngine.Application.targetFrameRate = Target;
        }
    }
}
