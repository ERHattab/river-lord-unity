using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;

namespace RiverLord.Progression
{
    /// <summary>
    /// Keeps minute 1 uncluttered, then opens Barracks, Research, Recruitment, World Map,
    /// Boss Raids, Alliances/Decrees, and Relic Forging as the lordship grows.
    /// </summary>
    public sealed class FeatureUnlockManager : MonoBehaviour
    {
        public static FeatureUnlockManager Instance { get; private set; }

        private RiverLordSaveData _save;
        private readonly HashSet<FeatureId> _unlocked = new HashSet<FeatureId>();

        public event System.Action<FeatureId> OnFeatureUnlocked;

        private void Awake()
        {
            Instance = this;
        }

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            Recalculate(silent: true);
        }

        public bool IsUnlocked(FeatureId feature)
        {
            Recalculate(silent: true);
            return _unlocked.Contains(feature);
        }

        public string LockedReasonTr(FeatureId feature)
        {
            switch (feature)
            {
                case FeatureId.Barracks: return "Kışla, Beylik Konağı Sv.3 olunca açılır.";
                case FeatureId.Research: return "Araştırma, Beylik Konağı Sv.4 olunca açılır.";
                case FeatureId.HeroRecruitment: return "Kahraman çağrısı, Beylik Konağı Sv.5 olunca açılır.";
                case FeatureId.WorldMap: return "Dünya haritası, ilk vadi seferinden sonra açılır.";
                case FeatureId.BossRaids: return "Boss akınları, Beylik Konağı Sv.8 olunca açılır.";
                case FeatureId.Alliances: return "İttifak sancağı, Beylik Konağı Sv.10 olunca açılır.";
                case FeatureId.Decrees: return "Beylik fermanları, Beylik Konağı Sv.5 olunca açılır.";
                case FeatureId.RelicForging: return "Yadigâr dövme, Demirci Sv.8 olunca açılır.";
                case FeatureId.Hospital: return "Şifa ocağı, ilk yaralı kahramandan sonra açılır.";
                case FeatureId.RiverPass: return "Nehir Yolu, Beylik Konağı Sv.3 olunca açılır.";
                default: return "Bu kapı henüz mühürlü.";
            }
        }

        public void Recalculate(bool silent = false)
        {
            int hq = HqLevel();
            int expedition = _save != null ? _save.HighestExpeditionStage : 0;
            int territory = _save != null ? _save.TerritoryStage : 0;
            int forge = BuildingLevel("forge");
            int day = GameManager.Instance != null ? GameManager.Instance.LordshipDay : 1;

            TryUnlock(FeatureId.Headquarters, true, silent);
            TryUnlock(FeatureId.Pier, true, silent);
            TryUnlock(FeatureId.Store, true, silent);
            TryUnlock(FeatureId.Mill, hq >= 2, silent);
            TryUnlock(FeatureId.Forge, hq >= 2, silent);
            TryUnlock(FeatureId.Barracks, hq >= 3, silent);
            TryUnlock(FeatureId.RiverPass, hq >= 3, silent);
            TryUnlock(FeatureId.Research, hq >= 4, silent);
            TryUnlock(FeatureId.HeroRecruitment, hq >= 5, silent);
            TryUnlock(FeatureId.WorldMap, hq >= 5 || expedition >= 1, silent);
            TryUnlock(FeatureId.Hospital, hq >= 4 || expedition >= 2, silent);
            TryUnlock(FeatureId.BossRaids, hq >= 8 || expedition >= 10, silent);
            TryUnlock(FeatureId.Alliances, hq >= 10 || territory >= 4, silent);
            TryUnlock(FeatureId.RelicForging, forge >= 8 || hq >= 12, silent);
            TryUnlock(FeatureId.Decrees, hq >= 5 || territory >= 1 || day >= 7, silent);
            TryUnlock(FeatureId.SecondBuilder, _save != null && (_save.SecondBuilderUnlocked || _save.BuilderLeaseUntilUtcTicks > UtcClock.UtcTicks), silent);
        }

        private void TryUnlock(FeatureId feature, bool condition, bool silent)
        {
            if (!condition) return;
            if (_unlocked.Add(feature) && !silent)
            {
                OnFeatureUnlocked?.Invoke(feature);
                GameEvents.RaiseFeatureUnlocked(feature.ToString(), DisplayNameTr(feature));
                GameEvents.RaiseToast($"{DisplayNameTr(feature)} açıldı.");
            }
            else
            {
                _unlocked.Add(feature);
            }
        }

        public static string DisplayNameTr(FeatureId feature)
        {
            switch (feature)
            {
                case FeatureId.Barracks: return "Kışla";
                case FeatureId.Research: return "İmparatorluk Araştırması";
                case FeatureId.HeroRecruitment: return "Kahraman Çağrısı";
                case FeatureId.WorldMap: return "Dünya Haritası";
                case FeatureId.BossRaids: return "Boss Akınları";
                case FeatureId.Alliances: return "İttifaklar";
                case FeatureId.Decrees: return "Dünya Fermanları";
                case FeatureId.RelicForging: return "Yadigâr Dövme";
                case FeatureId.Hospital: return "Şifa Ocağı";
                case FeatureId.RiverPass: return "Nehir Yolu";
                case FeatureId.Store: return "Mağaza";
                default: return feature.ToString();
            }
        }

        private int HqLevel()
        {
            return BuildingLevel("well");
        }

        private int BuildingLevel(string id)
        {
            if (_save?.Buildings == null) return id == "well" ? 1 : 0;
            for (int i = 0; i < _save.Buildings.Count; i++)
            {
                if (_save.Buildings[i].Id == id) return _save.Buildings[i].Level;
            }
            return id == "well" ? 1 : 0;
        }
    }
}
