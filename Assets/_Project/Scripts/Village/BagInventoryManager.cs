using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Village
{
    public enum BagTab
    {
        Speedups = 0,
        Resources = 1,
        HeroShards = 2,
        Potions = 3
    }

    public sealed class BagItemView
    {
        public string Id;
        public string TitleTr;
        public string DetailTr;
        public int Count;
        public BagTab Tab;
    }

    /// <summary>
    /// Usable bag: every listed item performs a real grant or speed-up.
    /// </summary>
    public sealed class BagInventoryManager : MonoBehaviour
    {
        public static BagInventoryManager Instance { get; private set; }

        private RiverLordSaveData _save;

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
        }

        public List<BagItemView> List(BagTab tab)
        {
            var list = new List<BagItemView>();
            var gm = GameManager.Instance;
            if (_save == null || gm == null) return list;

            if (tab == BagTab.Speedups)
            {
                AddSpeed(list, SpeedUpKind.Min1, "1 dk Hızlandırma", "Aktif inşaat, araştırma veya şifayı 1 dakika kısaltır.");
                AddSpeed(list, SpeedUpKind.Min5, "5 dk Hızlandırma", "Aktif işi 5 dakika kısaltır.");
                AddSpeed(list, SpeedUpKind.Min15, "15 dk Hızlandırma", "Aktif işi 15 dakika kısaltır.");
                AddSpeed(list, SpeedUpKind.Hour1, "1 sa Hızlandırma", "Aktif işi 1 saat kısaltır.");
                AddSpeed(list, SpeedUpKind.Hour3, "3 sa Hızlandırma", "Aktif işi 3 saat kısaltır.");
                AddSpeed(list, SpeedUpKind.Hour8, "8 sa Hızlandırma", "Aktif işi 8 saat kısaltır.");
            }
            else if (tab == BagTab.Resources)
            {
                list.Add(Item("chest_resource", "Kaynak Sandığı", "Tahıl, kereste, taş ve altın verir.", _save.ResourceChests, tab));
                list.Add(Item("pack_food", "Tahıl Çuvalı", "Anında 400 tahıl ekler.", CountBag("pack_food"), tab));
                list.Add(Item("pack_wood", "Kereste Destesi", "Anında 320 kereste ekler.", CountBag("pack_wood"), tab));
                list.Add(Item("pack_stone", "Taş Kasası", "Anında 240 taş ekler.", CountBag("pack_stone"), tab));
            }
            else if (tab == BagTab.HeroShards)
            {
                list.Add(Item("shards_generic", "Kahraman Parçası", "Genel parçaları keseye ekler; yıldız için kullanılır.", (int)gm.Resources.Get(ResourceType.HeroShards), tab));
                list.Add(Item("ticket_summon", "Çağrı Bileti", "Kahraman Edin panelinde ücretsiz çağrı yapar.", _save.SummonTickets, tab));
            }
            else
            {
                list.Add(Item("potion_xp", "EXP İksiri", "Kahraman yükseltmek için harcanır.", (int)System.Math.Min(int.MaxValue, _save.HeroXp), tab));
                list.Add(Item("potion_energy", "Enerji İksiri", "50 enerji doldurur.", _save.EnergyPotions, tab));
                list.Add(Item("potion_vip", "VIP Sandığı Anahtarı", "VIP panelindeki günlük sandığı açar.", VipManager.Instance != null && VipManager.Instance.CanClaimDaily ? 1 : 0, tab));
            }

            return list;
        }

        public bool TryUse(string itemId, out string reason)
        {
            reason = null;
            var gm = GameManager.Instance;
            if (_save == null || gm == null)
            {
                reason = "Çanta hazır değil.";
                return false;
            }

            if (itemId.StartsWith("speed_"))
            {
                if (!System.Enum.TryParse(itemId.Substring(6), out SpeedUpKind kind))
                {
                    reason = "Hızlandırma kartı tanınmadı.";
                    return false;
                }
                return TryApplySpeedup(kind, out reason);
            }

            switch (itemId)
            {
                case "chest_resource":
                    if (_save.ResourceChests <= 0) { reason = "Kaynak sandığın kalmadı."; return false; }
                    _save.ResourceChests--;
                    gm.Resources.AddBundle(new ResourceBundle(gold: 220, wood: 160, stone: 110, food: 180));
                    GameEvents.RaiseToast("Kaynak sandığı açıldı.");
                    return true;
                case "pack_food":
                    return ConsumeBag("pack_food", () => gm.Resources.Add(ResourceType.Food, 400), "Tahıl çuvalı boşaltıldı.", out reason);
                case "pack_wood":
                    return ConsumeBag("pack_wood", () => gm.Resources.Add(ResourceType.Wood, 320), "Kereste destesi kullanıldı.", out reason);
                case "pack_stone":
                    return ConsumeBag("pack_stone", () => gm.Resources.Add(ResourceType.Stone, 240), "Taş kasası kullanıldı.", out reason);
                case "shards_generic":
                    GameEvents.RaiseToast("Parçalar kahraman yıldızında harcanır. Kahraman ekranını aç.");
                    RiverLord.UI.VillageHudDirector.Instance?.OpenHeroRoster();
                    return true;
                case "ticket_summon":
                    RiverLord.UI.VillageHudDirector.Instance?.OpenRecruitment();
                    return true;
                case "potion_xp":
                    RiverLord.UI.VillageHudDirector.Instance?.OpenHeroRoster();
                    GameEvents.RaiseToast("EXP iksirini kahraman detayında Yükselt ile kullan.");
                    return true;
                case "potion_energy":
                    if (_save.EnergyPotions <= 0) { reason = "Enerji iksirin kalmadı."; return false; }
                    _save.EnergyPotions--;
                    LordVitalsManager.Instance?.AddEnergy(50);
                    GameEvents.RaiseToast("50 enerji doldu.");
                    return true;
                case "potion_vip":
                    RiverLord.UI.VillageHudDirector.Instance?.OpenVip();
                    return VipManager.Instance != null && VipManager.Instance.TryClaimDaily(out reason);
                default:
                    reason = "Bu eşya kullanılamıyor.";
                    return false;
            }
        }

        public void AddResourcePack(string id, int count)
        {
            if (_save == null || count <= 0) return;
            var entry = FindBag(id);
            if (entry == null)
            {
                _save.BagItems.Add(new BagItemSaveEntry { Id = id, Count = count });
            }
            else entry.Count += count;
        }

        private bool TryApplySpeedup(SpeedUpKind kind, out string reason)
        {
            reason = null;
            var timers = GameManager.Instance.Timers;
            if (GameManager.Instance.SpeedUps.GetCount(kind) <= 0)
            {
                reason = "Bu hızlandırma kartın yok.";
                return false;
            }

            foreach (var timer in timers.ActiveTimers)
            {
                if (timers.ApplySpeedUpCard(timer.TimerId, kind))
                {
                    GameEvents.RaiseToast("Hızlandırma uygulandı.");
                    return true;
                }
            }

            reason = "Hızlandırılacak aktif bir iş yok.";
            return false;
        }

        private void AddSpeed(List<BagItemView> list, SpeedUpKind kind, string title, string detail)
        {
            int count = GameManager.Instance.SpeedUps.GetCount(kind);
            list.Add(Item("speed_" + kind, title, detail, count, BagTab.Speedups));
        }

        private static BagItemView Item(string id, string title, string detail, int count, BagTab tab)
        {
            return new BagItemView { Id = id, TitleTr = title, DetailTr = detail, Count = count, Tab = tab };
        }

        private int CountBag(string id) => FindBag(id)?.Count ?? 0;

        private BagItemSaveEntry FindBag(string id)
        {
            if (_save?.BagItems == null) return null;
            for (int i = 0; i < _save.BagItems.Count; i++)
            {
                if (_save.BagItems[i].Id == id) return _save.BagItems[i];
            }
            return null;
        }

        private bool ConsumeBag(string id, System.Action grant, string toast, out string reason)
        {
            reason = null;
            var entry = FindBag(id);
            if (entry == null || entry.Count <= 0)
            {
                reason = "Bu kaynak paketin yok. Sandık aç veya mağazadan al.";
                return false;
            }
            entry.Count--;
            grant();
            GameEvents.RaiseToast(toast);
            return true;
        }
    }
}
