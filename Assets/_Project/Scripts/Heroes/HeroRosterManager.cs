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
        Relic = 2,
        Gloves = 3,
        Boots = 4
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
            EnsureStarterCatalog();
            EnsureRuntimeHeroes();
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

            long xpCost = GetLevelUpXpCost(entry.Level + 1);
            var save = SaveManager.Instance?.Data;
            if (save != null && save.HeroXp >= xpCost)
            {
                save.HeroXp -= xpCost;
            }
            else
            {
                long goldCost = def.GetLevelUpGoldCost(entry.Level + 1);
                if (!GameManager.Instance.Resources.TrySpendSingle(ResourceType.Gold, goldCost))
                {
                    failReason = $"Yetersiz EXP iksiri ({ResourceManager.FormatCompact(xpCost)} gerekli).";
                    return false;
                }
            }

            entry.Level++;
            RiverLord.Feel.GameFeelManager.Instance?.HeroLevelUp();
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
            int fromEntry = Mathf.Min(entry.Shards, shardCost);
            int fromGlobal = shardCost - fromEntry;
            if (fromGlobal > 0 && !GameManager.Instance.Resources.TrySpendSingle(ResourceType.HeroShards, fromGlobal))
            {
                failReason = $"Yetersiz Kahraman Parçası ({shardCost} gerekli).";
                return false;
            }
            entry.Shards -= fromEntry;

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

            int current = GetGearLevel(entry, slot);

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
                case GearSlot.Gloves: entry.GlovesEnhance++; break;
                case GearSlot.Boots: entry.BootsEnhance++; break;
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

            int baseP = def.CalculatePower(entry.Level, entry.Stars, entry.WeaponEnhance, entry.ArmorEnhance, entry.RelicEnhance + entry.GlovesEnhance + entry.BootsEnhance);
            float researchMult = GameManager.Instance?.Research != null
                ? GameManager.Instance.Research.GetHeroAttackMultiplier()
                : 1f;
            float decreeMult = RiverLord.WorldMap.LordshipDecreeManager.Instance != null
                ? RiverLord.WorldMap.LordshipDecreeManager.Instance.AttackMultiplier
                : 1f;
            return Mathf.RoundToInt(baseP * researchMult * decreeMult);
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

        public static long GetLevelUpXpCost(int targetLevel)
        {
            return (long)System.Math.Round(180 * System.Math.Pow(1.16, System.Math.Max(0, targetLevel - 1)));
        }

        public int GetGearLevel(string heroId, GearSlot slot)
        {
            return GetGearLevel(GetEntry(heroId), slot);
        }

        public static int GetGearLevel(HeroSaveEntry entry, GearSlot slot)
        {
            if (entry == null) return 0;
            return slot switch
            {
                GearSlot.Weapon => entry.WeaponEnhance,
                GearSlot.Armor => entry.ArmorEnhance,
                GearSlot.Relic => entry.RelicEnhance,
                GearSlot.Gloves => entry.GlovesEnhance,
                GearSlot.Boots => entry.BootsEnhance,
                _ => 0
            };
        }

        public bool CanLevelUp(string heroId)
        {
            var def = GetDefinition(heroId);
            var entry = GetEntry(heroId);
            if (def == null || entry == null || !entry.Unlocked || entry.Wounded) return false;
            if (entry.Level >= HeroDataSO.MaxLevel) return false;
            var save = SaveManager.Instance?.Data;
            long xp = GetLevelUpXpCost(entry.Level + 1);
            if (save != null && save.HeroXp >= xp) return true;
            return GameManager.Instance?.Resources != null
                && GameManager.Instance.Resources.Get(ResourceType.Gold) >= def.GetLevelUpGoldCost(entry.Level + 1);
        }

        public bool CanStarUp(string heroId)
        {
            var def = GetDefinition(heroId);
            var entry = GetEntry(heroId);
            if (def == null || entry == null) return false;
            if (entry.Unlocked && entry.Stars >= HeroDataSO.MaxStars) return false;
            int cost = entry.Unlocked ? def.GetStarUpShardCost(entry.Stars + 1) : def.unlockShardCost;
            long have = (GameManager.Instance?.Resources?.Get(ResourceType.HeroShards) ?? 0) + entry.Shards;
            return have >= cost;
        }

        public bool AnyHeroNeedsAttention()
        {
            if (_save?.Heroes == null) return false;
            for (int i = 0; i < _save.Heroes.Count; i++)
            {
                var e = _save.Heroes[i];
                if (e.Wounded) return true;
                if (CanLevelUp(e.Id) || CanStarUp(e.Id)) return true;
            }
            return false;
        }

        public bool TrySummon(bool useTicket, out string heroId, out string failReason)
        {
            heroId = null;
            failReason = null;
            var save = SaveManager.Instance?.Data;
            if (save == null)
            {
                failReason = "Çağrı kaydı hazır değil.";
                return false;
            }

            if (useTicket)
            {
                if (save.SummonTickets <= 0)
                {
                    failReason = "Çağrı biletin yok.";
                    return false;
                }
                save.SummonTickets--;
            }
            else if (!GameManager.Instance.Resources.TrySpendSingle(ResourceType.Diamonds, 300))
            {
                failReason = "300 elmas gerekli.";
                return false;
            }

            EnsureStarterCatalog();
            EnsureRuntimeHeroes();

            // Every hero in the summon pool has a verified GLB model and portrait (no blank capsules).
            string[] pool = { "bram", "sera", "alparslan", "elara", "mira", "rowan", "lina" };
            string pick = pool[UnityEngine.Random.Range(0, pool.Length)];
            var entry = GetEntry(pick);
            var def = GetDefinition(pick);
            if (entry == null && def != null)
            {
                entry = new HeroSaveEntry { Id = pick, Unlocked = false, Level = 1, Stars = 1 };
                _save.Heroes.Add(entry);
            }

            int shards = def != null && def.rarity >= HeroRarity.SSR ? 4 : 8;
            if (entry != null)
            {
                if (!entry.Unlocked)
                {
                    entry.Shards += shards;
                    int unlockCost = def?.unlockShardCost ?? 10;
                    if (entry.Shards >= unlockCost)
                    {
                        entry.Unlocked = true;
                        entry.Shards -= unlockCost;
                        GameEvents.RaiseToast($"{def?.displayNameTr ?? pick} saflarına katıldı!");
                    }
                    else
                    {
                        GameEvents.RaiseToast($"+{shards} {def?.displayNameTr ?? pick} parçası ({entry.Shards}/{unlockCost})");
                    }
                }
                else
                {
                    GameManager.Instance.Resources.Add(ResourceType.HeroShards, shards);
                    GameEvents.RaiseToast($"+{shards} kahraman parçası");
                }
                GameEvents.RaiseHeroUpdated(pick, entry.Level, entry.Stars);
            }
            else
            {
                GameManager.Instance.Resources.Add(ResourceType.HeroShards, shards);
            }

            heroId = pick;
            RiverLord.Feel.GameFeelManager.Instance?.SummonReveal();
            return true;
        }

        public void EnsureStarterCatalog()
        {
            if (heroCatalog != null && heroCatalog.Count > 0) return;
            AddRuntimeHero("rowan", "Rowan", "Kayıkçı", HeroRarity.R, HeroRole.Vanguard, 26, "Balık & Kıyı Üretimi +%15");
            AddRuntimeHero("lina", "Lina", "Pınar Ustası", HeroRarity.R, HeroRole.Healer, 25, "Temiz Su & Ocak Verimi +%20");
            AddRuntimeHero("bram", "Bram", "Set Ustası", HeroRarity.SR, HeroRole.Guardian, 38, "Taş Bendi & Savunma +%22");
            AddRuntimeHero("sera", "Sera", "Kıyı Okçusu", HeroRarity.SR, HeroRole.Ranger, 40, "Sefer Ganimeti +%18");
            AddRuntimeHero("alparslan", "Alparslan", "Nehir Komutanı", HeroRarity.SSR, HeroRole.Commander, 58, "Tüm Ordu Saldırısı +%28");
            AddRuntimeHero("elara", "Elara", "Pınar Kâhini", HeroRarity.SSR, HeroRole.Arcanist, 56, "Araştırma & İnşa Hızı +%25");
            var rowan = GetEntry("rowan");
            var lina = GetEntry("lina");
            if (rowan != null) rowan.Unlocked = true;
            if (lina != null) lina.Unlocked = true;
        }

        public void EnsureRuntimeHeroes()
        {
            EnsureStarterCatalog();
            AddRuntimeHero("mira", "Mira", "Vadi Şifacısı", HeroRarity.SR, HeroRole.Healer, 36, "Şifa ve destek");
        }

        private void AddRuntimeHero(string id, string name, string title, HeroRarity rarity, HeroRole role, int pwr, string bonus)
        {
            if (GetDefinition(id) != null) return;
            var so = ScriptableObject.CreateInstance<HeroDataSO>();
            so.heroId = id;
            so.displayNameTr = name;
            so.titleTr = title;
            so.rarity = rarity;
            so.role = role;
            so.unlockedByDefault = id == "rowan" || id == "lina";
            so.unlockShardCost = rarity == HeroRarity.UR ? 20 : 10;
            so.basePower = pwr;
            so.villageBonusLabelTr = bonus;
            if (heroCatalog == null) heroCatalog = new List<HeroDataSO>();
            heroCatalog.Add(so);
            RebuildMap();
            if (_save != null && GetEntry(id) == null)
            {
                _save.Heroes.Add(new HeroSaveEntry { Id = id, Unlocked = false, Level = 1, Stars = 1 });
            }
        }

        public int GetSkillLevel(string heroId, int index)
        {
            var entry = GetEntry(heroId);
            if (entry == null) return 0;
            return index switch
            {
                0 => Mathf.Max(1, entry.Skill0),
                1 => entry.Skill1,
                2 => entry.Skill2,
                3 => entry.Skill3,
                _ => 0
            };
        }

        public bool TryUpgradeSkill(string heroId, int index, out string failReason)
        {
            failReason = null;
            var entry = GetEntry(heroId);
            if (entry == null || !entry.Unlocked)
            {
                failReason = "Kahraman açık değil.";
                return false;
            }
            int starsNeeded = index == 0 ? 1 : index == 1 ? 1 : index == 2 ? 5 : 10;
            if (entry.Stars < starsNeeded)
            {
                failReason = $"Bu beceri {starsNeeded}★ olunca açılır.";
                return false;
            }
            int current = GetSkillLevel(heroId, index);
            if (current >= 10)
            {
                failReason = "Beceri maksimum seviyede.";
                return false;
            }
            long gold = 80 + current * 60;
            if (!GameManager.Instance.Resources.TrySpendSingle(ResourceType.Gold, gold))
            {
                failReason = "Yetersiz altın.";
                return false;
            }
            switch (index)
            {
                case 0: entry.Skill0 = current + 1; break;
                case 1: entry.Skill1 = current + 1; break;
                case 2: entry.Skill2 = current + 1; break;
                default: entry.Skill3 = current + 1; break;
            }
            GameEvents.RaiseHeroUpdated(heroId, entry.Level, entry.Stars);
            GameEvents.RaiseToast("Beceri güçlendi.");
            return true;
        }

        public void SetWounded(string heroId, bool wounded)
        {
            var entry = GetEntry(heroId);
            if (entry != null) entry.Wounded = wounded;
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
