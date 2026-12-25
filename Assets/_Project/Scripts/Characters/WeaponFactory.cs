using UnityEngine;
using RiverLord.World;

namespace RiverLord.Characters
{
    public enum WeaponKind
    {
        None = 0,
        Sword = 1,
        Shield = 2,
        Axe = 3,
        Spear = 4,
        Bow = 5,
        Staff = 6,
        Hammer = 7,
        Torch = 8
    }

    /// <summary>
    /// Distinct medieval weapons and shields with metallic URP PBR sheen.
    /// </summary>
    public static class WeaponFactory
    {
        public static Transform AttachLoadout(Transform rightHand, Transform leftHand, WeaponKind main, WeaponKind offhand, Color metalTint, string ownerId = null)
        {
            Transform weapon = null;
            if (rightHand != null && main != WeaponKind.None)
            {
                weapon = BuildWeapon(rightHand, main, metalTint, ownerId);
            }
            if (leftHand != null && offhand != WeaponKind.None)
            {
                BuildWeapon(leftHand, offhand, metalTint, ownerId);
            }
            return weapon;
        }

        public static Transform BuildWeapon(Transform hand, WeaponKind kind, Color metalTint, string ownerId = null)
        {
            string artId = ArtIdFor(kind, ownerId);
            var imported = RiverLord.Art.StudioArtSpawner.TrySpawnWeapon(artId, hand, Vector3.zero);
            if (imported != null)
            {
                imported.name = "Weapon_" + kind;
                imported.transform.localRotation = kind == WeaponKind.Shield
                    ? Quaternion.Euler(80f, 0f, 0f)
                    : Quaternion.Euler(-8f, 0f, 8f);
                return imported.transform;
            }

            string glb = RiverLord.Art.AssetOverrideRegistry.ResolveWeaponGlbPath(artId);
            if (!string.IsNullOrEmpty(glb))
            {
                var pending = StudioPrims.Empty(hand, "Weapon_" + kind, Vector3.zero);
                RiverLord.Art.StudioArtSpawner.SpawnGlbOrFallback(glb, artId, pending.transform, Vector3.zero, false, go =>
                {
                    if (go == null && pending != null)
                    {
                        // Keep the empty socket; procedural mesh is built only when no GLB exists.
                    }
                    else if (go != null)
                    {
                        go.transform.localRotation = kind == WeaponKind.Shield
                            ? Quaternion.Euler(80f, 0f, 0f)
                            : Quaternion.Euler(-8f, 0f, 8f);
                    }
                });
                return pending.transform;
            }

            var root = StudioPrims.Empty(hand, "Weapon_" + kind, Vector3.zero);
            var steel = StudioMaterials.Metal("wpn_steel_" + ColorUtility.ToHtmlStringRGB(metalTint), metalTint, 0.82f);
            var gold = StudioMaterials.Metal("wpn_gold", new Color(0.86f, 0.68f, 0.22f), 0.74f);
            var wood = StudioMaterials.Lit("wpn_wood", new Color(0.42f, 0.26f, 0.12f), 0.02f, 0.22f);
            var leather = StudioMaterials.Lit("wpn_leather", new Color(0.38f, 0.22f, 0.12f), 0.04f, 0.28f);
            var paint = StudioMaterials.Lit("wpn_paint", new Color(0.62f, 0.18f, 0.14f), 0.08f, 0.35f);

            switch (kind)
            {
                case WeaponKind.Sword:
                    StudioPrims.Box(root.transform, "Grip", new Vector3(0f, 0.02f, 0f), new Vector3(0.05f, 0.16f, 0.05f), leather);
                    StudioPrims.Box(root.transform, "Guard", new Vector3(0f, 0.12f, 0f), new Vector3(0.22f, 0.035f, 0.05f), gold);
                    StudioPrims.Box(root.transform, "Blade", new Vector3(0f, 0.48f, 0f), new Vector3(0.045f, 0.70f, 0.012f), steel);
                    StudioPrims.Box(root.transform, "Tip", new Vector3(0f, 0.86f, 0f), new Vector3(0.028f, 0.10f, 0.01f), steel);
                    root.transform.localRotation = Quaternion.Euler(-8f, 0f, 8f);
                    break;
                case WeaponKind.Shield:
                    StudioPrims.Cyl(root.transform, "Board", new Vector3(0f, 0.08f, 0.04f), new Vector3(0.42f, 0.035f, 0.50f), paint);
                    StudioPrims.Cyl(root.transform, "Rim", new Vector3(0f, 0.08f, 0.04f), new Vector3(0.46f, 0.02f, 0.54f), steel);
                    StudioPrims.Sphere(root.transform, "Boss", new Vector3(0f, 0.08f, 0.08f), new Vector3(0.12f, 0.12f, 0.08f), gold);
                    root.transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
                    break;
                case WeaponKind.Axe:
                    StudioPrims.Cyl(root.transform, "Haft", new Vector3(0f, 0.32f, 0f), new Vector3(0.045f, 0.38f, 0.045f), wood);
                    StudioPrims.Box(root.transform, "Head", new Vector3(0.10f, 0.64f, 0f), new Vector3(0.22f, 0.16f, 0.04f), steel);
                    StudioPrims.Box(root.transform, "Bit", new Vector3(0.22f, 0.64f, 0f), new Vector3(0.06f, 0.20f, 0.02f), steel);
                    break;
                case WeaponKind.Spear:
                    StudioPrims.Cyl(root.transform, "Shaft", new Vector3(0f, 0.55f, 0f), new Vector3(0.035f, 0.70f, 0.035f), wood);
                    StudioPrims.Box(root.transform, "Head", new Vector3(0f, 1.28f, 0f), new Vector3(0.05f, 0.22f, 0.02f), steel);
                    StudioPrims.Cyl(root.transform, "Collar", new Vector3(0f, 1.14f, 0f), new Vector3(0.05f, 0.03f, 0.05f), gold);
                    break;
                case WeaponKind.Bow:
                    StudioPrims.Cyl(root.transform, "LimbU", new Vector3(0f, 0.28f, 0f), new Vector3(0.03f, 0.28f, 0.03f), wood);
                    StudioPrims.Cyl(root.transform, "LimbD", new Vector3(0f, -0.22f, 0f), new Vector3(0.03f, 0.28f, 0.03f), wood);
                    StudioPrims.Box(root.transform, "String", new Vector3(-0.08f, 0.04f, 0f), new Vector3(0.01f, 0.72f, 0.01f), leather);
                    root.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
                    break;
                case WeaponKind.Staff:
                    StudioPrims.Cyl(root.transform, "Rod", new Vector3(0f, 0.50f, 0f), new Vector3(0.04f, 0.62f, 0.04f), wood);
                    StudioPrims.Sphere(root.transform, "Orb", new Vector3(0f, 1.16f, 0f), Vector3.one * 0.14f,
                        StudioMaterials.Emissive("wpn_orb", new Color(0.35f, 0.78f, 0.72f), new Color(0.25f, 0.85f, 0.70f), 1.8f));
                    break;
                case WeaponKind.Hammer:
                    StudioPrims.Cyl(root.transform, "Haft", new Vector3(0f, 0.28f, 0f), new Vector3(0.05f, 0.34f, 0.05f), wood);
                    StudioPrims.Box(root.transform, "Head", new Vector3(0f, 0.64f, 0f), new Vector3(0.28f, 0.16f, 0.16f), steel);
                    break;
                case WeaponKind.Torch:
                    StudioPrims.Cyl(root.transform, "Stick", new Vector3(0f, 0.18f, 0f), new Vector3(0.04f, 0.22f, 0.04f), wood);
                    StudioPrims.Sphere(root.transform, "Flame", new Vector3(0f, 0.44f, 0f), Vector3.one * 0.12f,
                        StudioMaterials.Emissive("wpn_flame", new Color(1f, 0.55f, 0.12f), new Color(1f, 0.45f, 0.08f), 3.2f));
                    break;
            }

            return root.transform;
        }

        public static void ResolveLoadout(string characterId, out WeaponKind main, out WeaponKind offhand, out Color metal)
        {
            main = WeaponKind.None;
            offhand = WeaponKind.None;
            metal = new Color(0.78f, 0.80f, 0.84f);

            switch (characterId)
            {
                case "lord":
                    main = WeaponKind.Sword; offhand = WeaponKind.Shield; metal = new Color(0.90f, 0.82f, 0.48f); break;
                case "rowan":
                    main = WeaponKind.Sword; offhand = WeaponKind.None; metal = new Color(0.72f, 0.78f, 0.86f); break;
                case "lina":
                    main = WeaponKind.Staff; break;
                case "bram":
                    main = WeaponKind.Hammer; offhand = WeaponKind.Shield; metal = new Color(0.62f, 0.64f, 0.68f); break;
                case "sera":
                    main = WeaponKind.Bow; break;
                case "alparslan":
                    main = WeaponKind.Spear; offhand = WeaponKind.Shield; metal = new Color(0.88f, 0.74f, 0.28f); break;
                case "elara":
                    main = WeaponKind.Staff; metal = new Color(0.52f, 0.50f, 0.46f); break;
                case "warrior":
                case "warrior_cc0":
                    main = WeaponKind.Sword; offhand = WeaponKind.Shield; break;
                case "axe_raider":
                    main = WeaponKind.Axe; offhand = WeaponKind.Torch; metal = new Color(0.55f, 0.52f, 0.48f); break;
                case "dam_guard":
                    main = WeaponKind.Spear; offhand = WeaponKind.Shield; metal = new Color(0.50f, 0.54f, 0.58f); break;
                case "keeper":
                case "boss":
                    main = WeaponKind.Hammer; offhand = WeaponKind.Shield; metal = new Color(0.42f, 0.48f, 0.52f); break;
                case "worker":
                case "worker_cc0":
                    main = WeaponKind.Axe; break;
                case "villager":
                case "villager_cc0":
                    main = WeaponKind.None; break;
                case "mira":
                    main = WeaponKind.Staff; break;
                default:
                    main = WeaponKind.Sword; offhand = WeaponKind.Shield; break;
            }
        }

        public static string ArtIdFor(WeaponKind kind, string ownerId)
        {
            switch (kind)
            {
                case WeaponKind.Sword:
                    if (ownerId == "lord") return "wpn_royal_sword";
                    if (ownerId == "rowan") return "wpn_longsword";
                    if (ownerId == "warrior_cc0" || ownerId == "warrior") return "wpn_claymore";
                    if (ownerId == "enemy_orc_warrior") return "wpn_greatsword";
                    return "wpn_arming_sword";
                case WeaponKind.Shield:
                    if (ownerId == "lord") return "wpn_royal_shield";
                    if (ownerId == "bram" || ownerId == "dam_guard") return "wpn_tower_shield";
                    if (ownerId == "alparslan") return "wpn_kite_shield";
                    if (ownerId == "warrior_cc0" || ownerId == "warrior") return "wpn_round_shield";
                    return "wpn_heater_shield";
                case WeaponKind.Axe:
                    return ownerId == "axe_raider" ? "wpn_double_battleaxe" : "wpn_battleaxe";
                case WeaponKind.Spear: return "wpn_spear";
                case WeaponKind.Bow: return ownerId == "sera" ? "wpn_longbow" : "wpn_golden_bow";
                case WeaponKind.Staff: return "wpn_staff";
                case WeaponKind.Hammer: return ownerId == "bram" ? "wpn_warhammer" : "wpn_mace";
                default: return "wpn_dagger";
            }
        }
    }
}
