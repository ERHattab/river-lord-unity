using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Heroes
{
    public enum GearSlot
    {
        Weapon = 0,
        Armor = 1,
        Relic = 2
    }

    public sealed class HeroRosterManager : MonoBehaviour
    {
        [SerializeField] private List<HeroDataSO> heroCatalog = new List<HeroDataSO>();

        private RiverLordSaveData _save;
        private readonly Dictionary<string, HeroDataSO> _heroMap = new Dictionary<string, HeroDataSO>();

        public IReadOnlyList<HeroDataSO> Catalog => heroCatalog;

        public void SetCatalog(List<HeroDataSO> catalog)
        {
            heroCatalog = catalog ?? new List<HeroDataSO>();
            RebuildMap();
        }

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            RebuildMap();
            for (int i = 0; i < heroCatalog.Count; i++)
            {
                var def = heroCatalog[i];
                if (def == null) continue;
                if (GetEntry(def.heroId) == null)
                {
                    _save.Heroes.Add(new HeroSaveEntry
                    {
                        Id = def.heroId,
                        Unlocked = def.unlockedByDefault,
                        Level = 1,
                        Stars = 1
                    });
                }
            }
        }

        public HeroSaveEntry GetEntry(string heroId)
        {
            if (_save?.Heroes == null) return null;
            for (int i = 0; i < _save.Heroes.Count; i++)
            {
                if (_save.Heroes[i].Id == heroId) return _save.Heroes[i];
            }
            return null;
        }

        public HeroDataSO GetDefinition(string heroId)
        {
            RebuildMap();
            return _heroMap.TryGetValue(heroId, out var def) ? def : null;
        }

        public bool TryLevelUpHero(string heroId, out string failReason)
        {
            failReason = null;
            var def = GetDefinition(heroId);
            var entry = GetEntry(heroId);
            if (def == null || entry == null || !entry.Unlocked)
            {
                failReason = "Kahraman henüz açık değil.";
                return false;
            }
            if (entry.Level >= HeroDataSO.MaxLevel)
            {
                failReason = "Kahraman maksimum seviyede (Sv.120).";
                return false;
            }

            long goldCost = def.GetLevelUpGoldCost(entry.Level + 1);
            if (!GameManager.Instance.Resources.TrySpendSingle(ResourceType.Gold, goldCost))
            {
                failReason = "Yetersiz altın.";
                return false;
            }

            entry.Level++;
            GameManager.Instance.Audio?.PlaySfx("levelup");
            GameEvents.RaiseHeroUpdated(heroId, entry.Level, entry.Stars);
            return true;
        }

        public bool TryStarUpHero(string heroId, out string failReason)
        {
            failReason = null;
            var def = GetDefinition(heroId);
            var entry = GetEntry(heroId);
            if (def == null || entry == null)
            {
                failReason = "Kahraman bulunamadı.";
                return false;
            }
            if (entry.Stars >= HeroDataSO.MaxStars)
            {
                failReason = "10★ Efsanevi Uyanış tamamlandı.";
                return false;
            }

            int shardCost = entry.Unlocked ? def.GetStarUpShardCost(entry.Stars + 1) : def.unlockShardCost;
            if (!GameManager.Instance.Resources.TrySpendSingle(ResourceType.HeroShards, shardCost))
            {
                failReason = $"Yetersiz Kahraman Parçası ({shardCost} gerekli).";
                return false;
            }

            if (!entry.Unlocked)
            {
                entry.Unlocked = true;
                GameEvents.RaiseToast($"{def.displayNameTr} saflarına katıldı!");
            }
            else
            {
                entry.Stars++;
                if (entry.Stars >= 6)
                {
                    GameEvents.RaiseToast($"{def.displayNameTr} {entry.Stars}★ Efsanevi Uyanış'a ulaştı!");
                }
            }

            GameManager.Instance.Audio?.PlaySfx("levelup");
            GameEvents.RaiseHeroUpdated(heroId, entry.Level, entry.Stars);
            GameManager.Instance.Quests?.Refresh();
            return true;
        }

        public bool TryForgeGear(string heroId, GearSlot slot, out string failReason)
        {
            failReason = null;
            var entry = GetEntry(heroId);
            if (entry == null || !entry.Unlocked)
            {
                failReason = "Kahraman açık değil.";
                return false;
            }

            int current = slot switch
            {
                GearSlot.Weapon => entry.WeaponEnhance,
                GearSlot.Armor => entry.ArmorEnhance,
                GearSlot.Relic => entry.RelicEnhance,
                _ => 0
            };

            if (current >= HeroDataSO.MaxGearEnhance)
            {
                failReason = "Teçhizat maksimum seviyede (+20).";
                return false;
            }

            long stoneCost = 3 + current * 2;
            long goldCost = 50 + current * 35;
            var cost = new ResourceBundle(gold: goldCost, forgeStones: stoneCost);
            if (!GameManager.Instance.Resources.TrySpend(cost))
            {
                failReason = "Yetersiz Altın veya Demirci Taşı.";
                return false;
            }

            switch (slot)
            {
                case GearSlot.Weapon: entry.WeaponEnhance++; break;
                case GearSlot.Armor: entry.ArmorEnhance++; break;
                case GearSlot.Relic: entry.RelicEnhance++; break;
            }

            GameManager.Instance.Audio?.PlaySfx("forge");
            GameEvents.RaiseHeroUpdated(heroId, entry.Level, entry.Stars);
            GameManager.Instance.Quests?.Refresh();
            return true;
        }

        public int GetHeroPower(string heroId)
        {
            var def = GetDefinition(heroId);
            var entry = GetEntry(heroId);
            if (def == null || entry == null || !entry.Unlocked) return 0;

            int baseP = def.CalculatePower(entry.Level, entry.Stars, entry.WeaponEnhance, entry.ArmorEnhance, entry.RelicEnhance);
            float researchMult = GameManager.Instance?.Research != null
                ? GameManager.Instance.Research.GetHeroAttackMultiplier()
                : 1f;
            return Mathf.RoundToInt(baseP * researchMult);
        }

        public int GetTotalSquadPower()
        {
            if (_save == null) return 0;
            int total = 0;
            for (int i = 0; i < _save.Heroes.Count; i++)
            {
                if (_save.Heroes[i].Unlocked)
                {
                    total += GetHeroPower(_save.Heroes[i].Id);
                }
            }
            return total;
        }

        private void RebuildMap()
        {
            _heroMap.Clear();
            if (heroCatalog == null) return;
            for (int i = 0; i < heroCatalog.Count; i++)
            {
                var def = heroCatalog[i];
                if (def != null && !string.IsNullOrEmpty(def.heroId))
                {
                    _heroMap[def.heroId] = def;
                }
            }
        }
    }
}
