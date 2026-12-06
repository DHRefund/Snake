using System;
using System.Collections.Generic;
using SnakeApple.Presentation.Store;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]

namespace SnakeApple.Integrations
{
    // Unity IAP 5 backend for the "remove ads" product. Connects at launch; owned purchases are fetched then, which
    // restores the unlock after a reinstall.
    [Preserve]
    internal sealed class UnityRemoveAdsBackend : IRemoveAdsBackend
    {
        private StoreController store;
        private Product product;

        public bool IsReady => product != null && product.availableToPurchase;

        public string PriceLabel => product != null ? product.metadata.localizedPriceString : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
#if UNITY_ANDROID || UNITY_IOS
            var backend = new UnityRemoveAdsBackend();
            RemoveAdsStore.Backend = backend;
            backend.Connect();
#endif
        }

        public void Buy()
        {
            if (IsReady) store.PurchaseProduct(product);
        }

        private async void Connect()
        {
            try
            {
                store = UnityIAPServices.StoreController();
                store.OnPurchasePending += OnPending;
                store.OnPurchaseFailed += order => Debug.LogWarning("[Store] Purchase failed.");
                store.OnPurchasesFetched += OnPurchases;
                store.OnPurchasesFetchFailed += failure => Debug.LogWarning("[Store] Could not fetch purchases.");
                store.OnProductsFetched += OnProducts;
                store.OnProductsFetchFailed += failure => Debug.LogWarning("[Store] Could not fetch products.");
                store.OnStoreDisconnected += failure => Debug.LogWarning("[Store] Disconnected.");
                await store.Connect();
                store.FetchProducts(new List<ProductDefinition>
                {
                    new ProductDefinition(RemoveAdsStore.ProductId, ProductType.NonConsumable)
                });
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Store] Unavailable: {exception.Message}");
            }
        }

        private void OnProducts(List<Product> products)
        {
            foreach (var candidate in products)
            {
                if (candidate.definition.id == RemoveAdsStore.ProductId) product = candidate;
            }

            store.FetchPurchases();
        }

        private void OnPurchases(Orders orders)
        {
            foreach (var order in orders.ConfirmedOrders)
            {
                if (Contains(order)) RemoveAdsStore.Grant();
            }
        }

        private void OnPending(PendingOrder order)
        {
            if (!Contains(order)) return;
            RemoveAdsStore.Grant();
            store.ConfirmPurchase(order); // unconfirmed purchases are refunded by Google after three days
        }

        private static bool Contains(Order order)
        {
            foreach (var item in order.CartOrdered.Items())
            {
                if (item.Product.definition.id == RemoveAdsStore.ProductId) return true;
            }

            return false;
        }
    }
}
