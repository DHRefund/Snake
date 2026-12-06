using System.Collections;
using System.Collections.Generic;
using SnakeApple.Application.GameSession;
using SnakeApple.Domain.Board;
using SnakeApple.Domain.Commands;
using SnakeApple.Domain.Entities;
using SnakeApple.Domain.Rules;
using SnakeApple.Infrastructure.Analytics;
using SnakeApple.Infrastructure.Levels;
using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.Ads;
using SnakeApple.Presentation.Audio;
using SnakeApple.Presentation.Navigation;
using SnakeApple.Presentation.Blocks;
using SnakeApple.Presentation.Cosmetics;
using SnakeApple.Presentation.Items;
using SnakeApple.Presentation.Snake;
using SnakeApple.Presentation.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    public sealed class GameplayScreenController : MonoBehaviour
    {
        private const string DefaultSnakeSkinResource = "SnakeSkins/LegacyV1SnakeSkin";
        private const string DefaultAutotileBlockSkinResource = "BlockSkins/IceBlockSkin";
        private const string DefaultBlockSkinResource = "BlockSkins/LegacyDefaultBlockSkin";
        // Items sit slightly above the tile centre so they line up with the blocks' raised top faces.
        private const float ItemLift = 0.08f;
        private const string DefaultItemSkinResource = "ItemSkins/DefaultItemSkin";
        private static readonly Color FloorColor = Color.clear;
        private static readonly Color WallColor = new Color32(72, 89, 91, 255);
        private static readonly Color ExitClosedColor = new Color32(104, 124, 113, 255);
        private static readonly Color ExitOpenColor = new Color32(51, 190, 118, 255);
        private static readonly Color AppleColor = new Color32(235, 73, 65, 255);
        private static readonly Color VipAppleColor = new Color32(255, 193, 48, 255);
        private static readonly Color HeadColor = new Color32(255, 178, 39, 255);
        private static readonly Color BodyColor = new Color32(255, 125, 37, 255);
        private static readonly Color TailColor = new Color32(239, 96, 34, 255);
        private static readonly Color RockColor = new Color32(112, 126, 132, 255);
        private static readonly Color HazardColor = new Color32(224, 72, 66, 255);
        private static readonly Color PortalColor = new Color32(151, 92, 220, 255);
        private static readonly Color ButtonColor = new Color32(246, 197, 57, 255);
        private static readonly Color DoorColor = new Color32(139, 91, 52, 255);
        private static readonly Color LaserColor = new Color32(255, 78, 111, 255);
        private static readonly Color WebColor = new Color32(187, 211, 215, 255);

        private readonly Dictionary<GridPos, Image> cellImages = new Dictionary<GridPos, Image>();
        private readonly Dictionary<GridPos, Text> cellLabels = new Dictionary<GridPos, Text>();
        private readonly Dictionary<GridPos, RectTransform> cellRects = new Dictionary<GridPos, RectTransform>();
        private readonly Dictionary<GridPos, BoardAppleView> appleViews = new Dictionary<GridPos, BoardAppleView>();
        private readonly Dictionary<GridPos, RectTransform> itemVisuals = new Dictionary<GridPos, RectTransform>();
        private RectTransform itemOverlay;
        private RectTransform portalFrontOverlay;
        // Teleporter cell -> direction of the cell its hidden pocket is in (grid axes, same orientation as the board
        // overlay). Used to orient the gate art and to fade the snake as it enters / leaves the pocket.
        private readonly Dictionary<GridPos, GridPos> portalDirs = new Dictionary<GridPos, GridPos>();
        private readonly Dictionary<GridPos, RectTransform> portalFronts = new Dictionary<GridPos, RectTransform>();
        // Light streaks that fill a teleporter's hidden pocket: one layer behind the snake, one over it.
        private readonly Dictionary<GridPos, RectTransform> portalLightBacks = new Dictionary<GridPos, RectTransform>();
        private readonly Dictionary<GridPos, RectTransform> portalLightFronts = new Dictionary<GridPos, RectTransform>();
        private readonly Dictionary<GridPos, RectTransform> portalBadges = new Dictionary<GridPos, RectTransform>();
        private readonly Dictionary<GridPos, GridPos> portalPartners = new Dictionary<GridPos, GridPos>();
        private readonly Dictionary<GridPos, int> portalStyles = new Dictionary<GridPos, int>();
        private TeleportExitHint teleportHint;
        private bool portalShaking;
        // Door latches, kept as siblings drawn just BEHIND their bar (the bar slides over the latch).
        private readonly Dictionary<GridPos, RectTransform> doorLatches = new Dictionary<GridPos, RectTransform>();
        private readonly Dictionary<GridPos, LaserBeamView> laserViews = new Dictionary<GridPos, LaserBeamView>();
        private readonly List<RectTransform> slideRails = new List<RectTransform>();
        private readonly Dictionary<GridPos, ToxicPoolView> toxicPools = new Dictionary<GridPos, ToxicPoolView>();
        private readonly Dictionary<GridPos, ExitPortalFx> exitFx = new Dictionary<GridPos, ExitPortalFx>();
        private readonly List<Direction> acceptedMoves = new List<Direction>();

        [Header("Legacy V1 snake demo")]
        [SerializeField] private SnakeSpriteSkin legacySnakeSkin;

        // Loaded on demand from the selected theme. Deliberately not serialized: a scene reference would keep that
        // skin's textures in memory whatever the player picked.
        private AutotileBlockSkin autotileBlockSkin;

        [Header("Legacy V1 default blocks")]
        [SerializeField] private BlockSpriteSkin legacyBlockSkin;

        [Header("Production item / object skin")]
        [SerializeField] private GameplayItemSkin itemSkin;

        private ScreenNavigator navigator;
        private PuzzleGameSession session;
        private LegacyLevelRecord levelRecord;
        private RectTransform boardGrid;
        private RectTransform snakeOverlay;
        private Text levelText;
        private Text pauseLevelText;
        private readonly List<(Toggle toggle, System.Func<bool> read)> quickSettingToggles = new List<(Toggle, System.Func<bool>)>();
        private Font cellLabelFont;
        private Text appleText;
        private Text appleIconText;
        private ExitStatusView exitStatus;
        private Text coinText;
        private Text feedbackText;
        private Text winRewardText;
        private Button winWatchAdButton;
        private Text winWatchAdLabel;
        private RewardedAdController rewardedAd;
        private bool winAdInProgress;
        private Text loseSubtitleText;
        private GameObject pauseOverlay;
        private GameObject pauseSettingsOverlay;
        private GameObject confirmHomeOverlay;
        private GameObject winOverlay;
        private GameObject loseOverlay;
        private Button undoButton;
        private Button loseUndoButton;
        private HintOfferPopup hintPopup;
        private Button loseSkipButton;
        private Button pauseSkipButton;
        private readonly SkipOffer skipOffer = new SkipOffer();
        private int hintPaidAt = -1; // move count whose hint was already obtained
        private bool unlockAdInProgress;
        private bool waitingForInterstitial;
        private Vector2 pointerDown;
        private bool pointerTracking;
        private bool completionCommitted;
        private Coroutine activeMoveRoutine;
        private bool isAnimating;
        // Moves pressed while the snake is still animating are buffered (a couple at most, extra presses are dropped) and
        // played back to back; while any are waiting the animations run faster so the snake keeps up with the player.
        private const int MaxQueuedMoves = 2;
        private const float CatchUpSpeed = 2f;
        private readonly Queue<Direction> queuedMoves = new Queue<Direction>();
        private float AnimationSpeed => queuedMoves.Count > 0 ? CatchUpSpeed : 1f;
        private readonly List<GameObject> snakeSegments = new List<GameObject>();

        private void Awake()
        {
            if (GetComponent<GameplayBanner>() == null) gameObject.AddComponent<GameplayBanner>();
            EnsureSnakeSkin();
            EnsureBlockSkin();
            EnsureItemSkin();
            ApplySelectedBackground();
            navigator = GetComponent<ScreenNavigator>();
            boardGrid = UiLookup.Find<RectTransform>(transform, "BoardGrid");
            snakeOverlay = UiLookup.Find<RectTransform>(transform, "SnakeOverlay");
            EnsureItemOverlay();
            levelText = UiLookup.Find<Text>(transform, "LevelText");
            coinText = UiLookup.FindOptional<Text>(transform, "CoinText");
            RefreshCoinText();
            appleText = UiLookup.FindOptional<Text>(transform, "AppleText"); // HUD exit status removed in UI v41
            appleIconText = UiLookup.FindOptional<Text>(transform, "AppleIcon");
            exitStatus = GetComponentInChildren<ExitStatusView>(true);
            feedbackText = UiLookup.Find<Text>(transform, "FeedbackText");
            pauseOverlay = UiLookup.FindObject(transform, "PauseOverlay");
            pauseSettingsOverlay = UiLookup.FindObject(transform, "PauseSettingsOverlay");
            confirmHomeOverlay = UiLookup.FindObject(transform, "ConfirmHomeOverlay");
            winOverlay = UiLookup.FindObject(transform, "WinOverlay");
            loseOverlay = UiLookup.FindObject(transform, "LoseOverlay");
            foreach (var popup in new[] { pauseOverlay, pauseSettingsOverlay, confirmHomeOverlay, winOverlay, loseOverlay })
                FullScreenDim.Attach(popup);
            winRewardText = UiLookup.Find<Text>(winOverlay.transform, "WinRewardText");
            loseSubtitleText = UiLookup.Find<Text>(loseOverlay.transform, "ModalSubtitle");
            undoButton = UiLookup.Find<Button>(transform, "UndoButton");
            loseUndoButton = UiLookup.Find<Button>(loseOverlay.transform, "LoseUndoButton");

            BindButton("PauseButton", ShowPause);
            BindButton("UndoButton", Undo);
            BindButton("RestartButton", Restart);
            BindButton("HintButton", ShowHint);
            BindButton("MoveUpButton", () => TryMove(Direction.Up));
            BindButton("MoveDownButton", () => TryMove(Direction.Down));
            BindButton("MoveLeftButton", () => TryMove(Direction.Left));
            BindButton("MoveRightButton", () => TryMove(Direction.Right));
            BindButton("PauseResumeButton", HidePause);
            BindButton("PauseSettingsButton", ShowPauseSettings);
            BindButton("PauseRestartButton", RestartFromPause);
            BindButton("PauseHomeButton", ShowHomeConfirmation);
            BindButton("PauseSettingsBackButton", HidePauseSettings);
            BindButton("ConfirmStayButton", HideHomeConfirmation);
            BindButton("ConfirmHomeButton", () => navigator.Load(ScreenNames.Home));
            BindButton("WinNextButton", NextLevel);
            BindButton("WinLevelsButton", () => LeaveWin(() => navigator.Load(ScreenNames.LevelSelect)));
            BindButton("WinHomeButton", () => LeaveWin(() => navigator.Load(ScreenNames.Home)));
            winWatchAdButton = UiLookup.Find<Button>(transform, "WinWatchAdButton");
            winWatchAdLabel = winWatchAdButton.GetComponentInChildren<Text>();
            winWatchAdButton.onClick.AddListener(WatchAdFromWin);
            rewardedAd = GetComponent<RewardedAdController>();
            if (rewardedAd == null) rewardedAd = gameObject.AddComponent<RewardedAdController>();
            BuildMonetizationUi();
            BindButton("LoseUndoButton", UndoFromLose);
            BindButton("LoseRestartButton", RestartFromLose);
            BindButton("LoseHomeButton", () => navigator.Load(ScreenNames.Home));

            BindQuickSetting("PauseMusicToggle", () => LocalProfileStore.Music, value => LocalProfileStore.Music = value);
            BindQuickSetting("PauseSfxToggle", () => LocalProfileStore.Sfx, value => LocalProfileStore.Sfx = value);
            BindQuickSetting("PauseHapticsToggle", () => LocalProfileStore.Haptics, value => LocalProfileStore.Haptics = value);
            BindQuickSetting("PauseReducedMotionToggle", () => LocalProfileStore.ReducedMotion,
                value => LocalProfileStore.ReducedMotion = value);
            // Pause popup V2: inline round toggles, a close button and the current level chip (optional so older
            // generated scenes still load).
            BindQuickSetting("PauseInlineMusicToggle", () => LocalProfileStore.Music, value => LocalProfileStore.Music = value, true);
            BindQuickSetting("PauseInlineSfxToggle", () => LocalProfileStore.Sfx, value => LocalProfileStore.Sfx = value, true);
            BindQuickSetting("PauseInlineHapticsToggle", () => LocalProfileStore.Haptics, value => LocalProfileStore.Haptics = value, true);
            var pauseCloseButton = UiLookup.FindOptional<Button>(transform, "PauseCloseButton");
            if (pauseCloseButton != null) pauseCloseButton.onClick.AddListener(HidePause);
            var pauseSettingsCloseButton = UiLookup.FindOptional<Button>(transform, "PauseSettingsCloseButton");
            if (pauseSettingsCloseButton != null) pauseSettingsCloseButton.onClick.AddListener(HidePauseSettings);
            pauseLevelText = UiLookup.FindOptional<Text>(transform, "PauseLevelText");

            pauseOverlay.SetActive(false);
            pauseSettingsOverlay.SetActive(false);
            confirmHomeOverlay.SetActive(false);
            winOverlay.SetActive(false);
            loseOverlay.SetActive(false);
        }

        private void OnEnable()
        {
            // Also runs after a Unity domain reload, when an already-open scene can lose a newly
            // introduced serialized reference until it is reloaded from disk.
            EnsureSnakeSkin();
            EnsureBlockSkin();
            EnsureItemSkin();
        }

        private void ApplySelectedBackground()
        {
            var themes = ThemeCatalog.Load();
            var selected = LocalProfileStore.SelectedBackground;
            var background = themes != null ? themes.FindBackground(selected) : null;
            if (background == null || !background.IsAvailable || !LocalProfileStore.IsBackgroundUnlocked(selected)) return;

            var art = UiLookup.FindOptional<Image>(transform, "BackgroundArt");
            var sprite = art != null ? background.LoadArt() : null;
            if (sprite == null) return;
            art.sprite = sprite;
            var fitter = art.GetComponent<AspectRatioFitter>();
            if (fitter != null) fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
            art.rectTransform.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height);
        }

        private void EnsureItemSkin()
        {
            if (itemSkin != null && itemSkin.IsConfigured) return;

            itemSkin = Resources.Load<GameplayItemSkin>(DefaultItemSkinResource);
            if (itemSkin == null)
            {
                Debug.LogWarning($"Item skin resource was not found at {DefaultItemSkinResource}.", this);
            }
        }

        private void EnsureSnakeSkin()
        {
            // The selected skin; an unknown saved id falls back to the default skin, then the first catalog skin.
            var catalog = SnakeSkinCatalog.Load();
            var loadedSkin = catalog != null ? catalog.ResolveSelectedSkin() : null;

            if (loadedSkin != null && loadedSkin.IsConfigured)
            {
                legacySnakeSkin = loadedSkin;
                return;
            }

            if (legacySnakeSkin != null && legacySnakeSkin.IsConfigured) return;

            legacySnakeSkin = Resources.Load<SnakeSpriteSkin>(DefaultSnakeSkinResource);
            if (legacySnakeSkin == null)
            {
                Debug.LogError($"Snake skin resource was not found at {DefaultSnakeSkinResource}.", this);
            }
            else if (!legacySnakeSkin.IsConfigured)
            {
                Debug.LogError(
                    $"Snake skin {legacySnakeSkin.name} is incomplete (phases: {legacySnakeSkin.PhaseCount}).",
                    legacySnakeSkin);
            }
        }

        private void EnsureBlockSkin()
        {
            var themes = ThemeCatalog.Load();
            var selectedTheme = LocalProfileStore.SelectedBlockTheme;
            var theme = themes != null ? themes.FindBlock(selectedTheme) : null;
            if (theme != null && theme.IsAvailable && LocalProfileStore.IsBlockThemeUnlocked(selectedTheme))
            {
                autotileBlockSkin = theme.LoadSkin();
            }

            if (autotileBlockSkin == null || !autotileBlockSkin.IsConfigured)
            {
                autotileBlockSkin = Resources.Load<AutotileBlockSkin>(DefaultAutotileBlockSkinResource);
            }

            if (autotileBlockSkin != null && autotileBlockSkin.IsConfigured) return;

            if (legacyBlockSkin != null && legacyBlockSkin.IsConfigured) return;

            legacyBlockSkin = Resources.Load<BlockSpriteSkin>(DefaultBlockSkinResource);
            if (legacyBlockSkin == null)
            {
                Debug.LogError($"Block skin resource was not found at {DefaultBlockSkinResource}.", this);
            }
            else if (!legacyBlockSkin.IsConfigured)
            {
                Debug.LogError($"Block skin {legacyBlockSkin.name} is incomplete.", legacyBlockSkin);
            }
        }

        private void Start()
        {
            LoadSelectedLevel();
            AudioManager.RescanWidgets();
        }

        private void WatchAdFromWin()
        {
            if (winAdInProgress) return;
            winAdInProgress = rewardedAd.TryShow(committed =>
            {
                winAdInProgress = false;
                RefreshCoinText();
                winRewardText.text = committed
                    ? $"+{RewardLedger.RewardCoins} BONUS COINS!"
                    : "NO REWARD THIS TIME";
            });
        }

        private void RefreshCoinText()
        {
            if (coinText != null) coinText.text = LocalProfileStore.Coins.ToString();
        }

        private void RefreshWinAdButton()
        {
            winWatchAdButton.gameObject.SetActive(true);
            winWatchAdLabel.text = winAdInProgress ? "WATCHING..." : $"WATCH AD  +{RewardLedger.RewardCoins}";
            winWatchAdButton.interactable = !winAdInProgress && rewardedAd.IsReady;
        }

        private void Update()
        {
            if (winOverlay.activeSelf) RefreshWinAdButton();
            RefreshMonetizationUi();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleBack();
                return;
            }

            if (session == null || IsModalOpen()) return;

            if (Input.GetKeyDown(KeyCode.Z))
            {
                Undo();
                return;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                Restart();
                return;
            }

            if (TryReadKeyboardDirection(out var direction))
            {
                TryMove(direction);
                heldDirection = direction;
                nextHoldRepeat = Time.unscaledTime + HoldRepeatDelay;
            }
            else if (heldDirection.HasValue && TryReadHeldDirection(out var held) && held == heldDirection.Value)
            {
                // Key kept down: keep moving, one step per finished animation (never piling up a queue).
                if (!isAnimating && queuedMoves.Count == 0 && Time.unscaledTime >= nextHoldRepeat) TryMove(held);
            }
            else
            {
                heldDirection = null;
            }

            ReadSwipe();
        }

        // Set when a level is loaded or restarted; the next snake render plays the head's intro animation.
        private bool headIntroPending;

        private void LoadSelectedLevel()
        {
            CancelActiveAnimation();
            cellRects.Clear();
            var catalog = LegacyLevelCatalogLoader.Load();
            var mode = LevelProgressStore.SelectedMode;
            var number = LevelProgressStore.SelectedLevel;
            levelRecord = catalog.Find(mode, number);
            if (levelRecord == null)
            {
                feedbackText.text = $"Missing {mode} level {number}.";
                return;
            }

            session = new PuzzleGameSession(LegacyLevelAdapter.ToDefinition(levelRecord), new PuzzleRules());
            headIntroPending = true;
            acceptedMoves.Clear();
            completionCommitted = false;
            pauseOverlay.SetActive(false);
            pauseSettingsOverlay.SetActive(false);
            confirmHomeOverlay.SetActive(false);
            winOverlay.SetActive(false);
            loseOverlay.SetActive(false);
            ResetMonetizationForLevel();
            GameAnalytics.Level("level_start", mode, number);
            levelText.text = $"{mode.ToUpperInvariant()}  {number}";
            RefreshBoard(IsChallengeMode()
                ? "Reach the exit. Apples are optional in Challenge."
                : "Eat every apple, then enter the exit.");
        }

        private void BuildBoard(PuzzleState state)
        {
            paintSignatures = null;
            for (var index = boardGrid.childCount - 1; index >= 0; index--)
            {
                // Destroy is deferred until end-of-frame. Disable first so GridLayoutGroup does
                // not include stale cells when this same frame builds the replacement board.
                var child = boardGrid.GetChild(index).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            ClearAppleViews();
            cellImages.Clear();
            cellLabels.Clear();
            cellRects.Clear();

            for (var index = snakeSegments.Count - 1; index >= 0; index--)
            {
                if (snakeSegments[index] != null)
                {
                    Destroy(snakeSegments[index]);
                }
            }
            snakeSegments.Clear();

            for (var index = snakeOverlay.childCount - 1; index >= 0; index--)
            {
                var child = snakeOverlay.GetChild(index).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            var minX = state.Size.Width;
            var minY = state.Size.Height;
            var maxX = 0;
            var maxY = 0;
            for (var y = 0; y < state.Size.Height; y++)
            {
                for (var x = 0; x < state.Size.Width; x++)
                {
                    var position = new GridPos(x, y);
                    if (state.CellAt(position) == '0') continue;
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            foreach (var segment in state.Snake)
            {
                minX = Mathf.Min(minX, segment.X);
                maxX = Mathf.Max(maxX, segment.X);
                minY = Mathf.Min(minY, segment.Y);
                maxY = Mathf.Max(maxY, segment.Y);
            }

            foreach (var movable in state.Movables)
            {
                minX = Mathf.Min(minX, movable.Key.X);
                maxX = Mathf.Max(maxX, movable.Key.X);
                minY = Mathf.Min(minY, movable.Key.Y);
                maxY = Mathf.Max(maxY, movable.Key.Y);
            }

            foreach (var platform in state.SlidePlatforms)
            {
                minX = Mathf.Min(minX, Mathf.Min(platform.First.X, platform.Second.X));
                maxX = Mathf.Max(maxX, Mathf.Max(platform.First.X, platform.Second.X));
                minY = Mathf.Min(minY, Mathf.Min(platform.First.Y, platform.Second.Y));
                maxY = Mathf.Max(maxY, Mathf.Max(platform.First.Y, platform.Second.Y));
            }

            minX = Mathf.Max(0, minX - 1);
            maxX = Mathf.Min(state.Size.Width - 1, maxX + 1);
            minY = Mathf.Max(0, minY - 1);
            maxY = Mathf.Min(state.Size.Height - 1, maxY + 1);
            var columns = Mathf.Max(1, maxX - minX + 1);
            var rows = Mathf.Max(1, maxY - minY + 1);
            var layout = boardGrid.GetComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = columns;
            layout.startCorner = GridLayoutGroup.Corner.LowerLeft;
            // V1 wall sprites are modular tiles whose edges meet exactly at the grid boundary.
            layout.spacing = Vector2.zero;
            var availableWidth = boardGrid.rect.width > 0f ? boardGrid.rect.width : 820f;
            var availableHeight = boardGrid.rect.height > 0f ? boardGrid.rect.height : 640f;
            var cellSize = Mathf.Min(
                availableWidth / columns,
                availableHeight / rows);
            cellSize = Mathf.Max(8f, cellSize);
            layout.cellSize = new Vector2(cellSize, cellSize);
            layout.childAlignment = TextAnchor.MiddleCenter;

            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var position = new GridPos(x, y);
                    var cellObject = new GameObject($"Cell_{x}_{y}", typeof(RectTransform), typeof(Image));
                    cellObject.transform.SetParent(boardGrid, false);
                    var image = cellObject.GetComponent<Image>();
                    image.raycastTarget = false;
                    var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
                    labelObject.transform.SetParent(cellObject.transform, false);
                    var labelRect = (RectTransform)labelObject.transform;
                    labelRect.anchorMin = Vector2.zero;
                    labelRect.anchorMax = Vector2.one;
                    labelRect.offsetMin = Vector2.zero;
                    labelRect.offsetMax = Vector2.zero;
                    var label = labelObject.GetComponent<Text>();
                    label.font = cellLabelFont != null ? cellLabelFont : (cellLabelFont = UiLookup.FontOf(transform, "LevelText"));
                    label.fontSize = Mathf.Clamp(Mathf.RoundToInt(cellSize * 0.22f), 9, 20);
                    label.fontStyle = FontStyle.Bold;
                    label.alignment = TextAnchor.MiddleCenter;
                    label.color = Color.white;
                    label.raycastTarget = false;
                    cellImages[position] = image;
                    cellLabels[position] = label;
                    cellRects[position] = (RectTransform)cellObject.transform;
                }
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(boardGrid);
        }

        private void RefreshBoard(string feedback)
        {
            var state = session.CurrentState;
            if (cellRects.Count == 0 || boardGrid.childCount == 0)
            {
                BuildBoard(state);
            }
            foreach (var entry in cellImages)
            {
                var pos = entry.Key;
                if (state.Movables.ContainsKey(pos) || IsSlidePlatformPosition(state, pos))
                {
                    InvalidateCellPaint(state, pos);
                    ClearWallVisuals(pos, false);
                    entry.Value.sprite = null;
                    entry.Value.color = FloorColor;
                    entry.Value.rectTransform.localEulerAngles = Vector3.zero;
                    cellLabels[pos].text = string.Empty;
                    continue;
                }

                if (!CellNeedsRepaint(state, pos)) continue;
                PaintStaticCell(state, pos);
            }

            SyncAppleViews(state);

            PaintSlidePlatforms(state);
            RefreshToxicPools(state);

            foreach (var movable in state.Movables)
            {
                var sprite = movable.Value == MovableKind.Bomb
                    ? (itemSkin != null ? itemSkin.Bomb : null)
                    : (itemSkin != null ? itemSkin.Rock : null);
                var fallbackColor = movable.Value == MovableKind.Bomb ? LaserColor : RockColor;
                var fallbackLabel = movable.Value == MovableKind.Bomb ? "BOMB" : "ROCK";
                SetCellSprite(movable.Key, sprite, Color.white, fallbackLabel);
            }

            RefreshLaserBeams(state);
            PaintSnake(state);
            RefreshTeleportHint(state);

            if (appleIconText != null) appleIconText.text = IsChallengeMode() ? "◇" : "●";
            if (appleText != null) appleText.text = IsChallengeMode() ? "EXIT" : state.RemainingApples.ToString();
            if (exitStatus != null) exitStatus.Apply(state.RemainingApples, IsChallengeMode());
            undoButton.interactable = session.CanUndo;
            loseUndoButton.interactable = session.CanUndo;
            feedbackText.text = feedback;
        }

        // Apples are drawn in their own overlay (above walls, below the snake) because wall sprites spill into
        // the neighbouring cells and would otherwise cover them.
        private void EnsureItemOverlay()
        {
            if (itemOverlay != null) return;
            var node = new GameObject("ItemOverlay", typeof(RectTransform));
            itemOverlay = (RectTransform)node.transform;
            itemOverlay.SetParent(boardGrid.parent, false);
            itemOverlay.anchorMin = snakeOverlay.anchorMin;
            itemOverlay.anchorMax = snakeOverlay.anchorMax;
            itemOverlay.pivot = snakeOverlay.pivot;
            itemOverlay.anchoredPosition = snakeOverlay.anchoredPosition;
            itemOverlay.sizeDelta = snakeOverlay.sizeDelta;
            itemOverlay.SetSiblingIndex(boardGrid.GetSiblingIndex() + 1);

            // Teleporter rims are drawn in front of the snake so the body looks like it passes through the gate.
            var front = new GameObject("PortalFrontOverlay", typeof(RectTransform));
            portalFrontOverlay = (RectTransform)front.transform;
            portalFrontOverlay.SetParent(snakeOverlay.parent, false);
            portalFrontOverlay.anchorMin = snakeOverlay.anchorMin;
            portalFrontOverlay.anchorMax = snakeOverlay.anchorMax;
            portalFrontOverlay.pivot = snakeOverlay.pivot;
            portalFrontOverlay.anchoredPosition = snakeOverlay.anchoredPosition;
            portalFrontOverlay.sizeDelta = snakeOverlay.sizeDelta;
            portalFrontOverlay.SetSiblingIndex(snakeOverlay.GetSiblingIndex() + 1);
        }

        private void PaintApple(PuzzleState state, GridPos position, bool vip)
        {
            var sprite = itemSkin != null ? (vip ? itemSkin.AppleVip : itemSkin.AppleNormal) : null;
            if (sprite == null || itemOverlay == null)
            {
                SetCellSprite(position, sprite, Color.white, vip ? "VIP" : "APPLE");
                return;
            }

            SetCell(position, Color.clear, string.Empty);
            if (!cellRects.TryGetValue(position, out var cellRect)) return;

            if (!appleViews.TryGetValue(position, out var view) || view == null)
            {
                view = BoardAppleView.Create(itemOverlay, position.X * 31 + position.Y * 17, sprite, vip, itemSkin);
                appleViews[position] = view;
                view.PlayAppear();
            }

            var restsOnWall = IsWallAt(state, new GridPos(position.X, position.Y - 1));
            var wallOnRight = IsWallAt(state, new GridPos(position.X + 1, position.Y));
            view.Place(itemOverlay.InverseTransformPoint(cellRect.position), GetCellSize(), restsOnWall, wallOnRight);
        }

        // An apple that is no longer in the state was eaten: play its pop effect instead of vanishing.
        private void SyncAppleViews(PuzzleState state)
        {
            List<GridPos> eaten = null;
            foreach (var pair in appleViews)
            {
                var cell = state.CellAt(pair.Key);
                if (cell == '2' || cell == '8') continue;
                if (eaten == null) eaten = new List<GridPos>();
                eaten.Add(pair.Key);
            }

            if (eaten == null) return;
            foreach (var position in eaten)
            {
                if (appleViews[position] != null) appleViews[position].PlayEat();
                appleViews.Remove(position);
            }
        }

        private void ClearAppleViews()
        {
            foreach (var view in appleViews.Values)
            {
                if (view != null) Destroy(view.gameObject);
            }

            appleViews.Clear();

            foreach (var visual in itemVisuals.Values)
            {
                if (visual != null) Destroy(visual.gameObject);
            }

            itemVisuals.Clear();

            foreach (var visual in portalFronts.Values)
            {
                if (visual != null) Destroy(visual.gameObject);
            }

            portalFronts.Clear();
            foreach (var visual in portalLightBacks.Values)
            {
                if (visual != null) Destroy(visual.gameObject);
            }

            portalLightBacks.Clear();
            foreach (var visual in portalLightFronts.Values)
            {
                if (visual != null) Destroy(visual.gameObject);
            }

            portalLightFronts.Clear();
            foreach (var visual in portalBadges.Values)
            {
                if (visual != null) Destroy(visual.gameObject);
            }

            portalBadges.Clear();
            HideTeleportHint();
            portalPartners.Clear();
            portalStyles.Clear();
            portalShaking = false;
            foreach (var latchVisual in doorLatches.Values)
            {
                if (latchVisual != null) Destroy(latchVisual.gameObject);
            }

            doorLatches.Clear();
            ClearLaserViews();
            ClearSlideRails();
            ClearToxicPools();
            ClearExitFx();
            portalDirs.Clear();
        }

        // Wall art lives in child objects of the cell (the autotile "BlockVisual", or the legacy edge / corner layers). They
        // are not part of the cell's own image, so when a wall disappears (a bomb blew it up) they must be removed or hidden
        // explicitly, otherwise the brick keeps being drawn on an empty cell. Legacy layers are rebuilt on every paint.
        private void ClearWallVisuals(GridPos position, bool keepBlockVisual)
        {
            if (!cellRects.TryGetValue(position, out var cellRect) || cellRect == null) return;
            for (var index = cellRect.childCount - 1; index >= 0; index--)
            {
                var child = cellRect.GetChild(index);
                if (child.name == "BlockVisual")
                {
                    child.gameObject.SetActive(keepBlockVisual);
                }
                else if (child.name == "TopEdge" || child.name == "LeftEdge" || child.name == "TopRightCorner" ||
                         child.name == "BottomLeftCorner")
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }
        }

        // Repainting every cell after every move (hundreds of wall tiles on a big board) is what made fast play stutter. A
        // cell is only repainted when something that its painting depends on has changed: its character, whether the
        // four neighbours are walls (autotile edges, apple / portal placement), door and button state, and exit state.
        private int[] paintSignatures;

        private int CellSignature(PuzzleState state, GridPos position)
        {
            var value = state.CellAt(position);
            var signature = (int)value;
            if (IsWallAt(state, new GridPos(position.X, position.Y + 1))) signature |= 1 << 16;
            if (IsWallAt(state, new GridPos(position.X + 1, position.Y))) signature |= 1 << 17;
            if (IsWallAt(state, new GridPos(position.X, position.Y - 1))) signature |= 1 << 18;
            if (IsWallAt(state, new GridPos(position.X - 1, position.Y))) signature |= 1 << 19;
            if (state.IsDoorClosed(position)) signature |= 1 << 20;
            if ("LMNOQRST".IndexOf(value) >= 0 && (state.IsButtonPressed(position) || IsButtonOccupied(state, position))) signature |= 1 << 21;
            if (value == 'X' && IsExitAvailable(state)) signature |= 1 << 22;
            return signature;
        }

        private bool CellNeedsRepaint(PuzzleState state, GridPos position)
        {
            var count = state.Size.Width * state.Size.Height;
            if (paintSignatures == null || paintSignatures.Length != count)
            {
                paintSignatures = new int[count];
                for (var i = 0; i < count; i++) paintSignatures[i] = -1;
            }

            var index = position.Y * state.Size.Width + position.X;
            var signature = CellSignature(state, position);
            if (paintSignatures[index] == signature) return false;
            paintSignatures[index] = signature;
            return true;
        }

        // Forces the next refresh to repaint this cell (it was painted by something other than PaintStaticCell).
        private void InvalidateCellPaint(PuzzleState state, GridPos position)
        {
            if (paintSignatures == null) return;
            var index = position.Y * state.Size.Width + position.X;
            if (index >= 0 && index < paintSignatures.Length) paintSignatures[index] = -1;
        }

        private void PaintStaticCell(PuzzleState state, GridPos position)
        {
            var value = state.CellAt(position);
            ClearWallVisuals(position, IsWallCell(value));
            if (IsWallCell(value))
            {
                if (autotileBlockSkin != null && autotileBlockSkin.IsConfigured)
                {
                    PaintAutotileWall(state, position);
                }
                else
                {
                    PaintLegacyWall(state, position);
                }
            }
            else if (value == '2')
            {
                PaintApple(state, position, false);
            }
            else if (value == '8')
            {
                PaintApple(state, position, true);
            }
            else if (value == 'X')
            {
                var available = IsExitAvailable(state);
                var tint = available ? Color.white : new Color(0.5f, 0.5f, 0.55f, 0.9f);
                SetCellSprite(position, itemSkin != null ? itemSkin.ExitPortal : null, tint, available ? "EXIT" : "LOCK",
                    0f, 1f, ItemLift);
                PaintExitFx(position, available);
            }
            else if ("ghij".IndexOf(value) >= 0)
            {
                var rot = value == 'g' ? 0f : value == 'h' ? 270f : value == 'i' ? 180f : 90f;
                SetCellSprite(position, itemSkin != null ? itemSkin.Spike : null, Color.white, "SPIKE", rot);
                // The spike art is a circular saw: keep it turning. Each saw starts at its own angle so a row of them
                // does not spin in lockstep.
                if (itemVisuals.TryGetValue(position, out var sawVisual) && sawVisual != null)
                {
                    var spin = sawVisual.GetComponent<SpinningVisual>();
                    if (spin == null) spin = sawVisual.gameObject.AddComponent<SpinningVisual>();
                    spin.Configure(rot, -200f, (position.X * 47 + position.Y * 29) % 360);
                }
            }
            else if (value == '6')
            {
                if (itemSkin != null && itemSkin.ToxicAcid != null) SetCell(position, FloorColor, string.Empty);
                else SetCellSprite(position, null, Color.white, "TOX");
            }
            else if (value == 'A')
            {
                SetCellSprite(position, itemSkin != null ? itemSkin.SpiderWeb : null, Color.white, "WEB");
                if (itemVisuals.TryGetValue(position, out var webVisual) && webVisual != null)
                {
                    var sway = webVisual.GetComponent<SpiderWebSway>();
                    if (sway == null) sway = webVisual.gameObject.AddComponent<SpiderWebSway>();
                    sway.Configure(position.X * 31 + position.Y * 17);
                }
            }
            else if ("cdefCDEF".IndexOf(value) >= 0)
            {
                PaintTeleport(state, position, value);
            }
            else if ("LMNOQRST".IndexOf(value) >= 0)
            {
                var isPressed = state.IsButtonPressed(position) || IsButtonOccupied(state, position);
                var btnSprite = itemSkin != null ? (isPressed ? itemSkin.ButtonPressed : itemSkin.ButtonReleased) : null;
                SetCellSprite(position, btnSprite, Color.white, "BUTTON");
            }
            else if ("lmno".IndexOf(value) >= 0)
            {
                PaintDoor(state, position, value);
            }
            else if ("qrst".IndexOf(value) >= 0)
            {
                PaintLaserGun(position, value);
            }
            else if (value == 'k')
            {
                SetCellSprite(position, itemSkin != null ? itemSkin.BombRemote : null, Color.white, "REMOTE");
            }
            else
            {
                SetCell(position, FloorColor, string.Empty);
            }
        }

        private void PaintAutotileWall(PuzzleState state, GridPos position)
        {
            var up = IsWallAt(state, new GridPos(position.X, position.Y + 1));
            var right = IsWallAt(state, new GridPos(position.X + 1, position.Y));
            var down = IsWallAt(state, new GridPos(position.X, position.Y - 1));
            var left = IsWallAt(state, new GridPos(position.X - 1, position.Y));

            var mask = 0;
            if (up) mask |= 1;
            if (right) mask |= 2;
            if (down) mask |= 4;
            if (left) mask |= 8;

            var sprite = autotileBlockSkin.GetSprite(mask, position);
            if (sprite == null)
            {
                PaintLegacyWall(state, position);
                return;
            }

            var baseImage = cellImages[position];
            baseImage.sprite = null;
            baseImage.color = Color.clear;
            cellLabels[position].text = string.Empty;

            var cellRect = cellRects[position];
            var visualTransform = cellRect.Find("BlockVisual");
            GameObject visualObject;
            if (visualTransform != null)
            {
                visualObject = visualTransform.gameObject;
            }
            else
            {
                visualObject = new GameObject("BlockVisual", typeof(RectTransform), typeof(Image));
                visualObject.transform.SetParent(cellRect, false);
            }

            visualObject.SetActive(true);
            var visualRect = (RectTransform)visualObject.transform;
            visualRect.anchorMin = visualRect.anchorMax = new Vector2(0.5f, 0.5f);

            var ppu = sprite.pixelsPerUnit > 0f ? sprite.pixelsPerUnit : 256f;
            var pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            visualRect.pivot = pivot;
            visualRect.anchoredPosition = Vector2.zero;

            var cellSize = Mathf.Min(cellRect.rect.width, cellRect.rect.height);
            if (cellSize <= 0f)
            {
                var layout = boardGrid.GetComponent<GridLayoutGroup>();
                if (layout != null) cellSize = layout.cellSize.x;
                if (cellSize <= 0f) cellSize = 64f;
            }

            var unitSize = sprite.rect.size / ppu;
            visualRect.sizeDelta = unitSize * cellSize;

            var visualImage = visualObject.GetComponent<Image>();
            visualImage.sprite = sprite;
            visualImage.color = Color.white;
            visualImage.type = Image.Type.Simple;
            visualImage.preserveAspect = false;
            visualImage.raycastTarget = false;
        }

        private void PaintLegacyWall(PuzzleState state, GridPos position)
        {
            if (legacyBlockSkin == null || !legacyBlockSkin.IsConfigured)
            {
                SetCell(position, WallColor, string.Empty);
                return;
            }

            var left = IsWallAt(state, new GridPos(position.X - 1, position.Y));
            var right = IsWallAt(state, new GridPos(position.X + 1, position.Y));
            var top = IsWallAt(state, new GridPos(position.X, position.Y + 1));
            var bottom = IsWallAt(state, new GridPos(position.X, position.Y - 1));

            var image = cellImages[position];
            image.sprite = legacyBlockSkin.Body(left, right, top, bottom, position);
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            cellLabels[position].text = string.Empty;

            // These are the five child layers and local positions used by V1's BoxObject.
            if (!top)
            {
                var topSprite = !left
                    ? legacyBlockSkin.TopLeft
                    : !right ? legacyBlockSkin.TopRight : legacyBlockSkin.TopMid;
                AddBlockLayer(position, "TopEdge", topSprite, new Vector2(-0.02f, 0.463f));
            }

            if (!left)
            {
                var leftSprite = !top
                    ? legacyBlockSkin.LeftTop
                    : !bottom ? legacyBlockSkin.LeftBot : legacyBlockSkin.LeftMid;
                AddBlockLayer(position, "LeftEdge", leftSprite, new Vector2(-0.456f, -0.011f));
            }

            if (!top && !right)
            {
                AddBlockLayer(position, "TopRightCorner", legacyBlockSkin.TopRightCorner,
                    new Vector2(0.5145f, 0.365f));
            }

            if (!left && !bottom)
            {
                AddBlockLayer(position, "BottomLeftCorner", legacyBlockSkin.BotLeftCorner,
                    new Vector2(-0.4099f, -0.6344f));
            }
        }

        private void AddBlockLayer(GridPos position, string layerName, Sprite sprite, Vector2 localPosition)
        {
            if (sprite == null) return;

            var cellRect = cellRects[position];
            var layerObject = new GameObject(layerName, typeof(RectTransform), typeof(Image));
            layerObject.transform.SetParent(cellRect, false);
            var layerRect = (RectTransform)layerObject.transform;
            layerRect.anchorMin = layerRect.anchorMax = new Vector2(0.5f, 0.5f);
            layerRect.pivot = new Vector2(0.5f, 0.5f);

            var unitSize = sprite.rect.size / sprite.pixelsPerUnit;
            var pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            var pivotCorrection = Vector2.Scale(new Vector2(0.5f - pivot.x, 0.5f - pivot.y), unitSize);
            var cellSize = Mathf.Min(cellRect.rect.width, cellRect.rect.height);
            layerRect.sizeDelta = unitSize * cellSize;
            layerRect.anchoredPosition = (localPosition + pivotCorrection) * cellSize;

            var layerImage = layerObject.GetComponent<Image>();
            layerImage.sprite = sprite;
            layerImage.color = Color.white;
            layerImage.type = Image.Type.Simple;
            layerImage.preserveAspect = true;
            layerImage.raycastTarget = false;
        }

        private static bool IsWallAt(PuzzleState state, GridPos position)
        {
            return position.X >= 0 && position.X < state.Size.Width &&
                   position.Y >= 0 && position.Y < state.Size.Height &&
                   IsWallCell(state.CellAt(position));
        }

        private static bool IsWallCell(char value)
        {
            return value == '1' || value == '7' || value == 'p' || value == 'B';
        }

        private void TryMove(Direction direction)
        {
            if (session == null || session.CurrentState.Status != SessionStatus.Playing) return;

            if (isAnimating)
            {
                if (queuedMoves.Count < MaxQueuedMoves) queuedMoves.Enqueue(direction);
                return;
            }

            var startState = session.CurrentState.Clone();
            var result = session.Move(direction);
            if (!result.IsAccepted)
            {
                StartCoroutine(BumpHeadRoutine(direction, result.RejectionReason));
                PlayPortalBlockedFeedback(startState, direction, result.RejectionReason);
                if (result.RejectionReason == MoveRejectionReason.MovableBlocked)
                {
                    StartCoroutine(ShakeMovableRoutine(startState.Head + direction.ToOffset(), direction));
                }
                else if (result.RejectionReason == MoveRejectionReason.ClosedDoor)
                {
                    StartCoroutine(ShakeMovableRoutine(DoorLatchCell(startState, startState.Head + direction.ToOffset()), direction,
                        new Color(1f, 0.55f, 0.5f, 1f)));
                }
                return;
            }

            acceptedMoves.Add(direction);
            HideTeleportHint();
            activeMoveRoutine = StartCoroutine(AnimateMoveRoutine(startState, result, direction));
        }

        private IEnumerator BumpHeadRoutine(Direction direction, MoveRejectionReason reason)
        {
            isAnimating = true;
            AudioManager.Play(SfxCue.Blocked);
            feedbackText.text = $"Blocked: {reason}";

            Transform headTransform = null;
            if (snakeSegments.Count > 0 && snakeSegments[snakeSegments.Count - 1] != null)
            {
                headTransform = snakeSegments[snakeSegments.Count - 1].transform;
            }
            else if (snakeOverlay.childCount > 0)
            {
                headTransform = snakeOverlay.GetChild(snakeOverlay.childCount - 1);
            }

            if (headTransform != null)
            {
                var spine = headTransform.GetComponentInChildren<SnakeSpineHead>();
                if (spine != null)
                {
                    spine.PlayHitWall();
                }

                var initialPos = headTransform.localPosition;
                var dirOffset = direction.ToOffset();
                var bumpOffset = new Vector3(dirOffset.X, dirOffset.Y, 0f) * (GetCellSize() * 0.16f);

                // The neck underlay is a child of the head, so it would travel with it and leave a gap to the
                // body. Pin its rear end in place and stretch it forward to follow the head instead.
                var neck = headTransform.Find("SpineNeck") as RectTransform;
                var neckActive = neck != null && neck.gameObject.activeSelf;
                var neckPos = neckActive ? neck.localPosition : Vector3.zero;
                var neckSize = neckActive ? neck.sizeDelta : Vector2.zero;
                var headRotationInverse = Quaternion.Inverse(headTransform.localRotation);
                var headScale = Mathf.Max(0.0001f, Mathf.Abs(headTransform.localScale.x));

                const float bumpDuration = 0.10f;
                var elapsed = 0f;
                while (elapsed < bumpDuration)
                {
                    elapsed += Time.deltaTime * AnimationSpeed;
                    var t = Mathf.Clamp01(elapsed / bumpDuration);
                    var pulse = Mathf.Sin(t * Mathf.PI);
                    var offset = bumpOffset * pulse;
                    headTransform.localPosition = initialPos + offset;
                    if (neckActive)
                    {
                        var local = headRotationInverse * offset / headScale; // offset in the head's own axes
                        neck.localPosition = neckPos - local;
                        neck.sizeDelta = new Vector2(neckSize.x + Mathf.Max(0f, local.x), neckSize.y);
                    }

                    yield return null;
                }

                headTransform.localPosition = initialPos;
                if (neckActive)
                {
                    neck.localPosition = neckPos;
                    neck.sizeDelta = neckSize;
                }
            }

            isAnimating = false;
            PlayQueuedMove();
        }

        private IEnumerator AnimateMoveRoutine(PuzzleState startState, PuzzleTurnResult result, Direction direction)
        {
            isAnimating = true;

            var slideSnake = result.PreGravitySnake ?? result.State.Snake;
            var startSnake = startState.Snake;

            var winning = result.State.Status == SessionStatus.Won;
            var entry = direction.ToOffset();
            var winningSnake = result.State.Snake;
            if (winning && winningSnake.Count > 1)
            {
                var neck = ResolveVisualNeighbor(winningSnake[0], winningSnake[1]);
                if (winningSnake[0].ManhattanDistance(neck) == 1)
                    entry = new GridPos(winningSnake[0].X - neck.X, winningSnake[0].Y - neck.Y);
            }
            if (winning && slideSnake[0].Equals(winningSnake[0]))
                BeginExitMask(winningSnake[0], entry);

            var startPositions = new Vector3[slideSnake.Count];
            var endPositions = new Vector3[slideSnake.Count];

            for (var i = 0; i < slideSnake.Count; i++)
            {
                if (i < startSnake.Count)
                {
                    startPositions[i] = GetCellLocalPosition(startSnake[i]);
                }
                else
                {
                    startPositions[i] = GetCellLocalPosition(startSnake[startSnake.Count - 1]);
                }

                endPositions[i] = GetCellLocalPosition(slideSnake[i]);
            }

            AudioManager.Play(SfxCue.Move);
            if (legacySnakeSkin != null && !string.IsNullOrEmpty(legacySnakeSkin.TrailEffect) && !LocalProfileStore.ReducedMotion
                && startSnake.Count > 0 && snakeOverlay != null)
            {
                SnakeTrailFx.SpawnMoveTrail(legacySnakeSkin.TrailEffect, snakeOverlay,
                    GetCellLocalPosition(startSnake[startSnake.Count - 1]), endPositions[0], GetCellSize());
            }

            for (var i = 0; i < slideSnake.Count && i < startSnake.Count; i++)
            {
                if (startSnake[i].ManhattanDistance(slideSnake[i]) > 1)
                {
                    AudioManager.Play(SfxCue.Teleport);
                    break;
                }
            }

            BeginMovableMotion(startState, result, direction, slideSnake[0]);

            // Flash only on the turn the head (or a pushed movable) goes through, not while the body keeps following.
            if (startSnake.Count > 1 && startSnake[0].ManhattanDistance(slideSnake[0]) > 1)
            {
                PlayTeleportFlash(startState, startSnake[1]);
            }

            var pushedInto = slideSnake[0] + direction.ToOffset();
            if (startState.Movables.ContainsKey(slideSnake[0]) &&
                PuzzleRules.IsPocketStep(startState, pushedInto, direction.ToOffset()))
            {
                AudioManager.Play(SfxCue.Teleport);
                PlayTeleportFlash(startState, pushedInto);
            }

            // Phase 1: Forward slide. 0.12 s with full ease-in/out read as a stutter between cells; a slightly longer
            // slide with a mostly linear curve keeps consecutive moves flowing like a crawl.
            const float slideDuration = 0.16f;
            var elapsed = 0f;
            var currentPositions = new Vector3[slideSnake.Count];

            // Plain steps are drawn as a fixed ribbon of full cells: only the head glides forward and the tail cap
            // retracts, so no cell ever lags behind or leaves a gap. Anything unusual (teleport) uses the old path.
            var smoothSlide = IsSmoothSlide(startSnake, slideSnake);
            GridPos? ghostCell = smoothSlide && slideSnake.Count == startSnake.Count
                ? startSnake[startSnake.Count - 1]
                : (GridPos?)null;

            while (elapsed < slideDuration)
            {
                elapsed += Time.deltaTime * AnimationSpeed;
                var t = Mathf.Clamp01(elapsed / slideDuration);
                var easeT = Mathf.Lerp(t, Mathf.SmoothStep(0f, 1f, t), 0.3f);
                UpdatePushedMovables(easeT, t);

                if (smoothSlide)
                {
                    for (var i = 0; i < slideSnake.Count; i++)
                    {
                        currentPositions[i] = i == 0
                            ? Vector3.Lerp(startPositions[0], endPositions[0], easeT)
                            : endPositions[i];
                    }

                    if (ghostCell.HasValue && easeT >= 5f / 8f)
                    {
                        // Last phase of the slide: draw the resting snake (round tail cap on the new tail cell). In tail
                        // phases 6-7 the cap's rounded end is already inside the new tail cell, but that cell is drawn as a
                        // square body segment while the ghost is active, so its corners show as a square block. The cap is
                        // only ~1/8 cell from its resting place here, so switching early is not noticeable.
                        // The colour sweep of the body keeps running; only the ghost is dropped.
                        RenderSnakeInterpolated(slideSnake, currentPositions, forceSweep: true,
                            tailPhase: Mathf.Min(7, Mathf.FloorToInt(easeT * 8f)));
                    }
                    else
                    {
                        // A growing step (apple) has no ghost but still sweeps the colours.
                        RenderSnakeInterpolated(slideSnake, currentPositions, ghostTail: ghostCell,
                            tailPhase: Mathf.Min(7, Mathf.FloorToInt(easeT * 8f)),
                            forceSweep: !ghostCell.HasValue, growing: !ghostCell.HasValue);
                    }

                    yield return null;
                    continue;
                }

                for (var i = 0; i < slideSnake.Count; i++)
                {
                    // A segment that went through a teleporter must not fly across the board: snap to the exit.
                    var teleported = i < startSnake.Count && startSnake[i].ManhattanDistance(slideSnake[i]) > 1;
                    currentPositions[i] = teleported
                        ? Vector3.Lerp(PortalMouthPosition(startState, slideSnake[i], endPositions[i]), endPositions[i], easeT)
                        : Vector3.Lerp(startPositions[i], endPositions[i], easeT);
                }

                RenderSnakeInterpolated(slideSnake, currentPositions);
                yield return null;
            }

            FinishPushedMovables();

            // Chomp feedback on apple eaten
            if (result.AteApple && slideSnake.Count > 0)
            {
                GetActiveSpineHead()?.PlayEat();
                AudioManager.Play(SfxCue.AppleEat);
                SetCell(slideSnake[0], FloorColor, string.Empty);
                var punchElapsed = 0f;
                const float punchDuration = 0.08f;
                while (punchElapsed < punchDuration)
                {
                    punchElapsed += Time.deltaTime * AnimationSpeed;
                    var pt = Mathf.Clamp01(punchElapsed / punchDuration);
                    var scalePunch = Mathf.Lerp(1.25f, 1f, pt);
                    RenderSnakeInterpolated(slideSnake, endPositions, headScaleMultiplier: scalePunch);
                    yield return null;
                }
            }

            // Phase 2: Gravity / Falling
            var finalSnake = result.State.Snake;
            var fell = slideSnake.Count > 0 && finalSnake.Count > 0 && slideSnake[0] != finalSnake[0];
            var fellOutside = result.State.LossReason == PuzzleLossReason.FellOutside;

            // Rocks and bombs dropped by gravity (or left hanging after being pushed off an edge) fall now.
            yield return FallMovablesRoutine(!(fell || fellOutside));

            if (fell || fellOutside)
            {
                var fallStartPositions = new Vector3[slideSnake.Count];
                var fallEndPositions = new Vector3[slideSnake.Count];

                for (var i = 0; i < slideSnake.Count; i++)
                {
                    fallStartPositions[i] = endPositions[i];
                    if (fellOutside)
                    {
                        fallEndPositions[i] = fallStartPositions[i] + new Vector3(0f, -GetCellSize() * 6f, 0f);
                    }
                    else if (i < finalSnake.Count)
                    {
                        fallEndPositions[i] = GetCellLocalPosition(finalSnake[i]);
                    }
                    else
                    {
                        fallEndPositions[i] = fallStartPositions[i];
                    }
                }

                AudioManager.Play(SfxCue.Fall);
                var dropCells = fellOutside ? 6 : Mathf.Abs(slideSnake[0].Y - finalSnake[0].Y);
                var fallDuration = Mathf.Clamp(dropCells * 0.065f, 0.08f, 0.28f);
                var fallElapsed = 0f;
                var fallingPositions = new Vector3[slideSnake.Count];

                while (fallElapsed < fallDuration)
                {
                    fallElapsed += Time.deltaTime * AnimationSpeed;
                    var t = Mathf.Clamp01(fallElapsed / fallDuration);
                    var easeFall = t * t;

                    for (var i = 0; i < slideSnake.Count; i++)
                    {
                        fallingPositions[i] = Vector3.Lerp(fallStartPositions[i], fallEndPositions[i], easeFall);
                    }

                    RenderSnakeInterpolated(fellOutside ? slideSnake : (IReadOnlyList<GridPos>)finalSnake, fallingPositions);
                    yield return null;
                }

                // Landing squash bounce (if landed inside board)
                if (!fellOutside)
                {
                    AudioManager.Play(SfxCue.Land);
                    var bounceElapsed = 0f;
                    const float bounceDuration = 0.09f;
                    while (bounceElapsed < bounceDuration)
                    {
                        bounceElapsed += Time.deltaTime * AnimationSpeed;
                        var bt = Mathf.Clamp01(bounceElapsed / bounceDuration);
                        var squashSin = Mathf.Sin(bt * Mathf.PI);
                        var squashScale = new Vector3(1f + 0.14f * squashSin, 1f - 0.14f * squashSin, 1f);
                        RenderSnakeInterpolated(finalSnake, fallEndPositions, bodySquash: squashScale);
                        yield return null;
                    }
                }
            }

            yield return PlayExplosionEffectsRoutine(startState, result.State);
            yield return PlayTriggerEffectsRoutine(startState, result.State);
            yield return PlaySlidePlatformMotionRoutine(startState, result.State);

            RestoreMovableVisuals();

            // Phase 3: Finalize board state and UI
            if (result.State.Status == SessionStatus.Won)
            {
                yield return SwallowSnakeRoutine(result.State, entry);
                GetActiveSpineHead()?.PlayWin();
                var reward = CommitCompletion();
                AudioManager.Play(SfxCue.Win);
                AudioManager.Play(SfxCue.WinFanfare);
                AudioManager.Play(SfxCue.Firework);
                if (reward > 0) AudioManager.Play(SfxCue.CoinReward);
                RefreshBoard(reward > 0 ? $"Level complete! +{reward} coins" : "Level complete!");
                // The whole snake went into the exit, so it must not reappear when the board is repainted.
                for (var i = 0; i < snakeSegments.Count; i++)
                {
                    if (snakeSegments[i] != null) snakeSegments[i].SetActive(false);
                }

                UiLookup.Find<Text>(winOverlay.transform, "WinMoveText").text =
                    $"Solved in {result.State.TurnIndex} moves";
                winRewardText.text = reward > 0 ? $"FIRST CLEAR  •  +{reward} COINS" : "LEVEL REPLAYED";
                SnakeApple.Presentation.Snake.WinPopupFx.Prepare(winOverlay,
                    legacySnakeSkin != null ? legacySnakeSkin.SkeletonDataAsset : null,
                    legacySnakeSkin != null ? legacySnakeSkin.SpineSkinName : null,
                    itemSkin != null ? itemSkin.AppleNormal : null, reward);
                winOverlay.SetActive(true);
            }
            else if (result.State.Status == SessionStatus.Lost)
            {
                GetActiveSpineHead()?.PlayDie();
                if (result.State.LossReason == PuzzleLossReason.Toxic) PlayToxicSplash(result.State);
                PlayLossSound(result.State.LossReason);
                RefreshBoard($"Try again: {result.State.LossReason}");
                loseSubtitleText.text = LossMessage(result.State.LossReason);
                skipOffer.RecordLoss();
                GameAnalytics.Level("level_lose", levelRecord.mode, levelRecord.number,
                    ("reason", result.State.LossReason.ToString()));
                loseOverlay.SetActive(true);
            }
            else
            {
                RefreshBoard(IsExitAvailable(result.State) ? "The exit is open!" : "Good move.");
            }

            isAnimating = false;
            activeMoveRoutine = null;

            PlayQueuedMove();
        }

        // Plays the next buffered move, if the level is still running; otherwise the buffer is thrown away.
        private void PlayQueuedMove()
        {
            if (queuedMoves.Count == 0) return;
            if (session == null || session.CurrentState.Status != SessionStatus.Playing)
            {
                queuedMoves.Clear();
                return;
            }

            TryMove(queuedMoves.Dequeue());
        }

        private static void PlayLossSound(PuzzleLossReason reason)
        {
            switch (reason)
            {
                case PuzzleLossReason.Spike: AudioManager.Play(SfxCue.Spike); break;
                case PuzzleLossReason.Toxic: AudioManager.Play(SfxCue.Toxic); break;
                case PuzzleLossReason.Explosion: AudioManager.Play(SfxCue.Explosion); break;
                case PuzzleLossReason.Laser:
                case PuzzleLossReason.Crushed: AudioManager.Play(SfxCue.Hurt); break;
                case PuzzleLossReason.FellOutside: AudioManager.Play(SfxCue.Scream); break;
            }
            AudioManager.Play(SfxCue.Lose);
        }

        // ---- Laser ---------------------------------------------------------------------------------------------------
        // V1 gun: the sprite faces left by default (nozzle on the left), 0.8 scale, sitting on the wall side of its cell
        // (0.439 cells from the centre) so the nozzle ends up near the cell centre. q up, r down, s right, t left.
        private static Vector2 LaserDirection(char value)
        {
            return value == 'q' ? Vector2.up : value == 'r' ? Vector2.down : value == 's' ? Vector2.right : Vector2.left;
        }

        private void PaintLaserGun(GridPos position, char value)
        {
            var gun = itemSkin != null ? itemSkin.LaserGun : null;
            SetCellSprite(position, gun, Color.white, "LASER");
            if (gun == null || !itemVisuals.TryGetValue(position, out var rect) || rect == null) return;
            var cell = Mathf.Max(1f, rect.sizeDelta.x);
            var direction = LaserDirection(value);
            rect.sizeDelta = new Vector2(130f / 214f * 0.8f * cell, 0.8f * cell);
            rect.anchoredPosition = rect.anchoredPosition - direction * (0.439f * cell);
            rect.localScale = new Vector3(value == 's' ? -1f : 1f, 1f, 1f);
            rect.localEulerAngles = new Vector3(0f, 0f, value == 'q' ? -90f : value == 'r' ? 90f : 0f);
        }

        private void ClearLaserViews()
        {
            foreach (var view in laserViews.Values)
            {
                if (view != null) Destroy(view.gameObject);
            }

            laserViews.Clear();
        }

        // Draws every beam in its current state. Views persist between repaints, so a beam that gets longer or shorter
        // (a rock pushed into it, a door opening) slides to its new length instead of jumping.
        private void RefreshLaserBeams(PuzzleState state)
        {
            var body = itemSkin != null ? itemSkin.LaserBeamBody : null;
            if (body == null || portalFrontOverlay == null)
            {
                ClearLaserViews();
                return;
            }

            var cell = GetCellSize();
            var beams = PuzzleRules.GetLaserBeams(state);
            var seen = new HashSet<GridPos>();
            foreach (var beam in beams)
            {
                if (!cellRects.TryGetValue(beam.Emitter, out var emitterRect)) continue;
                seen.Add(beam.Emitter);
                var created = false;
                if (!laserViews.TryGetValue(beam.Emitter, out var view) || view == null)
                {
                    view = LaserBeamView.Create(portalFrontOverlay, body, cell, beam.Emitter.X * 13 + beam.Emitter.Y * 7);
                    laserViews[beam.Emitter] = view;
                    created = true;
                }

                view.gameObject.SetActive(beam.Active);
                if (!beam.Active) continue;

                var direction = new Vector2(beam.Direction.X, beam.Direction.Y);
                var centre = (Vector2)portalFrontOverlay.InverseTransformPoint(emitterRect.position);
                var origin = centre - direction * (0.2f * cell); // the nozzle
                float end; // cells from the emitter centre
                switch (beam.Hit)
                {
                    case LaserHit.Block: end = beam.FreeCells + 0.5f; break;
                    case LaserHit.Movable: end = beam.FreeCells + 0.8f; break;
                    case LaserHit.Snake: end = beam.FreeCells + 1f; break;
                    default: end = beam.FreeCells + 1f; break;
                }

                var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                view.Place(origin, angle, end + 0.2f, beam.Hit != LaserHit.None, created);
            }

            List<GridPos> stale = null;
            foreach (var pair in laserViews)
            {
                if (seen.Contains(pair.Key)) continue;
                if (stale == null) stale = new List<GridPos>();
                stale.Add(pair.Key);
            }

            if (stale == null) return;
            foreach (var key in stale)
            {
                if (laserViews[key] != null) Destroy(laserViews[key].gameObject);
                laserViews.Remove(key);
            }
        }

        // ---- Exit portal --------------------------------------------------------------------------------------------
        private void ClearExitFx()
        {
            foreach (var fx in exitFx.Values)
            {
                if (fx != null) Destroy(fx.gameObject);
            }

            exitFx.Clear();
        }

        // Rays object just behind the portal disc, driving the disc's spin and pulse too.
        private void PaintExitFx(GridPos position, bool open)
        {
            var raysSprite = itemSkin != null ? itemSkin.ExitPortalRays : null;
            if (raysSprite == null || itemOverlay == null || !itemVisuals.TryGetValue(position, out var disc) || disc == null)
            {
                return;
            }

            if (!exitFx.TryGetValue(position, out var fx) || fx == null)
            {
                fx = ExitPortalFx.Create(itemOverlay, raysSprite);
                exitFx[position] = fx;
            }

            var rays = (RectTransform)fx.transform;
            if (rays.GetSiblingIndex() > disc.GetSiblingIndex()) rays.SetSiblingIndex(disc.GetSiblingIndex());
            fx.Configure(disc, disc.anchoredPosition, Mathf.Max(1f, disc.sizeDelta.x), open, position.X * 31 + position.Y * 17);
        }

        private ExitPortalFx FindExitFx()
        {
            foreach (var fx in exitFx.Values)
            {
                if (fx != null) return fx;
            }

            return null;
        }

        // The head is on the exit: the snake keeps "crawling" forward through the portal, exactly like a normal step of the
        // game repeated once per segment. The body is a rigid ribbon of full cells, so every cell keeps its own straight /
        // corner tile and the colour bands sweep through the bends (8 phases). Each step the head glides one more cell past
        // the exit while the visible tail follows the same path through the stencil.
        private IEnumerator SwallowSnakeRoutine(PuzzleState state, GridPos axisGrid)
        {
            var snake = state.Snake;
            if (snake.Count == 0) yield break;
            var count = snake.Count;

            const float secondsPerCell = 0.16f;
            var duration = count * secondsPerCell;
            FindExitFx()?.Swallow(duration + 0.25f);
            AudioManager.Play(SfxCue.Teleport);

            var cellSize = GetCellSize();
            var cells = new Vector3[count];
            for (var i = 0; i < count; i++) cells[i] = GetCellLocalPosition(snake[i]);

            var axis = new Vector2(axisGrid.X, axisGrid.Y);
            if (exitMaskedSegments == null) BeginExitMask(snake[0], axisGrid);

            var positions = new Vector3[count];
            var after = new List<GridPos>(count);
            var builtStep = -1;
            var headFrom = Vector3.zero;
            var headTo = Vector3.zero;
            GridPos? oldTail = null;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                var progress = elapsed / secondsPerCell;
                var step = Mathf.Min(count - 1, Mathf.FloorToInt(progress));
                var t = Mathf.Clamp01(progress - step);

                if (step != builtStep)
                {
                    builtStep = step;
                    lastMaskedSegment = step + 1;
                    // State after this step: the head is 'done' cells past the exit, the body follows its own cells, and the
                    // segment that was the tail is gone (it is drawn by the retracting tail ghost).
                    var done = step + 1;
                    after.Clear();
                    for (var i = 0; i < count; i++)
                    {
                        if (i < done)
                        {
                            var m = done - i;
                            after.Add(new GridPos(snake[0].X + axisGrid.X * m, snake[0].Y + axisGrid.Y * m));
                            positions[i] = cells[0] + (Vector3)(axis * (cellSize * m));
                        }
                        else
                        {
                            after.Add(snake[i - done]);
                            positions[i] = cells[i - done];
                        }
                    }

                    headFrom = cells[0] + (Vector3)(axis * (cellSize * step));
                    headTo = positions[0];
                    // On the last beat the real tail cap crosses the stencil.
                    oldTail = count >= 2 && step < count - 1 ? snake[count - 1 - step] : (GridPos?)null;
                }

                positions[0] = Vector3.Lerp(headFrom, headTo, t);
                if (step == count - 1 && count > 1)
                    positions[count - 1] = Vector3.Lerp(cells[0], cells[0] + (Vector3)(axis * cellSize), t);
                var phase = Mathf.Min(7, Mathf.FloorToInt(t * 8f));
                if (oldTail.HasValue && t >= 5f / 8f)
                {
                    // Same early hand-over as a normal step: no ghost, so the new tail cell shows a round cap.
                    RenderSnakeInterpolated(after, positions, forceSweep: true, tailPhase: phase);
                }
                else
                {
                    RenderSnakeInterpolated(after, positions, ghostTail: oldTail, tailPhase: phase);
                }

                yield return null;
                elapsed += Time.deltaTime;
            }

            RenderSnakeInterpolated(snake, positions, hiddenLeadingSegments: snake.Count);
            EndExitMask();
        }

        // ---- Toxic acid ---------------------------------------------------------------------------------------------
        private void ClearToxicPools()
        {
            foreach (var pool in toxicPools.Values)
            {
                if (pool != null) Destroy(pool.gameObject);
            }

            toxicPools.Clear();
        }

        // One slime pool per horizontal run of acid cells, keyed by the run's leftmost cell. A rock resting on acid ('z' in
        // the legacy data) is a movable over an acid cell, so the pool is drawn independently of the cell painting.
        private void RefreshToxicPools(PuzzleState state)
        {
            var sprite = itemSkin != null ? itemSkin.ToxicAcid : null;
            if (sprite == null || itemOverlay == null)
            {
                ClearToxicPools();
                return;
            }

            var cell = GetCellSize();
            var seen = new HashSet<GridPos>();
            for (var y = 0; y < state.Size.Height; y++)
            {
                var x = 0;
                while (x < state.Size.Width)
                {
                    if (state.CellAt(new GridPos(x, y)) != '6')
                    {
                        x++;
                        continue;
                    }

                    var start = new GridPos(x, y);
                    var run = 0;
                    while (x < state.Size.Width && state.CellAt(new GridPos(x, y)) == '6')
                    {
                        run++;
                        x++;
                    }

                    if (!cellRects.ContainsKey(start)) continue;
                    seen.Add(start);
                    if (!toxicPools.TryGetValue(start, out var pool) || pool == null)
                    {
                        pool = ToxicPoolView.Create(itemOverlay, sprite, start.X * 31 + start.Y * 17);
                        pool.transform.SetAsFirstSibling();
                        toxicPools[start] = pool;
                    }

                    pool.Place(CellCentreRaw(start) + new Vector2((run - 1) * 0.5f * cell, 0f), cell, run);
                }
            }

            List<GridPos> stale = null;
            foreach (var pair in toxicPools)
            {
                if (seen.Contains(pair.Key)) continue;
                if (stale == null) stale = new List<GridPos>();
                stale.Add(pair.Key);
            }

            if (stale == null) return;
            foreach (var key in stale)
            {
                if (toxicPools[key] != null) Destroy(toxicPools[key].gameObject);
                toxicPools.Remove(key);
            }
        }

        // The worm dipped into acid: a green splash and a ring over the head.
        private void PlayToxicSplash(PuzzleState state)
        {
            var overlay = portalFrontOverlay != null ? portalFrontOverlay : itemOverlay;
            if (overlay == null || state.Snake.Count == 0 || !cellRects.TryGetValue(state.Head, out var headRect)) return;
            var cell = GetCellSize();
            var position = (Vector2)overlay.InverseTransformPoint(headRect.position);
            var green = new Color(0.66f, 1f, 0.22f, 1f);
            DustPuff.Spawn(overlay, position, cell, 11, 0f, green);
            RingPulse.Spawn(overlay, position, cell, new Color(0.72f, 1f, 0.3f, 0.95f), 0.55f, 0.4f, 2f);
        }

        // ---- Slide platforms ----------------------------------------------------------------------------------------
        // A slide bar is a two cell solid slab: its anchor cell and the one before it along its axis (left for a horizontal
        // bar, below for a vertical one; see SlidePlatformState.Occupies). The 802 x 234 art spans both cells, with the
        // red button in the middle, and a dark rail is drawn along the path it travels between its two stops.
        private const float SlabAspect = 234f / 802f;

        private Vector2 CellCentreRaw(GridPos position)
        {
            return itemOverlay != null && cellRects.TryGetValue(position, out var cellRect)
                ? (Vector2)itemOverlay.InverseTransformPoint(cellRect.position)
                : Vector2.zero;
        }

        // Centre of the two covered cells of a platform anchored at 'current'.
        private Vector2 SlabMid(GridPos current, bool horizontal, float cell)
        {
            var anchor = CellCentreRaw(current);
            return anchor + (horizontal ? new Vector2(-0.5f * cell, 0f) : new Vector2(0f, -0.5f * cell));
        }

        private void ClearSlideRails()
        {
            foreach (var rail in slideRails)
            {
                if (rail != null) Destroy(rail.gameObject);
            }

            slideRails.Clear();
        }

        private void PaintSlidePlatforms(PuzzleState state)
        {
            var platforms = state.SlidePlatforms;
            var sprite = itemSkin != null ? itemSkin.SlidePlatform : null;
            if (platforms == null || platforms.Count == 0 || sprite == null || itemOverlay == null)
            {
                ClearSlideRails();
                if (platforms != null)
                {
                    foreach (var platform in platforms)
                    {
                        SetCellSprite(platform.Current, sprite, Color.white, "BAR");
                    }
                }

                return;
            }

            while (slideRails.Count > platforms.Count)
            {
                var last = slideRails[slideRails.Count - 1];
                if (last != null) Destroy(last.gameObject);
                slideRails.RemoveAt(slideRails.Count - 1);
            }

            for (var index = 0; index < platforms.Count; index++)
            {
                var platform = platforms[index];
                if (!cellRects.ContainsKey(platform.Current)) continue;

                SetCellSprite(platform.Current, sprite, Color.white, "BAR");
                if (!itemVisuals.TryGetValue(platform.Current, out var rect) || rect == null) continue;
                var cell = Mathf.Max(1f, rect.sizeDelta.x);
                var length = 2f * cell;
                var thickness = length * SlabAspect;
                var mid = SlabMid(platform.Current, platform.Horizontal, cell);

                rect.sizeDelta = new Vector2(length, thickness);
                rect.GetComponent<Image>().preserveAspect = false;
                if (platform.Horizontal)
                {
                    // Top face level with the top of the cells it fills, so the snake stands on it.
                    rect.anchoredPosition = mid + new Vector2(0f, 0.5f * cell - 0.5f * thickness);
                    rect.localEulerAngles = Vector3.zero;
                }
                else
                {
                    rect.anchoredPosition = mid;
                    rect.localEulerAngles = new Vector3(0f, 0f, -90f);
                }

                // Rail along the travel path, drawn under everything else.
                while (slideRails.Count <= index) slideRails.Add(null);
                var rail = slideRails[index];
                if (rail == null)
                {
                    var railObject = new GameObject("SlideRail", typeof(RectTransform), typeof(Image));
                    rail = (RectTransform)railObject.transform;
                    rail.SetParent(itemOverlay, false);
                    rail.SetAsFirstSibling();
                    railObject.GetComponent<Image>().raycastTarget = false;
                    slideRails[index] = rail;
                }

                var from = SlabMid(platform.First, platform.Horizontal, cell);
                var to = SlabMid(platform.Second, platform.Horizontal, cell);
                var span = to - from;
                var railThickness = 0.12f * cell;
                rail.anchorMin = rail.anchorMax = rail.pivot = new Vector2(0.5f, 0.5f);
                rail.anchoredPosition = (from + to) * 0.5f;
                rail.sizeDelta = new Vector2(railThickness, span.magnitude + railThickness);
                rail.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg - 90f);
                rail.GetComponent<Image>().color = new Color(0.13f, 0.15f, 0.2f, 0.65f);
            }
        }

        // The platforms that changed stop this turn glide to their new position, carrying the rocks / bombs resting on them.
        // Played on the still-unrepainted board; the repaint then draws the final state.
        private IEnumerator PlaySlidePlatformMotionRoutine(PuzzleState before, PuzzleState after)
        {
            var platformsBefore = before.SlidePlatforms;
            var platformsAfter = after.SlidePlatforms;
            if (platformsBefore == null || platformsAfter == null || itemOverlay == null) yield break;

            var rects = new List<RectTransform>();
            var starts = new List<Vector2>();
            var deltas = new List<Vector2>();
            var count = Mathf.Min(platformsBefore.Count, platformsAfter.Count);
            for (var index = 0; index < count; index++)
            {
                if (platformsBefore[index].AtFirst == platformsAfter[index].AtFirst) continue;
                var from = platformsBefore[index].Current;
                var to = platformsAfter[index].Current;
                var delta = CellOffset(from, to);
                if (itemVisuals.TryGetValue(from, out var slab) && slab != null)
                {
                    rects.Add(slab);
                    starts.Add(slab.anchoredPosition);
                    deltas.Add(delta);
                }

                // Rocks / bombs that ended up exactly one platform step further travelled with it.
                var step = new GridPos(to.X - from.X, to.Y - from.Y);
                foreach (var pair in before.Movables)
                {
                    var target = pair.Key + step;
                    if (!after.Movables.TryGetValue(target, out var kind) || kind != pair.Value) continue;
                    if (after.Movables.ContainsKey(pair.Key) && before.Movables.ContainsKey(target)) continue;
                    if (itemVisuals.TryGetValue(pair.Key, out var carried) && carried != null && !rects.Contains(carried))
                    {
                        rects.Add(carried);
                        starts.Add(carried.anchoredPosition);
                        deltas.Add(delta);
                    }
                }
            }

            if (rects.Count == 0) yield break;

            AudioManager.Play(SfxCue.Move);
            const float duration = 0.38f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime * AnimationSpeed;
                var k = Mathf.Clamp01(elapsed / duration);
                var ease = k * k * (3f - 2f * k);
                for (var i = 0; i < rects.Count; i++)
                {
                    if (rects[i] != null) rects[i].anchoredPosition = starts[i] + deltas[i] * ease;
                }

                yield return null;
            }

            // The repaint that follows places everything at its final cell; restore so a cancelled turn leaves no offset.
            for (var i = 0; i < rects.Count; i++)
            {
                if (rects[i] != null) rects[i].anchoredPosition = starts[i];
            }
        }

        // ---- Bomb / explosion effects -------------------------------------------------------------------------------
        // The domain only reports the board before and after a turn. A bomb that existed before, was not simply moved
        // (the motion plan has no entry for it) and is gone afterwards blew up; its last known cell is where it started
        // the turn. Played on the still-unrepainted board, then the repaint shows the destroyed walls / doors / webs.
        private IEnumerator PlayExplosionEffectsRoutine(PuzzleState before, PuzzleState after)
        {
            if (itemOverlay == null) yield break;

            var blasts = new List<GridPos>();
            foreach (var pair in before.Movables)
            {
                if (pair.Value != MovableKind.Bomb) continue;
                if (after.Movables.TryGetValue(pair.Key, out var stays) && stays == MovableKind.Bomb) continue;
                var moved = false;
                for (var i = 0; i < lastMovablePlan.Count; i++)
                {
                    if (lastMovablePlan[i].From == pair.Key) { moved = true; break; }
                }

                if (moved) continue;
                // A bomb that simply dropped off the board did not explode.
                if (WouldFallOffBoard(before, pair.Key) && !(after.Status == SessionStatus.Lost && after.LossReason == PuzzleLossReason.Explosion)) continue;
                blasts.Add(pair.Key);
            }

            // The remote switch lights up when the head steps onto it.
            var remoteHit = after.Head != before.Head && after.CellAt(after.Head) == 'k';
            if (remoteHit)
            {
                RingPulse.Spawn(itemOverlay, CellCenterInOverlay(after.Head), GetCellSize(), new Color(1f, 0.35f, 0.3f, 0.95f));
            }

            if (blasts.Count == 0) yield break;

            // 1. Fuse: the doomed bombs swell and flash red for a moment.
            var cell = GetCellSize();
            var fuses = new List<RectTransform>();
            var fuseImages = new List<Image>();
            foreach (var position in blasts)
            {
                if (itemVisuals.TryGetValue(position, out var bombVisual) && bombVisual != null)
                {
                    fuses.Add(bombVisual);
                    fuseImages.Add(bombVisual.GetComponent<Image>());
                }
            }

            const float fuseTime = 0.16f;
            var elapsed = 0f;
            while (elapsed < fuseTime)
            {
                elapsed += Time.deltaTime * AnimationSpeed;
                var k = Mathf.Clamp01(elapsed / fuseTime);
                var flicker = Mathf.Sin(k * Mathf.PI * 4f) * 0.5f + 0.5f;
                for (var i = 0; i < fuses.Count; i++)
                {
                    if (fuses[i] == null) continue;
                    fuses[i].localScale = Vector3.one * (1f + 0.22f * k);
                    if (fuseImages[i] != null) fuseImages[i].color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f, 1f), flicker);
                }

                yield return null;
            }

            // 2. Boom.
            var fatal = after.Status == SessionStatus.Lost && after.LossReason == PuzzleLossReason.Explosion;
            if (!fatal) AudioManager.Play(SfxCue.Explosion);
            for (var i = 0; i < blasts.Count; i++)
            {
                ExplosionFx.Spawn(itemOverlay, CellCenterInOverlay(blasts[i]), cell, blasts[i].X * 31 + blasts[i].Y * 17);
                // The bomb itself is gone from now on.
                if (itemVisuals.TryGetValue(blasts[i], out var gone) && gone != null) gone.gameObject.SetActive(false);

                // Walls, doors and webs the blast tore out of the 3 x 3 block around it.
                for (var dx = -1; dx <= 1; dx++)
                {
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var position = new GridPos(blasts[i].X + dx, blasts[i].Y + dy);
                        if (!before.Size.Contains(position)) continue;
                        var wasSolid = IsWallCell(before.CellAt(position)) || before.IsDoorClosed(position) || before.CellAt(position) == 'A';
                        var isSolid = IsWallCell(after.CellAt(position)) || after.IsDoorClosed(position) || after.CellAt(position) == 'A';
                        if (!wasSolid || isSolid) continue;
                        DustPuff.Spawn(itemOverlay, CellCenterInOverlay(position), cell, 8, 0f, new Color(0.86f, 0.7f, 0.46f, 1f));
                    }
                }
            }

            StartCoroutine(ShakeBoardRoutine(cell * 0.09f, 0.28f));

            // Let the blast play out a little before the repaint takes the destroyed tiles away.
            const float blastTime = 0.3f;
            elapsed = 0f;
            while (elapsed < blastTime)
            {
                elapsed += Time.deltaTime * AnimationSpeed;
                yield return null;
            }
        }

        private static bool WouldFallOffBoard(PuzzleState state, GridPos from)
        {
            var step = state.Definition.GravityReversed ? 1 : -1;
            for (var y = from.Y + step; y >= 0 && y < state.Size.Height; y += step)
            {
                var position = new GridPos(from.X, y);
                var value = state.CellAt(position);
                if (IsWallCell(value) || state.IsDoorClosed(position) || value == '2' || value == '8' || value == 'A' ||
                    state.Movables.ContainsKey(position))
                {
                    return false;
                }

                var snake = state.Snake;
                for (var i = 0; i < snake.Count; i++)
                {
                    if (snake[i] == position) return false;
                }
            }

            return true;
        }

        // A short decaying shake of the whole board (tiles and overlays together).
        private IEnumerator ShakeBoardRoutine(float magnitude, float duration)
        {
            if (LocalProfileStore.ReducedMotion) yield break;
            var targets = new List<RectTransform>();
            var starts = new List<Vector2>();
            foreach (var target in new[] { boardGrid, itemOverlay, snakeOverlay, portalFrontOverlay })
            {
                if (target == null) continue;
                targets.Add(target);
                starts.Add(target.anchoredPosition);
            }

            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var k = Mathf.Clamp01(elapsed / duration);
                var decay = (1f - k) * (1f - k);
                var offset = new Vector2(Mathf.Sin(elapsed * 85f), Mathf.Cos(elapsed * 71f)) * (magnitude * decay);
                for (var i = 0; i < targets.Count; i++)
                {
                    if (targets[i] != null) targets[i].anchoredPosition = starts[i] + offset;
                }

                yield return null;
            }

            for (var i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null) targets[i].anchoredPosition = starts[i];
            }
        }

        // ---- Button / door effects ----------------------------------------------------------------------------------
        private static bool IsButtonOccupied(PuzzleState state, GridPos position)
        {
            if (state.Movables.ContainsKey(position)) return true;
            var snake = state.Snake;
            for (var i = 0; i < snake.Count; i++)
            {
                if (snake[i] == position) return true;
            }

            return false;
        }

        // The door cell (latch) of the door whose bar covers 'cell'; 'cell' itself when it is not part of a door.
        private static GridPos DoorLatchCell(PuzzleState state, GridPos cell)
        {
            var doors = state.Definition.Doors;
            for (var index = 0; index < doors.Count; index++)
            {
                if (doors[index] == cell) return cell;
                if (state.TryGetDoorCompanion(doors[index], out var companion) && companion == cell) return doors[index];
            }

            return cell;
        }

        private Vector2 CellCenterInOverlay(GridPos position)
        {
            if (itemVisuals.TryGetValue(position, out var visual) && visual != null) return visual.anchoredPosition;
            return itemOverlay != null && cellRects.TryGetValue(position, out var cellRect)
                ? (Vector2)itemOverlay.InverseTransformPoint(cellRect.position)
                : Vector2.zero;
        }

        // Plays, on the still-unrepainted board, what a turn triggered: buttons squashing down with a ring and a click, a
        // spark flying from the button to the door it opens, and the door bars sliding away. The repaint that follows then
        // shows the final state.
        private IEnumerator PlayTriggerEffectsRoutine(PuzzleState before, PuzzleState after)
        {
            if (itemOverlay == null || after.Status != SessionStatus.Playing) yield break;

            var pressed = new List<GridPos>();
            foreach (var position in cellRects.Keys)
            {
                if ("LMNOQRST".IndexOf(after.CellAt(position)) < 0) continue;
                if (!IsButtonOccupied(before, position) && IsButtonOccupied(after, position)) pressed.Add(position);
            }

            var opened = new List<KeyValuePair<GridPos, GridPos>>(); // door -> the button that opens it
            var doors = after.Definition.Doors;
            var buttons = after.Definition.DoorButtons;
            for (var index = 0; index < doors.Count; index++)
            {
                if (!before.IsDoorClosed(doors[index]) || after.IsDoorClosed(doors[index])) continue;
                var button = buttons.Count == 0 ? doors[index] : buttons[Mathf.Min(index, buttons.Count - 1)];
                opened.Add(new KeyValuePair<GridPos, GridPos>(doors[index], button));
            }

            // The last apple was eaten: wake the exit portal.
            if (!IsExitAvailable(before) && IsExitAvailable(after))
            {
                var exitFlash = FindExitFx();
                if (exitFlash != null)
                {
                    exitFlash.Unlock();
                    AudioManager.Play(SfxCue.Unlock);
                }
            }

            // Webs that caught the snake or a rock / bomb this turn wobble and send out a ripple.
            var webCell = GetCellSize();
            foreach (var position in cellRects.Keys)
            {
                if (after.CellAt(position) != 'A') continue;
                if (IsButtonOccupied(before, position) || !IsButtonOccupied(after, position)) continue;
                if (itemVisuals.TryGetValue(position, out var caughtWeb) && caughtWeb != null)
                {
                    var caughtSway = caughtWeb.GetComponent<SpiderWebSway>();
                    if (caughtSway != null) caughtSway.Poke();
                }

                RingPulse.Spawn(itemOverlay, CellCenterInOverlay(position), webCell, new Color(0.95f, 0.97f, 1f, 0.9f), 0.5f, 0.5f, 1.5f);
                DustPuff.Spawn(itemOverlay, CellCenterInOverlay(position), webCell, 5, 0f, new Color(0.92f, 0.94f, 1f, 1f));
            }

            if (pressed.Count == 0 && opened.Count == 0) yield break;

            var cell = GetCellSize();
            var ringColor = new Color(1f, 0.85f, 0.3f, 0.95f);

            // 1. Buttons go down.
            var squashed = new List<RectTransform>();
            var squashedStart = new List<Vector2>();
            foreach (var position in pressed)
            {
                if (itemVisuals.TryGetValue(position, out var buttonVisual) && buttonVisual != null)
                {
                    var buttonImage = buttonVisual.GetComponent<Image>();
                    if (buttonImage != null && itemSkin != null && itemSkin.ButtonPressed != null)
                    {
                        buttonImage.sprite = itemSkin.ButtonPressed;
                    }

                    squashed.Add(buttonVisual);
                    squashedStart.Add(buttonVisual.anchoredPosition);
                }

                RingPulse.Spawn(itemOverlay, CellCenterInOverlay(position) + new Vector2(0f, -0.25f * cell), cell, ringColor);
            }

            if (pressed.Count > 0) AudioManager.Play(SfxCue.Select);

            // 2. Sparks fly from each button to the door it opens.
            const float sparkTime = 0.34f;
            foreach (var pair in opened)
            {
                if (pair.Key == pair.Value) continue;
                var doorChar = after.CellAt(pair.Key);
                var sparkColor = doorChar == 'l' || doorChar == 'm'
                    ? new Color(0.5f, 0.82f, 1f, 1f)
                    : new Color(0.55f, 1f, 0.62f, 1f);
                LinkSpark.Spawn(itemOverlay, CellCenterInOverlay(pair.Value), CellCenterInOverlay(pair.Key), cell, sparkColor, sparkTime);
            }

            const float squashTime = 0.18f;
            var wait = opened.Count > 0 ? sparkTime : squashTime;
            var elapsed = 0f;
            while (elapsed < wait)
            {
                elapsed += Time.deltaTime * AnimationSpeed;
                var k = Mathf.Clamp01(elapsed / squashTime);
                var dip = Mathf.Sin(k * Mathf.PI); // 0 -> 1 -> 0
                var sy = 1f - 0.30f * dip;
                var sx = 1f + 0.12f * dip;
                for (var i = 0; i < squashed.Count; i++)
                {
                    if (squashed[i] == null) continue;
                    squashed[i].localScale = new Vector3(sx, sy, 1f);
                    squashed[i].anchoredPosition = squashedStart[i] + new Vector2(0f, -(1f - sy) * 0.5f * cell);
                }

                yield return null;
            }

            for (var i = 0; i < squashed.Count; i++)
            {
                if (squashed[i] == null) continue;
                squashed[i].localScale = Vector3.one;
                squashed[i].anchoredPosition = squashedStart[i];
            }

            // 3. The bars retract into their latches, with a burst of sparkles.
            if (opened.Count == 0) yield break;
            AudioManager.Play(SfxCue.Unlock);
            var doorRects = new List<RectTransform>();
            var doorExtensions = new List<GridPos>();
            var doorLengths = new List<int>();
            var doorImages = new List<Image>();
            var doorSizes = new List<Vector2>();
            var doorStarts = new List<Vector2>();
            foreach (var pair in opened)
            {
                if (!itemVisuals.TryGetValue(pair.Key, out var doorVisual) || doorVisual == null) continue;
                var doorChar = after.CellAt(pair.Key);
                if (!DoorLayout.TryGetExtension(doorChar, out var extension)) continue;
                doorRects.Add(doorVisual);
                doorExtensions.Add(extension);
                doorLengths.Add(after.TryGetDoorCompanion(pair.Key, out _) ? DoorLayout.Length : 1);
                doorImages.Add(doorVisual.GetComponent<Image>());
                doorSizes.Add(doorVisual.sizeDelta);
                doorStarts.Add(doorVisual.anchoredPosition);
                var burst = doorChar == 'l' || doorChar == 'm'
                    ? new Color(0.55f, 0.85f, 1f, 1f)
                    : new Color(0.6f, 1f, 0.65f, 1f);
                DustPuff.Spawn(itemOverlay, doorVisual.anchoredPosition, cell, 7, 0f, burst);
            }

            const float openTime = 0.30f;
            elapsed = 0f;
            while (elapsed < openTime)
            {
                elapsed += Time.deltaTime * AnimationSpeed;
                var k = Mathf.Clamp01(elapsed / openTime);
                var openness = 1f - k * k;
                for (var i = 0; i < doorRects.Count; i++)
                {
                    if (doorRects[i] == null) continue;
                    // Re-derive the bar from the door's latch cell so it shrinks towards the wall.
                    var dir = new Vector2(doorExtensions[i].X, doorExtensions[i].Y);
                    var fullLength = doorSizes[i].x;
                    var barStart = (-0.5f + DoorBarStart) * cell;
                    var barLength = Mathf.Max(0.0001f, fullLength * openness);
                    var cellCentre = doorStarts[i] - dir * (barStart + fullLength * 0.5f);
                    doorRects[i].sizeDelta = new Vector2(barLength, doorSizes[i].y);
                    doorRects[i].anchoredPosition = cellCentre + dir * (barStart + barLength * 0.5f);
                }

                yield return null;
            }

            // The repaint that follows draws the final state; put everything back in case it does not (e.g. a cancelled turn).
            for (var i = 0; i < doorRects.Count; i++)
            {
                if (doorRects[i] == null) continue;
                doorRects[i].sizeDelta = doorSizes[i];
                doorRects[i].anchoredPosition = doorStarts[i];
            }
        }

        // ---- Rock / bomb motion -------------------------------------------------------------------------------------
        // The board is only repainted when a turn finishes, so rocks would otherwise jump from their old cell to their new
        // one. These helpers move the existing item visuals through the turn: pushed by the head, then dropped by gravity.
        private sealed class AnimatedMovable
        {
            public MovableMove Move;
            public RectTransform Rect;
            public Vector2 Position;
            public Vector3 Scale;
            public Quaternion Rotation;
        }

        private readonly List<AnimatedMovable> animatedMovables = new List<AnimatedMovable>();
        private List<MovableMove> lastMovablePlan = new List<MovableMove>();

        private Vector2 CellOffset(GridPos from, GridPos to)
        {
            return (Vector2)(GetCellLocalPosition(to) - GetCellLocalPosition(from));
        }

        private void BeginMovableMotion(PuzzleState startState, PuzzleTurnResult result, Direction direction, GridPos headTarget)
        {
            RestoreMovableVisuals();
            lastMovablePlan = new List<MovableMove>();
            if (startState.Movables.Count == 0 && result.State.Movables.Count == 0) return;

            var offset = direction.ToOffset();
            GridPos? pushedFrom = startState.Movables.ContainsKey(headTarget) ? headTarget : (GridPos?)null;
            var moves = MovableMotion.Plan(startState.Movables, result.State.Movables, pushedFrom, offset,
                startState.Definition.GravityReversed);
            lastMovablePlan = moves;
            var cell = GetCellSize();
            foreach (var move in moves)
            {
                if (move.Snap) continue;
                if (!itemVisuals.TryGetValue(move.From, out var rect) || rect == null) continue;
                var state = new AnimatedMovable
                {
                    Move = move,
                    Rect = rect,
                    Position = rect.anchoredPosition,
                    Scale = rect.localScale,
                    Rotation = rect.localRotation
                };
                animatedMovables.Add(state);

                if (move.Pushed && itemOverlay != null)
                {
                    // Dust kicked up behind the rock as the head shoves it.
                    var behind = new Vector2(-offset.X, -offset.Y);
                    var origin = state.Position + new Vector2(behind.x * 0.3f * cell, -0.42f * cell);
                    DustPuff.Spawn(itemOverlay, origin, cell, 4, offset.X == 0 ? 0f : -Mathf.Sign(offset.X));
                }
            }
        }

        private void UpdatePushedMovables(float easeT, float t)
        {
            for (var i = 0; i < animatedMovables.Count; i++)
            {
                var item = animatedMovables[i];
                if (!item.Move.Pushed || item.Rect == null) continue;
                var travel = CellOffset(item.Move.From, item.Move.Mid);
                item.Rect.anchoredPosition = item.Position + travel * easeT;
                // The rock rocks forward a little as it is shoved.
                var lean = -Mathf.Sin(t * Mathf.PI) * 7f * Mathf.Sign(travel.x == 0f ? 1f : travel.x);
                item.Rect.localRotation = item.Rotation * Quaternion.Euler(0f, 0f, lean);
            }
        }

        private void FinishPushedMovables()
        {
            for (var i = 0; i < animatedMovables.Count; i++)
            {
                var item = animatedMovables[i];
                if (!item.Move.Pushed || item.Rect == null) continue;
                item.Rect.anchoredPosition = item.Position + CellOffset(item.Move.From, item.Move.Mid);
                item.Rect.localRotation = item.Rotation;
            }
        }

        private IEnumerator FallMovablesRoutine(bool playLandSound)
        {
            var maxDrop = 0;
            for (var i = 0; i < animatedMovables.Count; i++)
            {
                if (animatedMovables[i].Move.Falls)
                {
                    maxDrop = Mathf.Max(maxDrop, Mathf.Abs(animatedMovables[i].Move.To.Y - animatedMovables[i].Move.Mid.Y));
                }
            }

            if (maxDrop == 0) yield break;

            var cell = GetCellSize();
            var duration = Mathf.Clamp(maxDrop * 0.065f, 0.08f, 0.28f);
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime * AnimationSpeed;
                var t = Mathf.Clamp01(elapsed / duration);
                var ease = t * t;
                for (var i = 0; i < animatedMovables.Count; i++)
                {
                    var item = animatedMovables[i];
                    if (!item.Move.Falls || item.Rect == null) continue;
                    var from = item.Position + CellOffset(item.Move.From, item.Move.Mid);
                    var to = item.Position + CellOffset(item.Move.From, item.Move.To);
                    item.Rect.anchoredPosition = Vector2.Lerp(from, to, ease);
                }

                yield return null;
            }

            // Landing: squash against the floor (the bottom edge stays put) and kick up dust.
            if (playLandSound) AudioManager.Play(SfxCue.Land);
            for (var i = 0; i < animatedMovables.Count; i++)
            {
                var item = animatedMovables[i];
                if (!item.Move.Falls || item.Rect == null) continue;
                item.Rect.anchoredPosition = item.Position + CellOffset(item.Move.From, item.Move.To);
                if (itemOverlay != null)
                {
                    DustPuff.Spawn(itemOverlay, item.Rect.anchoredPosition + new Vector2(0f, -0.42f * cell), cell, 5, 0f);
                }
            }

            const float squashDuration = 0.10f;
            elapsed = 0f;
            while (elapsed < squashDuration)
            {
                elapsed += Time.deltaTime * AnimationSpeed;
                var pulse = Mathf.Sin(Mathf.Clamp01(elapsed / squashDuration) * Mathf.PI);
                var sx = 1f + 0.16f * pulse;
                var sy = 1f - 0.16f * pulse;
                for (var i = 0; i < animatedMovables.Count; i++)
                {
                    var item = animatedMovables[i];
                    if (!item.Move.Falls || item.Rect == null) continue;
                    var rest = item.Position + CellOffset(item.Move.From, item.Move.To);
                    item.Rect.localScale = new Vector3(item.Scale.x * sx, item.Scale.y * sy, item.Scale.z);
                    item.Rect.anchoredPosition = rest + new Vector2(0f, -(1f - sy) * 0.5f * cell);
                }

                yield return null;
            }

            for (var i = 0; i < animatedMovables.Count; i++)
            {
                var item = animatedMovables[i];
                if (!item.Move.Falls || item.Rect == null) continue;
                item.Rect.localScale = item.Scale;
                item.Rect.anchoredPosition = item.Position + CellOffset(item.Move.From, item.Move.To);
            }
        }

        // Puts every animated visual back exactly as it was; the repaint that follows then places things properly.
        private void RestoreMovableVisuals()
        {
            for (var i = 0; i < animatedMovables.Count; i++)
            {
                var item = animatedMovables[i];
                if (item.Rect == null) continue;
                item.Rect.anchoredPosition = item.Position;
                item.Rect.localScale = item.Scale;
                item.Rect.localRotation = item.Rotation;
            }

            animatedMovables.Clear();
        }

        // A rock that cannot be pushed shudders along the push axis instead of staying dead still.
        private IEnumerator ShakeMovableRoutine(GridPos rockCell, Direction direction, Color? flash = null)
        {
            if (!itemVisuals.TryGetValue(rockCell, out var rect) || rect == null) yield break;
            var start = rect.anchoredPosition;
            var shakeImage = rect.GetComponent<Image>();
            var originalColor = shakeImage != null ? shakeImage.color : Color.white;
            var axis = new Vector2(direction.ToOffset().X, direction.ToOffset().Y);
            var cell = GetCellSize();
            const float duration = 0.16f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (rect == null) yield break;
                var k = Mathf.Clamp01(elapsed / duration);
                var wobble = Mathf.Sin(k * Mathf.PI * 3f) * (1f - k) * 0.055f * cell;
                rect.anchoredPosition = start + axis * wobble;
                if (flash.HasValue && shakeImage != null) shakeImage.color = Color.Lerp(flash.Value, originalColor, k);
                yield return null;
            }

            if (rect != null) rect.anchoredPosition = start;
            if (shakeImage != null) shakeImage.color = originalColor;
        }

        private void CancelActiveAnimation()
        {
            if (activeMoveRoutine != null)
            {
                StopCoroutine(activeMoveRoutine);
                activeMoveRoutine = null;
            }
            EndExitMask();
            RestoreMovableVisuals();
            isAnimating = false;
            queuedMoves.Clear();
        }

        private int CommitCompletion()
        {
            if (completionCommitted) return 0;
            completionCommitted = true;
            InterstitialService.Pacing.RecordWin();
            GameAnalytics.Level("level_win", levelRecord.mode, levelRecord.number,
                ("moves", session.CurrentState.TurnIndex));
            var reward = LevelProgressStore.Complete(levelRecord.mode, levelRecord.number, session.CurrentState.CollectedVipApples);
            RefreshCoinText();
            var total = LegacyLevelCatalogLoader.Load().Count(levelRecord.mode);
            UiLookup.Find<Button>(winOverlay.transform, "WinNextButton").GetComponentInChildren<Text>().text =
                levelRecord.number < total ? "NEXT LEVEL" : "ALL LEVELS";
            return reward;
        }

        private void NextLevel() => LeaveWin(GoToNextLevel);

        // Every way out of the win popup may show an interstitial first (InterstitialPacing decides).
        private void LeaveWin(System.Action go)
        {
            if (waitingForInterstitial) return;
            // levelRecord is still the level just won; progress already points at the next one.
            waitingForInterstitial = InterstitialService.TryShow(levelRecord.mode, levelRecord.number, () =>
            {
                if (this == null) return;
                waitingForInterstitial = false;
                go();
            });
            if (!waitingForInterstitial) go();
        }

        private void GoToNextLevel()
        {
            var total = LegacyLevelCatalogLoader.Load().Count(levelRecord.mode);
            if (levelRecord.number >= total)
            {
                navigator.Load(ScreenNames.LevelSelect);
                return;
            }

            LoadSelectedLevel();
        }

        private void Undo()
        {
            CancelActiveAnimation();
            if (session != null && session.Undo())
            {
                if (acceptedMoves.Count > 0) acceptedMoves.RemoveAt(acceptedMoves.Count - 1);
                AudioManager.Play(SfxCue.Undo);
                loseOverlay.SetActive(false);
                winOverlay.SetActive(false);
                RefreshBoard("Move undone.");
            }
            else if (session != null)
            {
                RefreshBoard("Nothing to undo.");
            }
        }

        private void Restart()
        {
            CancelActiveAnimation();
            if (session == null) return;
            skipOffer.RecordRestart();
            GameAnalytics.Level("level_restart", levelRecord.mode, levelRecord.number);
            hintPopup.Hide();
            session.Restart();
            headIntroPending = true;
            cellRects.Clear();
            acceptedMoves.Clear();
            completionCommitted = false;
            pauseOverlay.SetActive(false);
            pauseSettingsOverlay.SetActive(false);
            confirmHomeOverlay.SetActive(false);
            winOverlay.SetActive(false);
            loseOverlay.SetActive(false);
            RefreshBoard("Level restarted.");
        }

        private void ShowPause()
        {
            if (pauseLevelText != null) pauseLevelText.text = levelText.text;
            SyncQuickSettings();
            pauseOverlay.SetActive(true);
        }

        private void HidePause() => pauseOverlay.SetActive(false);
        private void ShowPauseSettings() { SyncQuickSettings(); pauseSettingsOverlay.SetActive(true); }
        private void HidePauseSettings() { pauseSettingsOverlay.SetActive(false); SyncQuickSettings(); }

        // The same setting can be shown by two toggles (pause popup row + quick-settings popup): refresh both.
        private void SyncQuickSettings()
        {
            foreach (var (toggle, read) in quickSettingToggles) toggle.SetIsOnWithoutNotify(read());
        }
        private void ShowHomeConfirmation() => confirmHomeOverlay.SetActive(true);
        private void HideHomeConfirmation() => confirmHomeOverlay.SetActive(false);
        private void RestartFromPause() { HidePause(); Restart(); }
        private void UndoFromLose() { loseOverlay.SetActive(false); Undo(); }
        private void RestartFromLose() { loseOverlay.SetActive(false); Restart(); }
        public bool IsGameplayOverlayOpen => IsModalOpen();

        private bool IsModalOpen() => pauseOverlay.activeSelf || pauseSettingsOverlay.activeSelf ||
                                      confirmHomeOverlay.activeSelf || winOverlay.activeSelf || loseOverlay.activeSelf ||
                                      (hintPopup != null && hintPopup.IsOpen);

        private void HandleBack()
        {
            if (unlockAdInProgress) return;
            if (hintPopup != null && hintPopup.IsOpen) { hintPopup.Hide(); return; }
            if (confirmHomeOverlay.activeSelf) { HideHomeConfirmation(); return; }
            if (pauseSettingsOverlay.activeSelf) { HidePauseSettings(); return; }
            if (pauseOverlay.activeSelf) { HidePause(); return; }
            if (winOverlay.activeSelf || loseOverlay.activeSelf) return;
            ShowPause();
        }

        private void ShowHint()
        {
            if (isAnimating || session == null || session.CurrentState.Status != SessionStatus.Playing) return;
            // Check first, so nobody pays for a hint that cannot be given.
            if (!TryGetHint(out _, out var problem))
            {
                RefreshBoard(problem);
                return;
            }

            queuedMoves.Clear();
            if (hintPaidAt == acceptedMoves.Count) RevealHint(null);
            else if (HintWallet.TryUseFree()) RevealHint("free");
            else hintPopup.Show();
        }

        private bool TryGetHint(out Direction direction, out string problem)
        {
            direction = default;
            problem = null;
            var solution = levelRecord?.solution ?? string.Empty;
            if (string.IsNullOrEmpty(solution))
            {
                problem = "Hint unavailable: this level has no verified solution yet.";
                return false;
            }

            for (var index = 0; index < acceptedMoves.Count; index++)
            {
                if (index >= solution.Length || ToSolutionSymbol(acceptedMoves[index]) !=
                    char.ToUpperInvariant(solution[index]))
                {
                    problem = "Hint unavailable here. Undo or restart to return to the solution path.";
                    return false;
                }
            }

            if (acceptedMoves.Count >= solution.Length ||
                !TryParseSolutionDirection(solution[acceptedMoves.Count], out direction))
            {
                problem = "No next hint is available from this position.";
                return false;
            }

            return true;
        }

        // source: how the hint was obtained, or null when it is only being shown again for the same position.
        private void RevealHint(string source)
        {
            hintPopup.Hide();
            if (!TryGetHint(out var direction, out var problem))
            {
                RefreshBoard(problem);
                return;
            }

            hintPaidAt = acceptedMoves.Count;
            if (source != null) GameAnalytics.Level("hint_used", levelRecord.mode, levelRecord.number, ("source", source));
            var left = source == "free" ? $" ({HintWallet.FreeLeft} free hints left)" : string.Empty;
            RefreshBoard($"Hint: move {direction.ToString().ToUpperInvariant()}.{left}");
        }

        // ---- hint offer and level skip ----
        private void BuildMonetizationUi()
        {
            var card = UiLookup.Find<Image>(pauseOverlay.transform, "ModalCard").sprite;
            var font = UiLookup.FontOf(transform, "LevelText");
            hintPopup = new HintOfferPopup(pauseOverlay.transform.parent, card, font, WatchAdForHint, BuyHint);
            loseSkipButton = CreateSkipButton(loseOverlay.transform, card, font, -500f);
            pauseSkipButton = CreateSkipButton(pauseOverlay.transform, card, font, -600f);
        }

        private Button CreateSkipButton(Transform overlay, Sprite sprite, Font font, float y)
        {
            var button = RuntimeUi.Button(overlay, sprite, font, "SkipLevelButton", "SKIP LEVEL  (AD)",
                RuntimeUi.Orange, new Vector2(0f, y), new Vector2(520f, 110f), out _);
            button.onClick.AddListener(WatchAdToSkip);
            button.gameObject.SetActive(false);
            return button;
        }

        private void ResetMonetizationForLevel()
        {
            hintPopup.Hide();
            hintPaidAt = -1;
            skipOffer.Reset();
        }

        private void RefreshMonetizationUi()
        {
            if (hintPopup == null || levelRecord == null) return;
            if (hintPopup.IsOpen) hintPopup.Refresh(rewardedAd.IsReady, unlockAdInProgress);
            if (!loseOverlay.activeSelf && !pauseOverlay.activeSelf) return;
            var offer = skipOffer.IsEarned && LevelProgressStore.CanSkip(levelRecord.mode, levelRecord.number);
            foreach (var button in new[] { loseSkipButton, pauseSkipButton })
            {
                button.gameObject.SetActive(offer);
                button.interactable = rewardedAd.IsReady && !unlockAdInProgress;
            }
        }

        private void BuyHint()
        {
            if (unlockAdInProgress || !HintWallet.TrySpendCoins()) return;
            RefreshCoinText();
            RevealHint("coins");
        }

        private void WatchAdForHint() => WatchUnlockAd("hint", () => RevealHint("ad"));

        private void WatchAdToSkip() => WatchUnlockAd("skip", () =>
        {
            if (!LevelProgressStore.Skip(levelRecord.mode, levelRecord.number)) return;
            GameAnalytics.Level("level_skip", levelRecord.mode, levelRecord.number);
            LoadSelectedLevel();
        });

        private void WatchUnlockAd(string unlock, System.Action granted)
        {
            if (unlockAdInProgress) return;
            var record = levelRecord;
            unlockAdInProgress = rewardedAd.TryShowForUnlock(unlock, earned =>
            {
                unlockAdInProgress = false;
                if (earned && levelRecord == record) granted();
            });
        }

        private static char ToSolutionSymbol(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return 'U';
                case Direction.Down: return 'D';
                case Direction.Left: return 'L';
                case Direction.Right: return 'R';
                default: return '?';
            }
        }

        private static bool TryParseSolutionDirection(char symbol, out Direction direction)
        {
            switch (char.ToUpperInvariant(symbol))
            {
                case 'U': direction = Direction.Up; return true;
                case 'D': direction = Direction.Down; return true;
                case 'L': direction = Direction.Left; return true;
                case 'R': direction = Direction.Right; return true;
                default: direction = default; return false;
            }
        }

        private bool IsChallengeMode()
        {
            return levelRecord != null &&
                   string.Equals(levelRecord.mode, LevelProgressStore.ChallengeMode, System.StringComparison.OrdinalIgnoreCase);
        }

        private bool IsExitAvailable(PuzzleState state) => IsChallengeMode() || state.IsExitOpen;

        private static string LossMessage(PuzzleLossReason reason)
        {
            switch (reason)
            {
                case PuzzleLossReason.Spike: return "A worm segment touched a spike.";
                case PuzzleLossReason.Toxic: return "A worm segment touched toxic ground.";
                case PuzzleLossReason.Laser: return "The worm crossed an active laser.";
                case PuzzleLossReason.Explosion: return "The worm was caught in an explosion.";
                case PuzzleLossReason.FellOutside: return "The worm fell outside the board.";
                case PuzzleLossReason.Crushed: return "The worm was crushed by a falling object.";
                default: return "The worm needs another route.";
            }
        }

        private void SetCell(GridPos position, Color color, string label)
        {
            if (!cellImages.TryGetValue(position, out var image)) return;
            image.sprite = null;
            image.color = color;
            image.rectTransform.localEulerAngles = Vector3.zero;
            cellLabels[position].text = label;
            RemoveItemVisual(position);
        }

        private void RemoveItemVisual(GridPos position)
        {
            if (portalFronts.TryGetValue(position, out var front))
            {
                portalFronts.Remove(position);
                if (front != null) Destroy(front.gameObject);
            }

            if (portalLightBacks.TryGetValue(position, out var lightBack))
            {
                portalLightBacks.Remove(position);
                if (lightBack != null) Destroy(lightBack.gameObject);
            }

            if (portalLightFronts.TryGetValue(position, out var lightFront))
            {
                portalLightFronts.Remove(position);
                if (lightFront != null) Destroy(lightFront.gameObject);
            }

            if (portalBadges.TryGetValue(position, out var badge))
            {
                portalBadges.Remove(position);
                if (badge != null) Destroy(badge.gameObject);
            }

            if (doorLatches.TryGetValue(position, out var doorLatch))
            {
                doorLatches.Remove(position);
                if (doorLatch != null) Destroy(doorLatch.gameObject);
            }

            if (!itemVisuals.TryGetValue(position, out var visual)) return;
            itemVisuals.Remove(position);
            if (visual != null)
            {
                visual.gameObject.SetActive(false);
                Destroy(visual.gameObject);
            }
        }

        // Item sprites (exit, hazards, rocks, doors...) are drawn in the item overlay, above wall tiles, so the
        // sprites that wall tiles spill into neighbouring cells can never cover them. `lift` raises the item
        // (fraction of a cell) so it lines up with the raised top faces of the blocks.
        private void SetCellSprite(GridPos position, Sprite sprite, Color tint, string fallbackLabel, float rotation = 0f, float scale = 1f, float lift = 0f)
        {
            if (!cellImages.TryGetValue(position, out var baseImage)) return;
            if (sprite == null)
            {
                baseImage.sprite = null;
                baseImage.color = tint;
                baseImage.rectTransform.localEulerAngles = Vector3.zero;
                cellLabels[position].text = fallbackLabel ?? string.Empty;
                RemoveItemVisual(position);
                return;
            }

            baseImage.sprite = null;
            baseImage.color = Color.clear;
            cellLabels[position].text = string.Empty;

            var cellRect = cellRects[position];
            var parent = itemOverlay != null ? (Transform)itemOverlay : cellRect;
            if (!itemVisuals.TryGetValue(position, out var visualRect) || visualRect == null)
            {
                var visualObject = new GameObject("ObjectVisual", typeof(RectTransform), typeof(Image));
                visualObject.transform.SetParent(parent, false);
                visualRect = (RectTransform)visualObject.transform;
                itemVisuals[position] = visualRect;
            }

            // The visual may be reused for a different object (e.g. a saw cell repainted as something else): stop any spin.
            var previousSpin = visualRect.GetComponent<SpinningVisual>();
            if (previousSpin != null) previousSpin.enabled = false;
            var previousSway = visualRect.GetComponent<SpiderWebSway>();
            if (previousSway != null) previousSway.enabled = false;

            visualRect.gameObject.SetActive(true);
            visualRect.anchorMin = visualRect.anchorMax = new Vector2(0.5f, 0.5f);
            visualRect.pivot = new Vector2(0.5f, 0.5f);
            visualRect.localEulerAngles = new Vector3(0f, 0f, rotation);
            visualRect.localScale = Vector3.one;

            var cellSize = Mathf.Min(cellRect.rect.width, cellRect.rect.height);
            if (cellSize <= 0f)
            {
                var layout = boardGrid.GetComponent<GridLayoutGroup>();
                if (layout != null) cellSize = layout.cellSize.x;
                if (cellSize <= 0f) cellSize = 64f;
            }

            var center = itemOverlay != null
                ? (Vector2)itemOverlay.InverseTransformPoint(cellRect.position)
                : Vector2.zero;
            visualRect.anchoredPosition = center + new Vector2(0f, cellSize * lift);
            visualRect.sizeDelta = new Vector2(cellSize * scale, cellSize * scale);

            var visualImage = visualRect.GetComponent<Image>();
            visualImage.sprite = sprite;
            visualImage.color = tint;
            visualImage.type = Image.Type.Simple;
            visualImage.preserveAspect = true;
            visualImage.raycastTarget = false;
        }

        // A door is a bar (two cells long) fixed to a wall by a latch. The latch stays when the door opens; the bar retracts into
        // it. The bar art runs left to right with its flat end at the latch, the latch art has its face on the left; both are
        // rotated / mirrored so the latch sits on the wall side given by the door character (see DoorLayout).
        // 0.345 cells is the art's native thickness (116 px at 336 px per unit); the bar is drawn at 90% of it, scaled about its centre.
        private const float DoorBarThickness = 0.345f * 0.9f;
        private const float DoorLockWidth = 0.405f;
        private const float DoorLockHeight = 0.548f;
        private const float DoorLockInset = 0.14f; // latch centre, in cells, from the wall edge of the door cell
        // The bar starts exactly where the latch ends (no overlap) and runs to the far end of the doorway.
        // Pulled back by DoorBarOverlap so the bar meets the latch art (the sprite has a little transparent margin).
        private const float DoorBarOverlap = 0.13f;
        private const float DoorBarStart = DoorLockInset + DoorLockWidth * 0.5f - DoorBarOverlap;

        private void PaintDoor(PuzzleState state, GridPos position, char value)
        {
            var blue = value == 'l' || value == 'm';
            var bar = itemSkin != null ? (blue ? itemSkin.DoorBarBlue : itemSkin.DoorBarGreen) : null;
            var latch = itemSkin != null ? (blue ? itemSkin.DoorLock : itemSkin.DoorLockGreen) : null;
            var closed = state.IsDoorClosed(position);
            if (bar == null || latch == null || itemOverlay == null || !cellRects.ContainsKey(position) ||
                !DoorLayout.TryGetExtension(value, out var extension))
            {
                if (closed) SetCellSprite(position, bar != null ? bar : itemSkin != null ? itemSkin.DoorLock : null, Color.white, "DOOR");
                else SetCell(position, FloorColor, string.Empty);
                return;
            }

            SetCellSprite(position, bar, Color.white, "DOOR");
            if (!itemVisuals.TryGetValue(position, out var rect) || rect == null) return;
            var cell = Mathf.Max(1f, rect.sizeDelta.x);
            var cellCentre = rect.anchoredPosition;
            var length = state.TryGetDoorCompanion(position, out _) ? DoorLayout.Length : 1;
            ApplyDoorLayout(rect, extension, length, cell, closed ? 1f : 0f);

            var barImage = rect.GetComponent<Image>();
            barImage.type = Image.Type.Sliced;
            barImage.preserveAspect = false;
            barImage.enabled = closed;
            // Keep the rounded cap at its native proportions instead of stretching it with the bar.
            var reference = barImage.canvas != null ? barImage.canvas.referencePixelsPerUnit : 100f;
            barImage.pixelsPerUnitMultiplier = Mathf.Max(0.01f, 116f * reference / (DoorBarThickness * cell * 336f));

            // The latch is a separate object placed right before the bar in the sibling order, so the bar is drawn over it.
            if (!doorLatches.TryGetValue(position, out var latchRect) || latchRect == null)
            {
                var latchObject = new GameObject("DoorLatch", typeof(RectTransform), typeof(Image));
                latchRect = (RectTransform)latchObject.transform;
                latchRect.SetParent(rect.parent, false);
                latchObject.GetComponent<Image>().raycastTarget = false;
                doorLatches[position] = latchRect;
            }

            if (latchRect.GetSiblingIndex() > rect.GetSiblingIndex()) latchRect.SetSiblingIndex(rect.GetSiblingIndex());
            var latchImage = latchRect.GetComponent<Image>();
            latchImage.sprite = latch;
            latchImage.preserveAspect = true;
            latchImage.color = Color.white;
            latchRect.anchorMin = latchRect.anchorMax = latchRect.pivot = new Vector2(0.5f, 0.5f);
            latchRect.sizeDelta = new Vector2(DoorLockWidth * cell, DoorLockHeight * cell);
            var latchDirection = new Vector2(extension.X, extension.Y);
            // Same turn as the bar; the latch art faces left, so mirror it to face along the bar.
            latchRect.localEulerAngles = new Vector3(0f, 0f, extension.X != 0 ? 0f : extension.Y > 0 ? 90f : -90f);
            latchRect.localScale = new Vector3(extension.X < 0 ? 1f : -1f, 1f, 1f);
            latchRect.anchoredPosition = cellCentre + latchDirection * ((-0.5f + DoorLockInset) * cell);
        }

        // Places the door's bar rect for the given extension direction and openness (1 = fully extended, 0 = retracted).
        // Distances are measured along the extension direction from the wall edge of the door cell.
        private void ApplyDoorLayout(RectTransform rect, GridPos extension, int length, float cell, float openness)
        {
            var cellCentre = rect.anchoredPosition;
            var barLength = Mathf.Max(0.0001f, (length - DoorBarStart) * cell * openness);
            var dir = new Vector2(extension.X, extension.Y);
            rect.sizeDelta = new Vector2(barLength, DoorBarThickness * cell);
            rect.anchoredPosition = cellCentre + dir * ((-0.5f + DoorBarStart) * cell + barLength * 0.5f);
            rect.localScale = new Vector3(extension.X < 0 ? -1f : 1f, 1f, 1f);
            rect.localEulerAngles = new Vector3(0f, 0f, extension.X != 0 ? 0f : extension.Y > 0 ? 90f : -90f);
        }

        // V1 builds a teleporter from layers: a glowing disc behind the snake and a metal rim in front of it, offset
        // towards the side where the hidden pocket (a wall cell) is. Lower case pairs are blue/green, upper case purple.
        private void PaintTeleport(PuzzleState state, GridPos position, char value)
        {
            // Both ends of a pair share a colour and a badge shape.
            var style = PortalStyle(state, position);
            var green = style == TeleportStyle.Green;
            var purple = style == TeleportStyle.Purple;
            var gate = itemSkin != null ? (green ? itemSkin.TeleportOrange : itemSkin.TeleportBlue) : null;
            Sprite core = null;
            if (itemSkin != null)
            {
                core = purple
                    ? itemSkin.TeleportCorePurple
                    : green ? itemSkin.TeleportCoreOrange : itemSkin.TeleportCoreBlue;
            }

            if (gate == null || core == null || itemOverlay == null || portalFrontOverlay == null ||
                !cellRects.ContainsKey(position))
            {
                SetCellSprite(position, gate, Color.white, "PORTAL");
                return;
            }

            TeleportLayout.TryGetPocketDirection(value, out var pocketDir);
            portalDirs[position] = pocketDir;
            // The disc / rim art is authored with the pocket on the left; right is a mirror, up / down are quarter turns.
            // The light streaks trail the opposite way, over the open side the snake approaches from.
            var axis = new Vector2(pocketDir.X, pocketDir.Y);
            var mirror = pocketDir.X > 0;
            var artRotation = pocketDir.Y > 0 ? -90f : pocketDir.Y < 0 ? 90f : 0f;
            const float coreAlong = 0.25f;
            var gateAlong = coreAlong - 0.148f;

            if (cellImages.TryGetValue(position, out var baseImage))
            {
                baseImage.sprite = null;
                baseImage.color = Color.clear;
                cellLabels[position].text = string.Empty;
            }

            // V1 light streaks (right edge pinned just behind the gate plane, trailing off over the tile and the cell the snake
            // approaches through: the "suck-in" cell). Offsets and sizes are V1's child transforms times the teleporter's 0.959 scale. Back layer is created
            // first so it sits under the core disc; the front layer is created after the rim so it sits over it.
            Sprite lightBack = null;
            Sprite lightFront = null;
            if (itemSkin != null)
            {
                if (purple)
                {
                    lightBack = itemSkin.TeleportLightPurpleBack;
                    lightFront = itemSkin.TeleportLightPurpleFront;
                }
                else if (green)
                {
                    lightBack = itemSkin.TeleportLightOrangeBack;
                    lightFront = itemSkin.TeleportLightOrangeFront;
                }
                else
                {
                    lightBack = itemSkin.TeleportLightBlueBack;
                    lightFront = itemSkin.TeleportLightBlueFront;
                }
            }

            if (lightBack != null)
            {
                PlacePortalPiece(portalLightBacks, itemOverlay, position, lightBack, new Vector2(1.143f, 0.932f),
                    coreAlong + 0.077f, axis, !mirror, artRotation, new Vector2(1f, 0.5f), -0.002f);
            }

            PlacePortalPiece(itemVisuals, itemOverlay, position, core, new Vector2(0.342f, 0.956f), coreAlong, axis, mirror, artRotation);
            PlacePortalPiece(portalFronts, portalFrontOverlay, position, gate, new Vector2(0.406f, 1.028f), gateAlong, axis, mirror, artRotation);
            if (lightFront != null)
            {
                PlacePortalPiece(portalLightFronts, portalFrontOverlay, position, lightFront, new Vector2(0.993f, 0.754f),
                    coreAlong + 0.181f, axis, !mirror, artRotation, new Vector2(1f, 0.5f), -0.022f);
            }

            // The badge sits on the pocket wall, where the snake is never drawn.
            PlacePortalPiece(portalBadges, portalFrontOverlay, position, TeleportSprites.Badge(style),
                new Vector2(0.34f, 0.34f), 0.74f, axis, false, 0f);
            portalBadges[position].GetComponent<Image>().color = TeleportStyle.Tint(style);
        }

        private void EnsurePortalPairs(PuzzleState state)
        {
            if (portalPartners.Count > 0) return;
            var lowerPairs = 0;
            foreach (var pair in PuzzleRules.GetTeleportPairs(state))
            {
                var style = char.IsUpper(state.CellAt(pair.Key)) ? TeleportStyle.Purple
                    : lowerPairs++ % 2 == 0 ? TeleportStyle.Blue : TeleportStyle.Green;
                portalPartners[pair.Key] = pair.Value;
                portalPartners[pair.Value] = pair.Key;
                portalStyles[pair.Key] = portalStyles[pair.Value] = style;
            }
        }

        private int PortalStyle(PuzzleState state, GridPos position)
        {
            EnsurePortalPairs(state);
            return portalStyles.TryGetValue(position, out var style) ? style : TeleportStyle.Blue;
        }

        // Centre of a portal's glowing disc (a quarter cell towards its pocket).
        private Vector2 PortalDiscCentre(GridPos portal)
        {
            var centre = (Vector2)portalFrontOverlay.InverseTransformPoint(cellRects[portal].position);
            return portalDirs.TryGetValue(portal, out var dir)
                ? centre + new Vector2(dir.X, dir.Y) * (0.25f * GetCellSize())
                : centre;
        }

        private void HideTeleportHint()
        {
            if (teleportHint == null) return;
            teleportHint.gameObject.SetActive(false);
            Destroy(teleportHint.gameObject);
            teleportHint = null;
        }

        // While the head waits in a pocket, light up the paired portal and point at the cells the next command can reach.
        private void RefreshTeleportHint(PuzzleState state)
        {
            HideTeleportHint();
            if (portalFrontOverlay == null || !PuzzleRules.TryGetPocketExit(state, out var exit) ||
                !cellRects.ContainsKey(exit)) return;

            EnsurePortalPairs(state);
            var origins = new List<Vector2>();
            var directions = new List<Vector2>();
            var rules = new PuzzleRules();
            foreach (Direction direction in System.Enum.GetValues(typeof(Direction)))
            {
                var offset = direction.ToOffset();
                // Execute works on a copy of the state, so it is a safe "would this command be accepted" probe.
                if (!cellRects.TryGetValue(exit + offset, out var target) || !rules.Execute(state, direction).IsAccepted) continue;
                origins.Add(portalFrontOverlay.InverseTransformPoint(target.position));
                directions.Add(new Vector2(offset.X, offset.Y));
            }

            teleportHint = TeleportExitHint.Create(portalFrontOverlay, PortalDiscCentre(exit), origins.ToArray(),
                directions.ToArray(), GetCellSize(), TeleportStyle.Tint(PortalStyle(state, exit)));
        }

        // Rings burst out of both ends when the head or a pushed movable goes through.
        private void PlayTeleportFlash(PuzzleState state, GridPos entry)
        {
            EnsurePortalPairs(state);
            if (portalFrontOverlay == null || !portalPartners.TryGetValue(entry, out var exit)) return;
            var tint = TeleportStyle.Tint(PortalStyle(state, entry));
            foreach (var portal in new[] { entry, exit })
            {
                if (!cellRects.ContainsKey(portal)) continue;
                RingPulse.Spawn(portalFrontOverlay, PortalDiscCentre(portal), GetCellSize(), tint, 0.4f, 0.4f, 1.9f);
                RingPulse.Spawn(portalFrontOverlay, PortalDiscCentre(portal), GetCellSize(), Color.white, 0.28f, 0.2f, 1.1f);
            }
        }

        // A refused command that would have come out of a portal shakes that portal and flashes it red.
        private void PlayPortalBlockedFeedback(PuzzleState state, Direction direction, MoveRejectionReason reason)
        {
            GridPos exit;
            if (!PuzzleRules.TryGetPocketExit(state, out exit))
            {
                if (reason != MoveRejectionReason.MovableBlocked) return;
                var offset = direction.ToOffset();
                var tile = state.Head + offset + offset;
                EnsurePortalPairs(state);
                if (!PuzzleRules.IsPocketStep(state, tile, offset) || !portalPartners.TryGetValue(tile, out exit)) return;
            }

            if (!cellRects.ContainsKey(exit) || portalFrontOverlay == null) return;
            RingPulse.Spawn(portalFrontOverlay, PortalDiscCentre(exit), GetCellSize(), new Color(1f, 0.3f, 0.25f, 1f),
                0.35f, 0.5f, 1.5f);
            if (!portalShaking) StartCoroutine(ShakePortalRoutine(exit));
        }

        private IEnumerator ShakePortalRoutine(GridPos portal)
        {
            var pieces = new List<RectTransform>();
            foreach (var store in new[] { itemVisuals, portalLightBacks, portalFronts, portalLightFronts, portalBadges })
            {
                if (store.TryGetValue(portal, out var piece) && piece != null) pieces.Add(piece);
            }

            var starts = pieces.ConvertAll(piece => piece.anchoredPosition);
            var colours = pieces.ConvertAll(piece => piece.GetComponent<Image>().color);
            var across = portalDirs.TryGetValue(portal, out var dir) && dir.X == 0 ? Vector2.right : Vector2.up;
            var cell = GetCellSize();
            var warning = new Color(1f, 0.45f, 0.4f, 1f);
            portalShaking = true;
            const float duration = 0.24f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var k = Mathf.Clamp01(elapsed / duration);
                var wobble = LocalProfileStore.ReducedMotion ? 0f : Mathf.Sin(k * Mathf.PI * 4f) * (1f - k) * 0.08f * cell;
                for (var i = 0; i < pieces.Count; i++)
                {
                    if (pieces[i] == null) continue;
                    pieces[i].anchoredPosition = starts[i] + across * wobble;
                    pieces[i].GetComponent<Image>().color = Color.Lerp(warning, colours[i], k);
                }

                yield return null;
            }

            for (var i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] == null) continue;
                pieces[i].anchoredPosition = starts[i];
                pieces[i].GetComponent<Image>().color = colours[i];
            }

            portalShaking = false;
        }

        private void PlacePortalPiece(
            Dictionary<GridPos, RectTransform> store,
            RectTransform overlay,
            GridPos position,
            Sprite sprite,
            Vector2 sizeInCells,
            float offsetInCells,
            Vector2 axis,
            bool mirror,
            float rotation,
            Vector2? pivot = null,
            float yOffsetInCells = 0f)
        {
            var cellRect = cellRects[position];
            var cellSize = Mathf.Min(cellRect.rect.width, cellRect.rect.height);
            if (cellSize <= 0f) cellSize = GetCellSize();

            if (!store.TryGetValue(position, out var rect) || rect == null)
            {
                var piece = new GameObject("PortalPiece", typeof(RectTransform), typeof(Image));
                piece.transform.SetParent(overlay, false);
                rect = (RectTransform)piece.transform;
                store[position] = rect;
            }

            rect.gameObject.SetActive(true);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            var center = (Vector2)overlay.InverseTransformPoint(cellRect.position);
            // offsetInCells runs along the pocket axis (positive towards the pocket); yOffsetInCells is across it.
            var across = Quaternion.Euler(0f, 0f, rotation) * new Vector3(0f, yOffsetInCells, 0f);
            rect.anchoredPosition = center + axis * (offsetInCells * cellSize) + (Vector2)across * cellSize;
            rect.sizeDelta = new Vector2(sizeInCells.x * cellSize, sizeInCells.y * cellSize);
            rect.localScale = new Vector3(mirror ? -1f : 1f, 1f, 1f);
            rect.localEulerAngles = new Vector3(0f, 0f, rotation);

            var image = rect.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
        }

        public bool HasItemSkin => itemSkin != null && itemSkin.IsConfigured;

        public void ConfigureItemSkin(GameplayItemSkin skin)
        {
            itemSkin = skin;
        }

        public bool HasLegacySnakeDemoSprites => legacySnakeSkin != null && legacySnakeSkin.IsConfigured;

        public void ConfigureLegacySnakeSkin(SnakeSpriteSkin skin)
        {
            legacySnakeSkin = skin;
        }



        private Vector3 GetCellLocalPosition(GridPos position)
        {
            if (cellRects.TryGetValue(position, out var cellRect))
            {
                return cellRect.localPosition;
            }

            var cellSize = GetCellSize();
            foreach (var kvp in cellRects)
            {
                var refPos = kvp.Key;
                var refLocal = kvp.Value.localPosition;
                return refLocal + new Vector3((position.X - refPos.X) * cellSize, (position.Y - refPos.Y) * cellSize, 0f);
            }

            return Vector3.zero;
        }

        private float GetCellSize()
        {
            foreach (var rect in cellRects.Values)
            {
                if (rect != null && rect.rect.width > 0f) return rect.rect.width;
            }

            var layout = boardGrid != null ? boardGrid.GetComponent<GridLayoutGroup>() : null;
            if (layout != null && layout.cellSize.x > 0f) return layout.cellSize.x;

            return 64f;
        }

        private void RenderSnakeInterpolated(
            IReadOnlyList<GridPos> snake,
            Vector3[] customPositions = null,
            float headScaleMultiplier = 1f,
            Vector3? bodySquash = null,
            GridPos? ghostTail = null,
            int tailPhase = 0,
            int hiddenLeadingSegments = 0,
            int[] shapeCells = null,
            bool forceSweep = false,
            bool growing = false)
        {
            // shapeCells (optional): for each segment, the index of the path cell whose shape it currently occupies. Used
            // while the snake is pulled into the exit: segments keep gliding along the path, so their sprite and rotation
            // must follow the path cell they are passing (0 = on / past the exit cell: straight, along the entry direction),
            // not the cell they started in.
            if (snake == null || snake.Count == 0) return;

            if (!HasLegacySnakeDemoSprites)
            {
                for (var index = snake.Count - 1; index >= 0; index--)
                {
                    var isHead = index == 0;
                    var isTail = index == snake.Count - 1;
                    SetCell(snake[index], isHead ? HeadColor : isTail ? TailColor : BodyColor,
                        isHead ? "HEAD" : isTail ? "TAIL" : string.Empty);
                }

                return;
            }

            var cellSize = GetCellSize();
            var baseCellSize = new Vector2(cellSize, cellSize);

            snakeSegments.RemoveAll(go => go == null);

            while (snakeSegments.Count < snake.Count)
            {
                var newObj = new GameObject($"Snake_Segment_{snakeSegments.Count:00}", typeof(RectTransform), typeof(Image));
                newObj.transform.SetParent(snakeOverlay, false);
                var img = newObj.GetComponent<Image>();
                img.raycastTarget = false;
                img.color = Color.white;
                snakeSegments.Add(newObj);
            }

            for (var i = 0; i < snakeSegments.Count; i++)
            {
                snakeSegments[i].SetActive(i < snake.Count);
            }

            UpdateTailGhost(snake, snake.Count >= 2 ? ghostTail : null, tailPhase, baseCellSize, snake.Count & 1);

            // Alternating colour bands travel with the snake (band = distance from the tail, so the tail is always the
            // base colour and growing at the head never recolours anything). A plain step moves every segment one cell
            // forward, so each board cell ends up showing the colour of the segment behind it. V1 animated that with
            // the 8 phase frames: while sliding, every tile shows the OPPOSITE family sweeping through phases 0..7,
            // which lands exactly on the new family's phase 0 at rest, so no tile ever pops between colours.
            var sweeping = ghostTail.HasValue || forceSweep;
            // Colour bands count from the tail, shifted by the snake's length parity so the segment right behind the head is
            // always the base family: the head has a fixed colour and must never sit next to a neck of the same colour.
            // A growing step (apple) flips that parity, so the tail keeps its old family until the step is over and the body
            // goes through the usual sweep to the new colours instead of popping.
            var bodyParity = snake.Count & 1;
            var tailBand = growing ? (snake.Count - 1) & 1 : bodyParity;

            for (var index = snake.Count - 1; index >= 0; index--)
            {
                var position = snake[index];
                if (index < hiddenLeadingSegments)
                {
                    // Already swallowed by the exit portal.
                    snakeSegments[snake.Count - 1 - index].SetActive(false);
                    continue;
                }

                var inPocket = IsInsidePortalPocket(position);

                // A segment resting in a teleporter's pocket is the one linking the entry portal to the exit portal: its
                // neighbour towards the head is on the far side (not adjacent). The snake's own cells skip the exit portal
                // tile, so nothing would be drawn there. Draw this segment ON the exit portal tile instead: it is faded by
                // the portal like the entry side, so the body appears to come out of the light.
                GridPos? exitSideCell = null;
                if (inPocket && index > 0 && position.ManhattanDistance(snake[index - 1]) != 1)
                {
                    var atRest = customPositions == null || index >= customPositions.Length ||
                                 ((Vector2)customPositions[index] - (Vector2)GetCellLocalPosition(position)).sqrMagnitude < 0.01f;
                    if (atRest && TryFindExitPortalTile(snake, index, out var exitTile)) exitSideCell = exitTile;
                }

                // While it slides into / out of a pocket the body is drawn through the light (fading towards the gate
                // plane); once it rests inside the pocket it is not drawn at all.
                if (!exitSideCell.HasValue && inPocket && (customPositions == null || !HasPortalFor(position)))
                {
                    // The body is inside the teleporter's hidden pocket: it is not drawn until it comes out.
                    snakeSegments[snake.Count - 1 - index].SetActive(false);
                    continue;
                }

                var localPos = exitSideCell.HasValue
                    ? GetCellLocalPosition(exitSideCell.Value)
                    : customPositions != null && index < customPositions.Length
                        ? customPositions[index]
                        : GetCellLocalPosition(position);

                Sprite sprite;
                float rotation;
                var scale = Vector3.one;
                var size = baseCellSize;
                // Neighbouring cells are separate rotated quads, so their anti-aliased edges leave a faint hairline.
                // Overlap them by about 2% so there is no gap to show through.
                var seamOverlap = index == 0 ? Vector3.one : new Vector3(1.02f, 1f, 1f);

                var band = snake.Count - 1 - index + bodyParity + (sweeping ? 1 : 0);
                var bandPhase = sweeping ? Mathf.Clamp(tailPhase, 0, 7) : PhaseForSegment(index);

                if (index == 0)
                {
                    sprite = legacySnakeSkin.Head;
                    // The whole snake is one rigid ribbon: crawling back leaves the back down-side-up, so the
                    // head rotates (upside down when it heads west) instead of being mirrored.
                    rotation = RotationForDirection(position, ResolveVisualNeighbor(position, snake[Mathf.Min(1, snake.Count - 1)]), true);

                    size = new Vector2(
                        size.x * legacySnakeSkin.HeadWidthInCells,
                        size.y * legacySnakeSkin.HeadHeightInCells);

                    scale *= headScaleMultiplier;
                }
                else if (exitSideCell.HasValue)
                {
                    // Coming out of the exit portal: a straight piece pointing from the portal tile to the segment ahead.
                    sprite = index == snake.Count - 1
                        ? legacySnakeSkin.TailAt(0, tailBand)
                        : legacySnakeSkin.BodyAt(0, band);
                    rotation = RotationForDirection(exitSideCell.Value, snake[index - 1], false);
                }
                else if (shapeCells != null && index < shapeCells.Length && snake.Count >= 2)
                {
                    // Being pulled into the exit: shape and rotation come from the path cell this segment is passing.
                    var shape = Mathf.Clamp(shapeCells[index], 0, snake.Count - 1);
                    var isLast = index == snake.Count - 1;
                    if (shape == 0)
                    {
                        // On / past the exit cell: straight along the direction the snake enters the exit.
                        rotation = RotationForDirection(snake[1], snake[0], false);
                        sprite = isLast
                            ? legacySnakeSkin.TailAt(0, tailBand)
                            : legacySnakeSkin.BodyAt(0, band);
                    }
                    else
                    {
                        var shapePos = snake[shape];
                        var previous = ResolveVisualNeighbor(shapePos, snake[shape - 1]);
                        if (isLast)
                        {
                            sprite = legacySnakeSkin.TailAt(0, tailBand);
                            rotation = RotationForDirection(shapePos, previous, false);
                        }
                        else if (shape == snake.Count - 1)
                        {
                            // Passing the original tail cell: nothing behind it, so it is a plain straight piece.
                            sprite = legacySnakeSkin.BodyAt(0, band);
                            rotation = RotationForDirection(shapePos, previous, false);
                        }
                        else
                        {
                            var next = ResolveVisualNeighbor(shapePos, snake[shape + 1]);
                            if (previous.X == next.X || previous.Y == next.Y)
                            {
                                sprite = legacySnakeSkin.BodyAt(0, band);
                                rotation = RotationForDirection(shapePos, previous, false);
                            }
                            else
                            {
                                var bellyInside = IsBellyInsideBend(shapePos, previous, next);
                                rotation = CornerRotation(shapePos, previous, next);
                                sprite = bellyInside
                                    ? legacySnakeSkin.CornerAt(0, band)
                                    : legacySnakeSkin.CornerOutsideAt(0, band);
                                seamOverlap = Vector3.one; // corner tiles are not stretched: same size as straight pieces
                            }
                        }
                    }
                }
                else if (index == snake.Count - 1 && !ghostTail.HasValue)
                {
                    // Tail phases are retraction frames (the cap slides away from the cell edge), so a resting tail
                    // must use the full-cap phase 0. Index based phases left the tail cell partly empty.
                    sprite = legacySnakeSkin.TailAt(0, tailBand);
                    rotation = RotationForDirection(position, ResolveVisualNeighbor(position, snake[index - 1]), false);
                }
                else
                {
                    var previous = ResolveVisualNeighbor(position, snake[index - 1]);
                    var next = ResolveVisualNeighbor(position, index + 1 < snake.Count ? snake[index + 1] : ghostTail.Value);
                    if (previous.X == next.X || previous.Y == next.Y)
                    {
                        sprite = legacySnakeSkin.BodyAt(bandPhase, band);
                        // Straight runs rotate with the travel direction (tail -> head); the belly is always
                        // on the right-hand side of that direction, so there is never a twist at a bend.
                        rotation = RotationForDirection(position, previous, false);
                    }
                    else
                    {
                        // Belly inside the bend uses the base corner art, belly outside uses the mirrored family.
                        var bellyInside = IsBellyInsideBend(position, previous, next);
                        rotation = CornerRotation(position, previous, next);
                        // The corner sweep frames always start at the tile's "source" arm (the bottom arm at 0 deg).
                        // When the tail side is the other arm the sweep would run head -> tail, so play the rest
                        // family backwards instead: same colours at both ends, boundary moving the right way.
                        var cornerBand = band;
                        var cornerPhase = bandPhase;
                        if (sweeping && !TailIsCornerSourceArm(rotation, position, next))
                        {
                            cornerBand = band - 1;
                            cornerPhase = 7 - bandPhase;
                        }

                        sprite = bellyInside
                            ? legacySnakeSkin.CornerAt(cornerPhase, cornerBand)
                            : legacySnakeSkin.CornerOutsideAt(cornerPhase, cornerBand);
                        seamOverlap = Vector3.one; // corner tiles are not stretched: same size as straight pieces
                    }
                }

                scale = Vector3.Scale(scale, seamOverlap);

                if (bodySquash.HasValue)
                {
                    scale = Vector3.Scale(scale, bodySquash.Value);
                }

                var childIndex = snake.Count - 1 - index;
                var segmentObj = snakeSegments[childIndex];
                var parent = exitMaskedSegments != null && index <= lastMaskedSegment ? exitMaskedSegments : snakeOverlay;
                if (segmentObj.transform.parent != parent) segmentObj.transform.SetParent(parent, false);
                segmentObj.transform.SetAsLastSibling();

                var rect = (RectTransform)segmentObj.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.localPosition = localPos;
                rect.sizeDelta = size;
                rect.localRotation = Quaternion.Euler(0f, 0f, rotation);
                rect.localScale = scale;

                var image = segmentObj.GetComponent<Image>();
                var spineChild = segmentObj.transform.Find("SpineHead");
                var neckChild = segmentObj.transform.Find("SpineNeck");

                if (index == 0 && legacySnakeSkin != null && legacySnakeSkin.UseSpineHead)
                {
                    // 1. Neck Underlay setup (ADR-007): bridges round Spine head to flat body segment
                    var neckSprite = legacySnakeSkin.Neck;
                    if (neckSprite != null)
                    {
                        if (neckChild == null)
                        {
                            var neckGo = new GameObject("SpineNeck", typeof(RectTransform), typeof(Image));
                            neckGo.transform.SetParent(segmentObj.transform, false);
                            neckChild = neckGo.transform;
                            var neckImg = neckGo.GetComponent<Image>();
                            neckImg.raycastTarget = false;
                        }

                        neckChild.SetSiblingIndex(0);
                        neckChild.gameObject.SetActive(true);

                        var neckImgComp = neckChild.GetComponent<Image>();
                        if (neckImgComp != null)
                        {
                            neckImgComp.sprite = neckSprite;
                            neckImgComp.color = Color.white;
                            neckImgComp.preserveAspect = false;
                            neckImgComp.raycastTarget = false;
                        }

                        var neckRect = (RectTransform)neckChild;
                        neckRect.anchorMin = neckRect.anchorMax = neckRect.pivot = new Vector2(0f, 0.5f);
                        neckRect.localPosition = new Vector3(-size.x * 0.5f, 0f, 0f);
                        var neckAspect = neckSprite.rect.height > 0f ? (neckSprite.rect.width / neckSprite.rect.height) : (146f / 256f);
                        neckRect.sizeDelta = new Vector2(size.x * neckAspect, size.y);
                        neckRect.localScale = Vector3.one;
                        neckRect.localRotation = Quaternion.identity;
                    }
                    else if (neckChild != null)
                    {
                        neckChild.gameObject.SetActive(false);
                    }

                    // 2. Spine Head setup
                    if (spineChild == null)
                    {
                        var spineGo = new GameObject("SpineHead", typeof(RectTransform));
                        spineGo.transform.SetParent(segmentObj.transform, false);
                        spineChild = spineGo.transform;
                    }

                    spineChild.SetSiblingIndex(1);

                    // Exactly one cell tall, bottom on the cell's lower edge: lines up with the body's outline.
                    SnakeSpineHead.PlaceInSegment((RectTransform)spineChild, size, baseCellSize.x);

                    var spineHead = spineChild.GetComponent<SnakeSpineHead>();
                    if (spineHead == null)
                    {
                        spineHead = spineChild.gameObject.AddComponent<SnakeSpineHead>();
                    }

                    if (!spineHead.IsInitialized || spineHead.CurrentSkinName != legacySnakeSkin.SpineSkinName)
                    {
                        spineHead.Initialize(legacySnakeSkin.SkeletonDataAsset, legacySnakeSkin.SpineSkinName);
                    }

                    if (spineHead.IsInitialized)
                    {
                        spineChild.gameObject.SetActive(true);
                        if (image != null) image.enabled = false;

                        if (headIntroPending)
                        {
                            // Level start / restart: the head pops in (V1 "start") and then settles and blinks.
                            headIntroPending = false;
                            spineHead.PlayStart();
                        }

                        spineHead.UpdateAppleProximity(
                            session != null && IsAdjacentToApple(session.CurrentState, position));
                    }
                    else
                    {
                        // Fallback to Sprite head if Spine is not ready or failed to initialize
                        if (neckChild != null) neckChild.gameObject.SetActive(false);
                        spineChild.gameObject.SetActive(false);
                        if (image != null)
                        {
                            image.enabled = true;
                            image.sprite = sprite;
                            image.color = Color.white;
                            image.preserveAspect = false;
                            image.raycastTarget = false;
                        }
                    }
                }
                else
                {
                    if (neckChild != null)
                    {
                        neckChild.gameObject.SetActive(false);
                    }

                    if (spineChild != null)
                    {
                        spineChild.gameObject.SetActive(false);
                    }

                    if (image != null)
                    {
                        image.enabled = true;
                        image.sprite = sprite;
                        image.color = Color.white;
                        image.preserveAspect = false;
                        image.raycastTarget = false;
                    }
                }

                ApplyPortalClip(segmentObj, image, spineChild, localPos, size);

                if (cellLabels.TryGetValue(position, out var label))
                {
                    label.text = string.Empty;
                }
            }
        }

        private SnakeSpineHead GetActiveSpineHead()
        {
            if (session == null || session.CurrentState == null) return null;
            var snake = session.CurrentState.Snake;
            if (snake == null || snake.Count == 0) return null;
            var headIndex = snake.Count - 1;
            if (headIndex >= 0 && headIndex < snakeSegments.Count && snakeSegments[headIndex] != null)
            {
                return snakeSegments[headIndex].GetComponentInChildren<SnakeSpineHead>();
            }
            return null;
        }

        private static bool IsSlidePlatformPosition(PuzzleState state, GridPos position)
        {
            if (state == null || state.SlidePlatforms == null) return false;
            for (var i = 0; i < state.SlidePlatforms.Count; i++)
            {
                if (state.SlidePlatforms[i].Current == position) return true;
            }
            return false;
        }

        private static bool IsAdjacentToApple(PuzzleState state, GridPos headPos)
        {
            if (state == null) return false;
            var dirs = new[] { new GridPos(1, 0), new GridPos(-1, 0), new GridPos(0, 1), new GridPos(0, -1) };
            for (var i = 0; i < dirs.Length; i++)
            {
                var neighbor = new GridPos(headPos.X + dirs[i].X, headPos.Y + dirs[i].Y);
                if (state.Size.Contains(neighbor))
                {
                    var val = state.CellAt(neighbor);
                    if (val == '2' || val == '8') return true;
                }
            }
            return false;
        }

        private void PaintSnake(PuzzleState state)
        {
            RenderSnakeInterpolated(state.Snake, null);
        }

        // While the snake slides forward, the cell the tail is leaving is drawn by this extra object: the tail
        // cap retracts across it using the eight tail phases, which are exactly those retraction frames.
        private GameObject tailGhost;

        private void UpdateTailGhost(IReadOnlyList<GridPos> snake, GridPos? ghost, int phase, Vector2 cellSize, int band)
        {
            if (!ghost.HasValue)
            {
                if (tailGhost != null && tailGhost.activeSelf) tailGhost.SetActive(false);
                return;
            }

            if (tailGhost == null)
            {
                tailGhost = new GameObject("Snake_TailGhost", typeof(RectTransform), typeof(Image));
                tailGhost.transform.SetParent(snakeOverlay, false);
                var ghostImage = tailGhost.GetComponent<Image>();
                ghostImage.raycastTarget = false;
                ghostImage.color = Color.white;
            }

            var cell = ghost.Value;
            var rect = (RectTransform)tailGhost.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localPosition = GetCellLocalPosition(cell);
            rect.sizeDelta = cellSize;
            rect.localScale = new Vector3(1.02f, 1f, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f,
                RotationForDirection(cell, ResolveVisualNeighbor(cell, snake[snake.Count - 1]), false));
            tailGhost.GetComponent<Image>().sprite = legacySnakeSkin.TailAt(Mathf.Clamp(phase, 0, 7), band);
            tailGhost.SetActive(true);
            rect.SetAsFirstSibling();
        }

        // True when the slide is a plain step: the body follows the head cell by cell with no teleport.
        private static bool IsSmoothSlide(IReadOnlyList<GridPos> start, IReadOnlyList<GridPos> slide)
        {
            if (start.Count < 2 || slide.Count < start.Count || slide.Count > start.Count + 1) return false;
            if (start[0].ManhattanDistance(slide[0]) != 1) return false;
            for (var i = 1; i < slide.Count && i - 1 < start.Count; i++)
            {
                if (slide[i] != start[i - 1]) return false;
            }

            return true;
        }

        private static int PhaseForSegment(int segmentIndex)
        {
            // The phased art is a set of animation frames, not a per-segment pattern: each phase puts a lighter
            // bar at a different place in the tile. Using a different phase per segment printed a visible bar
            // (a "border") at every segment. A resting snake uses the neutral phase 0 everywhere.
            return 0;
        }

        private static float RotationForDirection(GridPos position, GridPos neighbor, bool faceAwayFromNeighbor)
        {
            var x = faceAwayFromNeighbor ? position.X - neighbor.X : neighbor.X - position.X;
            var y = faceAwayFromNeighbor ? position.Y - neighbor.Y : neighbor.Y - position.Y;
            if (x > 0) return 0f;
            if (y > 0) return 90f;
            if (x < 0) return 180f;
            return -90f;
        }

        // The belly stays on the right-hand side of the tail -> head travel, so it is inside the bend on right turns.
        private static bool IsBellyInsideBend(GridPos position, GridPos previous, GridPos next)
        {
            // Travel goes tail -> head: in = next -> position, out = position -> previous.
            var inX = position.X - next.X;
            var inY = position.Y - next.Y;
            var outX = previous.X - position.X;
            var outY = previous.Y - position.Y;
            var cross = inX * outY - inY * outX; // > 0 : left turn, < 0 : right turn
            return cross < 0;
        }

        // The cell of the teleporter a segment is coming out of: it slides from the gate plane to its exit cell.
        private Vector3 PortalMouthPosition(PuzzleState state, GridPos exitCell, Vector3 fallback)
        {
            var offsets = new[] { new GridPos(1, 0), new GridPos(-1, 0), new GridPos(0, 1), new GridPos(0, -1) };
            for (var index = 0; index < offsets.Length; index++)
            {
                var candidate = exitCell + offsets[index];
                if ("cdefCDEF".IndexOf(state.CellAt(candidate)) < 0) continue;
                var mouth = GetCellLocalPosition(candidate);
                // Start fully behind the gate plane (plane = 0.25 cell towards the pocket, plus half a segment), so the
                // segment is revealed progressively as it slides out of the disc.
                if (portalDirs.TryGetValue(candidate, out var dir))
                {
                    mouth += new Vector3(dir.X, dir.Y, 0f) * (0.75f * GetCellSize());
                }
                return mouth;
            }

            return fallback;
        }

        private readonly PortalFadeZones fadeZones = new PortalFadeZones();
        private RectTransform exitMaskedSegments;
        private int lastMaskedSegment;

        private void BeginExitMask(GridPos cell, GridPos direction)
        {
            if (exitMaskedSegments != null || snakeOverlay == null) return;
            var size = GetCellSize();
            var node = new GameObject("Exit aperture", typeof(RectTransform), typeof(Image), typeof(Mask));
            var aperture = (RectTransform)node.transform;
            aperture.SetParent(snakeOverlay, false);
            aperture.sizeDelta = Vector2.one * (4f * size);
            // WinPortal's MaskRight pivot is (0.004, -0.043) cells from the portal origin.
            var portalCenter = itemVisuals.TryGetValue(cell, out var disc) && disc != null
                ? snakeOverlay.InverseTransformPoint(disc.position)
                : GetCellLocalPosition(cell);
            aperture.localPosition = portalCenter + new Vector3(0.004f, -0.043f) * size;
            aperture.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.Y, direction.X) * Mathf.Rad2Deg);
            var image = node.GetComponent<Image>();
            image.raycastTarget = false;
            image.sprite = itemSkin != null ? itemSkin.ExitVisibleArea : null;
            if (image.sprite == null)
            {
                // Older skins can still use a straight stencil ending at the far lip.
                aperture.localPosition -= new Vector3(direction.X, direction.Y) * (1.55f * size);
            }
            node.GetComponent<Mask>().showMaskGraphic = false;
            exitMaskedSegments = (RectTransform)new GameObject("Snake pieces", typeof(RectTransform)).transform;
            exitMaskedSegments.SetParent(aperture, false);
            exitMaskedSegments.SetPositionAndRotation(snakeOverlay.position, snakeOverlay.rotation);
            lastMaskedSegment = 0;
        }

        private void EndExitMask()
        {
            if (exitMaskedSegments == null) return;
            var aperture = exitMaskedSegments.parent.gameObject;
            while (exitMaskedSegments.childCount > 0)
                exitMaskedSegments.GetChild(0).SetParent(snakeOverlay, false);
            exitMaskedSegments = null;
            aperture.SetActive(false);
            Destroy(aperture);
        }

        // Fades a segment out inside the teleporter's light-filled pocket cell (V1's portal mask, but as a gradient): the
        // body is fully opaque up to the gate plane and fades to transparent by the centre of the pocket, so the snake
        // looks like it is being sucked into the light.
        private void ApplyPortalClip(
            GameObject segmentObj,
            Image image,
            Transform spineChild,
            Vector3 localPos,
            Vector2 size)
        {
            var mask = segmentObj.GetComponent<RectMask2D>();
            if (image != null && image.type != Image.Type.Simple) image.type = Image.Type.Simple;
            if (mask != null) mask.enabled = false;

            fadeZones.Clear();
            fadeZones.Space = snakeOverlay;
            fadeZones.Length = size.x * 0.75f; // plane -> centre of the pocket cell
            if (portalDirs.Count > 0 && size.x > 0f)
            {
                foreach (var pair in portalDirs)
                {
                    var center = (Vector2)GetCellLocalPosition(pair.Key);
                    var axis = new Vector2(pair.Value.X, pair.Value.Y);
                    var perpendicular = new Vector2(-axis.y, axis.x);
                    var offset = (Vector2)localPos - center;
                    if (Mathf.Abs(Vector2.Dot(offset, perpendicular)) > size.y * 0.45f) continue;
                    var plane = center + axis * (0.25f * size.x);
                    // Only the mouth cell, the tile and the pocket: a snake lying past the pocket wall stays visible.
                    var along = Vector2.Dot(offset, axis);
                    if (along < -1.5f * size.x || along > 1.25f * size.x) continue;
                    fadeZones.Add(plane, axis);
                }
            }

            ApplyFadeToImage(image, fadeZones);
            var neck = segmentObj.transform.Find("SpineNeck");
            if (neck != null) ApplyFadeToImage(neck.GetComponent<Image>(), fadeZones);
            if (spineChild != null)
            {
                var spineFade = spineChild.GetComponent<PortalFadeSpine>();
                if (spineFade == null && fadeZones.Active) spineFade = spineChild.gameObject.AddComponent<PortalFadeSpine>();
                if (spineFade != null) spineFade.SetZones(fadeZones);
            }
        }

        private static void ApplyFadeToImage(Image target, PortalFadeZones zones)
        {
            if (target == null) return;
            var effect = target.GetComponent<PortalFadeImage>();
            if (effect == null)
            {
                if (!zones.Active) return;
                effect = target.gameObject.AddComponent<PortalFadeImage>();
            }

            effect.SetZones(zones);
        }

        private bool HasPortalFor(GridPos pocket)
        {
            foreach (var dir in new[] { new GridPos(1, 0), new GridPos(-1, 0), new GridPos(0, 1), new GridPos(0, -1) })
            {
                if (portalDirs.TryGetValue(pocket + new GridPos(-dir.X, -dir.Y), out var pocketDir) && pocketDir == dir) return true;
            }

            return false;
        }

        // The teleporter tile a pocket segment comes out of: the portal tile next to the segment ahead of it (towards the
        // head), other than the entry tile right behind it.
        private bool TryFindExitPortalTile(IReadOnlyList<GridPos> snake, int index, out GridPos tile)
        {
            tile = default;
            var state = session != null ? session.CurrentState : null;
            if (state == null || index <= 0) return false;
            var ahead = snake[index - 1];
            GridPos? entry = index + 1 < snake.Count ? snake[index + 1] : (GridPos?)null;
            foreach (var offset in new[] { new GridPos(1, 0), new GridPos(-1, 0), new GridPos(0, 1), new GridPos(0, -1) })
            {
                var candidate = ahead + offset;
                if ("cdefCDEF".IndexOf(state.CellAt(candidate)) < 0) continue;
                if (entry.HasValue && candidate == entry.Value) continue;
                tile = candidate;
                return true;
            }

            return false;
        }

        private bool IsInsidePortalPocket(GridPos position)
        {
            var state = session != null ? session.CurrentState : null;
            if (state == null) return false;
            var value = state.CellAt(position);
            return value == '1' || value == '7' || value == 'p' || value == 'B';
        }

        // A neighbouring body segment can be on the far side of a teleporter. Its real cell is not adjacent, so
        // orient this segment as if the body continued straight out of the portal tile next to it.
        private GridPos ResolveVisualNeighbor(GridPos position, GridPos neighbor)
        {
            if (position.ManhattanDistance(neighbor) == 1) return neighbor;
            var state = session != null ? session.CurrentState : null;
            if (state == null) return neighbor;
            var offsets = new[] { new GridPos(1, 0), new GridPos(-1, 0), new GridPos(0, 1), new GridPos(0, -1) };
            for (var index = 0; index < offsets.Length; index++)
            {
                var candidate = position + offsets[index];
                if ("cdefCDEF".IndexOf(state.CellAt(candidate)) >= 0) return candidate;
            }

            return neighbor;
        }

        private static float CornerRotation(GridPos position, GridPos previous, GridPos next)
        {
            var previousX = previous.X - position.X;
            var previousY = previous.Y - position.Y;
            var nextX = next.X - position.X;
            var nextY = next.Y - position.Y;
            if (HasDirections(previousX, previousY, nextX, nextY, 1, 0, 0, -1)) return 0f;
            if (HasDirections(previousX, previousY, nextX, nextY, 0, 1, 1, 0)) return 90f;
            if (HasDirections(previousX, previousY, nextX, nextY, -1, 0, 0, 1)) return 180f;
            return -90f;
        }

        // Source arm of the corner art at each rotation (rotation 0 connects Right + Down, art starts at Down).
        private static bool TailIsCornerSourceArm(float rotation, GridPos position, GridPos tailSide)
        {
            var dx = tailSide.X - position.X;
            var dy = tailSide.Y - position.Y;
            if (Mathf.Approximately(rotation, 0f)) return dx == 0 && dy == -1;
            if (Mathf.Approximately(rotation, 90f)) return dx == 1 && dy == 0;
            if (Mathf.Approximately(rotation, 180f)) return dx == 0 && dy == 1;
            return dx == -1 && dy == 0;
        }

        private static bool HasDirections(
            int ax, int ay, int bx, int by,
            int expectedAx, int expectedAy, int expectedBx, int expectedBy)
        {
            return ax == expectedAx && ay == expectedAy && bx == expectedBx && by == expectedBy ||
                   ax == expectedBx && ay == expectedBy && bx == expectedAx && by == expectedAy;
        }

        private void BindButton(string objectName, UnityEngine.Events.UnityAction action)
        {
            UiLookup.Find<Button>(transform, objectName).onClick.AddListener(action);
        }

        private void BindQuickSetting(
            string objectName,
            System.Func<bool> read,
            UnityEngine.Events.UnityAction<bool> onChanged,
            bool optional = false)
        {
            var toggle = optional
                ? UiLookup.FindOptional<Toggle>(transform, objectName)
                : UiLookup.Find<Toggle>(transform, objectName);
            if (toggle == null) return;
            toggle.SetIsOnWithoutNotify(read());
            toggle.onValueChanged.AddListener(onChanged);
            quickSettingToggles.Add((toggle, read));
        }

        private void ReadSwipe()
        {
            if (Input.GetMouseButtonDown(0) && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                pointerDown = Input.mousePosition;
                pointerTracking = true;
            }

            if (!pointerTracking || !Input.GetMouseButtonUp(0)) return;
            pointerTracking = false;
            var delta = (Vector2)Input.mousePosition - pointerDown;
            if (delta.magnitude < 55f) return;
            TryMove(Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                ? delta.x > 0 ? Direction.Right : Direction.Left
                : delta.y > 0 ? Direction.Up : Direction.Down);
        }

        private Direction? heldDirection;
        private float nextHoldRepeat;
        private const float HoldRepeatDelay = 0.2f; // a short press still moves exactly one step

        private static bool TryReadHeldDirection(out Direction direction)
        {
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) { direction = Direction.Up; return true; }
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) { direction = Direction.Down; return true; }
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) { direction = Direction.Left; return true; }
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) { direction = Direction.Right; return true; }
            direction = default;
            return false;
        }

        private static bool TryReadKeyboardDirection(out Direction direction)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) { direction = Direction.Up; return true; }
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) { direction = Direction.Down; return true; }
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) { direction = Direction.Left; return true; }
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) { direction = Direction.Right; return true; }
            direction = default;
            return false;
        }
    }
}
