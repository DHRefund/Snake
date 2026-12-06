using System;
using System.Collections.Generic;
using SnakeApple.Infrastructure.Save;
using UnityEngine;

namespace SnakeApple.Presentation.Snake
{
    // Every snake skin, in shop order. Saves refer to a skin by its id (LocalProfileStore.SelectedSkinId), so the
    // order can change freely, but an id must never be renamed once it has shipped.
    [CreateAssetMenu(menuName = "Snake & Apple/Snake Skin Catalog", fileName = "SnakeSkinCatalog")]
    public sealed class SnakeSkinCatalog : ScriptableObject
    {
        public const string ResourcePath = "SnakeSkins/SnakeSkinCatalog";

        [Serializable]
        public sealed class Entry
        {
            public string id;
            public string displayName;
            [Min(0)] public int price;
            // A Resources path, not an object reference: a skin holds dozens of sprites, so only the one being worn
            // is loaded. Leaving the scene (a single-mode load) releases it again.
            public string skinResource;
            public Sprite preview; // the shop shows every entry, so it must not touch the skin itself

            public SnakeSpriteSkin LoadSkin()
            {
                return string.IsNullOrEmpty(skinResource) ? null : Resources.Load<SnakeSpriteSkin>(skinResource);
            }
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public int Count => entries.Count;
        public Entry this[int index] => entries[index];

        public Entry Find(int index)
        {
            return index >= 0 && index < entries.Count ? entries[index] : null;
        }

        public SnakeSpriteSkin SkinAt(int index)
        {
            var entry = Find(index);
            var skin = entry != null ? entry.LoadSkin() : null;
            return skin != null && skin.IsConfigured ? skin : null;
        }

        public int IndexOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (var index = 0; index < entries.Count; index++)
            {
                if (entries[index] != null && entries[index].id == id) return index;
            }

            return -1;
        }

        public Entry FindById(string id)
        {
            return Find(IndexOf(id));
        }

        public SnakeSpriteSkin SkinById(string id)
        {
            return SkinAt(IndexOf(id));
        }

        // The skin to draw for the player: their selected skin, else the default skin, else the first usable one.
        public SnakeSpriteSkin ResolveSelectedSkin()
        {
            var skin = SkinById(LocalProfileStore.SelectedSkinId) ?? SkinById(LocalProfileStore.DefaultSkinId);
            for (var index = 0; skin == null && index < entries.Count; index++) skin = SkinAt(index);
            return skin;
        }

        // Free skins (price 0) belong to everyone; the rest must have been bought.
        public bool IsOwned(Entry entry)
        {
            return entry != null && (entry.price <= 0 || LocalProfileStore.IsSkinUnlocked(entry.id));
        }

        public void SetEntries(List<Entry> newEntries)
        {
            entries = newEntries;
        }

        public static SnakeSkinCatalog Load()
        {
            return Resources.Load<SnakeSkinCatalog>(ResourcePath);
        }
    }
}
