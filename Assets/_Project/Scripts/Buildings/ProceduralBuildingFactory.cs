using UnityEngine;
using RiverLord.Art;
using RiverLord.Combat;
using RiverLord.World;

namespace RiverLord.Buildings
{
    /// <summary>
    /// Multi-part medieval buildings with stone foundations, half-timber walls, pitched roofs,
    /// glowing windows, banners, chimneys, waterwheels, forge embers, and level-tier dressing.
    /// </summary>
    public static class ProceduralBuildingFactory
    {
        public static void Rebuild(Transform visualRoot, string buildingId, int level)
        {
            if (visualRoot == null) return;
            for (int i = visualRoot.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(visualRoot.GetChild(i).gameObject);
            }

            string envId = EnvironmentIdFor(buildingId);
            var imported = StudioArtSpawner.TrySpawnEnvironment(envId, visualRoot, Vector3.zero);
            if (imported != null)
            {
                DressTier(visualRoot, buildingId, level);
                return;
            }

            string glb = AssetOverrideRegistry.ResolveEnvironmentGlbPath(envId);
            if (!string.IsNullOrEmpty(glb))
            {
                GltfModelSpawner.SpawnGlbAsync(glb, visualRoot, Vector3.zero, 1f, go =>
                {
                    if (go == null && visualRoot != null && visualRoot.childCount == 0)
                    {
                        BuildProcedural(visualRoot, buildingId, level);
                    }
                    else
                    {
                        if (go != null) StudioArtSpawner.FinishImported(go, envId, true);
                        DressTier(visualRoot, buildingId, level);
                    }
                });
                return;
            }

            BuildProcedural(visualRoot, buildingId, level);
        }

        public static void BuildProcedural(Transform visualRoot, string buildingId, int level)
        {
            int tier = Mathf.Clamp(level / 5, 0, 6);
            float h = 1f + tier * 0.12f;
            switch (buildingId)
            {
                case "well":
                    BuildKeep(visualRoot, h, tier);
                    break;
                case "mill":
                    BuildLumberMill(visualRoot, h, tier);
                    break;
                case "levee":
                    BuildQuarry(visualRoot, h, tier);
                    break;
                case "camp":
                    BuildFishery(visualRoot, h, tier);
                    break;
                case "watchtower":
                    BuildWatchtower(visualRoot, h, tier);
                    break;
                case "forge":
                    BuildForge(visualRoot, h, tier);
                    break;
                default:
                    BuildCottage(visualRoot, h);
                    break;
            }
        }

        private static void BuildKeep(Transform root, float h, int tier)
        {
            var stone = StudioMaterials.Lit("b_stone", new Color(0.62f, 0.58f, 0.50f), 0.04f, 0.22f);
            var timber = StudioMaterials.Lit("b_timber", new Color(0.40f, 0.24f, 0.12f), 0.03f, 0.2f);
            var plaster = StudioMaterials.Lit("b_plaster", new Color(0.86f, 0.78f, 0.62f), 0.02f, 0.18f);
            var roof = StudioMaterials.Lit("b_roof_slate", new Color(0.38f, 0.28f, 0.24f), 0.08f, 0.28f);
            var window = StudioMaterials.Emissive("b_window", new Color(1f, 0.78f, 0.38f), new Color(1f, 0.62f, 0.22f), 2.4f);

            StudioPrims.Box(root, "Foundation", new Vector3(0f, 0.22f, 0f), new Vector3(4.4f, 0.44f, 4.0f), stone);
            StudioPrims.Box(root, "Hall", new Vector3(0f, 1.35f * h, 0f), new Vector3(3.8f, 2.2f * h, 3.4f), plaster);
            StudioPrims.Box(root, "TimberL", new Vector3(-1.85f, 1.35f * h, 0f), new Vector3(0.12f, 2.2f * h, 3.45f), timber);
            StudioPrims.Box(root, "TimberR", new Vector3(1.85f, 1.35f * h, 0f), new Vector3(0.12f, 2.2f * h, 3.45f), timber);
            StudioPrims.Box(root, "Door", new Vector3(0f, 0.85f, 1.72f), new Vector3(0.8f, 1.4f, 0.08f), timber);
            StudioPrims.Box(root, "WinL", new Vector3(-1.1f, 1.55f * h, 1.72f), new Vector3(0.45f, 0.55f, 0.06f), window);
            StudioPrims.Box(root, "WinR", new Vector3(1.1f, 1.55f * h, 1.72f), new Vector3(0.45f, 0.55f, 0.06f), window);
            MakePitchedRoof(root, new Vector3(0f, 2.55f * h, 0f), new Vector3(4.3f, 1.1f, 3.9f), roof);
            MakeChimney(root, new Vector3(1.3f, 3.1f * h, -0.8f));
            MakeBanner(root, new Vector3(-2.1f, 2.4f * h, 1.6f), new Color(0.72f, 0.16f, 0.12f));
            if (tier >= 2) StudioPrims.Box(root, "Wing", new Vector3(2.6f, 1.1f, -0.4f), new Vector3(1.6f, 1.8f, 2.2f), plaster);
            if (tier >= 4) StudioPrims.Cyl(root, "Turret", new Vector3(-2.3f, 1.8f, -1.4f), new Vector3(1.1f, 1.8f, 1.1f), stone);
        }

        private static void BuildLumberMill(Transform root, float h, int tier)
        {
            var wood = StudioMaterials.Lit("b_wood", new Color(0.55f, 0.36f, 0.18f), 0.03f, 0.2f);
            var roof = StudioMaterials.Lit("b_roof_terra", new Color(0.62f, 0.28f, 0.16f), 0.05f, 0.24f);
            var stone = StudioMaterials.Lit("b_stone", new Color(0.62f, 0.58f, 0.50f), 0.04f, 0.22f);
            StudioPrims.Box(root, "Foundation", new Vector3(0f, 0.18f, 0f), new Vector3(3.8f, 0.36f, 3.2f), stone);
            StudioPrims.Box(root, "Shed", new Vector3(0f, 1.15f * h, 0f), new Vector3(3.3f, 1.9f * h, 2.8f), wood);
            MakePitchedRoof(root, new Vector3(0f, 2.2f * h, 0f), new Vector3(3.8f, 0.9f, 3.2f), roof);
            var wheel = StudioPrims.Cyl(root, "WaterWheel", new Vector3(2.05f, 1.15f, 0.2f), new Vector3(1.8f, 0.12f, 1.8f), wood);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.AddComponent<WaterWheelSpin>();
            StudioPrims.Box(root, "LogPile", new Vector3(-1.6f, 0.35f, 1.4f), new Vector3(1.2f, 0.5f, 0.7f), wood);
            MakeChimney(root, new Vector3(-1.1f, 2.5f * h, -0.7f));
            if (tier >= 3) StudioPrims.Box(root, "Loft", new Vector3(0f, 2.5f * h, 0f), new Vector3(2.2f, 0.8f, 2.0f), wood);
        }

        private static void BuildQuarry(Transform root, float h, int tier)
        {
            var stone = StudioMaterials.Lit("b_stone", new Color(0.58f, 0.56f, 0.52f), 0.06f, 0.2f);
            var wood = StudioMaterials.Lit("b_wood", new Color(0.50f, 0.34f, 0.18f), 0.03f, 0.2f);
            StudioPrims.Box(root, "CutFace", new Vector3(0f, 0.7f, -0.6f), new Vector3(3.6f, 1.4f, 1.6f), stone);
            StudioPrims.Box(root, "BlockA", new Vector3(-1.2f, 0.35f, 1.1f), new Vector3(0.8f, 0.6f, 0.7f), stone);
            StudioPrims.Box(root, "BlockB", new Vector3(0.9f, 0.28f, 1.2f), new Vector3(0.7f, 0.5f, 0.6f), stone);
            StudioPrims.Cyl(root, "CranePost", new Vector3(1.5f, 1.3f * h, 0.2f), new Vector3(0.18f, 1.3f * h, 0.18f), wood);
            StudioPrims.Box(root, "CraneArm", new Vector3(0.6f, 2.5f * h, 0.2f), new Vector3(2.0f, 0.12f, 0.12f), wood);
            if (tier >= 2) StudioPrims.Box(root, "Shed", new Vector3(-1.8f, 0.9f, -0.2f), new Vector3(1.4f, 1.5f, 1.6f), wood);
        }

        private static void BuildFishery(Transform root, float h, int tier)
        {
            var wood = StudioMaterials.Lit("b_wood", new Color(0.52f, 0.34f, 0.18f), 0.03f, 0.2f);
            var roof = StudioMaterials.Lit("b_roof_terra", new Color(0.58f, 0.26f, 0.14f), 0.05f, 0.24f);
            var water = StudioMaterials.Lit("b_net", new Color(0.28f, 0.42f, 0.40f), 0.04f, 0.3f);
            StudioPrims.Box(root, "Hut", new Vector3(-0.6f, 1.05f * h, 0f), new Vector3(2.4f, 1.8f * h, 2.2f), wood);
            MakePitchedRoof(root, new Vector3(-0.6f, 2.05f * h, 0f), new Vector3(2.8f, 0.8f, 2.6f), roof);
            for (int i = 0; i < 5; i++)
            {
                StudioPrims.Box(root, "Dock" + i, new Vector3(1.6f + i * 0.55f, 0.18f, 0.2f), new Vector3(0.5f, 0.12f, 1.6f), wood);
            }
            StudioPrims.Box(root, "Nets", new Vector3(0.8f, 0.7f, 1.2f), new Vector3(0.9f, 0.9f, 0.08f), water);
            var wheel = StudioPrims.Cyl(root, "FishWheel", new Vector3(-2.0f, 1.0f, 0f), new Vector3(1.4f, 0.1f, 1.4f), wood);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.AddComponent<WaterWheelSpin>().degreesPerSecond = 28f;
            if (tier >= 2) MakeBanner(root, new Vector3(-1.6f, 2.2f, 1.0f), new Color(0.18f, 0.42f, 0.55f));
        }

        private static void BuildWatchtower(Transform root, float h, int tier)
        {
            var stone = StudioMaterials.Lit("b_stone", new Color(0.60f, 0.56f, 0.48f), 0.05f, 0.22f);
            var wood = StudioMaterials.Lit("b_wood", new Color(0.46f, 0.30f, 0.16f), 0.03f, 0.2f);
            StudioPrims.Cyl(root, "Shaft", new Vector3(0f, 2.1f * h, 0f), new Vector3(1.7f, 2.1f * h, 1.7f), stone);
            StudioPrims.Cyl(root, "Deck", new Vector3(0f, 4.3f * h, 0f), new Vector3(2.2f, 0.12f, 2.2f), wood);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                StudioPrims.Box(root, "Cren" + i, new Vector3(Mathf.Cos(a) * 0.95f, 4.6f * h, Mathf.Sin(a) * 0.95f), new Vector3(0.28f, 0.45f, 0.28f), stone);
            }
            MakeBanner(root, new Vector3(0f, 5.2f * h, 0f), new Color(0.72f, 0.16f, 0.12f));
            if (tier >= 3) StudioPrims.Box(root, "Hoarding", new Vector3(0f, 3.4f * h, 0f), new Vector3(2.3f, 0.18f, 2.3f), wood);
        }

        private static void BuildForge(Transform root, float h, int tier)
        {
            var stone = StudioMaterials.Lit("b_stone", new Color(0.50f, 0.46f, 0.42f), 0.06f, 0.2f);
            var wood = StudioMaterials.Lit("b_wood", new Color(0.42f, 0.26f, 0.14f), 0.03f, 0.2f);
            var ember = StudioMaterials.Emissive("b_ember", new Color(1f, 0.38f, 0.08f), new Color(1f, 0.32f, 0.05f), 3.4f);
            StudioPrims.Box(root, "Foundation", new Vector3(0f, 0.18f, 0f), new Vector3(3.4f, 0.36f, 3.0f), stone);
            StudioPrims.Box(root, "Smithy", new Vector3(0f, 1.15f * h, 0f), new Vector3(3.0f, 1.9f * h, 2.6f), stone);
            MakePitchedRoof(root, new Vector3(0f, 2.2f * h, 0f), new Vector3(3.5f, 0.85f, 3.0f), wood);
            StudioPrims.Box(root, "Hearth", new Vector3(0.7f, 0.55f, 0.9f), new Vector3(0.9f, 0.7f, 0.7f), ember);
            StudioPrims.Box(root, "Anvil", new Vector3(-0.6f, 0.45f, 1.1f), new Vector3(0.55f, 0.28f, 0.28f),
                StudioMaterials.Metal("anvil", new Color(0.35f, 0.36f, 0.38f), 0.55f));
            MakeChimney(root, new Vector3(0.9f, 2.6f * h, -0.6f));
            CombatVfx.CreateLooping(root, "ForgeEmbers", new Vector3(0.7f, 1.0f, 0.9f), new Color(1f, 0.45f, 0.1f, 0.9f), 0.08f, 10f, 0.8f, new Vector3(0f, 0.8f, 0f));
            if (tier >= 2) StudioPrims.Box(root, "WeaponRack", new Vector3(-1.5f, 0.9f, 0.8f), new Vector3(0.12f, 1.4f, 0.8f), wood);
        }

        public static void BuildCottage(Transform root, float h)
        {
            var plaster = StudioMaterials.Lit("b_plaster", new Color(0.84f, 0.76f, 0.60f), 0.02f, 0.18f);
            var timber = StudioMaterials.Lit("b_timber", new Color(0.40f, 0.24f, 0.12f), 0.03f, 0.2f);
            var roof = StudioMaterials.Lit("b_roof_terra", new Color(0.60f, 0.28f, 0.16f), 0.05f, 0.24f);
            var window = StudioMaterials.Emissive("b_window", new Color(1f, 0.78f, 0.38f), new Color(1f, 0.62f, 0.22f), 2.2f);
            StudioPrims.Box(root, "Walls", new Vector3(0f, 0.85f * h, 0f), new Vector3(2.2f, 1.5f * h, 2.0f), plaster);
            StudioPrims.Box(root, "Beam", new Vector3(0f, 0.85f * h, 1.02f), new Vector3(2.22f, 0.1f, 0.08f), timber);
            StudioPrims.Box(root, "Win", new Vector3(0.55f, 0.95f * h, 1.02f), new Vector3(0.38f, 0.42f, 0.05f), window);
            MakePitchedRoof(root, new Vector3(0f, 1.7f * h, 0f), new Vector3(2.6f, 0.75f, 2.4f), roof);
            MakeChimney(root, new Vector3(0.7f, 2.05f * h, -0.4f));
        }

        public static void BuildScaffold(Transform root)
        {
            var wood = StudioMaterials.Lit("scaffold", new Color(0.62f, 0.46f, 0.24f), 0.03f, 0.2f);
            StudioPrims.Box(root, "PostA", new Vector3(-1.5f, 1.4f, -1.5f), new Vector3(0.12f, 2.8f, 0.12f), wood);
            StudioPrims.Box(root, "PostB", new Vector3(1.5f, 1.4f, -1.5f), new Vector3(0.12f, 2.8f, 0.12f), wood);
            StudioPrims.Box(root, "PostC", new Vector3(-1.5f, 1.4f, 1.5f), new Vector3(0.12f, 2.8f, 0.12f), wood);
            StudioPrims.Box(root, "PostD", new Vector3(1.5f, 1.4f, 1.5f), new Vector3(0.12f, 2.8f, 0.12f), wood);
            StudioPrims.Box(root, "Deck", new Vector3(0f, 1.6f, 0f), new Vector3(3.2f, 0.08f, 3.2f), wood);
        }

        private static void MakePitchedRoof(Transform root, Vector3 pos, Vector3 scale, Material mat)
        {
            var left = StudioPrims.Box(root, "RoofL", pos + new Vector3(-scale.x * 0.18f, 0f, 0f), new Vector3(scale.x * 0.62f, 0.12f, scale.z), mat);
            left.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
            var right = StudioPrims.Box(root, "RoofR", pos + new Vector3(scale.x * 0.18f, 0f, 0f), new Vector3(scale.x * 0.62f, 0.12f, scale.z), mat);
            right.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        }

        private static void MakeChimney(Transform root, Vector3 pos)
        {
            var stone = StudioMaterials.Lit("b_stone", new Color(0.55f, 0.50f, 0.44f), 0.04f, 0.2f);
            StudioPrims.Box(root, "Chimney", pos, new Vector3(0.38f, 0.9f, 0.38f), stone);
            CombatVfx.CreateLooping(root, "ChimneySmoke", pos + Vector3.up * 0.55f, new Color(0.72f, 0.70f, 0.66f, 0.45f), 0.28f, 6f, 2.2f, new Vector3(0.15f, 0.7f, 0.05f));
        }

        private static void MakeBanner(Transform root, Vector3 pos, Color color)
        {
            var pole = StudioMaterials.Lit("b_timber", new Color(0.40f, 0.24f, 0.12f), 0.03f, 0.2f);
            StudioPrims.Cyl(root, "BannerPole", pos, new Vector3(0.06f, 0.7f, 0.06f), pole);
            var cloth = StudioPrims.Box(root, "BannerCloth", pos + new Vector3(0.38f, 0.15f, 0f), new Vector3(0.7f, 0.9f, 0.04f),
                StudioMaterials.Lit("banner_" + ColorUtility.ToHtmlStringRGB(color), color, 0.03f, 0.22f));
            cloth.AddComponent<BannerFlutter>();
        }

        private static void DressTier(Transform root, string buildingId, int level)
        {
            if (level >= 10) MakeBanner(root, new Vector3(1.6f, 2.4f, 1.2f), new Color(0.72f, 0.16f, 0.12f));
        }

        private static string EnvironmentIdFor(string buildingId)
        {
            switch (buildingId)
            {
                case "well": return "mv_hall";
                case "camp": return "mv_baker";
                case "mill": return "env_sawmill";
                case "levee": return "env_barracks";
                case "watchtower": return "mv_watchtower";
                case "forge": return "env_blacksmith";
                default: return "mv_cottage";
            }
        }
    }
}
