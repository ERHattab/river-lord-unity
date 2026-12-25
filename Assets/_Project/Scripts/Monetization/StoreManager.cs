using System;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Monetization
{
    /// <summary>
    /// Storefront brain: live Unity IAP when available, otherwise a clean local sandbox.
    /// </summary>
    public sealed class StoreManager : MonoBehaviour
    {
        public static StoreManager Instance { get; private set; }

        public IIapProvider Provider { get; private set; }
        public bool UsingSandbox => Provider is MockIapProvider;

        private RiverLordSaveData _save;

        private void Awake()
        {
            Instance = this;
        }

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            var live = new UnityIapAdapter();
            live.Initialize((ok, _) =>
            {
                if (ok)
                {
                    Provider = live;
                    GameEvents.RaiseToast("Google Play mağazası bağlandı.");
                }
                else
                {
                    BindSandbox();
                }
            });

            if (Provider == null) BindSandbox();
            TickMonthlyCard();
        }

        public void Purchase(string sku, Action<bool, string> onDone = null)
        {
            if (Provider == null) BindSandbox();
            var product = IAPCatalog.Find(sku);
            if (product == null)
            {
                onDone?.Invoke(false, "Ürün bulunamadı.");
                return;
            }

            if (product.kind != IapProductKind.Consumable && HasPurchased(sku) && !product.grantsMonthlyCard)
            {
                onDone?.Invoke(false, "Bu paket zaten sende.");
                GameEvents.RaiseToast("Bu paket zaten sende.");
                return;
            }

            Provider.Purchase(sku, (ok, message) =>
            {
                if (ok) Grant(product);
                GameEvents.RaiseToast(ok ? $"{product.titleTr} alındı." : message);
                onDone?.Invoke(ok, message);
            });
        }

        public void Restore(Action<bool, string> onDone = null)
        {
            if (Provider == null) BindSandbox();
            Provider.Restore((ok, message) =>
            {
                RestoreOwnedNonConsumables();
                GameEvents.RaiseToast(message);
                onDone?.Invoke(ok, message);
            });
        }

        public string PriceLabel(string sku)
        {
            return Provider != null ? Provider.GetLocalizedPrice(sku) : "$—";
        }

        public bool HasPurchased(string sku)
        {
            return _save?.PurchasedProductIds != null && _save.PurchasedProductIds.Contains(sku);
        }

        public bool FirstDoubleAvailable(string sku)
        {
            var product = IAPCatalog.Find(sku);
            if (product == null || !product.firstPurchaseDouble) return false;
            return _save?.FirstDoubleConsumedSkus == null || !_save.FirstDoubleConsumedSkus.Contains(sku);
        }

        public void TickMonthlyCard()
        {
            if (_save == null) return;
            if (_save.MonthlyCardUntilUtcTicks <= UtcClock.UtcTicks) return;
            if (_save.MonthlyCardLastClaimDate == UtcClock.TodayKey) return;

            _save.MonthlyCardLastClaimDate = UtcClock.TodayKey;
            GameManager.Instance?.Resources?.Add(ResourceType.Diamonds, 80);
            GameManager.Instance?.SpeedUps?.Add(SpeedUpKind.Min15, 2);
            GameEvents.RaiseToast("Aylık Beylik Kartı: günlük elmas ve hızlandırma indi.");
        }

        public bool TryClaimMonthlyCard()
        {
            if (_save == null || _save.MonthlyCardUntilUtcTicks <= UtcClock.UtcTicks)
            {
                GameEvents.RaiseToast("Aylık Beylik Kartı aktif değil.");
                return false;
            }
            if (_save.MonthlyCardLastClaimDate == UtcClock.TodayKey)
            {
                GameEvents.RaiseToast("Bugünün kart ödülü alındı.");
                return false;
            }
            TickMonthlyCard();
            return true;
        }

        private static void VipManagerAdd(int xp)
        {
            RiverLord.Village.VipManager.Instance?.AddXp(xp);
        }

        private void BindSandbox()
        {
            var mock = new MockIapProvider();
            mock.Initialize((_, __) => { });
            Provider = mock;
        }

        private void Grant(IapProduct product)
        {
            if (_save == null || product == null) return;
            if (!_save.PurchasedProductIds.Contains(product.sku) && product.kind != IapProductKind.Consumable)
            {
                _save.PurchasedProductIds.Add(product.sku);
            }

            int gems = product.gemAmount;
            if (product.firstPurchaseDouble && FirstDoubleAvailable(product.sku))
            {
                gems *= 2;
                _save.FirstDoubleConsumedSkus.Add(product.sku);
            }

            if (gems > 0) GameManager.Instance.Resources.Add(ResourceType.Diamonds, gems);
            GrantSpeedups(product.speedupMinutes);

            if (product.grantsStarterHero)
            {
                GameManager.Instance.Resources.Add(ResourceType.HeroShards, 20);
                var bram = GameManager.Instance.Heroes.GetEntry("bram");
                if (bram != null && !bram.Unlocked)
                {
                    bram.Unlocked = true;
                    GameEvents.RaiseHeroUpdated("bram", bram.Level, bram.Stars);
                }
                RiverLord.LiveOps.LiveOpsCampaignManager.Instance?.NoteFirstPurchase();
            }

            if (product.sku == IAPCatalog.BuilderQueue)
            {
                VipManagerAdd(500);
                if (SaveManager.Instance?.Data != null) SaveManager.Instance.Data.ResourceChests += 5;
            }

            if (product.sku == IAPCatalog.TwinDragonBrooch)
            {
                GameManager.Instance.Resources.Add(ResourceType.ForgeStones, 20);
                GameManager.Instance.Resources.Add(ResourceType.HeroShards, 15);
                VipManagerAdd(200);
            }

            if (product.sku == IAPCatalog.BuilderHammer)
            {
                GameManager.Instance.Timers?.GrantBuilderLeaseHours(72);
                VipManagerAdd(80);
            }

            if (product.sku == IAPCatalog.ValuableSpecial
                || product.sku == IAPCatalog.ValuablePrecious
                || product.sku == IAPCatalog.ValuableMagnificent)
            {
                VipManagerAdd(product.sku == IAPCatalog.ValuableMagnificent ? 400 : 180);
            }

            if (product.grantsSecondBuilder)
            {
                _save.SecondBuilderUnlocked = true;
            }

            if (product.grantsMonthlyCard)
            {
                long now = UtcClock.UtcTicks;
                long add = TimeSpan.FromDays(30).Ticks;
                _save.MonthlyCardUntilUtcTicks = Math.Max(_save.MonthlyCardUntilUtcTicks, now) + add;
                _save.BuilderLeaseUntilUtcTicks = Math.Max(_save.BuilderLeaseUntilUtcTicks, now + TimeSpan.FromDays(3).Ticks);
                TickMonthlyCard();
            }

            if (product.grantsRiverPass)
            {
                GameManager.Instance.Pass?.UnlockPremiumPass();
            }

            SaveManager.Instance?.SaveLocal();
        }

        private void GrantSpeedups(int minutes)
        {
            if (minutes <= 0) return;
            var inv = GameManager.Instance?.SpeedUps;
            if (inv == null) return;
            if (minutes >= 60) inv.Add(SpeedUpKind.Hour1, minutes / 60);
            int remain = minutes % 60;
            if (remain >= 15) inv.Add(SpeedUpKind.Min15, remain / 15);
            remain %= 15;
            if (remain >= 5) inv.Add(SpeedUpKind.Min5, remain / 5);
            remain %= 5;
            if (remain > 0) inv.Add(SpeedUpKind.Min1, remain);
        }

        private void RestoreOwnedNonConsumables()
        {
            if (_save == null) return;
            if (HasPurchased(IAPCatalog.BuilderQueue)) _save.SecondBuilderUnlocked = true;
            if (HasPurchased(IAPCatalog.RiverPass)) GameManager.Instance?.Pass?.UnlockPremiumPass();
        }
    }
}
