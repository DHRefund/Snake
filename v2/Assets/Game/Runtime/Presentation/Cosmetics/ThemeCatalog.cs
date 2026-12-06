using System;
using System.Collections.Generic;
using SnakeApple.Presentation.Blocks;
using UnityEngine;

namespace SnakeApple.Presentation.Cosmetics
{
    // Ordered block themes and gameplay backgrounds. Index = saved selection, so entries are append-only.
    // Entries whose art is not authored yet stay in the list (stable indexes) but are hidden in the shop.
    [CreateAssetMenu(menuName = "Snake & Apple/Theme Catalog", fileName = "ThemeCatalog")]
    public sealed class ThemeCatalog : ScriptableObject
    {
        public const string ResourcePath = "Themes/ThemeCatalog";

        [Serializable]
        public sealed class BlockTheme
        {
            public string id;
            public string displayName;
            [Min(0)] public int price;
            // A Resources path, not an object reference: a skin holds 48 sprites, so only the one being played is
            // loaded. Leaving gameplay (a single-mode scene load) releases it again.
            public string skinResource;
            public Sprite preview; // small standalone thumbnail, never a sprite from the skin itself

            public bool IsAvailable => !string.IsNullOrEmpty(skinResource);

            public AutotileBlockSkin LoadSkin()
            {
                return IsAvailable ? Resources.Load<AutotileBlockSkin>(skinResource) : null;
            }
        }

        [Serializable]
        public sealed class BackgroundTheme
        {
            public string id;
            public string displayName;
            [Min(0)] public int price;
            public string artResource; // Resources path of the BackdropArt, so only the selected painting is loaded
            public Sprite preview;     // small standalone thumbnail for the shop
            public AudioClip music;    // gameplay track played on this backdrop; empty = the SoundBank default

            public bool IsAvailable => !string.IsNullOrEmpty(artResource);

            public Sprite LoadArt()
            {
                var holder = IsAvailable ? Resources.Load<BackdropArt>(artResource) : null;
                return holder != null ? holder.sprite : null;
            }
        }

        [SerializeField] private List<BlockTheme> blockThemes = new List<BlockTheme>();
        [SerializeField] private List<BackgroundTheme> backgrounds = new List<BackgroundTheme>();

        public int BlockCount => blockThemes.Count;
        public int BackgroundCount => backgrounds.Count;

        public BlockTheme FindBlock(int index)
        {
            return index >= 0 && index < blockThemes.Count ? blockThemes[index] : null;
        }

        public BackgroundTheme FindBackground(int index)
        {
            return index >= 0 && index < backgrounds.Count ? backgrounds[index] : null;
        }

        public void SetEntries(List<BlockTheme> blocks, List<BackgroundTheme> backgroundList)
        {
            blockThemes = blocks;
            backgrounds = backgroundList;
        }

        public static ThemeCatalog Load()
        {
            return Resources.Load<ThemeCatalog>(ResourcePath);
        }
    }
}
