using UnityEngine;

namespace SnakeApple.Presentation.Cosmetics
{
    // Holds one full-screen backdrop painting. It lives in Resources so the painting is only loaded when played.
    public sealed class BackdropArt : ScriptableObject
    {
        public Sprite sprite;
    }
}
