using System.Collections.Generic;
using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.Ads;
using SnakeApple.Presentation.Cosmetics;
using SnakeApple.Presentation.Navigation;
using SnakeApple.Presentation.Snake;
using SnakeApple.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    // Shop for the three cosmetic categories (snake skins, block themes, backdrops) plus the rewarded-ad coin offer.
    public sealed class CosmeticsScreenController : MonoBehaviour
    {
        private enum Tab
        {
            Snakes,
            Blocks,
            Backdrops
        }

        private struct Item
        {
            public int Index;
            public string Id; // snake skins only: the id the save stores
            public string Name;
            public Sprite Preview;
            public int Price;
        }

        private const int SlotCount = 15; // cells Skin_00..Skin_14 in a scrolling grid
        private readonly List<Item> items = new List<Item>();
        private Text coinText;
        private Text statusText;
        private Button watchAdButton;
        private Button tabSnakes;
        private Button tabBlocks;
        private Button tabBackdrops;
        private ScreenNavigator navigator;
        private SnakeSkinCatalog snakeCatalog;
        private ThemeCatalog themeCatalog;
        private RewardedAdController rewardedAd;
        private Tab tab = Tab.Snakes;
        private bool adInProgress;

        private void Awake()
        {
            navigator = GetComponent<ScreenNavigator>();
            UiLookup.Find<Button>(transform, "BackButton").onClick.AddListener(() => navigator.Load(ScreenNames.Home));
            coinText = UiLookup.Find<Text>(transform, "CoinText");
            statusText = UiLookup.Find<Text>(transform, "ShopStatusText");
            snakeCatalog = SnakeSkinCatalog.Load();
            themeCatalog = ThemeCatalog.Load();
            if (snakeCatalog == null)
            {
                Debug.LogError("[Snake Apple V2] Snake skin catalog is missing. Run Snake Apple V2 > Build Snake Skin Library.");
            }

            if (themeCatalog == null)
            {
                Debug.LogError("[Snake Apple V2] Theme catalog is missing. Run Snake Apple V2 > Build Theme Catalog.");
            }

            tabSnakes = UiLookup.Find<Button>(transform, "TabSkins");
            tabBlocks = UiLookup.Find<Button>(transform, "TabBlocks");
            tabBackdrops = UiLookup.Find<Button>(transform, "TabBackgrounds");
            tabSnakes.onClick.AddListener(() => SwitchTab(Tab.Snakes));
            tabBlocks.onClick.AddListener(() => SwitchTab(Tab.Blocks));
            tabBackdrops.onClick.AddListener(() => SwitchTab(Tab.Backdrops));

            // "WATCH AD +50" is baked into the button art (same as the win popup), so its label stays hidden.
            watchAdButton = UiLookup.Find<Button>(transform, "WatchAdButton");
            var watchAdLabel = watchAdButton.GetComponentInChildren<Text>();
            if (watchAdLabel != null) watchAdLabel.enabled = false;
            // The scene still has the old "next ad in ..." label; there is no limit any more.
            var cooldown = UiLookup.FindOptional<Text>(transform, "WatchAdCooldownText");
            if (cooldown != null) cooldown.gameObject.SetActive(false);
            watchAdButton.onClick.AddListener(WatchAd);
            rewardedAd = GetComponent<RewardedAdController>();
            if (rewardedAd == null) rewardedAd = gameObject.AddComponent<RewardedAdController>();

            for (var slot = 0; slot < SlotCount; slot++)
            {
                var capturedSlot = slot;
                UiLookup.Find<Button>(transform, $"Skin_{slot:00}").onClick.AddListener(() => SelectOrBuy(capturedSlot));
            }

            Refresh();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) navigator.Load(ScreenNames.Home);
            RefreshAdButton();
        }

        private void SwitchTab(Tab next)
        {
            tab = next;
            statusText.text = next == Tab.Snakes ? "Choose a look for your worm."
                : next == Tab.Blocks ? "Pick the blocks your puzzles are built from."
                : "Pick the backdrop behind your puzzles.";
            Refresh();
        }

        private void WatchAd()
        {
            if (adInProgress) return;
            adInProgress = rewardedAd.TryShow(committed =>
            {
                adInProgress = false;
                statusText.text = committed
                    ? $"+{RewardLedger.RewardCoins} coins!"
                    : "No reward this time. Try again.";
                Refresh();
            });
            if (!adInProgress) statusText.text = "No ad is ready yet. Try again in a moment.";
        }

        private void RefreshAdButton()
        {
            watchAdButton.interactable = !adInProgress && rewardedAd.IsReady;
        }

        private void SelectOrBuy(int slot)
        {
            if (slot < 0 || slot >= items.Count) return;
            var item = items[slot];
            if (!IsUnlocked(item))
            {
                if (LocalProfileStore.Coins < item.Price)
                {
                    statusText.text = $"You need {item.Price - LocalProfileStore.Coins} more coins for {item.Name}.";
                    return;
                }

                LocalProfileStore.Coins -= item.Price;
                Unlock(item);
                statusText.text = $"{item.Name} unlocked!";
            }
            else
            {
                statusText.text = $"{item.Name} selected.";
            }

            Select(item);
            Refresh();
        }

        private bool IsUnlocked(Item item)
        {
            return tab == Tab.Snakes ? snakeCatalog != null && snakeCatalog.IsOwned(snakeCatalog.FindById(item.Id))
                : tab == Tab.Blocks ? LocalProfileStore.IsBlockThemeUnlocked(item.Index)
                : LocalProfileStore.IsBackgroundUnlocked(item.Index);
        }

        private void Unlock(Item item)
        {
            if (tab == Tab.Snakes) LocalProfileStore.UnlockSkin(item.Id);
            else if (tab == Tab.Blocks) LocalProfileStore.UnlockBlockTheme(item.Index);
            else LocalProfileStore.UnlockBackground(item.Index);
        }

        private void Select(Item item)
        {
            if (tab == Tab.Snakes) LocalProfileStore.SelectedSkinId = item.Id;
            else if (tab == Tab.Blocks) LocalProfileStore.SelectedBlockTheme = item.Index;
            else LocalProfileStore.SelectedBackground = item.Index;
        }

        // Index (in the current tab's catalog) of what the player is using now.
        private int SelectedIndex()
        {
            if (tab == Tab.Snakes)
            {
                if (snakeCatalog == null) return -1;
                // An unknown saved id shows the skin that is actually drawn: the default one.
                var index = snakeCatalog.IndexOf(LocalProfileStore.SelectedSkinId);
                return index >= 0 ? index : snakeCatalog.IndexOf(LocalProfileStore.DefaultSkinId);
            }

            return tab == Tab.Blocks ? LocalProfileStore.SelectedBlockTheme : LocalProfileStore.SelectedBackground;
        }

        private void CollectItems()
        {
            items.Clear();
            if (tab == Tab.Snakes && snakeCatalog != null)
            {
                for (var index = 0; index < snakeCatalog.Count; index++)
                {
                    var entry = snakeCatalog.Find(index);
                    if (entry == null || string.IsNullOrEmpty(entry.id)) continue;
                    items.Add(new Item { Index = index, Id = entry.id, Name = entry.displayName, Preview = entry.preview, Price = entry.price });
                }
            }
            else if (tab == Tab.Blocks && themeCatalog != null)
            {
                for (var index = 0; index < themeCatalog.BlockCount; index++)
                {
                    var entry = themeCatalog.FindBlock(index);
                    if (!entry.IsAvailable) continue; // art not authored yet
                    items.Add(new Item { Index = index, Name = entry.displayName, Preview = entry.preview, Price = entry.price });
                }
            }
            else if (tab == Tab.Backdrops && themeCatalog != null)
            {
                for (var index = 0; index < themeCatalog.BackgroundCount; index++)
                {
                    var entry = themeCatalog.FindBackground(index);
                    if (!entry.IsAvailable) continue;
                    items.Add(new Item { Index = index, Name = entry.displayName, Preview = entry.preview, Price = entry.price });
                }
            }
        }

        private void Refresh()
        {
            coinText.text = LocalProfileStore.Coins.ToString();
            RefreshTabs();
            CollectItems();
            var selected = SelectedIndex();
            for (var slot = 0; slot < SlotCount; slot++)
            {
                var button = UiLookup.Find<Button>(transform, $"Skin_{slot:00}");
                var has = slot < items.Count;
                button.gameObject.SetActive(has);
                if (!has) continue;

                var item = items[slot];
                var state = selected == item.Index ? SkinCellState.Selected
                    : IsUnlocked(item) ? SkinCellState.Owned
                    : SkinCellState.Locked;
                var view = button.GetComponent<SkinCellView>();
                if (view != null) view.Apply(item.Name, item.Preview, state, item.Price);
            }
        }

        private void RefreshTabs()
        {
            SetTabTint(tabSnakes, tab == Tab.Snakes);
            SetTabTint(tabBlocks, tab == Tab.Blocks);
            SetTabTint(tabBackdrops, tab == Tab.Backdrops);
        }

        private static void SetTabTint(Button button, bool selected)
        {
            var visual = button.GetComponent<TabVisual>();
            if (visual != null)
            {
                visual.Apply(selected, true);
                return;
            }

            var tint = selected ? Color.white : new Color(0.62f, 0.62f, 0.62f, 1f);
            var colors = button.colors;
            colors.normalColor = tint;
            colors.highlightedColor = Color.Lerp(tint, Color.white, 0.2f);
            colors.pressedColor = Color.Lerp(tint, Color.black, 0.15f);
            button.colors = colors;
            button.GetComponent<Image>().color = tint;
        }
    }
}
