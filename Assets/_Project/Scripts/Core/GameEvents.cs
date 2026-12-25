using System;
using RiverLord.Economy;

namespace RiverLord.Core
{
    /// <summary>
    /// Decoupled static event bus so economy, buildings, combat, cutscenes, territory,
    /// audio, and UI stay reactive without tight coupling.
    /// </summary>
    public static class GameEvents
    {
        // Economy & Resources
        public static event Action<ResourceType, long, long> OnResourceChanged;
        public static event Action<OfflineEarningsReport> OnOfflineEarningsGranted;

        // Timers & Queues
        public static event Action<ActiveTimer> OnTimerStarted;
        public static event Action<ActiveTimer> OnTimerUpdated;
        public static event Action<ActiveTimer> OnTimerCompleted;
        public static event Action<string> OnTimerCancelled;
        public static event Action<SpeedUpKind, int> OnSpeedUpChanged;

        // Buildings
        public static event Action<string, int> OnBuildingUpgradeStarted;
        public static event Action<string, int, int> OnBuildingUpgraded; // id, newLevel, visualTier
        public static event Action<string, int> OnBuildingMilestoneReached;

        // Research
        public static event Action<string, int> OnResearchStarted;
        public static event Action<string, int> OnResearchCompleted;

        // Territory
        public static event Action<int, string> OnTerritoryExpanded; // stage, displayName

        // Heroes & Combat
        public static event Action<string, int, int> OnHeroUpdated; // heroId, level, stars
        public static event Action<int, bool> OnExpeditionFinished; // stageNumber, victory
        public static event Action<string> OnBossMidBattleTrigger; // bossId at 50% HP

        // Cutscenes & Guide
        public static event Action<string> OnCutsceneStarted;
        public static event Action<string> OnCutsceneFinished;
        public static event Action<string> OnToastRequested;

        // Live-Ops
        public static event Action<int> OnPassPointsAdded;
        public static event Action<string> OnWeeklyEventChanged;
        public static event Action<string, string> OnFeatureUnlocked;

        public static void RaiseResourceChanged(ResourceType type, long oldVal, long newVal)
            => OnResourceChanged?.Invoke(type, oldVal, newVal);

        public static void RaiseOfflineEarningsGranted(OfflineEarningsReport report)
            => OnOfflineEarningsGranted?.Invoke(report);

        public static void RaiseTimerStarted(ActiveTimer timer) => OnTimerStarted?.Invoke(timer);
        public static void RaiseTimerUpdated(ActiveTimer timer) => OnTimerUpdated?.Invoke(timer);
        public static void RaiseTimerCompleted(ActiveTimer timer) => OnTimerCompleted?.Invoke(timer);
        public static void RaiseTimerCancelled(string timerId) => OnTimerCancelled?.Invoke(timerId);
        public static void RaiseSpeedUpChanged(SpeedUpKind kind, int newCount) => OnSpeedUpChanged?.Invoke(kind, newCount);

        public static void RaiseBuildingUpgradeStarted(string buildingId, int targetLevel)
            => OnBuildingUpgradeStarted?.Invoke(buildingId, targetLevel);

        public static void RaiseBuildingUpgraded(string buildingId, int newLevel, int visualTier)
            => OnBuildingUpgraded?.Invoke(buildingId, newLevel, visualTier);

        public static void RaiseBuildingMilestoneReached(string buildingId, int level)
            => OnBuildingMilestoneReached?.Invoke(buildingId, level);

        public static void RaiseResearchStarted(string techId, int targetLevel)
            => OnResearchStarted?.Invoke(techId, targetLevel);

        public static void RaiseResearchCompleted(string techId, int newLevel)
            => OnResearchCompleted?.Invoke(techId, newLevel);

        public static void RaiseTerritoryExpanded(int stage, string displayName)
            => OnTerritoryExpanded?.Invoke(stage, displayName);

        public static void RaiseHeroUpdated(string heroId, int level, int stars)
            => OnHeroUpdated?.Invoke(heroId, level, stars);

        public static void RaiseExpeditionFinished(int stageNumber, bool victory)
            => OnExpeditionFinished?.Invoke(stageNumber, victory);

        public static void RaiseBossMidBattleTrigger(string bossId)
            => OnBossMidBattleTrigger?.Invoke(bossId);

        public static void RaiseCutsceneStarted(string cutsceneId)
            => OnCutsceneStarted?.Invoke(cutsceneId);

        public static void RaiseCutsceneFinished(string cutsceneId)
            => OnCutsceneFinished?.Invoke(cutsceneId);

        public static void RaiseToast(string message)
            => OnToastRequested?.Invoke(message);

        public static void RaisePassPointsAdded(int totalPoints)
            => OnPassPointsAdded?.Invoke(totalPoints);

        public static void RaiseWeeklyEventChanged(string eventId)
            => OnWeeklyEventChanged?.Invoke(eventId);

        public static void RaiseFeatureUnlocked(string featureId, string displayNameTr)
            => OnFeatureUnlocked?.Invoke(featureId, displayNameTr);
    }
}
