using System.Collections.Generic;
using System.IO;
using SnakeApple.Presentation.Blocks;
using SnakeApple.Presentation.Cosmetics;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;

namespace SnakeApple.Editor
{
    // Builds the ThemeCatalog (block themes + backgrounds) and one AutotileBlockSkin per authored theme.
    // A block theme is "available" once Sprites/Blocks/Skins/<Folder>/Runtime holds block_<id>_mXX_vYY.png for all
    // 16 masks. Re-runs on every editor load, so dropping new art in is enough: it also gives each theme its own
    // sprite atlas (one texture, so a board batches into few draw calls) and a small shop thumbnail.
    [InitializeOnLoad]
    public static class ThemeCatalogBuilder
    {
        private const string BlocksRoot = "Assets/Game/Content/Sprites/Blocks/Skins/";
        private const string BackgroundsRoot = "Assets/Game/Content/Sprites/UI/Backgrounds/";
        private const string BackdropFolder = "Assets/Game/Resources/Backdrops";
        private const string BackdropPreviewFolder = BackgroundsRoot + "Previews";
        private const int BackdropPreviewWidth = 188;
        private const int BackdropPreviewHeight = 334;
        private const string MusicRoot = "Assets/Game/Content/Audio/Music/";
        private const string ResourcesFolder = "Assets/Game/Resources/Themes";
        private const string BlockSkinFolder = "Assets/Game/Resources/BlockSkins";
        private const string AtlasFolder = "Assets/Game/Content/SpriteAtlases/Blocks";
        private const string PreviewFolder = "Assets/Game/Content/Sprites/Blocks/Previews";
        private const int AtlasMaxSize = 4096; // 48 tiles of 336x340 fit in 4096x2048

        // Thumbnail canvas. The shop cell's preview slot reaches the card's top edge, so the half-size tile (168x170)
        // sits in a taller canvas with most of the margin above it: smaller, and balanced inside the card.
        private const int PreviewWidth = 200;
        private const int PreviewHeight = 216;
        private const int PreviewMarginBottom = 10;

        private readonly struct BlockDefinition
        {
            public BlockDefinition(string id, string displayName, int price, string folder, string existingAsset)
            {
                Id = id;
                DisplayName = displayName;
                Price = price;
                Folder = folder;
                ExistingAsset = existingAsset;
            }

            public string Id { get; }
            public string DisplayName { get; }
            public int Price { get; }
            public string Folder { get; }
            public string ExistingAsset { get; }
        }

        private readonly struct BackgroundDefinition
        {
            public BackgroundDefinition(string id, string displayName, int price, string file, string music)
            {
                Id = id;
                DisplayName = displayName;
                Price = price;
                File = file;
                Music = music;
            }

            public string Id { get; }
            public string DisplayName { get; }
            public int Price { get; }
            public string File { get; }
            public string Music { get; }
        }

        // Order is the saved selection index: append only, never reorder.
        private static readonly BlockDefinition[] Blocks =
        {
            new BlockDefinition("ice", "Glacier", 0, "Ice", "IceBlockSkin"),
            new BlockDefinition("sandstone", "Temple", 0, "Sandstone", null),
            new BlockDefinition("forest", "Grassland", 300, "Forest", null),
            new BlockDefinition("lava", "Volcano", 400, "Lava", null),
            new BlockDefinition("candy", "Candy Land", 500, "Candy", null),
            new BlockDefinition("night", "Midnight", 600, "Night", null),
            new BlockDefinition("snow", "Snowfield", 350, "Snow", null),
            new BlockDefinition("desert", "Golden Dunes", 350, "Desert", null),
            new BlockDefinition("castle", "Old Castle", 450, "Castle", null),
            new BlockDefinition("wooden", "Timber", 450, "Wooden", null),
            new BlockDefinition("sakura", "Sakura", 550, "Sakura", null),
            new BlockDefinition("ocean", "Deep Ocean", 650, "Ocean", null),
            new BlockDefinition("autumn", "Autumn", 500, "Autumn", null),
            new BlockDefinition("royal", "Royal Palace", 800, "Royal", null),
            new BlockDefinition("cyber", "Cyber Neon", 900, "Cyber", null)
        };

        private static readonly BackgroundDefinition[] Backgrounds =
        {
            new BackgroundDefinition("ice", "Frozen Arctic", 0, "bg_ice.png", "bgm_gameplay.mp3"),
            new BackgroundDefinition("desert", "Desert Sunset", 150, "bg_desert.png", "bgm_desert.mp3"),
            new BackgroundDefinition("forest", "Fairy Forest", 250, "bg_forest.png", "bgm_forest.mp3"),
            new BackgroundDefinition("night", "Moonlit Cave", 350, "bg_night.png", "bgm_night.mp3"),
            new BackgroundDefinition("ocean", "Coral Reef", 450, "bg_ocean.png", "bgm_ocean.mp3"),
            new BackgroundDefinition("sandstone", "Ancient Sands", 500, "bg_sandstone.png", "bgm_sandstone.mp3"),
            new BackgroundDefinition("snow", "Snowy Village", 500, "bg_snow.png", "bgm_snow.mp3"),
            new BackgroundDefinition("lava", "Volcano Valley", 550, "bg_lava.png", "bgm_lava.mp3"),
            new BackgroundDefinition("candy", "Candy Kingdom", 550, "bg_candy.png", "bgm_candy.mp3"),
            new BackgroundDefinition("wooden", "Sunset Dock", 600, "bg_wooden.png", "bgm_wooden.mp3"),
            new BackgroundDefinition("castle", "Royal Castle", 650, "bg_castle.png", "bgm_castle.mp3"),
            new BackgroundDefinition("sakura", "Sakura Garden", 700, "bg_sakura.png", "bgm_sakura.mp3")
        };

        static ThemeCatalogBuilder()
        {
            // update, not delayCall: delayCall can sit unprocessed until an unfocused editor is clicked.
            EditorApplication.update += BuildWhenReady;
        }

        [MenuItem("Snake Apple V2/Build Theme Catalog")]
        public static void BuildFromMenu()
        {
            Build();
        }

        private static void BuildWhenReady()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EditorApplication.update -= BuildWhenReady;
            Build();
        }

        private static void Build()
        {
            EnsureFolder("Assets/Game/Resources", "Themes");
            EnsureFolder("Assets/Game/Content/Sprites/Blocks", "Previews");
            if (EditorSettings.spritePackerMode == SpritePackerMode.Disabled)
                EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;

            var blocks = new List<ThemeCatalog.BlockTheme>();
            foreach (var definition in Blocks)
            {
                var skin = LoadOrBuildBlockSkin(definition);
                if (skin != null) EnsureAtlas(definition);
                blocks.Add(new ThemeCatalog.BlockTheme
                {
                    id = definition.Id,
                    displayName = definition.DisplayName,
                    price = definition.Price,
                    skinResource = skin != null ? "BlockSkins/" + skin.name : string.Empty,
                    preview = skin != null ? EnsurePreview(definition) : null
                });
            }

            EnsureFolder("Assets/Game/Resources", "Backdrops");
            EnsureFolder("Assets/Game/Content/Sprites/UI/Backgrounds", "Previews");
            var backgrounds = new List<ThemeCatalog.BackgroundTheme>();
            foreach (var definition in Backgrounds)
            {
                backgrounds.Add(new ThemeCatalog.BackgroundTheme
                {
                    id = definition.Id,
                    displayName = definition.DisplayName,
                    price = definition.Price,
                    artResource = EnsureBackdrop(definition),
                    preview = EnsureBackdropPreview(definition),
                    music = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicRoot + definition.Music)
                });
            }

            var path = ResourcesFolder + "/ThemeCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<ThemeCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ThemeCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            catalog.SetEntries(blocks, backgrounds);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        private static string EnsureBackdrop(BackgroundDefinition definition)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundsRoot + definition.File);
            if (sprite == null) return string.Empty; // art not authored yet: the entry stays hidden

            var path = $"{BackdropFolder}/backdrop_{definition.Id}.asset";
            var holder = AssetDatabase.LoadAssetAtPath<BackdropArt>(path);
            if (holder == null)
            {
                holder = ScriptableObject.CreateInstance<BackdropArt>();
                AssetDatabase.CreateAsset(holder, path);
            }

            if (holder.sprite != sprite)
            {
                holder.sprite = sprite;
                EditorUtility.SetDirty(holder);
            }

            return "Backdrops/backdrop_" + definition.Id;
        }

        // Small copy of the painting: the shop shows every backdrop at once and must not load the full-size ones.
        private static Sprite EnsureBackdropPreview(BackgroundDefinition definition)
        {
            var source = BackgroundsRoot + definition.File;
            if (!File.Exists(source)) return null;

            var path = $"{BackdropPreviewFolder}/preview_{definition.File}";
            if (!File.Exists(path) || File.GetLastWriteTimeUtc(path) < File.GetLastWriteTimeUtc(source))
            {
                var full = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                full.LoadImage(File.ReadAllBytes(source));
                var small = new Texture2D(BackdropPreviewWidth, BackdropPreviewHeight, TextureFormat.RGBA32, false);
                var pixels = new Color[BackdropPreviewWidth * BackdropPreviewHeight];
                const int samples = 4; // averaged per axis, so thin outlines survive the shrink
                for (var y = 0; y < BackdropPreviewHeight; y++)
                {
                    for (var x = 0; x < BackdropPreviewWidth; x++)
                    {
                        var sum = Color.clear;
                        for (var sy = 0; sy < samples; sy++)
                        {
                            for (var sx = 0; sx < samples; sx++)
                            {
                                sum += full.GetPixelBilinear((x + (sx + 0.5f) / samples) / BackdropPreviewWidth,
                                    (y + (sy + 0.5f) / samples) / BackdropPreviewHeight);
                            }
                        }

                        pixels[y * BackdropPreviewWidth + x] = sum / (samples * samples);
                    }
                }

                small.SetPixels(pixels);
                File.WriteAllBytes(path, small.EncodeToPNG());
                Object.DestroyImmediate(full);
                Object.DestroyImmediate(small);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static AutotileBlockSkin LoadOrBuildBlockSkin(BlockDefinition definition)
        {
            if (definition.ExistingAsset != null)
            {
                return AssetDatabase.LoadAssetAtPath<AutotileBlockSkin>(
                    $"{BlockSkinFolder}/{definition.ExistingAsset}.asset");
            }

            var masks = new List<Sprite>[16];
            for (var mask = 0; mask < 16; mask++)
            {
                masks[mask] = new List<Sprite>();
                for (var variant = 1; variant <= 9; variant++)
                {
                    var sprite = LoadSprite(definition, mask, variant);
                    if (sprite != null) masks[mask].Add(sprite);
                }

                if (masks[mask].Count == 0) return null; // incomplete theme stays hidden
            }

            var assetPath = $"{BlockSkinFolder}/{definition.Folder}BlockSkin.asset";
            var skin = AssetDatabase.LoadAssetAtPath<AutotileBlockSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<AutotileBlockSkin>();
                AssetDatabase.CreateAsset(skin, assetPath);
            }

            for (var mask = 0; mask < 16; mask++) skin.SetMaskVariants(mask, masks[mask]);
            EditorUtility.SetDirty(skin);
            return skin;
        }

        private static void EnsureAtlas(BlockDefinition definition)
        {
            var path = $"{AtlasFolder}/block_{definition.Id}.spriteatlasv2";
            if (File.Exists(path)) return;

            var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(BlocksRoot + definition.Folder + "/Runtime");
            if (folder == null) return;
            var atlas = new SpriteAtlasAsset();
            atlas.Add(new Object[] { folder });
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path);

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            importer.includeInBuild = true;
            var packing = importer.packingSettings;
            packing.enableRotation = false; // UI Images cannot draw rotated atlas entries
            packing.enableTightPacking = false;
            packing.padding = 4;
            importer.packingSettings = packing;
            var texture = importer.textureSettings;
            texture.generateMipMaps = false;
            texture.sRGB = true;
            texture.filterMode = FilterMode.Bilinear;
            importer.textureSettings = texture;
            var platform = importer.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = AtlasMaxSize;
            platform.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformSettings(platform);
            importer.SaveAndReimport();
        }

        // Half-size copy of the single-block tile. The shop shows every theme at once, so it must not touch the
        // skins' own sprites (that would load all of their atlases).
        private static Sprite EnsurePreview(BlockDefinition definition)
        {
            var source = $"{BlocksRoot}{definition.Folder}/Runtime/block_{definition.Id}_m00_v01.png";
            var path = $"{PreviewFolder}/block_preview_{definition.Id}.png";
            if (!File.Exists(path) || File.GetLastWriteTimeUtc(path) < File.GetLastWriteTimeUtc(source) ||
                !HasPreviewSize(path))
            {
                var full = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                full.LoadImage(File.ReadAllBytes(source));
                var width = full.width / 2;
                var height = full.height / 2;
                var from = full.GetPixels(0);
                var to = new Color[width * height];
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var sum = Color.clear;
                        for (var i = 0; i < 4; i++)
                        {
                            var c = from[(y * 2 + i / 2) * full.width + x * 2 + i % 2];
                            sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a); // premultiplied: clean edges
                        }

                        to[y * width + x] = sum.a > 0f
                            ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / 4f)
                            : Color.clear;
                    }
                }

                var half = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGBA32, false);
                half.SetPixels(new Color[PreviewWidth * PreviewHeight]);
                // texture rows start at the bottom
                half.SetPixels((PreviewWidth - width) / 2, PreviewMarginBottom, width, height, to);
                File.WriteAllBytes(path, half.EncodeToPNG());
                Object.DestroyImmediate(full);
                Object.DestroyImmediate(half);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool HasPreviewSize(string path)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(path));
            var matches = texture.width == PreviewWidth && texture.height == PreviewHeight;
            Object.DestroyImmediate(texture);
            return matches;
        }

        private static Sprite LoadSprite(BlockDefinition definition, int mask, int variant)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(
                $"{BlocksRoot}{definition.Folder}/Runtime/block_{definition.Id}_m{mask:00}_v{variant:00}.png");
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
