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
            if (product == null) return "—";
            return FormatUsdTry(product.usdPrice);
        }

        public static string FormatUsdTry(float usd)
        {
            float tryPrice = usd switch
            {
                0.99f => 52.99f,
                1.99f => 104.99f,
                2.99f => 159.00f,
                4.99f => 264.99f,
                6.99f => 369.99f,
                9.99f => 529.99f,
                19.99f => 1049.99f,
                49.99f => 2649.99f,
                99.99f => 5299.99f,
                _ => usd * 53.5f
            };
            return $"${usd:0.00} / ₺{tryPrice:0.00}";
        }
    }
}
