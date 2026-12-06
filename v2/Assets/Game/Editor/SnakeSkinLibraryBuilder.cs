using System.Collections.Generic;
using SnakeApple.Presentation.Snake;
using UnityEditor;
using UnityEngine;

namespace SnakeApple.Editor
{
    // Builds the SnakeSpriteSkin assets for the V1 skins and the ordered SnakeSkinCatalog.
    // Source sprites live in Content/Sprites/Snake/Skins/<key>/ (head, preview, body_0-7, corner_0-7, tail_0-7).
    [InitializeOnLoad]
    public static class SnakeSkinLibraryBuilder
    {
        private const string SpritesRoot = "Assets/Game/Content/Sprites/Snake/Skins/";
        private const string ResourcesFolder = "Assets/Game/Resources/SnakeSkins";
        private const int PhaseCount = 8;

        private readonly struct Definition
        {
            public Definition(string id, string displayName, int price, string spriteKey, string spineSkin, string existingAsset,
                string trail = "")
            {
                Trail = trail;
                Id = id;
                DisplayName = displayName;
                Price = price;
                SpriteKey = spriteKey;
                SpineSkin = spineSkin;
                ExistingAsset = existingAsset;
            }

            public string Id { get; }
            public string DisplayName { get; }
            public int Price { get; }
            public string SpriteKey { get; }
            public string SpineSkin { get; }
            public string ExistingAsset { get; }
            public string Trail { get; }
        }

        // Shop order. Saves store the id (first argument), so the order can change, but never rename an id.
        // Classic, the free default skin (LocalProfileStore.DefaultSkinId), comes first.
        private static readonly Definition[] Definitions =
        {
            new Definition("classic", "Classic", 0, "default", "skin_default", null),
            new Definition("nemo", "Clownfish", 0, "nemo", "skin_nemo", null),
            new Definition("dog", "Puppy", 150, "dog", "skin_dog", null),
            new Definition("bird", "Birdie", 200, "bird", "skin_bird", null),
            new Definition("frog", "Froggy", 250, "frog", "skin_frog", null),
            new Definition("tiger", "Tiger", 300, "tiger", "skin_tiger", null),
            new Definition("bear", "Bear", 350, "bear", "skin_bear", null),
            new Definition("unicorn", "Unicorn", 450, "unicorn", "skin_unicorn", null),
            new Definition("dragon", "Dragon", 550, "dragon", "skin_dragon", null),
            new Definition("sorcerer", "Sorcerer", 600, "doctor_strange", "skin_docter_strange", null),
            new Definition("thunder", "Thunder", 700, "thor", "skin_thor", null),
            // V2 original: the unicorn rig in an icy palette (own atlas page, skeleton_3.png).
            new Definition("frost_unicorn", "Frost Unicorn", 900, "frost_unicorn", "skin_frost_unicorn", null, SnakeTrailFx.Snow),
            new Definition("cat", "Kitty", 100, "cat", "skin_cat", null)
        };

        static SnakeSkinLibraryBuilder()
        {
            // update, not delayCall: delayCall can sit unprocessed until an unfocused editor is clicked.
            EditorApplication.update += BuildIfNeeded;
        }

        [MenuItem("Snake Apple V2/Build Snake Skin Library")]
        public static void BuildFromMenu()
        {
            Build();
        }

        private static void BuildIfNeeded()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EditorApplication.update -= BuildIfNeeded;
            var catalog = AssetDatabase.LoadAssetAtPath<SnakeSkinCatalog>(CatalogPath);
            if (catalog == null || !MatchesDefinitions(catalog)) Build();
        }

        private static bool MatchesDefinitions(SnakeSkinCatalog catalog)
        {
            if (catalog.Count != Definitions.Length) return false;
            for (var index = 0; index < Definitions.Length; index++)
            {
                if (catalog[index] == null || catalog[index].id != Definitions[index].Id) return false;
                var skin = catalog[index].LoadSkin();
                if (skin == null || skin.TrailEffect != Definitions[index].Trail) return false;
            }

            return true;
        }

        private static string CatalogPath => ResourcesFolder + "/SnakeSkinCatalog.asset";

        private static void Build()
        {
            var entries = new List<SnakeSkinCatalog.Entry>();
            foreach (var definition in Definitions)
            {
                var skin = definition.ExistingAsset != null
                    ? AssetDatabase.LoadAssetAtPath<SnakeSpriteSkin>($"{ResourcesFolder}/{definition.ExistingAsset}.asset")
                    : BuildSkin(definition);
                if (skin == null)
                {
                    Debug.LogWarning($"[Snake Apple V2] Skin '{definition.Id}' skipped: assets are missing or not imported yet.");
                    return; // never write a partial catalog: a missing entry would hide a skin players own
                }

                entries.Add(new SnakeSkinCatalog.Entry
                {
                    id = definition.Id,
                    displayName = definition.DisplayName,
                    price = definition.Price,
                    skinResource = "SnakeSkins/" + skin.name,
                    preview = definition.SpriteKey != null ? LoadSprite(definition.SpriteKey, "preview") : skin.Head
                });
            }

            var catalog = AssetDatabase.LoadAssetAtPath<SnakeSkinCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SnakeSkinCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.SetEntries(entries);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Snake Apple V2] Snake skin catalog built with {entries.Count} skins.");
        }

        private static SnakeSpriteSkin BuildSkin(Definition definition)
        {
            var head = LoadSprite(definition.SpriteKey, "head");
            if (head == null) return null;
            var body = LoadPhases(definition.SpriteKey, "body");
            var corner = LoadPhases(definition.SpriteKey, "corner");
            var tail = LoadPhases(definition.SpriteKey, "tail");
            if (body == null || corner == null || tail == null) return null;

            var path = $"{ResourcesFolder}/Skin_{definition.Id}.asset";
            var skin = AssetDatabase.LoadAssetAtPath<SnakeSpriteSkin>(path);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<SnakeSpriteSkin>();
                AssetDatabase.CreateAsset(skin, path);
            }

            var serialized = new SerializedObject(skin);
            serialized.FindProperty("head").objectReferenceValue = head;
            serialized.FindProperty("headWidthInCells").floatValue = 1f;
            serialized.FindProperty("headHeightInCells").floatValue = 1f;
            AssignArray(serialized.FindProperty("bodyPhases"), body);
            AssignArray(serialized.FindProperty("cornerPhases"), corner);
            AssignArray(serialized.FindProperty("tailPhases"), tail);
            // Optional art: outside-bend corners, neck underlay and the alternate (second colour) family. Existing
            // arrays are kept when a skin does not ship the full 8-frame set.
            AssignOptionalArray(serialized.FindProperty("cornerOutsidePhases"), LoadPhases(definition.SpriteKey, "corner_out"));
            AssignOptionalArray(serialized.FindProperty("bodyAltPhases"), LoadPhases(definition.SpriteKey, "body_alt"));
            AssignOptionalArray(serialized.FindProperty("cornerAltPhases"), LoadPhases(definition.SpriteKey, "corner_alt"));
            AssignOptionalArray(serialized.FindProperty("cornerOutsideAltPhases"), LoadPhases(definition.SpriteKey, "corner_out_alt"));
            AssignOptionalArray(serialized.FindProperty("tailAltPhases"), LoadPhases(definition.SpriteKey, "tail_alt"));
            var neck = LoadSprite(definition.SpriteKey, "neck");
            if (neck != null) serialized.FindProperty("neck").objectReferenceValue = neck;
            serialized.FindProperty("useSpineHead").boolValue = true;
            serialized.FindProperty("spineSkinName").stringValue = definition.SpineSkin;
            serialized.FindProperty("trailEffect").stringValue = definition.Trail ?? string.Empty;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(skin);
            return skin;
        }

        private static Sprite LoadSprite(string key, string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesRoot}{key}/{name}.png");
        }

        private static Sprite[] LoadPhases(string key, string prefix)
        {
            var sprites = new Sprite[PhaseCount];
            for (var index = 0; index < PhaseCount; index++)
            {
                sprites[index] = LoadSprite(key, $"{prefix}_{index}");
                if (sprites[index] == null) return null;
            }

            return sprites;
        }

        private static void AssignOptionalArray(SerializedProperty property, Sprite[] sprites)
        {
            if (sprites != null) AssignArray(property, sprites);
        }

        private static void AssignArray(SerializedProperty property, Sprite[] sprites)
        {
            property.arraySize = sprites.Length;
            for (var index = 0; index < sprites.Length; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue = sprites[index];
            }
        }
    }
}
