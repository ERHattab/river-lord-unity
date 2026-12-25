using System;
using UnityEngine;

#if UNITY_PURCHASING
using UnityEngine.Purchasing;
#endif

namespace RiverLord.Monetization
{
    /// <summary>
    /// Live Google Play Billing adapter. Compiles as a no-op shell until
    /// com.unity.purchasing is enabled and UNITY_PURCHASING is defined.
    /// </summary>
    public sealed class UnityIapAdapter : IIapProvider
#if UNITY_PURCHASING
        , IStoreListener
#endif
    {
        public bool IsReady { get; private set; }
        public string ProviderNameTr => "Google Play Billing";

        private Action<bool, string> _pendingPurchase;
        private string _pendingSku;

#if UNITY_PURCHASING
        private IStoreController _controller;
        private IExtensionProvider _extensions;
#endif

        public void Initialize(Action<bool, string> onDone)
        {
#if UNITY_PURCHASING
            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            for (int i = 0; i < IAPCatalog.Products.Length; i++)
            {
                var p = IAPCatalog.Products[i];
                var type = p.kind == IapProductKind.Consumable ? ProductType.Consumable : ProductType.NonConsumable;
                builder.AddProduct(p.sku, type);
            }
            UnityPurchasing.Initialize(this, builder);
            _initDone = onDone;
#else
            IsReady = false;
            onDone?.Invoke(false, "Unity IAP paketi henüz açık değil.");
#endif
        }

        public void Purchase(string sku, Action<bool, string> onDone)
        {
#if UNITY_PURCHASING
            if (_controller == null)
            {
                onDone?.Invoke(false, "Mağaza henüz hazır değil.");
                return;
            }
            _pendingPurchase = onDone;
            _pendingSku = sku;
            _controller.InitiatePurchase(sku);
#else
            onDone?.Invoke(false, "Google Play Billing bu derlemede kapalı.");
#endif
        }

        public void Restore(Action<bool, string> onDone)
        {
#if UNITY_PURCHASING && UNITY_IOS
            var apple = _extensions != null ? _extensions.GetExtension<IAppleExtensions>() : null;
            if (apple == null)
            {
                onDone?.Invoke(false, "Geri yükleme bu platformda yok.");
                return;
            }
            apple.RestoreTransactions(result => onDone?.Invoke(result, result ? "Satın almalar geri yüklendi." : "Geri yükleme başarısız."));
#else
            onDone?.Invoke(true, "Google Play kalıcı ürünleri otomatik tanır.");
#endif
        }

        public string GetLocalizedPrice(string sku)
        {
#if UNITY_PURCHASING
            var product = _controller != null ? _controller.products.WithID(sku) : null;
            if (product != null && product.metadata != null && !string.IsNullOrEmpty(product.metadata.localizedPriceString))
                return product.metadata.localizedPriceString;
#endif
            var def = IAPCatalog.Find(sku);
            return def != null ? $"${def.usdPrice:0.00}" : "—";
        }

#if UNITY_PURCHASING
        private Action<bool, string> _initDone;

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _controller = controller;
            _extensions = extensions;
            IsReady = true;
            _initDone?.Invoke(true, "Google Play Billing hazır.");
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            IsReady = false;
            _initDone?.Invoke(false, "Mağaza açılamadı: " + error);
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            IsReady = false;
            _initDone?.Invoke(false, "Mağaza açılamadı: " + message);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            string sku = args.purchasedProduct.definition.id;
            _pendingPurchase?.Invoke(true, sku);
            _pendingPurchase = null;
            _pendingSku = null;
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            _pendingPurchase?.Invoke(false, "Satın alma başarısız: " + failureReason);
            _pendingPurchase = null;
            _pendingSku = null;
        }
#endif
    }
}
