using System;
using System.Collections.Generic;

namespace RiverLord.Monetization
{
    public enum IapProductKind
    {
        Consumable = 0,
        NonConsumable = 1,
        SubscriptionLike = 2
    }

    [Serializable]
    public sealed class IapProduct
    {
        public string sku;
        public string titleTr;
        public string descriptionTr;
        public float usdPrice;
        public IapProductKind kind;
        public int gemAmount;
        public int speedupMinutes;
        public bool firstPurchaseDouble;
        public bool grantsStarterHero;
        public bool grantsSecondBuilder;
        public bool grantsMonthlyCard;
        public bool grantsRiverPass;
    }

    /// <summary>
    /// Canonical Google Play SKUs. Play Console converts USD base prices to TRY and local currencies.
    /// </summary>
    public static class IAPCatalog
    {
        public const string StarterLord = "rl_starter_lord_099";
        public const string BuilderQueue = "rl_builder_queue_299";
        public const string MonthlyCard = "rl_monthly_card_499";
        public const string RiverPass = "rl_river_pass_999";
        public const string Gems099 = "rl_gems_099";
        public const string Gems499 = "rl_gems_499";
        public const string Gems999 = "rl_gems_999";
        public const string Gems1999 = "rl_gems_1999";
        public const string Gems4999 = "rl_gems_4999";
        public const string Gems9999 = "rl_gems_9999";

        public static readonly IapProduct[] Products =
        {
            P(StarterLord, "İlk Lord Başlangıç Paketi", "Yüksek değerli kahraman parçası, hızlandırma ve elmas. Tek seferlik.", 0.99f, IapProductKind.NonConsumable, gems: 180, speed: 60, starter: true),
            P(BuilderQueue, "Kalıcı 2. İnşaatçı Kuyruğu", "İkinci usta kalıcı olarak açılır. Aynı anda iki bina yükselir.", 2.99f, IapProductKind.NonConsumable, builder: true),
            P(MonthlyCard, "Aylık Beylik Kartı", "30 gün boyunca her gün elmas ve hızlandırma.", 4.99f, IapProductKind.SubscriptionLike, monthly: true),
            P(RiverPass, "Nehir Pass", "Sezonluk görev ödül yolu — premium hat açılır.", 9.99f, IapProductKind.NonConsumable, pass: true),
            P(Gems099, "Elmas Kesesi", "Küçük elmas ve hızlandırma paketi.", 0.99f, IapProductKind.Consumable, gems: 80, speed: 15, firstDouble: true),
            P(Gems499, "Elmas Sandığı", "Orta boy elmas ve hızlandırma paketi.", 4.99f, IapProductKind.Consumable, gems: 500, speed: 60, firstDouble: true),
            P(Gems999, "Elmas Mahzeni", "Büyük elmas ve hızlandırma paketi.", 9.99f, IapProductKind.Consumable, gems: 1100, speed: 180, firstDouble: true),
            P(Gems1999, "Beylik Hazinesi", "Çok büyük elmas ve hızlandırma paketi.", 19.99f, IapProductKind.Consumable, gems: 2400, speed: 360, firstDouble: true),
            P(Gems4999, "İmparatorluk Kasası", "Devasa elmas ve hızlandırma paketi.", 49.99f, IapProductKind.Consumable, gems: 6500, speed: 960, firstDouble: true),
            P(Gems9999, "Nehir Tacı", "En büyük elmas ve hızlandırma paketi.", 99.99f, IapProductKind.Consumable, gems: 14000, speed: 1920, firstDouble: true),
        };

        public static IapProduct Find(string sku)
        {
            for (int i = 0; i < Products.Length; i++)
            {
                if (Products[i].sku == sku) return Products[i];
            }
            return null;
        }

        public static IEnumerable<string> AllSkus()
        {
            for (int i = 0; i < Products.Length; i++) yield return Products[i].sku;
        }

        private static IapProduct P(string sku, string title, string desc, float usd, IapProductKind kind,
            int gems = 0, int speed = 0, bool firstDouble = false, bool starter = false, bool builder = false,
            bool monthly = false, bool pass = false)
        {
            return new IapProduct
            {
                sku = sku,
                titleTr = title,
                descriptionTr = desc,
                usdPrice = usd,
                kind = kind,
                gemAmount = gems,
                speedupMinutes = speed,
                firstPurchaseDouble = firstDouble,
                grantsStarterHero = starter,
                grantsSecondBuilder = builder,
                grantsMonthlyCard = monthly,
                grantsRiverPass = pass
            };
        }
    }
}
