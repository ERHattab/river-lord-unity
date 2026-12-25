using System;
using UnityEngine;

namespace RiverLord.Monetization
{
    /// <summary>
    /// Local sandbox used when Unity IAP / Google Play Billing is not linked yet.
    /// Grants catalog rewards immediately so Editor Play Mode stays testable.
    /// </summary>
    public sealed class MockIapProvider : IIapProvider
    {
        public bool IsReady { get; private set; }
        public string ProviderNameTr => "Yerel deneme kasası";

        public void Initialize(Action<bool, string> onDone)
        {
            IsReady = true;
            onDone?.Invoke(true, "Yerel mağaza hazır.");
        }

        public void Purchase(string sku, Action<bool, string> onDone)
        {
            var product = IAPCatalog.Find(sku);
            if (product == null)
            {
                onDone?.Invoke(false, "Ürün katalogda yok.");
                return;
            }

            Debug.Log($"[River Lord] Mock IAP satın alma: {sku}");
            onDone?.Invoke(true, $"{product.titleTr} deneme kasasından alındı.");
        }

        public void Restore(Action<bool, string> onDone)
        {
            onDone?.Invoke(true, "Kalıcı ürünler yerel kayıttan geri yüklendi.");
        }

        public string GetLocalizedPrice(string sku)
        {
            var product = IAPCatalog.Find(sku);
            return product != null ? $"${product.usdPrice:0.00}" : "—";
        }
    }
}
