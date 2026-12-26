using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Buildings
{
    public sealed class VillagePlotDef
    {
        public string CardId;
        public string BuildingId;
        public string TitleTr;
        public string Tab;
        public int MaxCopies;
        public ResourceType PreviewA;
        public ResourceType PreviewB;
        public Vector3 DefaultPos;
        public bool UniqueWorld;
    }

    /// <summary>
    /// Build-drawer cards mapped onto real village plots. Extra copies get their own ids.
    /// </summary>
    public static class VillagePlotCatalog
    {
        public static readonly VillagePlotDef[] All =
        {
            Card("warehouse", "warehouse", "Storehouse", "Ekonomi", 2, ResourceType.Food, ResourceType.Wood, new Vector3(-9.2f, 0f, 2.4f), false),
            Card("farm", "farm", "Çiftlik", "Ekonomi", 2, ResourceType.Food, ResourceType.Wood, new Vector3(-10.4f, 0f, -1.6f), false),
            Card("garden", "garden", "Bitki Bahçesi", "Ekonomi", 2, ResourceType.Food, ResourceType.Wood, new Vector3(-8.6f, 0f, -4.8f), false),
            Card("driftnet_fishery", "driftnet_fishery", "Driftnet Fishery", "Ekonomi", 1, ResourceType.Food, ResourceType.Wood, new Vector3(6.8f, 0f, 4.2f), true),
            Card("house", "house", "Konut", "Ekonomi", 2, ResourceType.Food, ResourceType.Wood, new Vector3(2.2f, 0f, -7.4f), false),
            Card("millhouse", "millhouse", "Millhouse", "Ekonomi", 1, ResourceType.Wood, ResourceType.Stone, new Vector3(-7.4f, 0f, 3.8f), true),
            Card("ironforge", "ironforge", "Ironforge", "Ekonomi", 1, ResourceType.Wood, ResourceType.Stone, new Vector3(4.6f, 0f, -3.2f), true),
            Card("clearwell", "clearwell", "Clearwell", "Ekonomi", 1, ResourceType.Wood, ResourceType.Stone, new Vector3(-3.6f, 0f, -1.2f), true),
            Card("riverhold_inn", "riverhold_inn", "Riverhold Inn", "Ekonomi", 1, ResourceType.Wood, ResourceType.Stone, new Vector3(-3.6f, 0f, -1.2f), true),
            Card("barracks", "barracks", "Barracks", "Askeriye", 1, ResourceType.Food, ResourceType.Wood, new Vector3(9.4f, 0f, -6.2f), false),
            Card("watchtower", "watchtower", "Watchtower", "Askeriye", 1, ResourceType.Wood, ResourceType.Stone, new Vector3(0.2f, 0f, -8.4f), true),
        };

        public static VillagePlotDef FindCard(string cardId)
        {
            cardId = BuildingIds.Canonical(cardId);
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].CardId == cardId) return All[i];
            }
            return null;
        }

        public static VillagePlotDef FindByBuilding(string buildingId)
        {
            buildingId = BuildingIds.Canonical(buildingId);
            for (int i = 0; i < All.Length; i++)
            {
                if (buildingId == All[i].BuildingId || buildingId.StartsWith(All[i].BuildingId + "_"))
                    return All[i];
            }
            return null;
        }

        public static int BuiltCount(VillagePlotDef def)
        {
            if (def == null || GameManager.Instance?.Buildings == null) return 0;
            int n = 0;
            for (int copy = 1; copy <= def.MaxCopies; copy++)
            {
                string id = CopyId(def, copy);
                if (GameManager.Instance.Buildings.GetLevel(id) > 0) n++;
            }
            return n;
        }

        public static string NextCopyId(VillagePlotDef def)
        {
            if (def == null) return null;
            for (int copy = 1; copy <= def.MaxCopies; copy++)
            {
                string id = CopyId(def, copy);
                if ((GameManager.Instance?.Buildings?.GetLevel(id) ?? 0) <= 0) return id;
            }
            return CopyId(def, def.MaxCopies);
        }

        public static string CopyId(VillagePlotDef def, int copy)
        {
            if (def.MaxCopies <= 1 || def.UniqueWorld) return def.BuildingId;
            return copy <= 1 ? def.BuildingId : def.BuildingId + "_" + copy;
        }

        public static int AffordableCount(string tab)
        {
            int n = 0;
            for (int i = 0; i < All.Length; i++)
            {
                if (!string.IsNullOrEmpty(tab) && All[i].Tab != tab) continue;
                string id = NextCopyId(All[i]);
                if (GameManager.Instance?.Buildings != null && GameManager.Instance.Buildings.CanAffordUpgrade(id)) n++;
                else if (BuiltCount(All[i]) < All[i].MaxCopies) n++;
            }
            return n;
        }

        public static void EnsureRuntimeDefinitions(BuildingManager buildings)
        {
            if (buildings == null) return;
            Add(buildings, "warehouse", "Kereste Deposu", "Kereste saklar ve atölyeyi besler.", ResourceType.Wood, 12f, 40, 10, 8);
            Add(buildings, "warehouse_2", "Kereste Deposu II", "İkinci kereste deposu.", ResourceType.Wood, 12f, 55, 14, 10);
            Add(buildings, "farm", "Çiftlik", "Tahıl üretir.", ResourceType.Food, 14f, 38, 18, 6);
            Add(buildings, "farm_2", "Çiftlik II", "İkinci çiftlik tarlası.", ResourceType.Food, 14f, 52, 22, 8);
            Add(buildings, "garden", "Bitki Bahçesi", "Şifalı ot ve erzak yetiştirir.", ResourceType.Food, 11f, 32, 16, 4);
            Add(buildings, "garden_2", "Bitki Bahçesi II", "İkinci bahçe.", ResourceType.Food, 11f, 46, 20, 6);
            Add(buildings, "house", "Konut", "Köylüleri barındırır.", ResourceType.Gold, 8f, 36, 20, 8);
            Add(buildings, "house_2", "Konut II", "İkinci konut.", ResourceType.Gold, 8f, 50, 24, 10);
            Add(buildings, "barracks", "Kışla", "Birlik talimi ve sefer hazırlığı.", ResourceType.Gold, 10f, 70, 40, 24);
        }

        public static Vector3 FindOpenSpot(Vector3 preferred)
        {
            var occupied = CollectOccupied();
            if (IsFree(preferred, occupied)) return preferred;
            for (int ring = 1; ring <= 8; ring++)
            {
                for (int i = 0; i < 10; i++)
                {
                    float ang = i * 36f * Mathf.Deg2Rad;
                    var p = preferred + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (ring * 2.4f);
                    p.x = Mathf.Clamp(p.x, -16f, 16f);
                    p.z = Mathf.Clamp(p.z, -14f, 12f);
                    if (IsFree(p, occupied)) return p;
                }
            }
            return preferred + new Vector3(3.2f, 0f, -2.4f);
        }

        public static bool IsBlocked(Vector3 pos)
        {
            return !IsFree(pos, CollectOccupied());
        }

        public static void RememberPlot(string id, Vector3 pos)
        {
            var save = SaveManager.Instance?.Data;
            if (save == null) return;
            save.BuildingPlots ??= new List<BuildingPlotSaveEntry>();
            for (int i = 0; i < save.BuildingPlots.Count; i++)
            {
                if (save.BuildingPlots[i].Id == id)
                {
                    save.BuildingPlots[i].X = pos.x;
                    save.BuildingPlots[i].Z = pos.z;
                    save.BuildingPlots[i].Placed = true;
                    return;
                }
            }
            save.BuildingPlots.Add(new BuildingPlotSaveEntry { Id = id, X = pos.x, Z = pos.z, Placed = true });
        }

        public static bool TryGetPlot(string id, out Vector3 pos)
        {
            pos = Vector3.zero;
            var save = SaveManager.Instance?.Data;
            if (save?.BuildingPlots == null) return false;
            for (int i = 0; i < save.BuildingPlots.Count; i++)
            {
                if (save.BuildingPlots[i].Id == id && save.BuildingPlots[i].Placed)
                {
                    pos = new Vector3(save.BuildingPlots[i].X, 0f, save.BuildingPlots[i].Z);
                    return true;
                }
            }
            return false;
        }

        private static List<Vector3> CollectOccupied()
        {
            var list = new List<Vector3>();
            var anchors = Object.FindObjectsByType<BuildingVisualAnchor>(FindObjectsSortMode.None);
            for (int i = 0; i < anchors.Length; i++)
            {
                if (anchors[i] != null) list.Add(anchors[i].transform.position);
            }
            return list;
        }

        private static bool IsFree(Vector3 pos, List<Vector3> occupied)
        {
            if (Mathf.Abs(pos.z - 9f) < 4.2f) return false;
            for (int i = 0; i < occupied.Count; i++)
            {
                Vector3 d = occupied[i] - pos;
                d.y = 0f;
                if (d.sqrMagnitude < 10.5f) return false;
            }
            return true;
        }

        private static void Add(BuildingManager buildings, string id, string name, string desc, ResourceType res,
            float prod, long g, long w, long s)
        {
            if (buildings.GetDefinition(id) != null) return;
            var so = ScriptableObject.CreateInstance<BuildingDataSO>();
            so.buildingId = id;
            so.displayNameTr = name;
            so.descriptionTr = desc;
            so.producedResource = res;
            so.baseProductionPerMin = prod;
            so.baseGoldCost = g;
            so.baseWoodCost = w;
            so.baseStoneCost = s;
            buildings.AddRuntimeDefinition(so);
        }

        private static VillagePlotDef Card(string card, string building, string title, string tab, int max,
            ResourceType a, ResourceType b, Vector3 pos, bool unique)
        {
            return new VillagePlotDef
            {
                CardId = card,
                BuildingId = building,
                TitleTr = title,
                Tab = tab,
                MaxCopies = max,
                PreviewA = a,
                PreviewB = b,
                DefaultPos = pos,
                UniqueWorld = unique
            };
        }
    }
}
