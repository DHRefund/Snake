using System;
using SnakeApple.Infrastructure.Analytics;
using SnakeApple.Infrastructure.Save;

namespace SnakeApple.Presentation.Store
{
    public interface IRemoveAdsBackend
    {
        bool IsReady { get; }      // the store answered and the product exists
        string PriceLabel { get; } // localized, from the store
        void Buy();
    }

    // The "remove ads" purchase as the UI sees it. The billing SDK lives in Runtime/Integrations/Purchasing.
    public static class RemoveAdsStore
    {
        // Create a one-time (non-consumable) product with this id in Play Console.
        public const string ProductId = "remove_ads";

        public static IRemoveAdsBackend Backend { get; set; }

        public static bool CanBuy => !Entitlements.AdsRemoved && Backend != null && Backend.IsReady;

        public static void Buy()
        {
            if (CanBuy) Backend.Buy();
        }

        // Called by the backend for a new purchase and again when an old one is restored.
        public static void Grant()
        {
            if (Entitlements.AdsRemoved) return;
            Entitlements.GrantAdsRemoved();
            GameAnalytics.Event("remove_ads_granted");
        }
    }
}
