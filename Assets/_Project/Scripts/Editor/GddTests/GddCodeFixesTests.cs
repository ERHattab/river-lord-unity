using System.Linq;
using NUnit.Framework;
using UnityEngine;
using RiverLord.Buildings;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.Story;
using RiverLord.Progression;

namespace RiverLord.Tests
{
    public sealed class GddCodeFixesTests
    {
        [Test]
        public void HospitalDirectorIsRemoved()
        {
            var t = System.AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } })
                .FirstOrDefault(x => x.Name == "HospitalDirector");
            Assert.IsNull(t, "HospitalDirector must be removed");
            Assert.IsNull(typeof(HeroSaveEntry).GetField("Wounded"), "Wounded save flag must be removed");
            Assert.IsFalse(System.Enum.GetNames(typeof(FeatureId)).Contains("Hospital"));
        }

        [Test]
        public void LegacyBuildingIdsMapToGddIds()
        {
            Assert.AreEqual("clearwell", BuildingIds.Canonical("well"));
            Assert.AreEqual("millhouse", BuildingIds.Canonical("mill"));
            Assert.AreEqual("broken_weirs", BuildingIds.Canonical("levee"));
            Assert.AreEqual("driftnet_fishery", BuildingIds.Canonical("camp"));
            Assert.AreEqual("ironforge", BuildingIds.Canonical("forge"));
            Assert.AreEqual("Clearwell", BuildingIds.DisplayName("well"));
            Assert.AreEqual("Millhouse", BuildingIds.DisplayName("mill"));
            Assert.AreEqual("Broken Weirs", BuildingIds.DisplayName("levee"));
        }

        [Test]
        public void LegacyWellMainLevelMovesToRiverholdInn()
        {
            var save = new RiverLordSaveData();
            save.Buildings.Add(new BuildingSaveEntry { Id = "well", Level = 6, AssignedWorkers = 1 });
            save.Buildings.Add(new BuildingSaveEntry { Id = "mill", Level = 2 });
            BuildingManager.MigrateLegacyBuildingIds(save);
            var inn = save.Buildings.First(b => b.Id == "riverhold_inn");
            Assert.AreEqual(6, inn.Level);
            var well = save.Buildings.First(b => b.Id == "clearwell");
            Assert.AreEqual(0, well.Level);
            Assert.IsTrue(save.Buildings.Any(b => b.Id == "millhouse" && b.Level == 2));
            Assert.IsFalse(save.Buildings.Any(b => b.Id == "well" || b.Id == "mill"));
        }

        [Test]
        public void FishLoopDataLoadsAndMatchesBalance()
        {
            FishLoop.Load();
            var d = FishLoop.Data;
            Assert.AreEqual("driftnet_fishery", d.producerBuildingId);
            Assert.AreEqual(18, FishLoop.InnUpgradeFishCost(1));
            Assert.AreEqual(30, FishLoop.InnUpgradeFishCost(2));
            Assert.AreEqual(34, FishLoop.InnUpgradeFishCost(3));
            Assert.AreEqual(85, FishLoop.InnUpgradeFishCost(4));
            Assert.AreEqual(389, FishLoop.InnUpgradeFishCost(10));
            Assert.AreEqual(10476, FishLoop.InnUpgradeFishCost(100));
            Assert.AreEqual(1, FishLoop.SlotsForBuildingLevel(1));
            Assert.AreEqual(1, FishLoop.SlotsForBuildingLevel(14));
            Assert.AreEqual(2, FishLoop.SlotsForBuildingLevel(15));
            Assert.AreEqual(6, FishLoop.SlotsForBuildingLevel(320));
            Assert.AreEqual(42.0, FishLoop.BaseFishPerHour(1), 1e-6);
            double expectedLv1 = 70.0 * FishLoop.BuildingLevelMultiplier(1) * 1.0 * FishLoop.WorkerMultiplier(1);
            Assert.AreEqual(70.21875, expectedLv1, 1e-9);
            Assert.AreEqual(expectedLv1, FishLoop.FisheryPerHour(1, 1, 1, 2), 1e-6);
            Assert.AreEqual(0.0, FishLoop.FisheryPerHour(1, 0, 1, 2), 1e-6);
            Assert.AreEqual(4, FishLoop.CatchFillets(false));
            Assert.AreEqual(8, FishLoop.CatchFillets(true));
        }

        [Test]
        public void FishProductionIsSavedAndCapped()
        {
            var save = new RiverLordSaveData();
            save.Buildings.Add(new BuildingSaveEntry { Id = "riverhold_inn", Level = 3 });
            FishLoop.EnsureSave(save);
            save.Fish = 0;
            long added = FishLoop.Produce(save, 3600.0);
            long expected = (long)System.Math.Floor(FishLoop.BaseFishPerHour(3));
            Assert.AreEqual(expected, added);
            Assert.AreEqual(expected, save.Fish);
            save.Fish = FishLoop.StorageCap(3, 0) + 10;
            Assert.AreEqual(0, FishLoop.Produce(save, 3600.0));
        }

        [Test]
        public void StoryDataLoadsInEnglishWithTurkishTable()
        {
            WitheredRiverStory.Reload();
            var d = WitheredRiverStory.Data;
            Assert.IsNotNull(d);
            Assert.AreEqual("The Withered River", d.titleEn);
            Assert.AreEqual("alparslan", d.mainHeroId);
            Assert.AreEqual("Lord", d.mainHeroDisplayName);
            Assert.AreEqual("alparslan.glb", d.mainHeroModel);
            var opening = WitheredRiverStory.FindScene("opening");
            Assert.IsNotNull(opening);
            Assert.IsTrue(opening.advanceOnTapOnly);
            Assert.IsFalse(opening.allowSkip);
            Assert.AreEqual(7, opening.lines.Length);
            Assert.AreEqual("This place… used to be a river.", opening.lines[0].lineEn);
            Assert.IsFalse(string.IsNullOrEmpty(opening.lines[0].lineTr));
            foreach (var boss in new[] { "ulgar", "rusk", "dagan", "skarn", "grimmor", "corvus_vane", "varek" })
            {
                Assert.IsNotNull(WitheredRiverStory.BattleIntro(boss), boss + " intro");
                Assert.IsNotNull(WitheredRiverStory.BattleOutro(boss), boss + " outro");
            }
            Assert.AreEqual("Corvus Vane", WitheredRiverStory.CharacterName("corvus_vane"));
            string all = JsonUtility.ToJson(d);
            Assert.IsFalse(all.Contains("Sable Vane"));
            Assert.IsFalse(all.Contains("Nehir Beyi"));
            Assert.IsFalse(opening.stages.Any(s => s.note.ToLower().Contains("horseback")));
        }

        [Test]
        public void OpeningCardsAdvanceOnlyOnTap()
        {
            WitheredRiverStory.Reload();
            var cursor = new DialogueCardCursor(WitheredRiverStory.FindScene("opening"));
            Assert.IsTrue(cursor.TapOnly);
            Assert.AreEqual(0, cursor.Index);
            cursor.Tick(600f);
            Assert.AreEqual(0, cursor.Index, "time must not advance a tap-only card");
            cursor.Tap();
            Assert.AreEqual(1, cursor.Index);
            for (int i = 0; i < 10; i++) cursor.Tap();
            Assert.IsTrue(cursor.Finished);
        }
    }
}
