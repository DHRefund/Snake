using System;
using System.IO;
using System.Linq;
using SnakeApple.Presentation.Blocks;
using SnakeApple.Presentation.Items;
using SnakeApple.Presentation.Navigation;
using SnakeApple.Presentation.Screens;
using SnakeApple.Presentation.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SnakeApple.Editor
{
    public static class UiSceneGenerator
    {
        private const string ScenesFolder = "Assets/Game/Scenes";
        private const string PrefabsFolder = "Assets/Game/Prefabs/UI";
        private const string BootScenePath = ScenesFolder + "/Boot.unity";
        private const string HomeScenePath = ScenesFolder + "/Home.unity";
        private const string LevelSelectScenePath = ScenesFolder + "/LevelSelect.unity";
        private const string GameplayScenePath = ScenesFolder + "/Gameplay.unity";
        private const string SettingsScenePath = ScenesFolder + "/Settings.unity";
        private const string CosmeticsScenePath = ScenesFolder + "/Cosmetics.unity";
        private const string GeneratedVersionPath = "Assets/Game/UI_GENERATED_VERSION.txt";
        private const string GeneratedVersion = "51";
        private const int CosmeticsSlotCount = 15; // must match CosmeticsScreenController.SlotCount
        private const string LegacySnakeFolder = "Assets/Game/Content/Sprites/Snake/LegacyDemo";

        private static readonly Color Teal = new Color32(21, 103, 105, 255);
        private static readonly Color DeepTeal = new Color32(12, 65, 69, 255);
        private static readonly Color Mint = new Color32(115, 211, 166, 255);
        private static readonly Color Cream = new Color32(255, 249, 226, 255);
        private static readonly Color Orange = new Color32(255, 132, 42, 255);
        private static readonly Color Yellow = new Color32(255, 197, 55, 255);
        private static readonly Color Red = new Color32(229, 73, 63, 255);
        private static readonly Color Ink = new Color32(38, 52, 54, 255);
        private static readonly Color MutedInk = new Color32(91, 108, 108, 255);

        private static Font font;      // display: LilitaOne (titles, buttons, labels)
        private static Font bodyFont;  // body: Nunito ExtraBold (sentences, descriptions)
        private static Sprite uiSprite;
        private static Sprite knobSprite;

        [InitializeOnLoadMethod]
        private static void GenerateOnFirstImport()
        {
            var bootPath = Path.Combine(UnityEngine.Application.dataPath, "Game/Scenes/Boot.unity");
            var versionFile = Path.Combine(UnityEngine.Application.dataPath, "Game/UI_GENERATED_VERSION.txt");
            var requiresGeneration = !File.Exists(bootPath) ||
                                     new FileInfo(bootPath).Length == 0 ||
                                     !File.Exists(versionFile) ||
                                     File.ReadAllText(versionFile).Trim() != GeneratedVersion;
            if (requiresGeneration)
            {
                EditorApplication.delayCall += GenerateWhenReady;
            }
        }

        [MenuItem("Snake Apple V2/Rebuild All UI Scenes")]
        public static void RebuildFromMenu()
        {
            GenerateAll();
        }

        private static void GenerateWhenReady()
        {
            // Scenes cannot be created in Play mode: wait until the editor is back in Edit mode, then try again.
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.playModeStateChanged -= GenerateAfterPlayMode;
                EditorApplication.playModeStateChanged += GenerateAfterPlayMode;
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += GenerateWhenReady;
                return;
            }

            GenerateAll();
        }

        private static void GenerateAfterPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= GenerateAfterPlayMode;
            EditorApplication.delayCall += GenerateWhenReady;
        }

        private static void GenerateAll()
        {
            // Premium UI font (SIL OFL, Assets/Game/Content/Fonts); falls back to the built-in font if not imported yet.
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Content/Fonts/LilitaOne-Regular.ttf")
                   ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Content/Fonts/Nunito-ExtraBold.ttf") ?? font;
            uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            EnsureFolder("Assets/Game", "Scenes");
            EnsureFolder("Assets/Game", "Prefabs");
            EnsureFolder("Assets/Game/Prefabs", "UI");
            CreateSharedPrefabs();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            var originalScene = SceneManager.GetActiveScene();
            var originalScenePath = originalScene.path;
            CreateBootScene();
            CreateHomeScene();
            CreateLevelSelectScene();
            CreateGameplayScene();
            CreateSettingsScene();
            CreateCosmeticsScene();
            if (originalScene.IsValid() && originalScene.isLoaded)
            {
                SceneManager.SetActiveScene(originalScene);
            }
            else if (!string.IsNullOrEmpty(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(HomeScenePath, true),
                new EditorBuildSettingsScene(LevelSelectScenePath, true),
                new EditorBuildSettingsScene(GameplayScenePath, true),
                new EditorBuildSettingsScene(SettingsScenePath, true),
                new EditorBuildSettingsScene(CosmeticsScenePath, true)
            };

            File.WriteAllText(
                Path.Combine(UnityEngine.Application.dataPath, "Game/UI_GENERATED_VERSION.txt"),
                GeneratedVersion);
            AssetDatabase.ImportAsset(GeneratedVersionPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UiSceneValidator.ValidateFromMenu();
            Debug.Log("[Snake Apple V2] Generated six UI scenes, two UI prefabs and build settings.");
        }

        private static void CreateBootScene()
        {
            CreateScene(BootScenePath, "BootScreen", root =>
            {
                root.AddComponent<BootScreenController>();
                root.AddComponent<ScreenNavigator>();
                var safe = BuildBase(root.transform, false);
                ApplyBackgroundArt(safe, "Backgrounds/bg_boot.png");

                // Title logo in the clear sky area.
                BuildLogo(safe, new Vector2(0, 300), 940f);

                var subtitle = Text(safe, "SubtitleText", "A CLEVER PUZZLE ADVENTURE", 30, FontStyle.Bold,
                    Color.white, new Vector2(0, 40), new Vector2(900, 56));
                AddLabelOutline(subtitle);

                // Progress bar: both sprites are 3-sliced capsules (2x art, 200 ppu), so their round ends never distort.
                var bar = Panel(safe, "ProgressTrack", Color.white, new Vector2(0, -520), new Vector2(640, 64),
                    LoadUiSprite("Progress/progress_track.png"));
                bar.type = Image.Type.Sliced;
                bar.raycastTarget = false;

                var fill = Panel(bar.transform, "ProgressFill", Color.white, Vector2.zero, Vector2.zero,
                    LoadUiSprite("Progress/progress_fill.png"));
                Stretch(fill.rectTransform, 6, 6, 6, 6);
                fill.type = Image.Type.Sliced;
                fill.raycastTarget = false;

                var status = Text(safe, "StatusText", "Loading your profile...", 30, FontStyle.Bold,
                    Color.white, new Vector2(0, -610), new Vector2(860, 56));
                Body(status);
                AddLabelOutline(status);

                var retry = SpriteButton(safe, "RetryButton", string.Empty, "ButtonsV2/btn_retry_v2.png",
                    new Vector2(0, -720), new Vector2(364, 121), 0);
                retry.gameObject.SetActive(false);

                var version = Text(safe, "VersionText", "V1.0", 22, FontStyle.Bold,
                    new Color(1, 1, 1, 0.75f), new Vector2(0, -880), new Vector2(500, 40));
                AddLabelOutline(version);

                // Studio splash: covers everything, fades in and out while the real loading runs underneath.
                var splash = Panel(safe.parent, "StudioSplash", new Color32(18, 52, 92, 255), Vector2.zero, Vector2.zero);
                Stretch(splash.rectTransform, 0, 0, 0, 0);
                splash.sprite = null;
                splash.type = Image.Type.Simple;
                var studioSprite = LoadUiSprite("Branding/studio_lumora.png");
                if (studioSprite != null)
                {
                    var studio = Panel(splash.transform, "StudioLogo", Color.white, new Vector2(0, 30),
                        new Vector2(760, 232), studioSprite);
                    studio.preserveAspect = true;
                    studio.type = Image.Type.Simple;
                    studio.raycastTarget = false;
                }

                splash.gameObject.AddComponent<CanvasGroup>();
                splash.transform.SetAsLastSibling();
            });
        }

        private const string UiSpritesRoot = "Assets/Game/Content/Sprites/UI/";
        private static readonly Color LabelOutline = new Color32(96, 44, 10, 255);
        private static readonly Color WarmInk = new Color32(70, 40, 20, 255);

        private static void CreateHomeScene()
        {
            CreateScene(HomeScenePath, "HomeScreen", root =>
            {
                root.AddComponent<HomeScreenController>();
                root.AddComponent<ScreenNavigator>();
                var safe = BuildBase(root.transform, false);
                ApplyBackgroundArt(safe, "Backgrounds/bg_home.png");

                // Top bar: anchored to the top edge so it follows the safe area on every aspect ratio.
                // The gear is baked into the button art. ButtonsV2 art is cropped tight (~3% margin), so the rect is the button.
                var settings = SpriteButton(safe, "SettingsButton", string.Empty, "ButtonsV2/btn_round_settings_v2.png",
                    Vector2.zero, new Vector2(124, 124), 0);
                AnchorTop(settings.GetComponent<RectTransform>(), -440f, 100f);

                CoinPillV2(safe, 360f, 100f, new Vector2(280, 93));

                BuildLogo(safe, new Vector2(0, 490), 940f);

                // Tagline on an orange ribbon under the logo. "HeroSubtitle" is the ribbon (HomeScreenController
                // animates it by name), the text is its child.
                var ribbon = Panel(safe, "HeroSubtitle", Color.white, new Vector2(0, 214), new Vector2(880, 153),
                    LoadUiSprite("ScreensV2/tagline_ribbon_v2.png"));
                ribbon.type = Image.Type.Simple;
                ribbon.raycastTarget = false;
                var hero = Text(ribbon.transform, "HeroSubtitleText", "EAT EVERY APPLE. FIND THE EXIT!", 40,
                    FontStyle.Bold, Cream, new Vector2(0, 3), new Vector2(600, 70));
                hero.resizeTextForBestFit = true;
                hero.resizeTextMinSize = 28;
                hero.resizeTextMaxSize = 40;
                AddLabelOutline(hero);

                // V2 home buttons: the label is baked into the art, so the Text child stays empty.
                // ButtonsV2 art is cropped tight, so the rect matches the visible button.
                var play = SpriteButton(safe, "PlayButton", string.Empty, "ButtonsV2/btn_home_play_v2.png",
                    new Vector2(0, -20), new Vector2(646, 290), 84);
                UnityEngine.Object.DestroyImmediate(play.GetComponent<UiPressScale>());
                play.gameObject.AddComponent<UiPulse>();
                SpriteButton(safe, "LevelsButton", string.Empty, "ButtonsV2/btn_home_levels_v2.png",
                    new Vector2(-170, -400), new Vector2(294, 294), 38);
                SpriteButton(safe, "CosmeticsButton", string.Empty, "ButtonsV2/btn_home_shop_v2.png",
                    new Vector2(170, -400), new Vector2(294, 294), 38);

                // Tip on the same dark pill as the gameplay hint; "FooterText" is the pill (animated by name).
                var footerPill = Panel(safe, "FooterText", Color.white, new Vector2(0, -800), new Vector2(760, 80),
                    LoadUiSprite("ScreensV2/hint_pill_v2.png"));
                footerPill.type = Image.Type.Simple;
                footerPill.raycastTarget = false;
                var footer = Text(footerPill.transform, "FooterLabel", "Swipe to move  •  Undo is always free", 32,
                    FontStyle.Bold, Cream, new Vector2(0, 1), new Vector2(700, 64));
                Body(footer);
            });
        }

        private static Sprite LoadUiSprite(string relativePath)
        {
            var path = UiSpritesRoot + relativePath;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"[Snake Apple V2] UI sprite not found or not imported as Sprite: {path}");
            }
            return sprite;
        }

        // Animated two-line title, "MainLogo". Letter art is cut from a 1760x880 layout; these are the box centres in
        // that layout (pixels, y down).
        private static readonly Vector2[] LogoLetterCentres =
        {
            new Vector2(333, 300), new Vector2(600, 280), new Vector2(894, 270), new Vector2(1182, 280),
            new Vector2(1436, 300), new Vector2(404, 620), new Vector2(683, 608), new Vector2(944, 602),
            new Vector2(1176, 608), new Vector2(1391, 620)
        };

        private static readonly Vector2 LogoLayoutSize = new Vector2(1760, 880);
        private static readonly Vector2 LogoLetterBox = new Vector2(440, 480);

        private static void BuildLogo(Transform parent, Vector2 position, float width)
        {
            var scale = width / LogoLayoutSize.x;
            var root = Node("MainLogo", parent);
            var rootRect = root.GetComponent<RectTransform>();
            Place(rootRect, new Vector2(0.5f, 0.5f), position, LogoLayoutSize * scale);

            // Sunburst: the holder flattens it into an ellipse while the image inside turns.
            var halo = Node("LogoHalo", root.transform);
            var haloRect = halo.GetComponent<RectTransform>();
            Place(haloRect, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            haloRect.localScale = new Vector3(1f, 0.64f, 1f);
            var rays = LogoImage(halo.transform, "LogoRays", "Branding/Logo/logo_rays.png",
                new Color(1f, 0.94f, 0.66f, 0.72f), Vector2.zero, Vector2.one * (1900f * scale));

            var letters = new RectTransform[LogoLetterCentres.Length];
            var shines = new RectTransform[LogoLetterCentres.Length];
            for (var index = 0; index < LogoLetterCentres.Length; index++)
            {
                var centre = LogoLetterCentres[index];
                var offset = new Vector2(centre.x - LogoLayoutSize.x * 0.5f, LogoLayoutSize.y * 0.5f - centre.y);
                var letter = LogoImage(root.transform, $"LogoLetter_{index}", $"Branding/Logo/logo_letter_{index}.png",
                    Color.white, offset * scale, LogoLetterBox * scale);
                letters[index] = letter.rectTransform;

                var face = LogoImage(letter.transform, "Face", $"Branding/Logo/logo_face_{index}.png",
                    Color.white, Vector2.zero, LogoLetterBox * scale);
                face.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var shine = LogoImage(face.transform, "Shine", "Branding/Logo/logo_shine.png",
                    new Color(1f, 1f, 1f, 0.9f), Vector2.zero, new Vector2(260f, 800f) * scale);
                shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -22f);
                shine.gameObject.SetActive(false);
                shines[index] = shine.rectTransform;
            }

            // x, y in layout pixels (y down), size
            var spots = new[]
            {
                new Vector3(196, 150, 150), new Vector3(1590, 190, 124), new Vector3(150, 600, 104),
                new Vector3(1640, 668, 150), new Vector3(790, 66, 96), new Vector3(1050, 806, 92),
                new Vector3(1015, 432, 84)
            };
            var sparkles = new RectTransform[spots.Length];
            for (var index = 0; index < spots.Length; index++)
            {
                var offset = new Vector2(spots[index].x - LogoLayoutSize.x * 0.5f,
                    LogoLayoutSize.y * 0.5f - spots[index].y);
                var sparkle = Node($"LogoSparkle_{index}", root.transform).AddComponent<Image>();
                sparkle.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Resources/Fx/win_sparkle.png");
                sparkle.color = new Color(1f, 0.97f, 0.72f, 1f);
                sparkle.raycastTarget = false;
                Place(sparkle.rectTransform, new Vector2(0.5f, 0.5f), offset * scale, Vector2.one * (spots[index].z * scale));
                sparkles[index] = sparkle.rectTransform;
            }

            root.AddComponent<LogoFx>().Configure(letters, shines, rays.rectTransform, sparkles);
        }

        private static Image LogoImage(Transform parent, string name, string spritePath, Color color, Vector2 position,
            Vector2 size)
        {
            var image = Node(name, parent).AddComponent<Image>();
            image.sprite = LoadUiSprite(spritePath);
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform, new Vector2(0.5f, 0.5f), position, size);
            return image;
        }

        // Fullscreen art that covers the canvas at any aspect ratio without stretching.
        private static void ApplyBackgroundArt(Transform safe, string spritePath)
        {
            var sprite = LoadUiSprite(spritePath);
            var background = safe.parent.Find("Background");
            if (sprite == null || background == null) return;
            for (var index = 0; index < background.childCount; index++)
            {
                background.GetChild(index).gameObject.SetActive(false); // decorative blobs clash with art
            }

            var art = Node("BackgroundArt", background);
            art.transform.SetAsFirstSibling();
            var image = art.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height);
            var fitter = art.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
        }

        private static void AnchorTop(RectTransform rect, float x, float distanceFromTop)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, -distanceFromTop);
        }

        // Switch a generated Text to the body font (Nunito ExtraBold: rounder and easier to read at small sizes).
        private static Text Body(Text text)
        {
            text.font = bodyFont;
            text.fontStyle = FontStyle.Normal;
            text.lineSpacing = 1.05f;
            return text;
        }

        private static void AddLabelOutline(Text text)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = LabelOutline;
            outline.effectDistance = new Vector2(3f, -3f);
        }

        private static void MoveLabelDown(Button button, float offsetY)
        {
            var label = button.GetComponentInChildren<Text>();
            if (label != null) label.rectTransform.anchoredPosition = new Vector2(0f, offsetY);
        }

        // Button drawn by a pre-made sprite (no tint-swapping background); the label is overlaid on top.
        private static Button SpriteButton(Transform parent, string name, string label, string spritePath,
            Vector2 position, Vector2 size, int fontSize)
        {
            var node = Node(name, parent);
            var image = node.AddComponent<Image>();
            image.sprite = LoadUiSprite(spritePath);
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            Place(image.rectTransform, new Vector2(0.5f, 0.5f), position, size);
            var button = node.AddComponent<Button>();
            button.targetGraphic = image;
            node.AddComponent<UiPressScale>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.5f);
            button.colors = colors;
            var text = Text(node.transform, "Label", label, fontSize, FontStyle.Bold, Cream,
                Vector2.zero, size);
            AddLabelOutline(text);
            return button;
        }

        private static void CreateLevelSelectScene()
        {
            CreateScene(LevelSelectScenePath, "LevelSelectScreen", root =>
            {
                root.AddComponent<LevelSelectScreenController>();
                root.AddComponent<ScreenNavigator>();
                var safe = BuildBase(root.transform, false);
                ApplyBackgroundArt(safe, "Backgrounds/bg_home.png");

                // Header: anchored to the top edge.
                ScreenHeaderV2(safe, "title_levels_v2.png", new Vector2(307, 95));

                // Mode tabs: one sprite, state shown by tint (see LevelSelectScreenController.RefreshTab).
                SpriteTab(safe, "NormalTab", "NORMAL", -330f, selected: true);
                SpriteTab(safe, "HardTab", "HARD", 0f);
                SpriteTab(safe, "ChallengeTab", "CHALLENGE", 330f);

                // Level card: 960 x 1230, top edge 380 below the screen top.
                var card = Panel(safe, "LevelCard", Color.white, Vector2.zero, new Vector2(960, 1230),
                    LoadUiSprite("PopupV2/popup_card_v2.png"));
                card.type = Image.Type.Sliced;
                card.raycastTarget = false;
                AnchorTop(card.rectTransform, 0f, 380f + 615f);

                var chapter = Text(card.transform, "ChapterText", "NORMAL  -  LEVELS 1-20", 38, FontStyle.Bold, Ink,
                    new Vector2(0, 520), new Vector2(860, 64));
                var subtext = Text(card.transform, "ChapterSubtext", "Complete levels to unlock the path ahead", 28,
                    FontStyle.Normal, MutedInk, new Vector2(0, 460), new Vector2(860, 50));
                Body(subtext);
                chapter.color = WarmInk;
                subtext.color = new Color32(110, 80, 50, 255);

                var gridObject = Node("LevelGrid", card.transform);
                var gridRect = gridObject.GetComponent<RectTransform>();
                Place(gridRect, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(896, 712));
                var grid = gridObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(160, 160);
                grid.spacing = new Vector2(24, 24);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 5;
                grid.childAlignment = TextAnchor.UpperCenter;

                var available = LoadUiSprite("ButtonsV2/btn_level_available_v2.png");
                var completed = LoadUiSprite("ButtonsV2/btn_level_completed_v2.png");
                var locked = LoadUiSprite("ButtonsV2/btn_level_locked_v2.png");
                for (var level = 1; level <= 20; level++)
                {
                    var slot = SpriteButton(gridObject.transform, $"Level_{level:000}", level.ToString(),
                        "ButtonsV2/btn_level_available_v2.png", Vector2.zero, new Vector2(160, 160), 60);
                    var slotColors = slot.colors;
                    slotColors.disabledColor = Color.white; // locked look comes from the sprite, not alpha
                    slot.colors = slotColors;
                    var view = slot.gameObject.AddComponent<LevelSlotView>();
                    view.Configure(slot.GetComponent<Image>(), slot.GetComponentInChildren<Text>(),
                        available, completed, locked);
                    view.Apply(level == 1 ? LevelSlotState.Available : LevelSlotState.Locked, level);
                    slot.interactable = level == 1;
                }

                // V2 art has the label baked in.
                SpriteButton(card.transform, "PrevPageButton", string.Empty, "ButtonsV2/btn_levels_prev_v2.png",
                    new Vector2(-320, -500), new Vector2(234, 91), 0);
                var pageText = Text(card.transform, "PageText", "PAGE 1 / 9", 30, FontStyle.Bold, WarmInk,
                    new Vector2(0, -500), new Vector2(280, 70));
                pageText.color = WarmInk;
                SpriteButton(card.transform, "NextPageButton", string.Empty, "ButtonsV2/btn_levels_next_v2.png",
                    new Vector2(320, -500), new Vector2(234, 91), 0);
            });
        }

        private static void SpriteTab(Transform parent, string name, string label, float x, float top = 270f,
            bool selected = false)
        {
            var tab = SpriteButton(parent, name, label,
                selected ? "ScreensV2/tab_on_v2.png" : "ScreensV2/tab_off_v2.png",
                Vector2.zero, new Vector2(300, 116), 36);
            AnchorTop(tab.GetComponent<RectTransform>(), x, top);
            // Selected tab = yellow, others = blue (TabVisual, applied by the screen controller).
            tab.gameObject.AddComponent<TabVisual>().Configure(tab.GetComponent<Image>(),
                LoadUiSprite("ScreensV2/tab_on_v2.png"), LoadUiSprite("ScreensV2/tab_off_v2.png"));
            MoveLabelDown(tab, 3f);
        }

        private static void CreateGameplayScene()
        {
            CreateScene(GameplayScenePath, "GameplayScreen", root =>
            {
                var controller = root.AddComponent<GameplayScreenController>();
                controller.ConfigureLegacySnakeSkin(
                    AssetDatabase.LoadAssetAtPath<SnakeApple.Presentation.Snake.SnakeSpriteSkin>(
                        "Assets/Game/Resources/SnakeSkins/LegacyV1SnakeSkin.asset"));
                controller.ConfigureItemSkin(
                    AssetDatabase.LoadAssetAtPath<GameplayItemSkin>(
                        "Assets/Game/Resources/ItemSkins/DefaultItemSkin.asset"));
                root.AddComponent<ScreenNavigator>();
                var safe = BuildBase(root.transform, false);
                ApplyBackgroundArt(safe, "Backgrounds/bg_ice.png");
                // HUD: anchored to the top edge so it stays above the board on every aspect ratio.
                var levelPill = Panel(safe, "LevelPill", Color.white, Vector2.zero, new Vector2(380, 100),
                    LoadUiSprite("ScreensV2/level_pill_v2.png"));
                levelPill.type = Image.Type.Simple;
                levelPill.raycastTarget = false;
                AnchorTop(levelPill.rectTransform, 0f, 100f);
                var levelText = Text(levelPill.transform, "LevelText", "LEVEL 1", 46, FontStyle.Bold, PillInk,
                    new Vector2(0, 4), new Vector2(350, 80));
                levelText.color = PillInk;
                // V2 pause button (yellow square with a baked pause symbol), about 116 px visible like the old one.
                var pause = SpriteButton(safe, "PauseButton", string.Empty, "ButtonsV2/btn_round_pause_v2.png",
                    Vector2.zero, new Vector2(120, 120), 0);
                var pauseLabel = pause.GetComponentInChildren<Text>();
                if (pauseLabel != null) pauseLabel.enabled = false;
                AnchorTop(pause.GetComponent<RectTransform>(), -430f, 100f);

                // (No HUD exit-status icon: the portal on the board and the hint line already show it.)

                // Top-right: Restart (no coin pill here: hints are free, coins only matter on Win / Cosmetics).
                var restart = RoundIconButton(safe, "RestartButton", "ButtonsV2/btn_round_blank_yellow_v2.png",
                    "Icons/icon_restart.png", 120f);
                AnchorTop(restart, 430f, 100f);

                // Board sits directly on the themed background (no card). The invisible BoardCard keeps the
                // hierarchy the controller expects and must not swallow swipe input.
                // BoardArea stretches between the HUD and the control tray; the board keeps its 1040 x 940 design size
                // (the controller sizes cells from it) and FitToParent scales it to fit the area.
                var boardArea = Node("BoardArea", safe);
                var areaRect = boardArea.GetComponent<RectTransform>();
                areaRect.anchorMin = Vector2.zero;
                areaRect.anchorMax = Vector2.one;
                areaRect.pivot = new Vector2(0.5f, 0.5f);
                areaRect.offsetMin = new Vector2(20f, GameplayBoardBottom);
                areaRect.offsetMax = new Vector2(-20f, -GameplayBoardTop);
                var boardCard = Panel(boardArea.transform, "BoardCard", new Color(1, 1, 1, 0), Vector2.zero,
                    new Vector2(1040, 940));
                boardCard.raycastTarget = false;
                boardCard.gameObject.AddComponent<FitToParent>().Configure(new Vector2(1040, 940), 1.1f);
                var gridObject = Node("BoardGrid", boardCard.transform);
                var gridRect = gridObject.GetComponent<RectTransform>();
                Place(gridRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040, 940));
                gridObject.AddComponent<GridLayoutGroup>();
                var snakeOverlay = Node("SnakeOverlay", boardCard.transform);
                var snakeOverlayRect = snakeOverlay.GetComponent<RectTransform>();
                Place(snakeOverlayRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040, 940));
                snakeOverlay.transform.SetAsLastSibling();
                // Bottom control tray (drawn first so the hint pill and buttons sit on top of it).
                var tray = Panel(safe, "ControlTray", Color.white, Vector2.zero, new Vector2(1040, 560),
                    LoadUiSprite("ScreensV2/control_tray_v2.png"));
                tray.type = Image.Type.Simple;
                tray.raycastTarget = false;
                AnchorBottom(tray.rectTransform, 0f, 290f);

                var feedbackPill = Panel(safe, "FeedbackPill", Color.white, Vector2.zero,
                    new Vector2(900, 80), LoadUiSprite("ScreensV2/hint_pill_v2.png"));
                feedbackPill.type = Image.Type.Simple;
                feedbackPill.raycastTarget = false;
                AnchorBottom(feedbackPill.rectTransform, 0f, 626f);
                var feedback = Text(safe, "FeedbackText", "Guide the worm to the apple, then reach the exit.", 32,
                    FontStyle.Bold, Cream, Vector2.zero, new Vector2(860, 70));
                Body(feedback);
                AnchorBottom(feedback.rectTransform, 0f, 626f);
                feedback.resizeTextForBestFit = true;
                feedback.resizeTextMinSize = 22;
                feedback.resizeTextMaxSize = 32;
                AddLabelOutline(feedback);

                // Thumb zone: big captioned UNDO (left, most used) and HINT (right) either side of the D-pad.
                var undo = RoundIconButton(safe, "UndoButton", "ButtonsV2/btn_round_blank_orange_v2.png",
                    "Icons/icon_undo.png", 168f);
                AnchorBottom(undo, -390f, 262f);
                ControlCaption(safe, "UndoCaption", "UNDO", -390f, 140f);
                var hint = RoundIconButton(safe, "HintButton", "ButtonsV2/btn_round_blank_green_v2.png",
                    "Icons/icon_hint.png", 168f);
                AnchorBottom(hint, 390f, 262f);
                ControlCaption(safe, "HintCaption", "HINT", 390f, 140f);
                CreateDpad(safe);

                CreatePausePopup(safe);
                CreateQuickSettingsPopup(safe);
                CreateConfirmPopup(safe);
                CreateWinPopup(safe);
                CreateLosePopup(safe);
            });
        }

        private static void CreateSettingsScene()
        {
            CreateScene(SettingsScenePath, "SettingsScreen", root =>
            {
                root.AddComponent<SettingsScreenController>();
                root.AddComponent<ScreenNavigator>();
                var safe = BuildBase(root.transform, false);
                ApplyBackgroundArt(safe, "Backgrounds/bg_home.png");

                ScreenHeaderV2(safe, "title_settings_screen_v2.png", new Vector2(417, 95));

                // Card: 960 x 1150, top edge 300 below the screen top.
                var card = Panel(safe, "SettingsCard", Color.white, Vector2.zero, new Vector2(960, 1150),
                    LoadUiSprite("PopupV2/popup_card_v2.png"));
                card.type = Image.Type.Sliced;
                card.raycastTarget = false;
                AnchorTop(card.rectTransform, 0f, 300f + 575f);

                SectionTitle(card.transform, "SoundTitle", "SOUND & FEEDBACK", 500);
                SpriteToggleRow(card.transform, "MusicToggle", "Music", "Background soundtrack", 380, "music");
                SpriteToggleRow(card.transform, "SfxToggle", "Sound effects", "Moves, apples and hazards", 180, "sound");
                SpriteToggleRow(card.transform, "HapticsToggle", "Haptics", "Gentle vibration feedback", -20, "vibrate");
                SectionTitle(card.transform, "AccessTitle", "ACCESSIBILITY", -160);
                SpriteToggleRow(card.transform, "ReducedMotionToggle", "Reduced motion",
                    "Shorter and simpler animations", -280, "motion");

                var privacy = Text(card.transform, "PrivacyText",
                    "Privacy options become available when advertising consent requires them.",
                    26, FontStyle.Normal, MutedInk, new Vector2(0, -460), new Vector2(820, 90));
                Body(privacy);
                privacy.color = new Color32(110, 80, 50, 255);

                // Footer on the same dark pill as the Home tip.
                var buildPill = Panel(safe, "BuildPill", Color.white, Vector2.zero, new Vector2(600, 72),
                    LoadUiSprite("ScreensV2/hint_pill_v2.png"));
                buildPill.type = Image.Type.Simple;
                buildPill.raycastTarget = false;
                AnchorBottom(buildPill.rectTransform, 0f, 80f);
                var build = Text(buildPill.transform, "BuildText", "Snake & Apple: Puzzle Adventure", 30, FontStyle.Bold,
                    Cream, new Vector2(0, 1), new Vector2(560, 60));
                Body(build);
            });
        }

        private static void SectionTitle(Transform parent, string name, string value, float y)
        {
            var text = Text(parent, name, value, 30, FontStyle.Bold, WarmInk,
                new Vector2(-40, y), new Vector2(760, 56), TextAnchor.MiddleLeft);
            text.color = new Color32(150, 100, 45, 255);
        }

        // Setting row: round state icon on the left (btn_round_<key>_on/off_v2), title + subtitle, and an ON/OFF
        // switch on the right (btn_toggle_on/off_v2). Every row looks the same, and both the icon and the switch
        // show the current state.
        private static void SpriteToggleRow(Transform parent, string toggleName, string title, string subtitle,
            float y, string iconKey)
        {
            var row = Node(toggleName + "Row", parent);
            Place(row.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(860, 170));

            var iconOn = LoadUiSprite($"ButtonsV2/btn_round_{iconKey}_on_v2.png");
            var iconOff = LoadUiSprite($"ButtonsV2/btn_round_{iconKey}_off_v2.png");
            var icon = Panel(row.transform, toggleName + "Icon", Color.white, new Vector2(-365, 0), new Vector2(112, 112),
                iconOn);
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var titleText = Text(row.transform, toggleName + "Title", title, 40, FontStyle.Bold, WarmInk,
                new Vector2(-30, 28), new Vector2(520, 60), TextAnchor.MiddleLeft);
            titleText.color = WarmInk;
            var sub = Text(row.transform, toggleName + "Subtitle", subtitle, 28, FontStyle.Normal, MutedInk,
                new Vector2(-30, -26), new Vector2(520, 50), TextAnchor.MiddleLeft);
            Body(sub);
            sub.color = new Color32(110, 80, 50, 255);

            var onSprite = LoadUiSprite("ButtonsV2/btn_toggle_on_v2.png");
            var offSprite = LoadUiSprite("ButtonsV2/btn_toggle_off_v2.png");
            var node = Node(toggleName, row.transform);
            var background = node.AddComponent<Image>();
            background.sprite = onSprite;
            background.type = Image.Type.Simple;
            background.preserveAspect = true;
            Place(background.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(350, 0), new Vector2(132, 132));
            var toggle = node.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            toggle.isOn = true;
            var colors = toggle.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            toggle.colors = colors;

            var view = node.AddComponent<SpriteToggleView>();
            view.Configure(background, onSprite, offSprite, icon, iconOn, iconOff, null);
        }

        private static Sprite LoadLegacySnakeSprite(string fileName)
        {
            var path = $"{LegacySnakeFolder}/{fileName}";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException($"Legacy snake demo sprite is missing or not imported: {path}");
            }

            return sprite;
        }

        private static void CreateCosmeticsScene()
        {
            CreateScene(CosmeticsScenePath, "CosmeticsScreen", root =>
            {
                root.AddComponent<CosmeticsScreenController>();
                root.AddComponent<ScreenNavigator>();
                var safe = BuildBase(root.transform, false);
                ApplyBackgroundArt(safe, "Backgrounds/bg_home.png");

                // Long title: as tall as fits between the back button and the coin pill.
                ScreenHeaderV2(safe, "title_closet_v2.png", new Vector2(480, 73));
                CoinPillV2(safe, 375f, 100f, new Vector2(240, 80));

                // Rewarded ad: +50 coins, capped per rolling 24 h. Same art as the win popup's button: "WATCH AD +50"
                // is baked into it, so the label stays disabled. When today's ads are used up, CosmeticsScreenController hides
                // the button (as the win popup does) and shows the time until the next ad in WatchAdCooldownText,
                // which sits in the button's place.
                var watchAd = SpriteButton(safe, "WatchAdButton", string.Empty, "ButtonsV2/btn_win_watch_ad_v2.png",
                    Vector2.zero, new Vector2(440, 144), 32);
                var watchAdLabel = watchAd.GetComponentInChildren<Text>();
                if (watchAdLabel != null) watchAdLabel.enabled = false;
                // Below the card (it used to crowd the header).
                AnchorTop(watchAd.GetComponent<RectTransform>(), 0f, 1690f);
                var adCooldown = Text(safe, "WatchAdCooldownText", string.Empty, 32, FontStyle.Bold, Cream,
                    Vector2.zero, new Vector2(620, 90));
                AnchorTop(adCooldown.rectTransform, 0f, 1690f);
                AddLabelOutline(adCooldown);
                adCooldown.raycastTarget = false;

                SpriteTab(safe, "TabSkins", "SNAKES", -320f, 240f, true);
                SpriteTab(safe, "TabBlocks", "BLOCKS", 0f, 240f);
                SpriteTab(safe, "TabBackgrounds", "BACKDROPS", 320f, 240f);

                // Card: 980 x 1290, top edge 320 below the screen top.
                var card = Panel(safe, "ShopCard", Color.white, Vector2.zero, new Vector2(980, 1290),
                    LoadUiSprite("PopupV2/popup_card_v2.png"));
                card.type = Image.Type.Sliced;
                card.raycastTarget = false;
                AnchorTop(card.rectTransform, 0f, 320f + 645f);

                // The grid scrolls vertically inside a clipped viewport once there are more than 12 items (4 rows).
                var viewport = Node("SkinViewport", card.transform);
                var viewportRect = viewport.GetComponent<RectTransform>();
                Place(viewportRect, new Vector2(0.5f, 0.5f), new Vector2(0, 35), new Vector2(900, 1200));
                viewport.AddComponent<RectMask2D>();
                var viewportHit = viewport.AddComponent<Image>();
                viewportHit.color = new Color(1f, 1f, 1f, 0f); // transparent: lets drags anywhere scroll the grid
                var gridObject = Node("SkinGrid", viewport.transform);
                var gridRect = gridObject.GetComponent<RectTransform>();
                gridRect.anchorMin = new Vector2(0f, 1f);
                gridRect.anchorMax = new Vector2(1f, 1f);
                gridRect.pivot = new Vector2(0.5f, 1f);
                gridRect.anchoredPosition = Vector2.zero;
                gridRect.sizeDelta = new Vector2(-20f, 1180f);
                var scroll = viewport.AddComponent<ScrollRect>();
                scroll.content = gridRect;
                scroll.viewport = viewportRect;
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Elastic;
                scroll.elasticity = 0.12f;
                scroll.decelerationRate = 0.12f;
                scroll.scrollSensitivity = 30f;
                var fitter = gridObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var grid = gridObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(272, 284);
                grid.spacing = new Vector2(22, 12);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 3;
                grid.padding = new RectOffset(0, 0, 14, 14); // room for the selected tick that pokes out of a cell
                grid.childAlignment = TextAnchor.UpperCenter;

                for (var index = 0; index < CosmeticsSlotCount; index++)
                {
                    CreateSkinCell(gridObject.transform, $"Skin_{index:00}");
                }

                PrefillSkinCells(gridObject.transform);

                var status = Text(card.transform, "ShopStatusText", "Choose a look for your worm.", 28, FontStyle.Bold,
                    WarmInk, new Vector2(0, -600), new Vector2(860, 56));
                Body(status);
                status.color = WarmInk;
            });
        }

        // Saved-scene state matches a fresh profile: catalog order, default skin in use, free skins owned.
        private static void PrefillSkinCells(Transform grid)
        {
            var catalog = SnakeApple.Presentation.Snake.SnakeSkinCatalog.Load();
            if (catalog == null)
            {
                Debug.LogWarning("[Snake Apple V2] Snake skin catalog missing; Cosmetics cells keep placeholders.");
                return;
            }

            var slot = 0;
            for (var index = 0; index < catalog.Count && slot < grid.childCount; index++)
            {
                var entry = catalog.Find(index);
                if (entry == null || string.IsNullOrEmpty(entry.id)) continue;
                var state = entry.id == SnakeApple.Infrastructure.Save.LocalProfileStore.DefaultSkinId
                    ? SkinCellState.Selected
                    : entry.price <= 0 ? SkinCellState.Owned : SkinCellState.Locked;
                grid.GetChild(slot).GetComponent<SkinCellView>().Apply(entry.displayName, entry.preview, state, entry.price);
                slot++;
            }

            for (; slot < grid.childCount; slot++) grid.GetChild(slot).gameObject.SetActive(false);
        }

        private static void CreateSkinCell(Transform parent, string name)
        {
            var cardSprite = LoadUiSprite("ScreensV2/skin_card_v2.png");
            var node = Node(name, parent);
            var background = node.AddComponent<Image>();
            background.sprite = cardSprite;
            background.type = Image.Type.Simple;
            Place(background.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(272, 284));
            var button = node.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            button.colors = colors;

            var preview = Panel(node.transform, "Preview", Color.white, new Vector2(0, 72), new Vector2(210, 137));
            preview.sprite = null;
            preview.type = Image.Type.Simple;
            preview.preserveAspect = true;
            preview.raycastTarget = false;

            var nameText = Text(node.transform, "SkinName", "Skin", 28, FontStyle.Bold, WarmInk,
                new Vector2(0, -22), new Vector2(264, 40));

            var face = Panel(node.transform, "ActionFace", Color.white, new Vector2(0, -92), new Vector2(200, 88),
                LoadUiSprite("ScreensV2/btn_skin_use_v2.png"));
            face.type = Image.Type.Simple;
            face.raycastTarget = false;
            var coin = Panel(face.transform, "CoinIcon", Color.white, new Vector2(-62, 4), new Vector2(40, 40),
                LoadUiSprite("Currency/coin.png"));
            coin.type = Image.Type.Simple;
            coin.raycastTarget = false;
            var actionText = Text(face.transform, "ActionText", "USE", 34, FontStyle.Bold, Cream,
                new Vector2(0, 4), new Vector2(190, 60));
            AddLabelOutline(actionText);

            var frame = Panel(node.transform, "SelectedFrame", Color.white, Vector2.zero, new Vector2(290, 306),
                LoadUiSprite("ScreensV2/skin_card_selected_v2.png"));
            frame.type = Image.Type.Simple;
            frame.raycastTarget = false;
            frame.gameObject.SetActive(false);
            var badge = Panel(node.transform, "SelectedBadge", Color.white, new Vector2(108, 112), new Vector2(60, 60),
                LoadUiSprite("Cosmetics/icon_skin_selected.png"));
            badge.type = Image.Type.Simple;
            badge.raycastTarget = false;
            badge.gameObject.SetActive(false);

            var view = node.AddComponent<SkinCellView>();
            view.Configure(preview, nameText, face, actionText, coin, frame.gameObject, badge.gameObject,
                LoadUiSprite("ScreensV2/btn_skin_use_v2.png"), LoadUiSprite("ScreensV2/btn_skin_price_v2.png"));
        }

        private static void CreateScene(string path, string rootName, Action<GameObject> build)
        {
            var previous = SceneManager.GetActiveScene();
            var batchMode = UnityEngine.Application.isBatchMode;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                batchMode ? NewSceneMode.Single : NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            // A scene cannot safely be overwritten while an older copy of that same path is loaded.
            // Close the old copy only after the replacement scene exists, so Unity always has a loaded scene.
            var loadedCopy = SceneManager.GetSceneByPath(path);
            if (loadedCopy.IsValid() && loadedCopy.isLoaded && loadedCopy != scene)
            {
                EditorSceneManager.CloseScene(loadedCopy, true);
            }

            var root = new GameObject(rootName);
            build(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            if (!batchMode)
            {
                EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded)
                {
                    SceneManager.SetActiveScene(previous);
                }
            }
        }

        private static Transform BuildBase(Transform root, bool addHeroDecorations)
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(root, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Portrait compromise: preserve enough width on tall phones and enough height on tablets.
            scaler.matchWidthOrHeight = 0.45f;

            var background = Panel(canvasObject.transform, "Background", Teal, Vector2.zero, Vector2.zero);
            Stretch(background.rectTransform, 0, 0, 0, 0);
            background.transform.SetAsFirstSibling();
            Blob(background.transform, "BlobTop", new Vector2(420, 760), 520, new Color(0.34f, 0.82f, 0.63f, 0.15f));
            Blob(background.transform, "BlobBottom", new Vector2(-430, -730), 680, new Color(1f, 0.65f, 0.22f, 0.10f));
            if (addHeroDecorations)
            {
                Blob(background.transform, "AppleGlow", new Vector2(-390, 420), 220, new Color(1f, 0.8f, 0.2f, 0.10f));
            }

            var safeObject = Node("SafeArea", canvasObject.transform);
            Stretch(safeObject.GetComponent<RectTransform>(), 0, 0, 0, 0);
            safeObject.AddComponent<SafeAreaPanel>();

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(root, false);

            var cameraObject = new GameObject("UICamera", typeof(Camera));
            cameraObject.transform.SetParent(root, false);
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = DeepTeal;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.cullingMask = 0;
            return safeObject.transform;
        }

        private static void Header(Transform parent, string title, string objectName = "ScreenTitle")
        {
            Text(parent, objectName, title, 39, FontStyle.Bold, Cream,
                new Vector2(0, -88), new Vector2(650, 80));
        }

        private static void CreateLogo(Transform parent, Vector2 position, float scale)
        {
            var logo = Node("WormLogo", parent);
            Place(logo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), position, new Vector2(520, 220) * scale);
            for (var index = 0; index < 4; index++)
            {
                var segment = Panel(logo.transform, $"Segment_{index}", index == 3 ? Yellow : Orange,
                    new Vector2((-150 + index * 92) * scale, 0), new Vector2(132, 132) * scale, knobSprite);
                if (index == 3)
                {
                    Text(segment.transform, "Face", "••", Mathf.RoundToInt(38 * scale), FontStyle.Bold, Ink,
                        new Vector2(13, 16), new Vector2(100, 60));
                    Text(segment.transform, "Smile", "⌣", Mathf.RoundToInt(35 * scale), FontStyle.Bold, Ink,
                        new Vector2(18, -26), new Vector2(80, 45));
                }
            }
            var apple = Panel(logo.transform, "Apple", Red, new Vector2(210 * scale, -60 * scale),
                new Vector2(92, 92) * scale, knobSprite);
            apple.transform.SetAsFirstSibling();
        }

        private static readonly Color PillInk = new Color32(96, 54, 20, 255);

        // Header used by LevelSelect / Settings / Cosmetics: round back button (top-left) and a baked title image.
        private static void ScreenHeaderV2(Transform safe, string titleSprite, Vector2 titleSize)
        {
            var back = SpriteButton(safe, "BackButton", string.Empty, "ButtonsV2/btn_round_back_v2.png",
                Vector2.zero, new Vector2(124, 124), 0);
            AnchorTop(back.GetComponent<RectTransform>(), -430f, 100f);
            var title = Panel(safe, "ScreenTitle", Color.white, Vector2.zero, titleSize, LoadUiSprite("ScreensV2/" + titleSprite));
            title.type = Image.Type.Simple;
            title.preserveAspect = true;
            title.raycastTarget = false;
            AnchorTop(title.rectTransform, 0f, 100f);
        }

        // Cream coin pill (CoinPill / CoinIcon / CoinText are looked up by the screen controllers).
        private static void CoinPillV2(Transform safe, float x, float top, Vector2 size)
        {
            var pill = Panel(safe, "CoinPill", Color.white, Vector2.zero, size, LoadUiSprite("ScreensV2/coin_pill_v2.png"));
            pill.type = Image.Type.Simple;
            pill.raycastTarget = false;
            AnchorTop(pill.rectTransform, x, top);
            var icon = Panel(pill.transform, "CoinIcon", Color.white, new Vector2(-size.x * 0.31f, 2), Vector2.one * size.y * 0.66f,
                LoadUiSprite("Currency/coin.png"));
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var text = Text(pill.transform, "CoinText", "0", Mathf.RoundToInt(size.y * 0.44f), FontStyle.Bold, PillInk,
                new Vector2(size.x * 0.1f, 3), new Vector2(size.x * 0.62f, size.y * 0.8f));
            text.color = PillInk;
        }

        private static void CreateCoinPill(Transform parent, Vector2 position)
        {
            var pill = Panel(parent, "CoinPill", new Color(1, 1, 1, 0.16f), position, new Vector2(250, 78));
            Text(pill.transform, "CoinIcon", "●", 34, FontStyle.Bold, Yellow,
                new Vector2(-72, 0), new Vector2(55, 55));
            Text(pill.transform, "CoinText", "0", 28, FontStyle.Bold, Cream,
                new Vector2(22, 0), new Vector2(110, 55));
        }

        // Gameplay layout (canvas units, measured inside the safe area, which already excludes the banner).
        private const float GameplayBoardTop = 190f;     // just below the HUD row
        private const float GameplayBoardBottom = 676f;  // above the hint pill and the control tray

        private static void AnchorBottom(RectTransform rect, float x, float distanceFromBottom)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, distanceFromBottom);
        }

        // Round sprite button with a white icon on top; the tap area is the whole circle.
        private static RectTransform RoundIconButton(Transform parent, string name, string basePath, string iconPath,
            float size)
        {
            var button = SpriteButton(parent, name, string.Empty, basePath, Vector2.zero, new Vector2(size, size), 0);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) label.enabled = false;
            var icon = Panel(button.transform, "Icon", Color.white, new Vector2(0, size * 0.03f),
                new Vector2(size * 0.52f, size * 0.52f), LoadUiSprite(iconPath));
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return button.GetComponent<RectTransform>();
        }

        private static void ControlCaption(Transform parent, string name, string value, float x, float y)
        {
            var text = Text(parent, name, value, 34, FontStyle.Bold, Cream, Vector2.zero, new Vector2(220, 50));
            AnchorBottom(text.rectTransform, x, y);
            AddLabelOutline(text);
        }

        private static void IconButton(Transform parent, string name, string iconPath, Vector2 position)
        {
            var button = SpriteButton(parent, name, string.Empty, "ButtonsV2/btn_round_blank_blue_v2.png", position,
                new Vector2(126, 126), 0);
            var icon = Panel(button.transform, "Icon", Color.white, new Vector2(0, 4), new Vector2(64, 64),
                LoadUiSprite(iconPath));
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        // Cross-shaped d-pad (up / left + right / down). The arrow is baked into each button's art.
        private static void CreateDpad(Transform parent)
        {
            // Bottom-anchored inside the control tray; 172 px buttons, 178 px apart (easy thumb targets).
            DpadButton(parent, "MoveUpButton", "up", new Vector2(0, 450));
            DpadButton(parent, "MoveLeftButton", "left", new Vector2(-178, 278));
            DpadButton(parent, "MoveRightButton", "right", new Vector2(178, 278));
            DpadButton(parent, "MoveDownButton", "down", new Vector2(0, 106));
        }

        private static void DpadButton(Transform parent, string name, string direction, Vector2 position)
        {
            var button = SpriteButton(parent, name, string.Empty, "ButtonsV2/btn_dpad_" + direction + "_v2.png", position,
                new Vector2(172, 172), 0);
            AnchorBottom(button.GetComponent<RectTransform>(), position.x, position.y);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) label.enabled = false;
        }

        // ---- Gameplay popups (sprite style). Object names are the contract with GameplayScreenController. ----

        // Popup V2 shell: dimmed full-screen overlay, cream card (9-sliced), a round badge sitting on the card's
        // top edge (optionally with light rays behind it) and a baked title under it. Returns the card; the overlay
        // starts hidden. Art: UI/PopupV2 and UI/ButtonsV2 (cropped tight, so each rect is the visible art and tap area).
        private static readonly Color PopupInk = new Color32(120, 82, 40, 255);

        private static Transform PopupCardV2(Transform safe, string overlayName, Vector2 size, string badge,
            string title, Vector2 titleSize, bool rays = false)
        {
            var overlay = Panel(safe, overlayName, new Color(0.02f, 0.08f, 0.1f, 0.78f), Vector2.zero, Vector2.zero);
            Stretch(overlay.rectTransform, 0, 0, 0, 0);
            var cardImage = Panel(overlay.transform, "ModalCard", Color.white, new Vector2(0, -20), size,
                LoadUiSprite("PopupV2/popup_card_v2.png"));
            cardImage.type = Image.Type.Sliced;
            cardImage.raycastTarget = true; // swallow taps so the board underneath never receives them
            cardImage.gameObject.AddComponent<UiPopIn>();
            var card = cardImage.transform;
            var top = size.y / 2f;
            if (rays)
            {
                var glow = PopupArt(card, "PopupRays", "PopupV2/popup_rays_v2.png", new Vector2(0, top - 5), new Vector2(460, 460));
                glow.gameObject.AddComponent<UiSpin>();
            }
            PopupArt(card, "PopupBadge", "PopupV2/" + badge, new Vector2(0, top - 5), new Vector2(190, 190));
            PopupArt(card, "PopupTitle", "PopupV2/" + title, new Vector2(0, top - 168), titleSize);
            overlay.gameObject.SetActive(false);
            return card;
        }

        // Rounded chip (9-sliced pill) with a centred label.
        private static Text PopupChip(Transform card, string name, string chipSprite, Vector2 position, Vector2 size,
            string textName, string value, int fontSize, Color color)
        {
            var chip = Panel(card, name, Color.white, position, size, LoadUiSprite("PopupV2/" + chipSprite));
            chip.type = Image.Type.Sliced;
            chip.raycastTarget = false;
            var text = Text(chip.transform, textName, value, fontSize, FontStyle.Bold, color,
                Vector2.zero, new Vector2(size.x - 30, size.y - 6));
            text.color = color;
            return text;
        }

        // Pause popup: level chip, RESUME / RESTART / HOME, and a row of round quick toggles (music, sound,
        // vibration) plus MORE, which opens the full quick-settings popup. A close button resumes too.
        private static void CreatePausePopup(Transform safe)
        {
            var card = PopupCardV2(safe, "PauseOverlay", new Vector2(860, 980), "popup_badge_pause_v2.png",
                "title_paused_v2.png", new Vector2(420, 115));
            PopupChip(card, "PauseLevelChip", "chip_v2.png", new Vector2(0, 232), new Vector2(330, 62),
                "PauseLevelText", "NORMAL  1", 30, PopupInk);

            WinArtButton(card, "PauseCloseButton", "ButtonsV2/btn_round_close_v2.png", new Vector2(372, 432), new Vector2(104, 104));
            WinArtButton(card, "PauseResumeButton", "ButtonsV2/btn_pause_resume_v2.png", new Vector2(0, 95), new Vector2(580, 207));
            WinArtButton(card, "PauseRestartButton", "ButtonsV2/btn_pause_restart_v2.png", new Vector2(-172, -100), new Vector2(330, 140));
            WinArtButton(card, "PauseHomeButton", "ButtonsV2/btn_pause_home_v2.png", new Vector2(172, -100), new Vector2(330, 140));

            // "QUICK SETTINGS" with a thin line on each side.
            foreach (var x in new[] { -225f, 225f })
            {
                var line = Panel(card, "QuickSettingsLine", new Color32(150, 110, 60, 70), new Vector2(x, -205), new Vector2(210, 3));
                line.sprite = null;
                line.type = Image.Type.Simple;
                line.raycastTarget = false;
            }
            var quickLabel = Text(card, "QuickSettingsLabel", "QUICK SETTINGS", 24, FontStyle.Bold, PopupInk,
                new Vector2(0, -205), new Vector2(240, 40));
            quickLabel.color = new Color32(160, 120, 70, 255);

            RoundToggle(card, "PauseInlineMusicToggle", "music", "MUSIC", -255f);
            RoundToggle(card, "PauseInlineSfxToggle", "sound", "SOUND", -85f);
            RoundToggle(card, "PauseInlineHapticsToggle", "vibrate", "VIBRATE", 85f);
            WinArtButton(card, "PauseSettingsButton", "ButtonsV2/btn_round_settings_v2.png", new Vector2(255, -310), new Vector2(128, 128));
            RoundCaption(card, "MORE", 255f);
        }

        private static Image PopupArt(Transform parent, string name, string spritePath, Vector2 position, Vector2 size)
        {
            var image = Panel(parent, name, Color.white, position, size, LoadUiSprite(spritePath));
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        // Round sprite toggle: coloured icon when on, grey icon with a red slash when off.
        private static void RoundToggle(Transform parent, string name, string key, string caption, float x)
        {
            var onSprite = LoadUiSprite($"ButtonsV2/btn_round_{key}_on_v2.png");
            var offSprite = LoadUiSprite($"ButtonsV2/btn_round_{key}_off_v2.png");
            var node = Node(name, parent);
            var image = node.AddComponent<Image>();
            image.sprite = onSprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, -310), new Vector2(128, 128));
            var toggle = node.AddComponent<Toggle>();
            toggle.targetGraphic = image;
            toggle.isOn = true;
            var colors = toggle.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            toggle.colors = colors;
            node.AddComponent<SpriteToggleView>().Configure(image, onSprite, offSprite, null, null, null, null);
            RoundCaption(parent, caption, x);
        }

        private static void RoundCaption(Transform parent, string caption, float x)
        {
            var text = Text(parent, caption + "Caption", caption, 24, FontStyle.Bold, PopupInk,
                new Vector2(x, -400), new Vector2(170, 40));
            text.color = PopupInk;
        }

        // Full quick-settings popup (opened by MORE in the pause popup): four toggle rows, DONE and a close button.
        private static void CreateQuickSettingsPopup(Transform safe)
        {
            var card = PopupCardV2(safe, "PauseSettingsOverlay", new Vector2(900, 1100), "popup_badge_settings_v2.png",
                "title_settings_v2.png", new Vector2(420, 100));
            WinArtButton(card, "PauseSettingsCloseButton", "ButtonsV2/btn_round_close_v2.png", new Vector2(392, 492), new Vector2(104, 104));
            SpriteToggleRow(card, "PauseMusicToggle", "Music", "Background soundtrack", 250f, "music");
            SpriteToggleRow(card, "PauseSfxToggle", "Sound effects", "Moves, apples and hazards", 85f, "sound");
            SpriteToggleRow(card, "PauseHapticsToggle", "Haptics", "Gentle vibration feedback", -80f, "vibrate");
            SpriteToggleRow(card, "PauseReducedMotionToggle", "Reduced motion", "Shorter animations", -245f, "motion");
            WinArtButton(card, "PauseSettingsBackButton", "ButtonsV2/btn_done_v2.png", new Vector2(0, -410),
                new Vector2(330, 140));
        }

        // "Leave level?" confirmation: KEEP PLAYING is the big safe choice, LEAVE the smaller red one.
        private static void CreateConfirmPopup(Transform safe)
        {
            var card = PopupCardV2(safe, "ConfirmHomeOverlay", new Vector2(860, 740), "popup_badge_confirm_v2.png",
                "title_confirm_v2.png", new Vector2(560, 100));
            var subtitle = Text(card, "ModalSubtitle", "Current moves will be lost.", 32, FontStyle.Bold, PopupInk,
                new Vector2(0, 115), new Vector2(700, 60));
            Body(subtitle);
            subtitle.color = PopupInk;
            WinArtButton(card, "ConfirmStayButton", "ButtonsV2/btn_confirm_stay_v2.png", new Vector2(0, -25),
                new Vector2(580, 207));
            WinArtButton(card, "ConfirmHomeButton", "ButtonsV2/btn_confirm_home_v2.png", new Vector2(0, -220),
                new Vector2(360, 153));
        }

        // Win popup: star badge with slowly spinning rays, move count and reward chips, NEXT LEVEL, WATCH AD,
        // LEVELS / HOME. Labels are baked into the art (Text stays disabled; the controller may still write to it).
        private static void CreateWinPopup(Transform safe)
        {
            var card = PopupCardV2(safe, "WinOverlay", new Vector2(860, 1000), "popup_badge_win_v2.png",
                "title_win_v2.png", new Vector2(640, 100), rays: true);
            // V1-style animated mascot (play mode): the classic worm, belly full of apples, over the star badge.
            card.gameObject.AddComponent<SnakeApple.Presentation.Snake.PopupMascot>()
                .Configure("end_win", new Vector2(0, 405), 250f);
            Body(PopupChip(card, "WinMoveChip", "chip_v2.png", new Vector2(0, 250), new Vector2(420, 62),
                "WinMoveText", "Solved in 0 moves", 30, PopupInk));
            var rewardColor = new Color32(150, 92, 10, 255);
            var reward = PopupChip(card, "WinRewardChip", "chip_gold_v2.png", new Vector2(0, 178), new Vector2(520, 62),
                "WinRewardText", "FIRST CLEAR  •  +0 COINS", 28, rewardColor);
            reward.rectTransform.anchoredPosition = new Vector2(22, 0);
            var coin = Panel(reward.transform.parent, "RewardCoin", Color.white, new Vector2(-215, 0), new Vector2(46, 46),
                LoadUiSprite("Currency/coin.png"));
            coin.type = Image.Type.Simple;
            coin.preserveAspect = true;
            coin.raycastTarget = false;

            WinArtButton(card, "WinNextButton", "ButtonsV2/btn_win_next_v2.png", new Vector2(0, 30), new Vector2(580, 207));
            WinArtButton(card, "WinWatchAdButton", "ButtonsV2/btn_win_watch_ad_v2.png", new Vector2(0, -170), new Vector2(500, 163));
            WinArtButton(card, "WinLevelsButton", "ButtonsV2/btn_win_levels_v2.png", new Vector2(-172, -350), new Vector2(330, 140));
            WinArtButton(card, "WinHomeButton", "ButtonsV2/btn_pause_home_v2.png", new Vector2(172, -350), new Vector2(330, 140));
        }

        private static void WinArtButton(Transform parent, string name, string spritePath, Vector2 position, Vector2 size)
        {
            var button = SpriteButton(parent, name, string.Empty, spritePath, position, size, 36);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) label.enabled = false;
        }

        // Lose popup: the reason in a chip (ModalSubtitle, written by the controller), UNDO as the main action,
        // RESTART / HOME below.
        private static void CreateLosePopup(Transform safe)
        {
            var card = PopupCardV2(safe, "LoseOverlay", new Vector2(860, 760), "popup_badge_lose_v2.png",
                "title_lose_v2.png", new Vector2(460, 100));
            card.gameObject.AddComponent<SnakeApple.Presentation.Snake.PopupMascot>()
                .Configure("end_lose_new", new Vector2(0, 285), 240f);
            card.gameObject.AddComponent<SnakeApple.Presentation.Snake.LosePopupFx>();
            Body(PopupChip(card, "LoseReasonChip", "chip_v2.png", new Vector2(0, 120), new Vector2(660, 86),
                "ModalSubtitle", "The worm needs another route.", 30, PopupInk));
            WinArtButton(card, "LoseUndoButton", "ButtonsV2/btn_lose_undo_v2.png", new Vector2(0, -35), new Vector2(580, 207));
            WinArtButton(card, "LoseRestartButton", "ButtonsV2/btn_pause_restart_v2.png", new Vector2(-172, -230), new Vector2(330, 140));
            WinArtButton(card, "LoseHomeButton", "ButtonsV2/btn_pause_home_v2.png", new Vector2(172, -230), new Vector2(330, 140));
        }

        private static void CreateSharedPrefabs()
        {
            var primary = Button(null, "PrimaryButton", "BUTTON", Orange, Cream, Vector2.zero, new Vector2(720, 112), 31);
            PrefabUtility.SaveAsPrefabAsset(primary.gameObject, PrefabsFolder + "/PrimaryButton.prefab");
            UnityEngine.Object.DestroyImmediate(primary.gameObject);

            var modal = Panel(null, "ModalCard", Cream, Vector2.zero, new Vector2(790, 760));
            Text(modal.transform, "Title", "MODAL TITLE", 48, FontStyle.Bold, Ink,
                new Vector2(0, 250), new Vector2(680, 90));
            Body(Text(modal.transform, "Body", "Modal content", 24, FontStyle.Normal, MutedInk,
                new Vector2(0, 150), new Vector2(650, 100)));
            PrefabUtility.SaveAsPrefabAsset(modal.gameObject, PrefabsFolder + "/ModalCard.prefab");
            UnityEngine.Object.DestroyImmediate(modal.gameObject);
        }

        private static GameObject Node(string name, Transform parent)
        {
            var node = new GameObject(name, typeof(RectTransform));
            if (parent != null)
            {
                node.transform.SetParent(parent, false);
            }
            return node;
        }

        private static Image Panel(
            Transform parent,
            string name,
            Color color,
            Vector2 position,
            Vector2 size,
            Sprite sprite = null)
        {
            var node = Node(name, parent);
            var image = node.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : uiSprite;
            image.type = sprite == knobSprite ? Image.Type.Simple : Image.Type.Sliced;
            image.color = color;
            Place(image.rectTransform, new Vector2(0.5f, 0.5f), position, size);
            return image;
        }

        private static Text Text(
            Transform parent,
            string name,
            string value,
            int size,
            FontStyle style,
            Color color,
            Vector2 position,
            Vector2 dimensions,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var node = Node(name, parent);
            var text = node.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            if (font != null && font.name.StartsWith("LilitaOne")) text.fontStyle = FontStyle.Normal; // no faux bold
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            Place(text.rectTransform, new Vector2(0.5f, 0.5f), position, dimensions);
            return text;
        }

        private static Button Button(
            Transform parent,
            string name,
            string label,
            Color background,
            Color foreground,
            Vector2 position,
            Vector2 size,
            int fontSize)
        {
            var resources = new DefaultControls.Resources { standard = uiSprite };
            var node = DefaultControls.CreateButton(resources);
            node.name = name;
            if (parent != null)
            {
                node.transform.SetParent(parent, false);
            }
            var rect = node.GetComponent<RectTransform>();
            Place(rect, new Vector2(0.5f, 0.5f), position, size);
            var image = node.GetComponent<Image>();
            image.sprite = uiSprite;
            image.type = Image.Type.Sliced;
            image.color = background;
            var button = node.GetComponent<Button>();
            var colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = Color.Lerp(background, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(background, Color.black, 0.12f);
            colors.disabledColor = new Color(background.r, background.g, background.b, 0.48f);
            button.colors = colors;
            var text = node.GetComponentInChildren<Text>();
            text.font = font;
            text.text = label;
            text.fontSize = fontSize;
            text.fontStyle = font != null && font.name.StartsWith("LilitaOne") ? FontStyle.Normal : FontStyle.Bold;
            text.color = foreground;
            text.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private static void Blob(Transform parent, string name, Vector2 position, float size, Color color)
        {
            Panel(parent, name, color, position, new Vector2(size, size), knobSprite).raycastTarget = false;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void EnsureFolder(string parent, string child)
        {
            var path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

    }
}
