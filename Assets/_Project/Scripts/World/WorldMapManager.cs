using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.Feel;
using RiverLord.Progression;
using RiverLord.Retention;
using RiverLord.Village;

namespace RiverLord.WorldMap
{
    public enum WorldNodeKind
    {
        Resource = 0,
        Bandit = 1,
        Fortress = 2,
        Boss = 3
    }

    public sealed class WorldNodeDef
    {
        public string Id;
        public string TitleTr;
        public string DetailTr;
        public WorldNodeKind Kind;
        public int RequiredTerritory;
        public int RecommendedPower;
        public float MapX;
        public float MapY;
        public double MarchSeconds;
        public double BattleSeconds;
        public int EnergyCost;
    }

    /// <summary>
    /// Valley & world map expeditions with UTC march/battle timers, squad power checks,
    /// and Savaş Raporu mail on return.
    /// </summary>
    public sealed class WorldMapManager : MonoBehaviour
    {
        public static WorldMapManager Instance { get; private set; }

        public static readonly WorldNodeDef[] Nodes =
        {
            new WorldNodeDef { Id = "node_farm", TitleTr = "Tahıl Tarlası", DetailTr = "Vadi kıyısındaki bereketli tarla.", Kind = WorldNodeKind.Resource, RequiredTerritory = 0, RecommendedPower = 40, MapX = 0.22f, MapY = 0.28f, MarchSeconds = 18, BattleSeconds = 8, EnergyCost = 6 },
            new WorldNodeDef { Id = "node_timber", TitleTr = "Kereste Kampı", DetailTr = "Nehir kenarı oduncu kampı.", Kind = WorldNodeKind.Resource, RequiredTerritory = 0, RecommendedPower = 55, MapX = 0.38f, MapY = 0.46f, MarchSeconds = 22, BattleSeconds = 8, EnergyCost = 6 },
            new WorldNodeDef { Id = "node_bandit_1", TitleTr = "Haydut Kampı", DetailTr = "Kuzey geçidini tutan haydutlar.", Kind = WorldNodeKind.Bandit, RequiredTerritory = 1, RecommendedPower = 90, MapX = 0.30f, MapY = 0.68f, MarchSeconds = 28, BattleSeconds = 10, EnergyCost = 8 },
            new WorldNodeDef { Id = "node_stone", TitleTr = "Taş Sırtı", DetailTr = "Doğu yamacındaki taş damarı.", Kind = WorldNodeKind.Resource, RequiredTerritory = 2, RecommendedPower = 120, MapX = 0.62f, MapY = 0.40f, MarchSeconds = 32, BattleSeconds = 9, EnergyCost = 8 },
            new WorldNodeDef { Id = "node_bandit_2", TitleTr = "Gece Baskını", DetailTr = "Güney tepedeki yağmacı yuvası.", Kind = WorldNodeKind.Bandit, RequiredTerritory = 3, RecommendedPower = 170, MapX = 0.48f, MapY = 0.18f, MarchSeconds = 36, BattleSeconds = 12, EnergyCost = 10 },
            new WorldNodeDef { Id = "node_dam", TitleTr = "Baraj Muhafız Kalesi", DetailTr = "Yukarı barajı tutan muhafız kalesi.", Kind = WorldNodeKind.Fortress, RequiredTerritory = 4, RecommendedPower = 280, MapX = 0.52f, MapY = 0.78f, MarchSeconds = 48, BattleSeconds = 16, EnergyCost = 12 },
            new WorldNodeDef { Id = "node_canyon", TitleTr = "Gümüş Kanyon Kampı", DetailTr = "Kanyon ağzındaki kaynak muhafızları.", Kind = WorldNodeKind.Bandit, RequiredTerritory = 6, RecommendedPower = 380, MapX = 0.18f, MapY = 0.82f, MarchSeconds = 56, BattleSeconds = 16, EnergyCost = 12 },
            new WorldNodeDef { Id = "node_wyvern", TitleTr = "Wyvern Hükümdarı İni", DetailTr = "İmparatorluk ucundaki wyvern yuvası.", Kind = WorldNodeKind.Boss, RequiredTerritory = 8, RecommendedPower = 520, MapX = 0.78f, MapY = 0.86f, MarchSeconds = 70, BattleSeconds = 22, EnergyCost = 16 },
        };

        private RiverLordSaveData _save;
        private float _tick;

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            if (_save == null) return;
            _save.WorldMarches ??= new List<RiverLord.Core.WorldMarchSaveEntry>();
            _save.ClearedWorldNodeIds ??= new List<string>();
            ProcessCompletedMarches(offline: true);
        }

        private void Update()
        {
            _tick += Time.unscaledDeltaTime;
            if (_tick < 0.25f) return;
            _tick = 0f;
            ProcessCompletedMarches(offline: false);
        }

        public int TerritoryStage => _save?.TerritoryStage ?? GameManager.Instance?.Territory?.CurrentStage ?? 0;

        public bool IsUnlocked(WorldNodeDef node)
        {
            if (node == null) return false;
            if (node.RequiredTerritory <= 0) return true;
            return TerritoryStage >= node.RequiredTerritory;
        }

        public bool IsCleared(string nodeId)
        {
            return _save?.ClearedWorldNodeIds != null && _save.ClearedWorldNodeIds.Contains(nodeId);
        }

        public RiverLord.Core.WorldMarchSaveEntry ActiveMarch
        {
            get
            {
                if (_save?.WorldMarches == null) return null;
                for (int i = 0; i < _save.WorldMarches.Count; i++)
                {
                    if (_save.WorldMarches[i] != null && !_save.WorldMarches[i].Resolved)
                        return _save.WorldMarches[i];
                }
                return null;
            }
        }

        public static WorldNodeDef Find(string id)
        {
            for (int i = 0; i < Nodes.Length; i++)
            {
                if (Nodes[i].Id == id) return Nodes[i];
            }
            return null;
        }

        public int ComputeSquadPower(IList<string> heroIds)
        {
            var heroes = GameManager.Instance?.Heroes;
            if (heroes == null || heroIds == null) return 0;
            int power = 0;
            for (int i = 0; i < heroIds.Count; i++)
            {
                power += heroes.GetHeroPower(heroIds[i]);
            }
            return Mathf.Max(0, power);
        }

        public bool TryDispatch(string nodeId, List<string> heroIds, out string reason)
        {
            reason = null;
            var node = Find(nodeId);
            if (_save == null || node == null)
            {
                reason = "Hedef bulunamadı.";
                return false;
            }
            if (!IsUnlocked(node))
            {
                reason = "Bu bölge hâlâ sis altında. Önce vadiyi genişlet.";
                return false;
            }
            if (ActiveMarch != null)
            {
                reason = "Birlik zaten yolda. Sefer bitince yeniden gönder.";
                return false;
            }
            if (heroIds == null || heroIds.Count == 0)
            {
                reason = "En az bir kahraman seç.";
                return false;
            }

            var features = GameManager.Instance?.Features;
            if (features != null && node.RequiredTerritory >= 4 && !features.IsUnlocked(FeatureId.WorldMap) && TerritoryStage < 4)
            {
                reason = features.LockedReasonTr(FeatureId.WorldMap);
                return false;
            }

            if (LordVitalsManager.Instance != null && !LordVitalsManager.Instance.TrySpendEnergy(node.EnergyCost, out reason))
            {
                return false;
            }

            int power = ComputeSquadPower(heroIds);
            var now = UtcClock.Now;
            var march = new RiverLord.Core.WorldMarchSaveEntry
            {
                MarchId = "march_" + node.Id + "_" + now.UtcTicks,
                NodeId = node.Id,
                HeroIdsCsv = string.Join(",", heroIds),
                SquadPower = power,
                DepartUtcTicks = now.UtcTicks,
                ArriveUtcTicks = now.AddSeconds(node.MarchSeconds).UtcTicks,
                BattleEndUtcTicks = now.AddSeconds(node.MarchSeconds + node.BattleSeconds).UtcTicks,
                Resolved = false
            };
            _save.WorldMarches.Insert(0, march);
            GameFeelManager.Instance?.Tap();
            GameEvents.RaiseToast(node.TitleTr + " için birlik yola çıktı.");
            SaveManager.Instance?.SaveLocal();
            return true;
        }

        public string MarchStatusTr()
        {
            var march = ActiveMarch;
            if (march == null) return "Birlik köyde bekliyor.";
            var node = Find(march.NodeId);
            string name = node != null ? node.TitleTr : march.NodeId;
            double toArrive = UtcClock.RemainingSeconds(march.ArriveUtcTicks);
            double toEnd = UtcClock.RemainingSeconds(march.BattleEndUtcTicks);
            if (toArrive > 0.05) return name + " yürüyüşü  " + Format(toArrive);
            if (toEnd > 0.05) return name + " savaşı  " + Format(toEnd);
            return name + " dönüşü hazırlanıyor.";
        }

        public void ProcessCompletedMarches(bool offline)
        {
            if (_save?.WorldMarches == null) return;
            for (int i = 0; i < _save.WorldMarches.Count; i++)
            {
                var march = _save.WorldMarches[i];
                if (march == null || march.Resolved) continue;
                if (UtcClock.RemainingSeconds(march.BattleEndUtcTicks) > 0.05) continue;
                ResolveMarch(march, offline);
            }
        }

        private void ResolveMarch(RiverLord.Core.WorldMarchSaveEntry march, bool offline)
        {
            var node = Find(march.NodeId);
            march.Resolved = true;
            if (node == null) return;

            bool victory = march.SquadPower >= Mathf.RoundToInt(node.RecommendedPower * 0.88f);
            var loot = BuildLoot(node, victory);
            string report = BuildReport(node, march, victory, loot);
            MailInboxManager.Instance?.PushWorldBattleReport(node, victory, loot, report);

            if (victory)
            {
                _save.ClearedWorldNodeIds ??= new List<string>();
                if (!_save.ClearedWorldNodeIds.Contains(node.Id)) _save.ClearedWorldNodeIds.Add(node.Id);
                GameManager.Instance?.Audio?.PlaySfx("victory");
            }
            else
            {
                GameFeelManager.Instance?.BossHit();
            }

            if (offline)
            {
                OfflineCatchUpManager.Instance?.NoteCompleted(victory
                    ? node.TitleTr + " seferi zaferle bitti"
                    : node.TitleTr + " seferinden geri çekilindi");
            }
            else
            {
                GameEvents.RaiseToast(victory ? node.TitleTr + " zafer raporu postaya düştü." : node.TitleTr + " raporu postaya düştü.");
            }

            GameManager.Instance?.Features?.Recalculate();
            GameManager.Instance?.Quests?.Refresh();
        }

        private static ResourceBundle BuildLoot(WorldNodeDef node, bool victory)
        {
            if (!victory)
            {
                return new ResourceBundle(gold: 20, food: 15);
            }

            float lootMult = GameManager.Instance?.Research != null ? GameManager.Instance.Research.GetLootMultiplier() : 1f;
            long gold = (long)Math.Round((40 + node.RecommendedPower * 0.6f) * lootMult);
            long wood = node.Kind == WorldNodeKind.Resource ? (long)Math.Round(50 * lootMult) : 18;
            long stone = node.Kind == WorldNodeKind.Fortress || node.Id == "node_stone" ? (long)Math.Round(46 * lootMult) : 12;
            long food = node.Id == "node_farm" ? (long)Math.Round(70 * lootMult) : 22;
            long diamonds = node.Kind == WorldNodeKind.Boss ? 30 : node.Kind == WorldNodeKind.Fortress ? 12 : 4;
            long shards = node.Kind == WorldNodeKind.Boss ? 6 : 1;
            return new ResourceBundle(gold: gold, wood: wood, stone: stone, food: food, diamonds: diamonds, heroShards: shards);
        }

        private static string BuildReport(WorldNodeDef node, RiverLord.Core.WorldMarchSaveEntry march, bool victory, ResourceBundle loot)
        {
            string outcome = victory ? "ZAFER" : "GERİ ÇEKİLME";
            return $"{node.TitleTr}\nSonuç: {outcome}\nBirlik gücü: {march.SquadPower}\nÖnerilen güç: {node.RecommendedPower}\nKahramanlar: {march.HeroIdsCsv}\nGanimet: Altın {loot.Gold} · Kereste {loot.Wood} · Taş {loot.Stone} · Tahıl {loot.Food} · Elmas {loot.Diamonds}";
        }

        public static string Format(double seconds)
        {
            if (seconds <= 0) return "00:00";
            var ts = TimeSpan.FromSeconds(seconds);
            return $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
        }
    }
}
