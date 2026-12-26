using System;

namespace RiverLord.Buildings
{
    /// <summary>
    /// Canonical building ids from the GDD "The Withered River" (section 7).
    /// The GDD card-name note says the legacy ids mean: well = Clearwell (water),
    /// mill = Millhouse (grain and bread), levee = Broken Weirs repair (not a building).
    /// "camp" is the fishery (Driftnet Fishery) and "forge" is Ironforge.
    /// The legacy "well" plot also carried the main level in old code, so on migration its
    /// level moves to the Riverhold Inn entry (the GDD main level) and Clearwell starts ruined.
    /// </summary>
    public static class BuildingIds
    {
        public const string RiverholdInn = "riverhold_inn";
        public const string DriftnetFishery = "driftnet_fishery";
        public const string TimberCamp = "timber_camp";
        public const string Millhouse = "millhouse";
        public const string Clearwell = "clearwell";
        public const string StoneQuarry = "stone_quarry";
        public const string Storehouse = "storehouse";
        public const string Watchtower = "watchtower";
        public const string Ironforge = "ironforge";
        public const string Barracks = "barracks";
        public const string RiversideMarket = "riverside_market";
        public const string Riverwall = "riverwall";
        public const string BrokenWeirs = "broken_weirs";

        public const string LegacyWell = "well";
        public const string LegacyFishery = "camp";
        public const string LegacyMill = "mill";
        public const string LegacyLevee = "levee";
        public const string LegacyForge = "forge";

        /// <summary>Main level building (GDD: Riverhold Inn level is the main level).</summary>
        public const string Headquarters = RiverholdInn;

        public static string Canonical(string id)
        {
            if (string.IsNullOrEmpty(id)) return id;
            switch (id)
            {
                case LegacyWell: return Clearwell;
                case LegacyFishery: return DriftnetFishery;
                case LegacyMill: return Millhouse;
                case LegacyLevee: return BrokenWeirs;
                case LegacyForge: return Ironforge;
            }
            return id;
        }

        /// <summary>Id understood by the procedural visual factory (keeps existing models).</summary>
        public static string LegacyVisual(string id)
        {
            if (string.IsNullOrEmpty(id)) return id;
            switch (id)
            {
                case Clearwell: return LegacyWell;
                case RiverholdInn: return LegacyWell;
                case DriftnetFishery: return LegacyFishery;
                case Millhouse: return LegacyMill;
                case TimberCamp: return LegacyMill;
                case BrokenWeirs: return LegacyLevee;
                case StoneQuarry: return LegacyLevee;
                case Ironforge: return LegacyForge;
            }
            return id;
        }

        public static bool IsHeadquarters(string id) => Canonical(id) == RiverholdInn;

        public static string DisplayName(string id)
        {
            switch (Canonical(id))
            {
                case RiverholdInn: return "Riverhold Inn";
                case DriftnetFishery: return "Driftnet Fishery";
                case TimberCamp: return "Timber Camp";
                case Millhouse: return "Millhouse";
                case Clearwell: return "Clearwell";
                case StoneQuarry: return "Stone Quarry";
                case Storehouse: return "Storehouse";
                case Watchtower: return "Watchtower";
                case Ironforge: return "Ironforge";
                case Barracks: return "Barracks";
                case RiversideMarket: return "Riverside Market";
                case Riverwall: return "Riverwall";
                case BrokenWeirs: return "Broken Weirs";
                default: return null;
            }
        }
    }
}
