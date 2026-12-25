using System.Collections.Generic;
using UnityEngine;

namespace RiverLord.Art
{
    public enum ModelScaleMode
    {
        Height = 0,
        Length = 1,
        Longest = 2
    }

    /// <summary>
    /// Measures instantiated GLB renderer bounds and uniformly rescales each pack
    /// to grounded medieval world sizes so nothing is giant, tiny, buried, or floating.
    /// Documented source sizes come from EXPANSION_MODELS_REPORT.json (KayKit hex tiles
    /// ~1.1–1.6 m, mv_cottage ~8.9 m, weapons ~5.45 m, mounts ~5.7 m).
    /// </summary>
    public static class ModelScaleNormalizer
    {
        public const float HeroHeight = 1.85f;
        public const float VillagerHeight = 1.75f;
        public const float WarhorseShoulder = 2.2f;
        public const float WarhorseLength = 2.6f;
        public const float CottageHeight = 5.5f;
        public const float HallHeight = 8.5f;
        public const float WatchtowerHeight = 9.5f;

        private static readonly Dictionary<string, float> TargetSize = new Dictionary<string, float>
        {
            { "lord", HeroHeight }, { "rowan", HeroHeight }, { "lina", HeroHeight },
            { "bram", HeroHeight }, { "sera", HeroHeight }, { "alparslan", HeroHeight },
            { "elara", HeroHeight }, { "keeper", 1.95f }, { "mira", VillagerHeight },
            { "villager", VillagerHeight }, { "villager_cc0", VillagerHeight },
            { "worker", VillagerHeight }, { "worker_cc0", VillagerHeight },
            { "warrior_cc0", 1.82f }, { "dam_guard", 1.88f }, { "axe_raider", 1.82f },
            { "char_female_casual", VillagerHeight }, { "char_female_dress", VillagerHeight },
            { "char_male_long", VillagerHeight }, { "char_male_shirt", VillagerHeight },
            { "beast", 1.55f }, { "enemy_dire_wolf", 1.35f }, { "enemy_orc_warrior", 2.05f },
            { "enemy_skeleton_knight", 1.90f }, { "enemy_skeleton_mage", 1.90f },
            { "boss_wyvern", 4.2f }, { "boss_yeti", 3.6f }, { "boss_dragon", 4.5f },
            { "boss_demon_lord", 3.4f }, { "boss_demon_warlord", 3.5f }, { "boss", 3.8f },

            { "mount_warhorse_black", WarhorseLength }, { "mount_warhorse_brown", WarhorseLength },
            { "mount_warhorse_white", WarhorseLength }, { "mount_donkey_grey", 2.25f },

            { "wpn_dagger", 0.48f }, { "wpn_arming_sword", 1.12f }, { "wpn_longsword", 1.18f },
            { "wpn_royal_sword", 1.22f }, { "wpn_claymore", 1.32f }, { "wpn_greatsword", 1.30f },
            { "sword_0", 1.18f }, { "wpn_battleaxe", 1.15f }, { "wpn_double_battleaxe", 1.28f },
            { "wpn_spear", 2.15f }, { "wpn_staff", 1.72f }, { "wpn_longbow", 1.28f },
            { "wpn_golden_bow", 1.28f }, { "wpn_crossbow", 0.85f }, { "wpn_mace", 0.95f },
            { "wpn_warhammer", 1.12f }, { "wpn_heater_shield", 0.72f }, { "wpn_kite_shield", 0.78f },
            { "wpn_round_shield", 0.62f }, { "wpn_royal_shield", 0.80f }, { "wpn_tower_shield", 0.95f },
            { "helmet_2", 0.32f }, { "pauldrons", 0.42f },

            { "mv_cottage", CottageHeight }, { "mv_hall", HallHeight }, { "mv_baker", 6.2f },
            { "mv_watchtower", WatchtowerHeight }, { "house_a", 5.4f }, { "house_b", 5.6f },
            { "env_village_house_a", 5.4f }, { "env_village_house_b", 5.5f },
            { "env_tavern", 6.4f }, { "env_blacksmith", 6.0f }, { "env_sawmill", 6.1f },
            { "env_stable", 5.6f }, { "env_barracks", 6.3f }, { "env_bell_tower", 8.2f },
            { "env_stone_gate", 3.4f }, { "env_stone_wall", 2.5f },
            { "rl_mill", 6.4f }, { "rl_levee", 3.2f }, { "rl_watchtower", WatchtowerHeight },
            { "rl_well", 2.4f }, { "rl_camp", 3.4f }, { "well", 1.45f }, { "windmill", 9.2f },
            { "gazebo", 3.6f }, { "stall", 2.5f }, { "fence", 1.15f },

            { "nature_kit", 7.4f }, { "props_kit", 2.6f },
            { "prop_anvil_forge", 1.05f }, { "prop_barrel_stack", 1.25f },
            { "prop_blacksmith_workbench", 0.95f }, { "prop_campfire", 0.55f },
            { "prop_market_stall", 2.65f }, { "prop_training_dummy", 1.85f },
            { "prop_war_banner", 2.7f }, { "prop_weapon_stand", 1.15f },
            { "prop_well_stone", 1.45f }, { "prop_wooden_cart", 1.55f },
            { "cart", 1.35f }, { "crate", 0.62f }, { "hay", 0.85f },
            { "rl_pine", 7.2f }, { "tree1", 6.4f }, { "tree2", 7.0f }, { "tree3", 6.2f },
            { "rock1", 1.15f }, { "rl_boat", 1.15f }, { "boat", 0.85f }
        };

        public static ModelScaleMode ModeFor(string assetId)
        {
            if (string.IsNullOrEmpty(assetId)) return ModelScaleMode.Height;
            if (assetId.StartsWith("mount_")) return ModelScaleMode.Length;
            if (assetId.StartsWith("wpn_") || assetId == "sword_0" || assetId == "helmet_2" || assetId == "pauldrons")
                return ModelScaleMode.Longest;
            if (assetId == "enemy_dire_wolf" || assetId == "beast" || assetId == "rl_boat" || assetId == "boat"
                || assetId == "prop_wooden_cart" || assetId == "cart")
                return ModelScaleMode.Length;
            return ModelScaleMode.Height;
        }

        public static float TargetFor(string assetId)
        {
            if (!string.IsNullOrEmpty(assetId) && TargetSize.TryGetValue(assetId, out float target))
                return target;
            if (string.IsNullOrEmpty(assetId)) return 1.8f;
            if (assetId.StartsWith("boss_")) return 3.8f;
            if (assetId.StartsWith("enemy_")) return 1.9f;
            if (assetId.StartsWith("mount_")) return WarhorseLength;
            if (assetId.StartsWith("wpn_")) return 1.15f;
            if (assetId.StartsWith("prop_")) return 1.4f;
            if (assetId.StartsWith("mv_") || assetId.StartsWith("env_") || assetId.StartsWith("rl_")) return 6.0f;
            return 1.85f;
        }

        public static bool ShouldGround(string assetId)
        {
            if (string.IsNullOrEmpty(assetId)) return true;
            if (assetId.StartsWith("wpn_") || assetId == "sword_0" || assetId == "helmet_2" || assetId == "pauldrons")
                return false;
            return true;
        }

        public static Bounds ComputeWorldBounds(GameObject root)
        {
            var bounds = new Bounds(root != null ? root.transform.position : Vector3.zero, Vector3.zero);
            if (root == null) return bounds;

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            bool has = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null || renderer is ParticleSystemRenderer || renderer is TrailRenderer) continue;
                if (!has)
                {
                    bounds = renderer.bounds;
                    has = true;
                }
                else bounds.Encapsulate(renderer.bounds);
            }

            if (!has)
            {
                var filters = root.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    if (filters[i] == null || filters[i].sharedMesh == null) continue;
                    var meshBounds = filters[i].sharedMesh.bounds;
                    var worldCenter = filters[i].transform.TransformPoint(meshBounds.center);
                    var worldSize = Vector3.Scale(meshBounds.size, Abs(filters[i].transform.lossyScale));
                    var wb = new Bounds(worldCenter, worldSize);
                    if (!has) { bounds = wb; has = true; }
                    else bounds.Encapsulate(wb);
                }
            }

            return bounds;
        }

        public static void Normalize(GameObject instance, string assetId, bool? ground = null)
        {
            if (instance == null) return;
            var bounds = ComputeWorldBounds(instance);
            float current = Measure(bounds, ModeFor(assetId));
            if (current < 0.0001f) return;

            float target = TargetFor(assetId);
            float factor = target / current;
            if (factor < 0.001f || factor > 400f) return;

            instance.transform.localScale *= factor;

            bool doGround = ground ?? ShouldGround(assetId);
            if (doGround) GroundToAnchor(instance);
        }

        public static void GroundToAnchor(GameObject instance)
        {
            if (instance == null) return;
            var bounds = ComputeWorldBounds(instance);
            float anchorY = instance.transform.parent != null
                ? instance.transform.parent.position.y
                : 0f;
            if (instance.transform.parent != null && instance.transform.parent.position.y == 0f)
                anchorY = 0f;

            float delta = anchorY - bounds.min.y;
            if (Mathf.Abs(delta) < 0.0005f) return;
            instance.transform.position += Vector3.up * delta;
        }

        private static float Measure(Bounds bounds, ModelScaleMode mode)
        {
            switch (mode)
            {
                case ModelScaleMode.Length:
                    return Mathf.Max(bounds.size.x, bounds.size.z);
                case ModelScaleMode.Longest:
                    return Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                default:
                    return bounds.size.y;
            }
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
