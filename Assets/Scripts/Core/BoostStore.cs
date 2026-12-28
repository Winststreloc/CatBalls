using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace SatisfyRings.Core
{
    public enum BoostStoreStatus
    {
        Connecting,
        Unavailable,
        /// <summary>The store answered, but sells none of the packs, for example before Apple's Paid Apps agreement is active.</summary>
        NoProducts,
        Ready,
        Buying,
        WaitingForApproval,
        PurchaseFailed,
        Purchased
    }

    /// <summary>
    /// Talks to the App Store / Google Play through Unity IAP. A purchase is confirmed to the store only
    /// after the boosts are saved on the device; until then the store delivers it again on the next launch.
    /// </summary>
    public class BoostStore : MonoBehaviour
    {
        private GameManager _gm;
        private StoreController _controller;
        private bool _connecting;
        private bool _productsLoaded;

        public BoostStoreStatus Status { get; private set; } = BoostStoreStatus.Connecting;
        public event Action OnChanged;

        public void Bind(GameManager gm)
        {
            _gm = gm;
            _controller = UnityIAPServices.StoreController();
            _controller.OnStoreDisconnected += HandleDisconnected;
            _controller.OnProductsFetched += HandleProductsFetched;
            _controller.OnProductsFetchFailed += HandleProductsFetchFailed;
            _controller.OnPurchasePending += HandlePurchasePending;
            _controller.OnPurchaseConfirmed += HandlePurchaseConfirmed;
            _controller.OnPurchaseFailed += HandlePurchaseFailed;
            _controller.OnPurchaseDeferred += HandlePurchaseDeferred;
            Connect();
        }

        private void OnDestroy()
        {
            if (_controller == null) return;
            _controller.OnStoreDisconnected -= HandleDisconnected;
            _controller.OnProductsFetched -= HandleProductsFetched;
            _controller.OnProductsFetchFailed -= HandleProductsFetchFailed;
            _controller.OnPurchasePending -= HandlePurchasePending;
            _controller.OnPurchaseConfirmed -= HandlePurchaseConfirmed;
            _controller.OnPurchaseFailed -= HandlePurchaseFailed;
            _controller.OnPurchaseDeferred -= HandlePurchaseDeferred;
        }

        /// <summary>Called when the shop opens: clears the last result and reconnects after an offline start.</summary>
        public void Refresh()
        {
            if (!_productsLoaded || Status == BoostStoreStatus.Unavailable) Connect();
            else if (Status != BoostStoreStatus.Connecting && Status != BoostStoreStatus.Buying)
                SetStatus(BoostStoreStatus.Ready);
        }

        /// <summary>Localized price from the store, or null while the product cannot be bought.</summary>
        public string PriceOf(string productId)
        {
            var product = _controller?.GetProductById(productId);
            return product != null && product.availableToPurchase ? product.metadata.localizedPriceString : null;
        }

        public bool CanBuy(string productId) =>
            Status != BoostStoreStatus.Connecting && Status != BoostStoreStatus.Unavailable
            && Status != BoostStoreStatus.NoProducts && Status != BoostStoreStatus.Buying && PriceOf(productId) != null;

        public void Buy(string productId)
        {
            if (!CanBuy(productId)) return;
            SetStatus(BoostStoreStatus.Buying);
            _controller.PurchaseProduct(productId);
        }

        private async void Connect()
        {
            if (_connecting) return;
            _connecting = true;
            SetStatus(BoostStoreStatus.Connecting);
            try
            {
                await _controller.Connect();
                if (this == null) return;
                var products = new List<ProductDefinition>();
                foreach (var pack in BoostCatalog.Packs)
                    products.Add(new ProductDefinition(pack.ProductId, ProductType.Consumable));
                _controller.FetchProducts(products);
            }
            catch (Exception e)
            {
                TelemetryService.LogException("BoostStore.Connect", e);
                if (this != null) SetStatus(BoostStoreStatus.Unavailable);
            }
            finally
            {
                _connecting = false;
            }
        }

        private void HandleDisconnected(StoreConnectionFailureDescription failure)
        {
            TelemetryService.TrackEvent("store_disconnected", failure.message);
            SetStatus(BoostStoreStatus.Unavailable);
        }

        private void HandleProductsFetched(List<Product> products)
        {
            _productsLoaded = true;
            if (Status != BoostStoreStatus.Buying) SetStatus(BoostStoreStatus.Ready);
            // Brings back orders that were paid but not confirmed, for example after a crash.
            _controller.FetchPurchases();
        }

        private void HandleProductsFetchFailed(ProductFetchFailed failure)
        {
            TelemetryService.TrackEvent("store_products_failed", failure.FailureReason);
            if (Status != BoostStoreStatus.Connecting) return;
            SetStatus(Application.internetReachability == NetworkReachability.NotReachable
                ? BoostStoreStatus.Unavailable
                : BoostStoreStatus.NoProducts);
        }

        private void HandlePurchasePending(PendingOrder order)
        {
            if (!_gm.DeliverPurchase(order.Info.TransactionID, ReadPacks(order)))
            {
                // Left unconfirmed on purpose, so the store delivers it again.
                SetStatus(BoostStoreStatus.PurchaseFailed);
                return;
            }
            _controller.ConfirmPurchase(order);
            SetStatus(BoostStoreStatus.Purchased);
        }

        private static List<(string productId, int quantity)> ReadPacks(Order order)
        {
            var packs = new List<(string, int)>();
            foreach (var item in order.CartOrdered.Items())
                packs.Add((item.Product.definition.id, item.Quantity));
            return packs;
        }

        private static void HandlePurchaseConfirmed(Order order)
        {
            // The boosts are already saved. An unconfirmed order comes back later and is not added twice.
            if (order is FailedOrder failed)
                TelemetryService.TrackEvent("purchase_confirm_failed", failed.FailureReason.ToString());
        }

        private void HandlePurchaseFailed(FailedOrder order)
        {
            TelemetryService.TrackEvent("purchase_failed", order.FailureReason.ToString());
            SetStatus(order.FailureReason == PurchaseFailureReason.UserCancelled
                ? BoostStoreStatus.Ready
                : BoostStoreStatus.PurchaseFailed);
        }

        private void HandlePurchaseDeferred(DeferredOrder order) => SetStatus(BoostStoreStatus.WaitingForApproval);

        private void SetStatus(BoostStoreStatus status)
        {
            Status = status;
            OnChanged?.Invoke();
        }
    }
}
