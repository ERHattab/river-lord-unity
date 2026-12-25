using UnityEngine;
using RiverLord.Art;
using RiverLord.World;

namespace RiverLord.Characters
{
    public sealed class CharacterRig : MonoBehaviour
    {
        public string characterId;
        public ProceduralCharacterAnimator animator;
        public Transform weapon;
        public Transform nameplate;
        public HorseActor mount;
        public bool isMounted;
    }

    /// <summary>
    /// Articulated studio humanoids. Prefers teammate GLB overrides, otherwise builds
    /// readable multi-part characters with weapons, shields, and optional mounts.
    /// </summary>
    public static class ProceduralCharacterFactory
    {
        public static CharacterRig Spawn(Transform parent, string characterId, Vector3 worldPos, bool mounted = false)
        {
            var root = new GameObject("Char_" + characterId);
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            var prefab = AssetOverrideRegistry.LoadCharacterModel(characterId)
                         ?? AssetOverrideRegistry.LoadCharacterModel(characterId + "_cc0");
            GameObject visual = null;
            bool waitingForGlb = false;
            if (prefab != null)
            {
                visual = GltfModelSpawner.TryInstantiatePrefab(prefab, root.transform, Vector3.zero, 1f);
            }
            else
            {
                string glb = AssetOverrideRegistry.ResolveCharacterGlbPath(characterId)
                             ?? AssetOverrideRegistry.ResolveCharacterGlbPath(characterId + "_cc0");
                if (!string.IsNullOrEmpty(glb))
                {
                    waitingForGlb = true;
                    GltfModelSpawner.SpawnGlbAsync(glb, root.transform, Vector3.zero, 1f, go =>
                    {
                        if (root == null) return;
                        if (go == null && root.transform.Find("BodyRoot") == null)
                        {
                            BuildProceduralBody(root.transform, characterId);
                        }
                        else if (go != null)
                        {
                            var body = root.transform.Find("BodyRoot");
                            if (body != null) UnityEngine.Object.Destroy(body.gameObject);
                            AttachWeaponsToImported(root.transform, characterId);
                        }
                    });
                }
            }

            ProceduralCharacterAnimator anim;
            Transform weapon;
            if (visual != null)
            {
                anim = root.GetComponent<ProceduralCharacterAnimator>() ?? root.AddComponent<ProceduralCharacterAnimator>();
                weapon = AttachWeaponsToImported(root.transform, characterId);
                anim.weapon = weapon;
            }
            else if (waitingForGlb)
            {
                var built = BuildProceduralBody(root.transform, characterId);
                anim = built.animator;
                weapon = built.weapon;
            }
            else
            {
                var built = BuildProceduralBody(root.transform, characterId);
                anim = built.animator;
                weapon = built.weapon;
            }

            HorseActor horse = null;
            if (mounted)
            {
                horse = HorseFactory.Spawn(root.transform, "Mount", worldPos, CoatFor(characterId), armored: characterId == "lord" || characterId == "alparslan");
                horse.transform.localPosition = Vector3.zero;
                root.transform.position = worldPos;
                // Keep rider visually seated.
                var body = root.transform.Find("BodyRoot");
                if (body != null) body.localPosition = new Vector3(0f, 0.72f, 0.02f);
            }

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, mounted ? 1.6f : 0.95f, 0f);
            capsule.height = mounted ? 2.4f : 1.9f;
            capsule.radius = 0.38f;

            var rig = root.AddComponent<CharacterRig>();
            rig.characterId = characterId;
            rig.animator = anim;
            rig.weapon = weapon;
            rig.mount = horse;
            rig.isMounted = mounted;
            return rig;
        }

        public static CharacterRig BuildBoss(Transform parent, string bossId, Vector3 worldPos)
        {
            var rig = Spawn(parent, bossId, worldPos, mounted: false);
            rig.transform.localScale = Vector3.one * 2.35f;
            return rig;
        }

        private static CharacterRig BuildProceduralBody(Transform root, string characterId)
        {
            Palette(characterId, out Color skin, out Color cloth, out Color accent, out Color hair, out bool helmet, out bool cape);

            var body = StudioPrims.Empty(root, "BodyRoot", Vector3.zero);
            var hips = StudioPrims.Empty(body.transform, "Hips", new Vector3(0f, 0.92f, 0f));
            var torso = StudioPrims.Box(hips.transform, "Torso", new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.52f, 0.28f),
                StudioMaterials.Lit("cloth_" + characterId, cloth, 0.06f, 0.28f));
            StudioPrims.Box(hips.transform, "Belt", new Vector3(0f, 0.02f, 0f), new Vector3(0.48f, 0.08f, 0.30f),
                StudioMaterials.Lit("belt", new Color(0.32f, 0.20f, 0.10f), 0.08f, 0.3f));
            var head = StudioPrims.Sphere(hips.transform, "Head", new Vector3(0f, 0.68f, 0f), Vector3.one * 0.28f,
                StudioMaterials.Lit("skin_" + characterId, skin, 0.02f, 0.35f));
            if (helmet)
            {
                StudioPrims.Sphere(head.transform, "Helm", new Vector3(0f, 0.04f, 0f), new Vector3(1.12f, 0.85f, 1.12f),
                    StudioMaterials.Metal("helm_" + characterId, accent, 0.7f));
            }
            else
            {
                StudioPrims.Sphere(head.transform, "Hair", new Vector3(0f, 0.08f, -0.02f), new Vector3(1.05f, 0.72f, 1.08f),
                    StudioMaterials.Lit("hair_" + characterId, hair, 0.02f, 0.22f));
            }

            Transform capeT = null;
            if (cape)
            {
                capeT = StudioPrims.Box(hips.transform, "Cape", new Vector3(0f, 0.18f, -0.18f), new Vector3(0.50f, 0.70f, 0.05f),
                    StudioMaterials.Lit("cape_" + characterId, accent, 0.04f, 0.25f)).transform;
            }

            var lArmU = StudioPrims.Empty(hips.transform, "LUpperArm", new Vector3(-0.30f, 0.46f, 0f));
            StudioPrims.Capsule(lArmU.transform, "LArmMesh", new Vector3(0f, -0.16f, 0f), new Vector3(0.12f, 0.16f, 0.12f),
                StudioMaterials.Lit("cloth_" + characterId, cloth, 0.06f, 0.28f));
            var lArmL = StudioPrims.Empty(lArmU.transform, "LLowerArm", new Vector3(0f, -0.34f, 0f));
            StudioPrims.Capsule(lArmL.transform, "LForeMesh", new Vector3(0f, -0.14f, 0f), new Vector3(0.10f, 0.14f, 0.10f),
                StudioMaterials.Lit("skin_" + characterId, skin, 0.02f, 0.35f));
            var lHand = StudioPrims.Empty(lArmL.transform, "LeftHand", new Vector3(0f, -0.30f, 0.02f));

            var rArmU = StudioPrims.Empty(hips.transform, "RUpperArm", new Vector3(0.30f, 0.46f, 0f));
            StudioPrims.Capsule(rArmU.transform, "RArmMesh", new Vector3(0f, -0.16f, 0f), new Vector3(0.12f, 0.16f, 0.12f),
                StudioMaterials.Lit("cloth_" + characterId, cloth, 0.06f, 0.28f));
            var rArmL = StudioPrims.Empty(rArmU.transform, "RLowerArm", new Vector3(0f, -0.34f, 0f));
            StudioPrims.Capsule(rArmL.transform, "RForeMesh", new Vector3(0f, -0.14f, 0f), new Vector3(0.10f, 0.14f, 0.10f),
                StudioMaterials.Lit("skin_" + characterId, skin, 0.02f, 0.35f));
            var rHand = StudioPrims.Empty(rArmL.transform, "RightHand", new Vector3(0f, -0.30f, 0.02f));

            var lLegU = StudioPrims.Empty(hips.transform, "LUpperLeg", new Vector3(-0.12f, -0.02f, 0f));
            StudioPrims.Capsule(lLegU.transform, "LThigh", new Vector3(0f, -0.20f, 0f), new Vector3(0.14f, 0.20f, 0.14f),
                StudioMaterials.Lit("pants_" + characterId, cloth * 0.75f, 0.04f, 0.24f));
            var lLegL = StudioPrims.Empty(lLegU.transform, "LLowerLeg", new Vector3(0f, -0.40f, 0f));
            StudioPrims.Capsule(lLegL.transform, "LShin", new Vector3(0f, -0.18f, 0f), new Vector3(0.12f, 0.18f, 0.12f),
                StudioMaterials.Lit("pants_" + characterId, cloth * 0.75f, 0.04f, 0.24f));
            StudioPrims.Box(lLegL.transform, "LBoot", new Vector3(0f, -0.40f, 0.04f), new Vector3(0.14f, 0.10f, 0.22f),
                StudioMaterials.Lit("boot", new Color(0.22f, 0.14f, 0.08f), 0.06f, 0.28f));

            var rLegU = StudioPrims.Empty(hips.transform, "RUpperLeg", new Vector3(0.12f, -0.02f, 0f));
            StudioPrims.Capsule(rLegU.transform, "RThigh", new Vector3(0f, -0.20f, 0f), new Vector3(0.14f, 0.20f, 0.14f),
                StudioMaterials.Lit("pants_" + characterId, cloth * 0.75f, 0.04f, 0.24f));
            var rLegL = StudioPrims.Empty(rLegU.transform, "RLowerLeg", new Vector3(0f, -0.40f, 0f));
            StudioPrims.Capsule(rLegL.transform, "RShin", new Vector3(0f, -0.18f, 0f), new Vector3(0.12f, 0.18f, 0.12f),
                StudioMaterials.Lit("pants_" + characterId, cloth * 0.75f, 0.04f, 0.24f));
            StudioPrims.Box(rLegL.transform, "RBoot", new Vector3(0f, -0.40f, 0.04f), new Vector3(0.14f, 0.10f, 0.22f),
                StudioMaterials.Lit("boot", new Color(0.22f, 0.14f, 0.08f), 0.06f, 0.28f));

            WeaponFactory.ResolveLoadout(characterId, out var main, out var off, out var metal);
            var weapon = WeaponFactory.AttachLoadout(rHand.transform, lHand.transform, main, off, metal);

            var anim = root.GetComponent<ProceduralCharacterAnimator>() ?? root.gameObject.AddComponent<ProceduralCharacterAnimator>();
            anim.hips = hips.transform;
            anim.torso = torso.transform;
            anim.head = head.transform;
            anim.leftUpperArm = lArmU.transform;
            anim.rightUpperArm = rArmU.transform;
            anim.leftLowerArm = lArmL.transform;
            anim.rightLowerArm = rArmL.transform;
            anim.leftUpperLeg = lLegU.transform;
            anim.rightUpperLeg = rLegU.transform;
            anim.leftLowerLeg = lLegL.transform;
            anim.rightLowerLeg = rLegL.transform;
            anim.cape = capeT;
            anim.weapon = weapon;

            var rig = root.GetComponent<CharacterRig>() ?? root.gameObject.AddComponent<CharacterRig>();
            rig.animator = anim;
            rig.weapon = weapon;
            rig.characterId = characterId;
            return rig;
        }

        private static void Palette(string id, out Color skin, out Color cloth, out Color accent, out Color hair, out bool helmet, out bool cape)
        {
            skin = new Color(0.86f, 0.68f, 0.52f);
            cloth = new Color(0.42f, 0.32f, 0.22f);
            accent = new Color(0.72f, 0.55f, 0.22f);
            hair = new Color(0.22f, 0.14f, 0.08f);
            helmet = false;
            cape = false;

            switch (id)
            {
                case "lord":
                    cloth = new Color(0.55f, 0.18f, 0.14f); accent = new Color(0.86f, 0.68f, 0.22f); cape = true; helmet = true; hair = new Color(0.18f, 0.12f, 0.08f); break;
                case "rowan":
                    cloth = new Color(0.22f, 0.42f, 0.58f); accent = new Color(0.78f, 0.62f, 0.28f); hair = new Color(0.35f, 0.22f, 0.10f); break;
                case "lina":
                    cloth = new Color(0.28f, 0.58f, 0.48f); accent = new Color(0.85f, 0.78f, 0.42f); hair = new Color(0.55f, 0.32f, 0.16f); cape = true; break;
                case "bram":
                    cloth = new Color(0.38f, 0.34f, 0.40f); accent = new Color(0.55f, 0.56f, 0.60f); helmet = true; hair = new Color(0.28f, 0.18f, 0.10f); break;
                case "sera":
                    cloth = new Color(0.42f, 0.28f, 0.22f); accent = new Color(0.62f, 0.22f, 0.18f); hair = new Color(0.12f, 0.10f, 0.10f); break;
                case "alparslan":
                    cloth = new Color(0.48f, 0.16f, 0.14f); accent = new Color(0.90f, 0.74f, 0.28f); helmet = true; cape = true; break;
                case "elara":
                    cloth = new Color(0.32f, 0.28f, 0.52f); accent = new Color(0.78f, 0.72f, 0.95f); hair = new Color(0.72f, 0.62f, 0.38f); cape = true; break;
                case "axe_raider":
                    cloth = new Color(0.28f, 0.22f, 0.18f); accent = new Color(0.45f, 0.18f, 0.12f); helmet = true; break;
                case "dam_guard":
                    cloth = new Color(0.24f, 0.28f, 0.32f); accent = new Color(0.40f, 0.44f, 0.48f); helmet = true; break;
                case "keeper":
                case "boss":
                    skin = new Color(0.55f, 0.62f, 0.58f); cloth = new Color(0.22f, 0.32f, 0.34f); accent = new Color(0.35f, 0.55f, 0.52f); helmet = true; cape = true; break;
                case "beast":
                    skin = new Color(0.42f, 0.32f, 0.22f); cloth = new Color(0.32f, 0.24f, 0.16f); hair = new Color(0.18f, 0.12f, 0.08f); break;
                case "mira":
                    cloth = new Color(0.62f, 0.42f, 0.28f); hair = new Color(0.42f, 0.22f, 0.12f); break;
                case "villager":
                case "villager_cc0":
                    cloth = new Color(0.58f, 0.46f, 0.28f); hair = new Color(0.30f, 0.18f, 0.10f); break;
                case "worker":
                case "worker_cc0":
                    cloth = new Color(0.40f, 0.36f, 0.28f); hair = new Color(0.20f, 0.14f, 0.08f); break;
            }
        }

        private static Color CoatFor(string id)
        {
            if (id == "lord") return new Color(0.28f, 0.18f, 0.12f);
            if (id == "alparslan") return new Color(0.42f, 0.32f, 0.22f);
            return new Color(0.50f, 0.36f, 0.22f);
        }

        private static Transform AttachWeaponsToImported(Transform root, string characterId)
        {
            WeaponFactory.ResolveLoadout(characterId, out var main, out var off, out var metal);
            var handR = FindDeep(root, "RightHand") ?? FindDeep(root, "Hand_R") ?? root;
            var handL = FindDeep(root, "LeftHand") ?? FindDeep(root, "Hand_L") ?? root;
            return WeaponFactory.AttachLoadout(handR, handL, main, off, metal);
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
