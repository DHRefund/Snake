using System;
using SnakeApple.Infrastructure.Save;
using SnakeApple.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeApple.Presentation.Screens
{
    // "Need a hint?" popup shown once the free hints are used up: watch a rewarded ad or pay coins.
    internal sealed class HintOfferPopup
    {
        private readonly GameObject overlay;
        private readonly Button adButton;
        private readonly Button coinButton;
        private readonly Button closeButton;
        private readonly Text adLabel;
        private readonly Text bodyText;

        public HintOfferPopup(Transform parent, Sprite card, Font font, Action watchAd, Action payCoins)
        {
            var root = RuntimeUi.Node(parent, "HintOverlay", Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            overlay = root.gameObject;
            overlay.AddComponent<Image>().color = new Color(0.02f, 0.08f, 0.1f, 0.78f);
            FullScreenDim.Attach(overlay);

            var panel = RuntimeUi.Node(root, "HintCard", new Vector2(0f, -20f), new Vector2(820f, 700f));
            RuntimeUi.Sliced(panel, card, Color.white);
            panel.gameObject.AddComponent<UiPopIn>();

            RuntimeUi.Label(panel, font, "HintTitle", "NEED A HINT?", 60, RuntimeUi.Cream, new Vector2(0f, 235f),
                new Vector2(700f, 90f), true);
            bodyText = RuntimeUi.Label(panel, font, "HintBody", string.Empty, 34, RuntimeUi.Ink, new Vector2(0f, 135f),
                new Vector2(660f, 90f), false);
            adButton = RuntimeUi.Button(panel, card, font, "HintAdButton", "WATCH AD", RuntimeUi.Green,
                new Vector2(0f, 15f), new Vector2(560f, 120f), out adLabel);
            coinButton = RuntimeUi.Button(panel, card, font, "HintCoinButton", $"USE {HintWallet.CoinPrice} COINS",
                RuntimeUi.Orange, new Vector2(0f, -125f), new Vector2(560f, 120f), out _);
            closeButton = RuntimeUi.Button(panel, card, font, "HintCloseButton", "NO THANKS", RuntimeUi.Red,
                new Vector2(0f, -260f), new Vector2(400f, 100f), out _);
            adButton.onClick.AddListener(() => watchAd());
            coinButton.onClick.AddListener(() => payCoins());
            closeButton.onClick.AddListener(Hide);
            overlay.SetActive(false);
        }

        public bool IsOpen => overlay.activeSelf;

        public void Show()
        {
            overlay.transform.SetAsLastSibling();
            overlay.SetActive(true);
        }

        public void Hide() => overlay.SetActive(false);

        public void Refresh(bool adReady, bool watching)
        {
            var coins = LocalProfileStore.Coins;
            bodyText.text = $"You have {coins} coins.";
            adLabel.text = watching ? "WATCHING..." : adReady ? "WATCH AD" : "AD LOADING...";
            adButton.interactable = adReady && !watching;
            coinButton.interactable = coins >= HintWallet.CoinPrice && !watching;
            closeButton.interactable = !watching;
        }
    }
}
