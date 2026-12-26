using System;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Heroes;
using RiverLord.Progression;

namespace RiverLord.Story
{
    public enum QuestGoalKind
    {
        UpgradeBuilding = 0,
        ClearExpedition = 1,
        UnlockHero = 2,
        ExpandTerritory = 3,
        StartResearch = 4,
        ForgeGear = 5,
        ClaimDecree = 6,
        OpenFeature = 7
    }

    [Serializable]
    public sealed class GuidedQuest
    {
        public string questId;
        public StoryEra era;
        public string titleTr;
        public string hintTr;
        public string targetId;
        public QuestGoalKind kind;
        public string payload;
        public int requiredValue;
        public string cinematicId;
    }

    /// <summary>
    /// Always-on objective chain from minute 1 through Day 365+ and endless rule.
    /// Never ends on a chapter summary.
    /// </summary>
    public sealed class QuestGuidanceManager : MonoBehaviour
    {
        public static QuestGuidanceManager Instance { get; private set; }

        public GuidedQuest Current { get; private set; }
        public event Action<GuidedQuest> OnQuestChanged;

        public bool IsReadyToClaim => Current != null && IsComplete(Current) && !IsClaimed(Current.questId);

        private RiverLordSaveData _save;
        private float _refreshTimer;

        private void Awake()
        {
            Instance = this;
        }

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            Refresh();
        }

        private void Update()
        {
            _refreshTimer += Time.unscaledDeltaTime;
            if (_refreshTimer < 0.6f) return;
            _refreshTimer = 0f;
            Refresh();
        }

        public void Refresh()
        {
            var next = ResolveCurrent();
            bool changed = Current == null || next == null || Current.questId != next.questId;
            Current = next;
            if (changed)
            {
                OnQuestChanged?.Invoke(Current);
                if (Current != null && !string.IsNullOrEmpty(Current.cinematicId))
                {
                    SagaDirector.Instance?.TryPlay(Current.cinematicId);
                }
            }
        }

        public void TapCurrentObjective()
        {
            if (Current == null)
            {
                Current = BuildEndlessQuest();
            }

            var router = UnityEngine.Object.FindFirstObjectByType<UI.OneTapGuideRouter>();
            var hud = UnityEngine.Object.FindFirstObjectByType<UI.UIPanelController>();
            GameManager.Instance?.Audio?.PlaySfx("click");

            if (IsReadyToClaim)
            {
                ClaimCurrent();
                return;
            }

            switch (Current.kind)
            {
                case QuestGoalKind.UpgradeBuilding:
                    router?.RouteToTarget(Current.targetId, Current.titleTr);
                    int have = GameManager.Instance?.Buildings?.GetLevel(Current.payload) ?? 0;
                    if (have <= 0)
                    {
                        RiverLord.UI.VillageHudDirector.Instance?.BeginPlacementForQuest(Current.payload);
                    }
                    else
                    {
                        hud?.OpenBuildingUpgradeCard(Current.targetId);
                    }
                    break;
                case QuestGoalKind.ClearExpedition:
                    router?.RouteToTarget("watchtower", Current.titleTr);
                    hud?.OnClickQuickExpedition();
                    break;
                case QuestGoalKind.UnlockHero:
                    router?.RouteToTarget(Current.targetId, Current.titleTr);
                    hud?.OpenHeroCard(Current.payload);
                    TryUnlockHero(Current.payload);
                    break;
                case QuestGoalKind.ExpandTerritory:
                    router?.RouteToTarget("well", Current.titleTr);
                    GameManager.Instance?.Territory?.ExpandToStage(Current.requiredValue);
                    break;
                case QuestGoalKind.StartResearch:
                    hud?.OpenResearchCard();
                    break;
                case QuestGoalKind.ForgeGear:
                    hud?.OpenHeroCard(Current.payload);
                    if (GameManager.Instance.Heroes.TryForgeGear(Current.payload, GearSlot.Weapon, out string reason))
                        GameEvents.RaiseToast("Yadigâr dövüldü.");
                    else GameEvents.RaiseToast(reason);
                    break;
                case QuestGoalKind.ClaimDecree:
                    ClaimDailyDecree();
                    break;
                default:
                    router?.RouteToTarget(Current.targetId, Current.titleTr);
                    break;
            }

            Refresh();
        }

        public string TrackerLabelTr()
        {
            if (Current == null) return "Yol açık — yeni bir ferman bekle.";
            GetProgress(Current, out int cur, out int req);
            string mark = IsReadyToClaim ? "  ✓" : "";
            return $"{Current.titleTr} ({cur}/{req}){mark}";
        }

        public int ClaimableCount => IsReadyToClaim ? 1 : 0;

        public void GetProgress(GuidedQuest q, out int current, out int required)
        {
            current = 0;
            required = q != null ? Math.Max(1, q.requiredValue) : 1;
            var gm = GameManager.Instance;
            if (gm == null || q == null) return;
            switch (q.kind)
            {
                case QuestGoalKind.UpgradeBuilding:
                    current = gm.Buildings != null ? gm.Buildings.GetLevel(q.payload) : 0;
                    break;
                case QuestGoalKind.ClearExpedition:
                    current = gm.Expeditions != null ? gm.Expeditions.HighestClearedStage : 0;
                    break;
                case QuestGoalKind.UnlockHero:
                    var entry = gm.Heroes?.GetEntry(q.payload);
                    current = entry != null && entry.Unlocked ? 1 : 0;
                    required = 1;
                    break;
                case QuestGoalKind.ExpandTerritory:
                    current = gm.Territory != null ? gm.Territory.CurrentStage : 0;
                    break;
                case QuestGoalKind.StartResearch:
                    current = gm.Research != null ? gm.Research.GetLevel(q.payload) : 0;
                    break;
                case QuestGoalKind.ForgeGear:
                    var hero = gm.Heroes?.GetEntry(q.payload);
                    current = hero != null ? hero.WeaponEnhance : 0;
                    break;
                case QuestGoalKind.ClaimDecree:
                    current = _save != null && _save.LastDecreeClaimDate == UtcClock.TodayKey ? 1 : 0;
                    required = 1;
                    break;
            }
            current = Math.Min(current, required);
        }

        public bool ClaimCurrent()
        {
            if (!IsReadyToClaim || _save == null) return false;
            _save.ClaimedGuidedQuestIds ??= new System.Collections.Generic.List<string>();
            if (!_save.ClaimedGuidedQuestIds.Contains(Current.questId))
            {
                _save.ClaimedGuidedQuestIds.Add(Current.questId);
            }

            var reward = YearEconomyConfig.LoadOrFallback().DailyDecreeReward(GameManager.Instance?.LordshipDay ?? 1);
            GameManager.Instance.Resources.AddBundle(new RiverLord.Economy.ResourceBundle(
                gold: Math.Max(60, reward.Gold / 2),
                wood: 40,
                food: 40,
                diamonds: 8));
            if (SaveManager.Instance?.Data != null) SaveManager.Instance.Data.HeroXp += 180;
            GameManager.Instance.Pass?.AddPoints(12);
            GameEvents.RaiseToast("+180 EXP  +Kaynak");
            RiverLord.UI.VillageHudDirector.Instance?.ShowFloatingReward("+180 EXP", "+Kaynak");
            GameManager.Instance.Audio?.PlaySfx("coin");
            Refresh();
            return true;
        }

        private GuidedQuest ResolveCurrent()
        {
            var authored = AuthoredChain();
            for (int i = 0; i < authored.Length; i++)
            {
                if (!IsClaimed(authored[i].questId)) return authored[i];
            }
            var endless = BuildEndlessQuest();
            if (IsClaimed(endless.questId) && IsComplete(endless))
            {
                return BuildEndlessQuest();
            }
            return endless;
        }

        private bool IsClaimed(string questId)
        {
            return _save?.ClaimedGuidedQuestIds != null && _save.ClaimedGuidedQuestIds.Contains(questId);
        }

        private bool IsComplete(GuidedQuest q)
        {
            var gm = GameManager.Instance;
            if (gm == null || q == null) return false;
            switch (q.kind)
            {
                case QuestGoalKind.UpgradeBuilding:
                    return gm.Buildings != null && gm.Buildings.GetLevel(q.payload) >= q.requiredValue;
                case QuestGoalKind.ClearExpedition:
                    return gm.Expeditions != null && gm.Expeditions.HighestClearedStage >= q.requiredValue;
                case QuestGoalKind.UnlockHero:
                    var entry = gm.Heroes?.GetEntry(q.payload);
                    return entry != null && entry.Unlocked;
                case QuestGoalKind.ExpandTerritory:
                    return gm.Territory != null && gm.Territory.CurrentStage >= q.requiredValue;
                case QuestGoalKind.StartResearch:
                    return gm.Research != null && gm.Research.GetLevel(q.payload) >= q.requiredValue;
                case QuestGoalKind.ForgeGear:
                    var hero = gm.Heroes?.GetEntry(q.payload);
                    return hero != null && hero.WeaponEnhance >= q.requiredValue;
                case QuestGoalKind.ClaimDecree:
                    return _save != null && _save.LastDecreeClaimDate == UtcClock.TodayKey;
                default:
                    return false;
            }
        }

        private GuidedQuest[] AuthoredChain()
        {
            return new[]
            {
                Q("q_hq2", StoryEra.OpeningRaid, "Beylik Konağı'nı yükselt", "İlk taş senin elinde.", "riverhold_inn", QuestGoalKind.UpgradeBuilding, "riverhold_inn", 2),
                Q("q_pier", StoryEra.ValleyConsolidation, "İskeleyi ve balıkhaneyi onar", "Kıyı yeniden nefes alsın.", "camp", QuestGoalKind.UpgradeBuilding, "camp", 1, StorySagaCatalog.PierRestored.sequenceId),
                Q("q_hq3", StoryEra.ValleyConsolidation, "Beylik Konağı Sv.3", "Kışla sancağı görünsün.", "riverhold_inn", QuestGoalKind.UpgradeBuilding, "riverhold_inn", 3),
                Q("q_mill", StoryEra.ValleyConsolidation, "Kereste atölyesini ayağa kaldır", "Köprü kerestesi buradan çıkar.", "mill", QuestGoalKind.UpgradeBuilding, "mill", 1),
                Q("q_forge", StoryEra.ValleyConsolidation, "Demirci ocağını yak", "Kılıç yoksa merhamet de olmaz.", "forge", QuestGoalKind.UpgradeBuilding, "forge", 1, StorySagaCatalog.BridgeAndForge.sequenceId),
                Q("q_exp1", StoryEra.ValleyConsolidation, "İlk vadi seferini kazan", "Kurt izleri güneyde.", "watchtower", QuestGoalKind.ClearExpedition, "1", 1),
                Q("q_bram", StoryEra.ValleyConsolidation, "Bram'ı saflara kat", "Set ustası taşı bekliyor.", "levee", QuestGoalKind.UnlockHero, "bram", 1),
                Q("q_levee", StoryEra.ValleyConsolidation, "Taş ocağını aç", "Surlar bu taşla yükselir.", "levee", QuestGoalKind.UpgradeBuilding, "levee", 1),
                Q("q_tower", StoryEra.ValleyConsolidation, "Gözetleme kulesini dik", "Gece kurtları kule ister.", "watchtower", QuestGoalKind.UpgradeBuilding, "watchtower", 1, StorySagaCatalog.WatchtowerWolves.sequenceId),
                Q("q_sera", StoryEra.ValleyConsolidation, "Sera'yı saflara kat", "Kıyı okçusu kulede bekler.", "watchtower", QuestGoalKind.UnlockHero, "sera", 1),
                Q("q_exp3", StoryEra.ValleyConsolidation, "Nehir haydutlarını dağıt", "Sis içindeki kayıkları kır.", "watchtower", QuestGoalKind.ClearExpedition, "3", 3, StorySagaCatalog.RiverBandits.sequenceId),
                Q("q_alp", StoryEra.ValleyConsolidation, "Lord'u saflara kat", "Komutan atını bekliyor.", "watchtower", QuestGoalKind.UnlockHero, "alparslan", 1),
                Q("q_elara", StoryEra.ValleyConsolidation, "Elara'yı saflara kat", "Pınar kâhini suyu okur.", "well", QuestGoalKind.UnlockHero, "elara", 1),
                Q("q_hq4", StoryEra.ValleyConsolidation, "Beylik Konağı Sv.4", "Araştırma masası açılsın.", "riverhold_inn", QuestGoalKind.UpgradeBuilding, "riverhold_inn", 4),
                Q("q_research", StoryEra.ValleyConsolidation, "İlk araştırmayı başlat", "Su çarkı dişlileri.", "well", QuestGoalKind.StartResearch, "eco_waterwheel", 1),
                Q("q_terr2", StoryEra.ValleyConsolidation, "Doğu taş bendini aç", "Pus çekilsin.", "levee", QuestGoalKind.ExpandTerritory, "2", 2),
                Q("q_hq8", StoryEra.RivalWarlords, "Beylik Konağı Sv.8", "Boss akını kapısı.", "riverhold_inn", QuestGoalKind.UpgradeBuilding, "riverhold_inn", 8),
                Q("q_exp10", StoryEra.RivalWarlords, "Baraj bekçisine meydan oku", "Kaynak yukarıda kesildi.", "watchtower", QuestGoalKind.ClearExpedition, "10", 10, StorySagaCatalog.DamSiege.sequenceId),
                Q("q_terr4", StoryEra.RivalWarlords, "Yukarı baraj kapısını aç", "Yeni vadi sisin ardında.", "watchtower", QuestGoalKind.ExpandTerritory, "4", 4),
                Q("q_exp20", StoryEra.RivalWarlords, "Demir savaş beylerini kır", "Doğu geçidi düşmeli.", "watchtower", QuestGoalKind.ClearExpedition, "20", 20, StorySagaCatalog.IronWarlords.sequenceId),
                Q("q_hq14", StoryEra.ImperialAscent, "Beylik Konağı Sv.14", "Ferman salonu açılsın.", "riverhold_inn", QuestGoalKind.UpgradeBuilding, "riverhold_inn", 14),
                Q("q_exp40", StoryEra.ImperialAscent, "Wyvern Hükümdarı'na yürü", "Gök yarıldı.", "watchtower", QuestGoalKind.ClearExpedition, "40", 40, StorySagaCatalog.WyvernSovereign.sequenceId),
                Q("q_relic", StoryEra.ImperialAscent, "Lord'un yadigârını döv", "Yadigâr ocağı seni bekler.", "forge", QuestGoalKind.ForgeGear, "alparslan", 1),
                Q("q_hq20", StoryEra.ImperialAscent, "Beylik Konağı Sv.20", "İmparatorluk silueti.", "riverhold_inn", QuestGoalKind.UpgradeBuilding, "riverhold_inn", 20),
                Q("q_decree", StoryEra.ImperialAscent, "Günün dünya fermanını oku", "Hüküm her sabah yenilenir.", "well", QuestGoalKind.ClaimDecree, "decree", 1, StorySagaCatalog.ImperialDecree.sequenceId),
                Q("q_hq30", StoryEra.EndlessRule, "Beylik Konağı Sv.30", "Bir yıllık taş tamamlanır.", "riverhold_inn", QuestGoalKind.UpgradeBuilding, "riverhold_inn", 30),
            };
        }

        private GuidedQuest BuildEndlessQuest()
        {
            var gm = GameManager.Instance;
            int day = gm != null ? gm.LordshipDay : 1;
            int hq = gm?.Buildings != null ? gm.Buildings.GetLevel("riverhold_inn") : 1;
            int exp = gm?.Expeditions != null ? gm.Expeditions.HighestClearedStage : 0;
            int terr = gm?.Territory != null ? gm.Territory.CurrentStage : 0;

            if (_save != null && _save.LastDecreeClaimDate != UtcClock.TodayKey && day >= 2)
            {
                return Q("q_daily_decree_" + UtcClock.TodayKey, StoryEra.EndlessRule,
                    "Günün fermanını mühürle", "Hüküm durmaz.", "well", QuestGoalKind.ClaimDecree, "decree", 1);
            }

            if (hq < 100)
            {
                int next = hq + 1;
                return Q("q_endless_hq_" + next, StoryEra.EndlessRule,
                    $"Beylik Konağı Sv.{next}", "İmparatorluk taşı yükselmeye devam eder.",
                    "riverhold_inn", QuestGoalKind.UpgradeBuilding, "riverhold_inn", next);
            }

            if (terr < 8)
            {
                int nextTerr = terr + 1;
                return Q("q_endless_terr_" + nextTerr, StoryEra.EndlessRule,
                    $"Sınır bölgesi {nextTerr} açılsın", "Pus her zaferde biraz daha çekilir.",
                    "watchtower", QuestGoalKind.ExpandTerritory, nextTerr.ToString(), nextTerr);
            }

            int nextStage = exp + 1;
            return Q("q_endless_exp_" + nextStage, StoryEra.EndlessRule,
                $"Sonsuz vadi seferi {nextStage}", "Fetih bitmez. Yeni sancak ufukta.",
                "watchtower", QuestGoalKind.ClearExpedition, nextStage.ToString(), nextStage);
        }

        private void TryUnlockHero(string heroId)
        {
            var heroes = GameManager.Instance?.Heroes;
            if (heroes == null) return;
            var entry = heroes.GetEntry(heroId);
            if (entry != null && entry.Unlocked) return;
            if (heroes.TryStarUpHero(heroId, out string reason))
            {
                GameEvents.RaiseToast("Yeni yoldaş saflara katıldı.");
            }
            else
            {
                GameEvents.RaiseToast(reason);
            }
        }

        private void ClaimDailyDecree()
        {
            if (_save == null) return;
            if (_save.LastDecreeClaimDate == UtcClock.TodayKey)
            {
                GameEvents.RaiseToast("Bugünün fermanı zaten mühürlendi. Yarın yeni hüküm iner.");
                return;
            }

            int day = GameManager.Instance != null ? GameManager.Instance.LordshipDay : 1;
            var reward = YearEconomyConfig.LoadOrFallback().DailyDecreeReward(day);
            GameManager.Instance.Resources.AddBundle(reward);
            _save.LastDecreeClaimDate = UtcClock.TodayKey;
            GameManager.Instance.Pass?.AddPoints(20);
            GameEvents.RaiseToast($"Ferman mühürlendi. Gün {day} hükmü indi.");
        }

        private static GuidedQuest Q(string id, StoryEra era, string title, string hint, string target,
            QuestGoalKind kind, string payload, int required, string cinematic = null)
        {
            return new GuidedQuest
            {
                questId = id,
                era = era,
                titleTr = title,
                hintTr = hint,
                targetId = target,
                kind = kind,
                payload = payload,
                requiredValue = required,
                cinematicId = cinematic
            };
        }
    }
}
