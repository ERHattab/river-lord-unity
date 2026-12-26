using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Village
{
    public sealed class AchievementDef
    {
        public string Id;
        public string TitleTr;
        public string DetailTr;
        public int GemReward;
        public int ShardReward;
        public System.Func<bool> IsComplete;
    }

    public sealed class LordshipStarManager : MonoBehaviour
    {
        public static LordshipStarManager Instance { get; private set; }

        private RiverLordSaveData _save;
        private readonly List<AchievementDef> _defs = new List<AchievementDef>();

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            BuildDefs();
        }

        public IReadOnlyList<AchievementDef> All
        {
            get
            {
                if (_defs.Count == 0) BuildDefs();
                return _defs;
            }
        }

        public int ClaimableCount
        {
            get
            {
                int n = 0;
                var all = All;
                for (int i = 0; i < all.Count; i++)
                {
                    if (CanClaim(all[i].Id)) n++;
                }
                return n;
            }
        }

        public bool IsClaimed(string id) => _save?.ClaimedAchievementIds != null && _save.ClaimedAchievementIds.Contains(id);

        public bool CanClaim(string id)
        {
            var def = Find(id);
            return def != null && !IsClaimed(id) && def.IsComplete != null && def.IsComplete();
        }

        public bool TryClaim(string id, out string reason)
        {
            reason = null;
            var def = Find(id);
            if (def == null)
            {
                reason = "Başarı bulunamadı.";
                return false;
            }
            if (IsClaimed(id))
            {
                reason = "Bu yıldız ödülü alındı.";
                return false;
            }
            if (def.IsComplete == null || !def.IsComplete())
            {
                reason = "Bu beylik yıldızı henüz dolmadı.";
                return false;
            }

            _save.ClaimedAchievementIds.Add(id);
            GameManager.Instance.Resources.Add(ResourceType.Diamonds, def.GemReward);
            GameManager.Instance.Resources.Add(ResourceType.HeroShards, def.ShardReward);
            GameEvents.RaiseToast($"{def.TitleTr}: +{def.GemReward} elmas, +{def.ShardReward} parça");
            GameManager.Instance.Audio?.PlaySfx("coin");
            return true;
        }

        private AchievementDef Find(string id)
        {
            var all = All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Id == id) return all[i];
            }
            return null;
        }

        private void BuildDefs()
        {
            _defs.Clear();
            _defs.Add(Def("star_hq2", "Ocak Yükseldi", "Beylik Konağı Sv.2", 20, 4, () => Hq() >= 2));
            _defs.Add(Def("star_pier", "İskele Onarıldı", "Balıkhane Sv.1", 20, 4, () => Lvl("camp") >= 1));
            _defs.Add(Def("star_hero3", "Üç Yoldaş", "3 kahraman safta", 30, 8, () => UnlockedHeroes() >= 3));
            _defs.Add(Def("star_power", "Beylik Kudreti", "Savaş gücü 20.000", 40, 6, () => (LordVitalsManager.Instance?.GetCombatPower() ?? 0) >= 20000));
            _defs.Add(Def("star_exp1", "İlk Sefer", "1 vadi seferi kazan", 25, 5, () => (GameManager.Instance?.Expeditions?.HighestClearedStage ?? 0) >= 1));
            _defs.Add(Def("star_vip2", "VIP 2", "VIP seviyesi 2", 30, 4, () => (VipManager.Instance?.Level ?? 1) >= 2));
            _defs.Add(Def("star_day3", "Üçüncü Şafak", "Beylik günü 3", 35, 6, () => (GameManager.Instance?.LordshipDay ?? 1) >= 3));
            _defs.Add(Def("star_forge", "Demirci Ateşi", "Demirci Sv.1", 20, 5, () => Lvl("forge") >= 1));
        }

        private static AchievementDef Def(string id, string title, string detail, int gems, int shards, System.Func<bool> complete)
        {
            return new AchievementDef { Id = id, TitleTr = title, DetailTr = detail, GemReward = gems, ShardReward = shards, IsComplete = complete };
        }

        private static int Hq() => GameManager.Instance?.Buildings?.GetLevel("riverhold_inn") ?? 0;
        private static int Lvl(string id) => GameManager.Instance?.Buildings?.GetLevel(id) ?? 0;

        private static int UnlockedHeroes()
        {
            var heroes = GameManager.Instance?.Heroes;
            if (heroes == null) return 0;
            int n = 0;
            for (int i = 0; i < heroes.Catalog.Count; i++)
            {
                var def = heroes.Catalog[i];
                if (def == null) continue;
                var entry = heroes.GetEntry(def.heroId);
                if (entry != null && entry.Unlocked) n++;
            }
            return n;
        }
    }
}
