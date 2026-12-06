using System.Collections.Generic;
using UnityEngine;

namespace SnakeApple.Infrastructure.Save
{
    public static class LocalProfileStore
    {
        private const string CoinsKey = "profile.wallet.softCurrency";
        private const string SelectedSkinKey = "profile.cosmetics.selectedSkin"; // version 1 (index), migrated away
        private const string MusicKey = "settings.music";
        private const string SfxKey = "settings.sfx";
        private const string HapticsKey = "settings.haptics";
        private const string ReducedMotionKey = "settings.reducedMotion";

        // Coins a fresh install starts with, so new players have a real choice in the shop right away.
        // Only used while nothing has been saved yet. Test coins: Snake Apple V2 > Debug > Grant Coins.
        public const int StartingCoins = 500;

        public static int Coins
        {
            get => PlayerPrefs.GetInt(CoinsKey, StartingCoins);
            set
            {
                PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        // ---------- snake skins ----------
        // Skins are saved by their catalog id (SnakeSkinCatalog.Entry.id), so the shop order can change freely.
        // Ids are permanent: never rename one that has shipped.

        // The snake a fresh install starts with.
        public const string DefaultSkinId = "classic";

        private const string SelectedSkinIdKey = "profile.cosmetics.selectedSkinId";
        private const string SkinSaveVersionKey = "profile.cosmetics.skinSaveVersion";
        private const int SkinSaveVersion = 2;

        // Save version 1 stored the selected skin and unlocks by catalog index. This was the catalog order then;
        // it is only used to migrate those saves and must never change.
        private static readonly string[] LegacySkinIdsByIndex =
        {
            "nemo", "dog", "bird", "frog", "tiger", "bear", "unicorn", "dragon", "sorcerer", "thunder", "classic", "cat"
        };

        private static bool skinSaveChecked;

        public static string SelectedSkinId
        {
            get
            {
                EnsureSkinSaveMigrated();
                var id = PlayerPrefs.GetString(SelectedSkinIdKey, DefaultSkinId);
                return string.IsNullOrEmpty(id) ? DefaultSkinId : id;
            }
            set
            {
                EnsureSkinSaveMigrated();
                PlayerPrefs.SetString(SelectedSkinIdKey, string.IsNullOrEmpty(value) ? DefaultSkinId : value);
                PlayerPrefs.Save();
            }
        }

        // Owned by purchase (or carried over from an old save). Free skins (price 0) are owned by everyone: the
        // shop checks the price itself, the default skin is always owned here.
        public static bool IsSkinUnlocked(string skinId)
        {
            if (string.IsNullOrEmpty(skinId)) return false;
            if (skinId == DefaultSkinId) return true;
            EnsureSkinSaveMigrated();
            return PlayerPrefs.GetInt(SkinUnlockKey(skinId), 0) == 1;
        }

        public static void UnlockSkin(string skinId)
        {
            if (string.IsNullOrEmpty(skinId)) return;
            EnsureSkinSaveMigrated();
            PlayerPrefs.SetInt(SkinUnlockKey(skinId), 1);
            PlayerPrefs.Save();
        }

        // Forgets every skin purchase and the selection, as on a fresh install (editor debug tool).
        // skinIds: every id in the catalog.
        public static void ResetSkinSave(IEnumerable<string> skinIds)
        {
            foreach (var id in LegacySkinIdsByIndex) PlayerPrefs.DeleteKey(SkinUnlockKey(id));
            if (skinIds != null)
            {
                foreach (var id in skinIds)
                {
                    if (!string.IsNullOrEmpty(id)) PlayerPrefs.DeleteKey(SkinUnlockKey(id));
                }
            }

            for (var index = 0; index < LegacySkinIdsByIndex.Length; index++)
            {
                PlayerPrefs.DeleteKey(LegacySkinUnlockKey(index));
            }

            PlayerPrefs.DeleteKey(SelectedSkinKey);
            PlayerPrefs.DeleteKey(SelectedSkinIdKey);
            PlayerPrefs.SetInt(SkinSaveVersionKey, SkinSaveVersion);
            PlayerPrefs.Save();
            skinSaveChecked = true;
        }

        private static string SkinUnlockKey(string skinId) => $"profile.cosmetics.skinById.{skinId}.unlocked";

        private static string LegacySkinUnlockKey(int index) => $"profile.cosmetics.skin.{index}.unlocked";

        // Converts a version 1 (index based) save once. A player who already had a save keeps the skin they were
        // using and everything they bought; old index 0 (Clownfish) was free for them, so it stays theirs.
        private static void EnsureSkinSaveMigrated()
        {
            if (skinSaveChecked) return;
            skinSaveChecked = true;
            if (PlayerPrefs.GetInt(SkinSaveVersionKey, 1) >= SkinSaveVersion) return;

            var hadLegacySave = PlayerPrefs.HasKey(SelectedSkinKey);
            for (var index = 0; index < LegacySkinIdsByIndex.Length; index++)
            {
                var key = LegacySkinUnlockKey(index);
                if (!PlayerPrefs.HasKey(key)) continue;
                hadLegacySave = true;
                if (PlayerPrefs.GetInt(key, 0) == 1)
                {
                    PlayerPrefs.SetInt(SkinUnlockKey(LegacySkinIdsByIndex[index]), 1);
                }

                PlayerPrefs.DeleteKey(key);
            }

            if (PlayerPrefs.HasKey(SelectedSkinKey))
            {
                var index = PlayerPrefs.GetInt(SelectedSkinKey, 0);
                if (index >= 0 && index < LegacySkinIdsByIndex.Length)
                {
                    PlayerPrefs.SetString(SelectedSkinIdKey, LegacySkinIdsByIndex[index]);
                }

                PlayerPrefs.DeleteKey(SelectedSkinKey);
            }

            if (hadLegacySave)
            {
                PlayerPrefs.SetInt(SkinUnlockKey(LegacySkinIdsByIndex[0]), 1);
            }

            PlayerPrefs.SetInt(SkinSaveVersionKey, SkinSaveVersion);
            PlayerPrefs.Save();
        }

        // ThemeCatalogBuilder order is append-only; index 1 is Sandstone, the free default block theme.
        public const int DefaultBlockThemeIndex = 1;

        public static int SelectedBlockTheme
        {
            get => PlayerPrefs.GetInt("profile.cosmetics.blockTheme", DefaultBlockThemeIndex);
            set
            {
                PlayerPrefs.SetInt("profile.cosmetics.blockTheme", Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static int SelectedBackground
        {
            get => PlayerPrefs.GetInt("profile.cosmetics.background", 0);
            set
            {
                PlayerPrefs.SetInt("profile.cosmetics.background", Mathf.Max(0, value));
                PlayerPrefs.Save();
            }
        }

        public static bool IsBlockThemeUnlocked(int index)
        {
            return index == 0 || index == DefaultBlockThemeIndex ||
                   PlayerPrefs.GetInt($"profile.cosmetics.blockTheme.{index}.unlocked", 0) == 1;
        }

        public static void UnlockBlockTheme(int index)
        {
            PlayerPrefs.SetInt($"profile.cosmetics.blockTheme.{index}.unlocked", 1);
            PlayerPrefs.Save();
        }

        public static bool IsBackgroundUnlocked(int index)
        {
            return index == 0 || PlayerPrefs.GetInt($"profile.cosmetics.background.{index}.unlocked", 0) == 1;
        }

        public static void UnlockBackground(int index)
        {
            PlayerPrefs.SetInt($"profile.cosmetics.background.{index}.unlocked", 1);
            PlayerPrefs.Save();
        }

        public static bool Music
        {
            get => GetBool(MusicKey, true);
            set => SetBool(MusicKey, value);
        }

        public static bool Sfx
        {
            get => GetBool(SfxKey, true);
            set => SetBool(SfxKey, value);
        }

        public static bool Haptics
        {
            get => GetBool(HapticsKey, true);
            set => SetBool(HapticsKey, value);
        }

        public static bool ReducedMotion
        {
            get => GetBool(ReducedMotionKey, false);
            set => SetBool(ReducedMotionKey, value);
        }

        private static bool GetBool(string key, bool defaultValue)
        {
            return PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) == 1;
        }

        private static void SetBool(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}

