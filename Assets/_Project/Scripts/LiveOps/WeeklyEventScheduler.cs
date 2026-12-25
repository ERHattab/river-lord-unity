using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.LiveOps
{
    public enum WeeklyEventType
    {
        RiverCrisisDefense = 0,
        GrandBuildFestival = 1,
        HeroPowerSummit = 2
    }

    [Serializable]
    public struct DailyQuestDef
    {
        public string QuestId;
        public string TitleTr;
        public int PassPoints;
        public long GoldReward;
        public long DiamondReward;
    }

    /// <summary>
    /// Rotating weekly Crisis / Build / Hero Power events + local-date daily quests.
    /// </summary>
    public sealed class WeeklyEventScheduler : MonoBehaviour
    {
        private RiverLordSaveData _save;

        public WeeklyEventType ActiveWeeklyEvent { get; private set; }
        public string ActiveEventTitleTr { get; private set; }

        public readonly List<DailyQuestDef> DailyQuests = new List<DailyQuestDef>
        {
            new DailyQuestDef { QuestId = "dq_build_1", TitleTr = "Herhangi bir binayı 1 kez yükselt", PassPoints = 25, GoldReward = 120, DiamondReward = 10 },
            new DailyQuestDef { QuestId = "dq_research_1", TitleTr = "İmparatorluk araştırması başlat", PassPoints = 25, GoldReward = 140, DiamondReward = 10 },
            new DailyQuestDef { QuestId = "dq_expedition_1", TitleTr = "Vadi seferinde 1 zafer kazan", PassPoints = 30, GoldReward = 180, DiamondReward = 15 },
            new DailyQuestDef { QuestId = "dq_hero_1", TitleTr = "Bir kahramanın seviyesini veya teçhizatını artır", PassPoints = 20, GoldReward = 100, DiamondReward = 10 },
        };

        public void RefreshSchedule(RiverLordSaveData save)
        {
            _save = save;

            // Weekly rotation based on ISO week number
            int weekIndex = (DateTime.UtcNow.DayOfYear / 7) % 3;
            ActiveWeeklyEvent = (WeeklyEventType)weekIndex;
            ActiveEventTitleTr = ActiveWeeklyEvent switch
            {
                WeeklyEventType.RiverCrisisDefense => "Haftalık Etkinlik: Kara Baraj Krizi",
                WeeklyEventType.GrandBuildFestival => "Haftalık Etkinlik: Büyük İnşa Şenliği",
                WeeklyEventType.HeroPowerSummit => "Haftalık Etkinlik: Kahramanlar Zirvesi",
                _ => "Nehir Şenliği"
            };
            GameEvents.RaiseWeeklyEventChanged(ActiveWeeklyEvent.ToString());

            // Local-date daily quest reset
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (_save.LastDailyResetDate != today)
            {
                _save.LastDailyResetDate = today;
                _save.CompletedDailyQuestIds.Clear();
                _save.DailyReplayRewardsUsed = 0;
            }
        }

        public bool TryCompleteDailyQuest(string questId)
        {
            if (_save == null || _save.CompletedDailyQuestIds.Contains(questId)) return false;

            for (int i = 0; i < DailyQuests.Count; i++)
            {
                if (DailyQuests[i].QuestId == questId)
                {
                    var q = DailyQuests[i];
                    _save.CompletedDailyQuestIds.Add(questId);
                    GameManager.Instance.Resources.AddBundle(new ResourceBundle(gold: q.GoldReward, diamonds: q.DiamondReward));
                    GameManager.Instance.Pass?.AddPoints(q.PassPoints);
                    GameManager.Instance.Audio?.PlaySfx("coin");
                    GameEvents.RaiseToast($"Günlük görev tamamlandı: {q.TitleTr}");
                    return true;
                }
            }
            return false;
        }
    }
}
