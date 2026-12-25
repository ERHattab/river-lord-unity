using UnityEngine;
using RiverLord.Art;
using RiverLord.Buildings;
using RiverLord.Combat;

namespace RiverLord.World
{
    /// <summary>
    /// Sculpted riverside valley: embankments, pier, arched bridge, trees, reeds, roads,
    /// palisades, golden-hour lighting, fog, and living village dressing.
    /// </summary>
    public static class ValleyEnvironmentBuilder
    {
        public static Transform Build(Transform parent)
        {
            var root = StudioPrims.Empty(parent, "StudioValley", Vector3.zero).transform;
            ApplyAtmosphere();
            VillagePostProcess.Ensure();
            BuildTerrain(root);
            BuildRiver(root);
            BuildBridgeAndDock(root);
            BuildRoads(root);
            BuildNature(root);
            BuildBossArena(root);
            BuildPalisade(root);
            BuildVillageDressing(root);
            BuildStudioKits(root);
            BuildParticles(root);
            return root;
        }

        public static void ApplyAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.68f, 0.72f);
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 108f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.62f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.56f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.30f, 0.24f);

            Light sun = null;
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    sun = lights[i];
                    break;
                }
            }
            if (sun != null)
            {
                sun.color = new Color(1f, 0.93f, 0.80f);
                sun.intensity = 1.28f;
                sun.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.58f;
            }

            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.50f, 0.62f, 0.74f);
                cam.farClipPlane = 135f;
                cam.fieldOfView = 32f;
            }
        }

        private static void BuildTerrain(Transform root)
        {
            var grass = StudioPrims.Prim(PrimitiveType.Plane, root, "ValleyGrass", Vector3.zero, new Vector3(9.5f, 1f, 9.5f), HandPaintedGround.CreateMaterial(), true);
            grass.layer = 0;
            SpawnHallGlow(root, new Vector3(-3.6f, 0f, -1.2f));

            var earth = StudioMaterials.GroundDirt();
            var mud = StudioMaterials.GroundMud();
            var pebbles = StudioMaterials.GroundPebble();
            StudioPrims.Box(root, "WestRise", new Vector3(-28f, 1.4f, 0f), new Vector3(10f, 2.8f, 70f), earth);
            StudioPrims.Box(root, "EastRise", new Vector3(28f, 1.4f, 0f), new Vector3(10f, 2.8f, 70f), earth);
            StudioPrims.Box(root, "SouthRise", new Vector3(0f, 1.1f, -32f), new Vector3(70f, 2.2f, 8f), earth);
            StudioPrims.Box(root, "NorthRise", new Vector3(0f, 1.35f, 34f), new Vector3(72f, 2.7f, 10f), earth);
            StudioPrims.Box(root, "NorthWestCliff", new Vector3(-22f, 1.8f, 26f), new Vector3(14f, 3.6f, 12f), earth);
            StudioPrims.Box(root, "NorthEastCliff", new Vector3(22f, 1.8f, 26f), new Vector3(14f, 3.6f, 12f), earth);
            StudioPrims.Box(root, "MudBankNear", new Vector3(0f, 0.04f, 6.15f), new Vector3(62f, 0.06f, 1.3f), mud);
            StudioPrims.Box(root, "MudBankFar", new Vector3(0f, 0.04f, 13.85f), new Vector3(62f, 0.06f, 1.3f), mud);
            StudioPrims.Box(root, "PebbleShoreNear", new Vector3(0f, 0.05f, 6.55f), new Vector3(62f, 0.04f, 0.55f), pebbles);
            StudioPrims.Box(root, "PebbleShoreFar", new Vector3(0f, 0.05f, 13.45f), new Vector3(62f, 0.04f, 0.55f), pebbles);

            var stone = StudioMaterials.GroundCobble();
            StudioPrims.Box(root, "EmbankmentNear", new Vector3(0f, 0.28f, 6.4f), new Vector3(62f, 0.55f, 0.7f), stone);
            StudioPrims.Box(root, "EmbankmentFar", new Vector3(0f, 0.28f, 13.6f), new Vector3(62f, 0.55f, 0.7f), stone);
        }

        private static void BuildRiver(Transform root)
        {
            var water = StudioPrims.RiverMesh(root, "GreatRiverWater", 64f, 7.2f, 40, 10, StudioMaterials.Water());
            water.transform.position = new Vector3(0f, 0.08f, 10f);
        }

        private static void BuildBridgeAndDock(Transform root)
        {
            var stone = StudioMaterials.Lit("bridge_stone", new Color(0.58f, 0.54f, 0.48f), 0.05f, 0.22f);
            var wood = StudioMaterials.Lit("bridge_wood", new Color(0.48f, 0.32f, 0.16f), 0.03f, 0.2f);
            StudioPrims.Box(root, "BridgeDeck", new Vector3(0f, 0.55f, 10f), new Vector3(3.2f, 0.18f, 8.2f), wood);
            StudioPrims.Box(root, "BridgeArchL", new Vector3(-1.5f, 0.35f, 10f), new Vector3(0.35f, 0.7f, 7.6f), stone);
            StudioPrims.Box(root, "BridgeArchR", new Vector3(1.5f, 0.35f, 10f), new Vector3(0.35f, 0.7f, 7.6f), stone);
            StudioPrims.Box(root, "RailL", new Vector3(-1.5f, 1.05f, 10f), new Vector3(0.1f, 0.7f, 8.0f), wood);
            StudioPrims.Box(root, "RailR", new Vector3(1.5f, 1.05f, 10f), new Vector3(0.1f, 0.7f, 8.0f), wood);

            for (int i = 0; i < 6; i++)
            {
                StudioPrims.Box(root, "Pier" + i, new Vector3(7.5f + i * 0.7f, 0.2f, 6.6f), new Vector3(0.62f, 0.12f, 2.4f), wood);
            }
            StudioPrims.Cyl(root, "PierPostA", new Vector3(7.6f, 0.5f, 5.6f), new Vector3(0.16f, 0.5f, 0.16f), wood);
            StudioPrims.Cyl(root, "PierPostB", new Vector3(11.2f, 0.5f, 5.6f), new Vector3(0.16f, 0.5f, 0.16f), wood);
        }

        private static void BuildRoads(Transform root)
        {
            // Paths are painted into the hand-painted ground texture so the village floor stays one continuous surface.
        }

        private static void BuildNature(Transform root)
        {
            Vector3[] pines =
            {
                new Vector3(-14f, 0f, -10f), new Vector3(-18f, 0f, 2f), new Vector3(-12f, 0f, 8f),
                new Vector3(16f, 0f, -12f), new Vector3(19f, 0f, 1f), new Vector3(14f, 0f, 7f),
                new Vector3(-8f, 0f, -16f), new Vector3(9f, 0f, -18f), new Vector3(-20f, 0f, -4f)
            };
            for (int i = 0; i < pines.Length; i++) SpawnPine(root, pines[i], 0.9f + (i % 3) * 0.12f);

            Vector3[] oaks =
            {
                new Vector3(-10f, 0f, -6f), new Vector3(11f, 0f, -7f), new Vector3(-6f, 0f, 4f), new Vector3(6.5f, 0f, -14f)
            };
            for (int i = 0; i < oaks.Length; i++) SpawnOak(root, oaks[i], 1f + (i % 2) * 0.15f);

            var reedMat = StudioMaterials.Lit("reed", new Color(0.38f, 0.52f, 0.22f), 0.02f, 0.18f);
            for (int i = 0; i < 18; i++)
            {
                float x = -16f + i * 1.8f;
                var reed = StudioPrims.Cyl(root, "Reed" + i, new Vector3(x, 0.45f, 6.7f + (i % 3) * 0.15f), new Vector3(0.06f, 0.45f, 0.06f), reedMat);
                reed.AddComponent<WindSway>().amplitude = 10f;
            }

            var moss = StudioMaterials.Lit("moss_rock", new Color(0.42f, 0.46f, 0.34f), 0.04f, 0.18f);
            StudioPrims.Sphere(root, "BoulderA", new Vector3(-5.5f, 0.35f, 6.2f), new Vector3(1.3f, 0.7f, 1.0f), moss);
            StudioPrims.Sphere(root, "BoulderB", new Vector3(9.2f, 0.32f, 6.4f), new Vector3(1.1f, 0.6f, 0.9f), moss);
            StudioPrims.Sphere(root, "BoulderC", new Vector3(-11f, 0.4f, 13.2f), new Vector3(1.6f, 0.8f, 1.2f), moss);
        }

        private static void SpawnPine(Transform root, Vector3 pos, float scale)
        {
            var tree = StudioPrims.Empty(root, "Pine", pos);
            tree.transform.localScale = Vector3.one * scale;
            var bark = StudioMaterials.Lit("bark", new Color(0.32f, 0.20f, 0.10f), 0.02f, 0.16f);
            var leafA = StudioMaterials.Lit("pine_leaf_a", new Color(0.231f, 0.349f, 0.294f), 0.02f, 0.14f);
            var leafB = StudioMaterials.Lit("pine_leaf_b", new Color(0.180f, 0.278f, 0.239f), 0.02f, 0.12f);
            StudioPrims.Cyl(tree.transform, "Trunk", new Vector3(0f, 0.9f, 0f), new Vector3(0.22f, 0.9f, 0.22f), bark);
            var crown = StudioPrims.Empty(tree.transform, "Crown", new Vector3(0f, 1.55f, 0f));
            StudioPrims.Cyl(crown.transform, "C1", new Vector3(0f, 0.35f, 0f), new Vector3(1.55f, 0.55f, 1.55f), leafA);
            StudioPrims.Cyl(crown.transform, "C2", new Vector3(0f, 1.05f, 0f), new Vector3(1.18f, 0.48f, 1.18f), leafB);
            StudioPrims.Cyl(crown.transform, "C3", new Vector3(0f, 1.68f, 0f), new Vector3(0.78f, 0.42f, 0.78f), leafA);
            crown.AddComponent<WindSway>().amplitude = 4.5f;
        }

        private static void SpawnOak(Transform root, Vector3 pos, float scale)
        {
            var tree = StudioPrims.Empty(root, "Oak", pos);
            tree.transform.localScale = Vector3.one * scale;
            var bark = StudioMaterials.Lit("bark", new Color(0.34f, 0.22f, 0.12f), 0.02f, 0.16f);
            var leaf = StudioMaterials.Lit("oak_leaf", new Color(0.34f, 0.52f, 0.22f), 0.02f, 0.16f);
            StudioPrims.Cyl(tree.transform, "Trunk", new Vector3(0f, 1.0f, 0f), new Vector3(0.32f, 1.0f, 0.32f), bark);
            var crown = StudioPrims.Sphere(tree.transform, "Crown", new Vector3(0f, 2.3f, 0f), new Vector3(2.2f, 1.8f, 2.2f), leaf);
            crown.AddComponent<WindSway>().amplitude = 5.5f;
        }

        private static void BuildBossArena(Transform root)
        {
            var cobble = StudioMaterials.GroundCobble();
            var dirt = StudioMaterials.GroundDirt();
            var grass = StudioMaterials.GroundGrass();
            var moss = StudioMaterials.Lit("arena_moss", new Color(0.40f, 0.44f, 0.32f), 0.04f, 0.16f);
            var stone = StudioMaterials.Lit("arena_stone", new Color(0.50f, 0.47f, 0.40f), 0.05f, 0.20f);
            var ruin = StudioMaterials.Lit("arena_ruin", new Color(0.46f, 0.43f, 0.36f), 0.04f, 0.18f);

            StudioPrims.Box(root, "NorthPathBlend", new Vector3(0f, 0.028f, 15.4f), new Vector3(8.4f, 0.03f, 3.2f), dirt);
            StudioPrims.Cyl(root, "BossPlaza", new Vector3(0f, 0.03f, 18.6f), new Vector3(11.6f, 0.03f, 11.6f), cobble);
            StudioPrims.Cyl(root, "BossPlazaInner", new Vector3(0f, 0.038f, 18.6f), new Vector3(7.4f, 0.02f, 7.4f), dirt);
            StudioPrims.Box(root, "ArenaGrassL", new Vector3(-10.5f, 0.02f, 19.5f), new Vector3(8f, 0.025f, 12f), grass);
            StudioPrims.Box(root, "ArenaGrassR", new Vector3(10.5f, 0.02f, 19.5f), new Vector3(8f, 0.025f, 12f), grass);

            Vector3[] boulders =
            {
                new Vector3(-8.8f, 0.42f, 16.2f), new Vector3(9.1f, 0.38f, 16.4f),
                new Vector3(-11.4f, 0.55f, 21.8f), new Vector3(11.6f, 0.50f, 22.2f),
                new Vector3(-6.2f, 0.48f, 25.4f), new Vector3(6.8f, 0.46f, 25.8f),
                new Vector3(-14.2f, 0.70f, 18.6f), new Vector3(14.4f, 0.66f, 19.1f)
            };
            for (int i = 0; i < boulders.Length; i++)
            {
                float s = 1.15f + (i % 3) * 0.28f;
                StudioPrims.Sphere(root, "ArenaBoulder" + i, boulders[i], new Vector3(s * 1.3f, s * 0.75f, s), moss);
            }

            Vector3[] pines =
            {
                new Vector3(-13.5f, 0f, 16.8f), new Vector3(13.8f, 0f, 17.2f),
                new Vector3(-15.2f, 0f, 23.4f), new Vector3(15.4f, 0f, 23.8f),
                new Vector3(-9.6f, 0f, 27.2f), new Vector3(10.2f, 0f, 27.6f),
                new Vector3(-4.8f, 0f, 29.4f), new Vector3(5.2f, 0f, 29.8f)
            };
            for (int i = 0; i < pines.Length; i++) SpawnPine(root, pines[i], 0.95f + (i % 3) * 0.1f);

            SpawnRuinPillar(root, new Vector3(-5.4f, 0f, 22.6f), stone, ruin, 2.4f);
            SpawnRuinPillar(root, new Vector3(5.6f, 0f, 22.8f), stone, ruin, 2.1f);
            SpawnRuinPillar(root, new Vector3(-7.2f, 0f, 19.4f), stone, ruin, 1.6f);
            SpawnRuinPillar(root, new Vector3(7.4f, 0f, 19.6f), stone, ruin, 1.8f);

            SpawnTorch(root, new Vector3(-3.4f, 0f, 15.6f));
            SpawnTorch(root, new Vector3(3.4f, 0f, 15.6f));
            SpawnBrazier(root, new Vector3(-4.6f, 0f, 21.4f));
            SpawnBrazier(root, new Vector3(4.6f, 0f, 21.4f));

            TrySpawnEnv(root, "rock1", new Vector3(-9.4f, 0f, 17.8f));
            TrySpawnEnv(root, "rock1", new Vector3(9.8f, 0f, 18.2f));
            TrySpawnEnv(root, "env_stone_wall", new Vector3(-8.6f, 0f, 26.4f));
            TrySpawnEnv(root, "env_stone_wall", new Vector3(8.6f, 0f, 26.4f));
            TrySpawnEnv(root, "prop_war_banner", new Vector3(-2.4f, 0f, 23.8f));
            TrySpawnEnv(root, "prop_war_banner", new Vector3(2.4f, 0f, 23.8f));
            TrySpawnEnv(root, "rl_pine", new Vector3(-16.5f, 0f, 20.5f));
            TrySpawnEnv(root, "tree2", new Vector3(16.8f, 0f, 21.2f));
            TrySpawnEnv(root, "nature_kit", new Vector3(0f, 0f, 30.5f));
        }

        private static void SpawnRuinPillar(Transform root, Vector3 pos, Material stone, Material ruin, float height)
        {
            var pillar = StudioPrims.Empty(root, "RuinPillar", pos);
            StudioPrims.Cyl(pillar.transform, "Shaft", new Vector3(0f, height * 0.5f, 0f), new Vector3(0.55f, height * 0.5f, 0.55f), stone);
            StudioPrims.Box(pillar.transform, "Cap", new Vector3(0.04f, height + 0.08f, -0.02f), new Vector3(0.78f, 0.16f, 0.72f), ruin);
            StudioPrims.Box(pillar.transform, "Broken", new Vector3(0.42f, 0.18f, 0.28f), new Vector3(0.46f, 0.28f, 0.34f), ruin);
        }

        private static void SpawnBrazier(Transform root, Vector3 pos)
        {
            var iron = StudioMaterials.Lit("brazier_iron", new Color(0.28f, 0.26f, 0.24f), 0.55f, 0.28f);
            var bowl = StudioPrims.Empty(root, "Brazier", pos);
            StudioPrims.Cyl(bowl.transform, "Stem", new Vector3(0f, 0.38f, 0f), new Vector3(0.12f, 0.38f, 0.12f), iron);
            StudioPrims.Cyl(bowl.transform, "Cup", new Vector3(0f, 0.82f, 0f), new Vector3(0.42f, 0.10f, 0.42f), iron);
            var flame = StudioPrims.Sphere(bowl.transform, "Flame", new Vector3(0f, 1.02f, 0f), Vector3.one * 0.18f,
                StudioMaterials.Emissive("brazier_flame", new Color(0.92f, 0.48f, 0.12f), new Color(0.86f, 0.36f, 0.08f), 0.9f));
            var lightGo = new GameObject("BrazierLight");
            lightGo.transform.SetParent(bowl.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.58f, 0.24f);
            light.range = 7.2f;
            light.intensity = 1.35f;
            light.shadows = LightShadows.None;
            var flicker = bowl.AddComponent<TorchFlicker>();
            flicker.pointLight = light;
            flicker.flame = flame.transform;
        }

        private static void BuildPalisade(Transform root)
        {
            var wood = StudioMaterials.Lit("log_fence", new Color(0.40f, 0.27f, 0.14f), 0.03f, 0.16f);
            BuildLogFence(root, "FenceSouth", new Vector3(-16f, 0f, -19.2f), new Vector3(16f, 0f, -19.2f), wood);
            BuildLogFence(root, "FenceWest", new Vector3(-17.4f, 0f, -18.4f), new Vector3(-17.4f, 0f, 5.2f), wood);
            BuildLogFence(root, "FenceEast", new Vector3(17.4f, 0f, -18.4f), new Vector3(17.4f, 0f, 5.2f), wood);
            BuildLogFence(root, "FenceRiverL", new Vector3(-16.8f, 0f, 5.4f), new Vector3(-2.2f, 0f, 5.4f), wood);
            BuildLogFence(root, "FenceRiverR", new Vector3(2.2f, 0f, 5.4f), new Vector3(16.8f, 0f, 5.4f), wood);

            StudioPrims.Cyl(root, "FallenLogA", new Vector3(-6.4f, 0.18f, -13.6f), new Vector3(0.28f, 1.4f, 0.28f), wood).transform.localRotation = Quaternion.Euler(0f, 28f, 90f);
            StudioPrims.Cyl(root, "FallenLogB", new Vector3(7.8f, 0.16f, -14.2f), new Vector3(0.24f, 1.2f, 0.24f), wood).transform.localRotation = Quaternion.Euler(0f, -18f, 90f);
            SpawnCampfire(root, new Vector3(-5.4f, 0f, -8.8f));
        }

        private static void BuildLogFence(Transform root, string name, Vector3 from, Vector3 to, Material wood)
        {
            var fence = StudioPrims.Empty(root, name, Vector3.zero);
            Vector3 delta = to - from;
            float length = delta.magnitude;
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.35f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float t = i / (float)(posts - 1);
                Vector3 p = Vector3.Lerp(from, to, t);
                StudioPrims.Cyl(fence.transform, "Post" + i, p + new Vector3(0f, 0.62f, 0f), new Vector3(0.12f, 0.62f, 0.12f), wood);
            }
            Vector3 mid = (from + to) * 0.5f;
            var rail = StudioPrims.Box(fence.transform, "Rail", mid + new Vector3(0f, 0.78f, 0f), new Vector3(Mathf.Abs(delta.x) + 0.12f, 0.08f, Mathf.Abs(delta.z) + 0.12f), wood);
            if (Mathf.Abs(delta.x) < Mathf.Abs(delta.z))
            {
                rail.transform.localScale = new Vector3(0.08f, 0.08f, length);
            }
            else
            {
                rail.transform.localScale = new Vector3(length, 0.08f, 0.08f);
            }
        }

        private static void SpawnCampfire(Transform root, Vector3 pos)
        {
            var stone = StudioMaterials.Lit("camp_stone", new Color(0.42f, 0.40f, 0.36f), 0.04f, 0.16f);
            var fire = StudioPrims.Empty(root, "VillageCampfire", pos);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                StudioPrims.Sphere(fire.transform, "Stone" + i, new Vector3(Mathf.Cos(a) * 0.42f, 0.10f, Mathf.Sin(a) * 0.42f), Vector3.one * 0.18f, stone);
            }
            var flame = StudioPrims.Sphere(fire.transform, "Flame", new Vector3(0f, 0.38f, 0f), Vector3.one * 0.28f,
                StudioMaterials.Emissive("camp_flame", new Color(0.92f, 0.48f, 0.12f), new Color(0.86f, 0.36f, 0.08f), 0.85f));
            var lightGo = new GameObject("CampLight");
            lightGo.transform.SetParent(fire.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.28f);
            light.range = 7.4f;
            light.intensity = 1.15f;
            light.shadows = LightShadows.None;
            var flicker = fire.AddComponent<TorchFlicker>();
            flicker.pointLight = light;
            flicker.flame = flame.transform;
        }

        private static void SpawnHallGlow(Transform root, Vector3 pos)
        {
            var glow = new GameObject("HallDoorGlow");
            glow.transform.SetParent(root, false);
            glow.transform.position = pos + new Vector3(0f, 1.35f, 1.15f);
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.48f);
            light.range = 6.2f;
            light.intensity = 0.95f;
            light.shadows = LightShadows.None;
        }

        private static void BuildVillageDressing(Transform root)
        {
            Vector3[] cottages =
            {
                new Vector3(-8.5f, 0f, -4.5f), new Vector3(-11f, 0f, -1.5f), new Vector3(8.8f, 0f, -5.2f),
                new Vector3(11.2f, 0f, -2.0f), new Vector3(-3.5f, 0f, -11f), new Vector3(3.8f, 0f, -11.5f)
            };
            string[] cottageIds = { "mv_cottage", "house_a", "env_village_house_a", "house_b", "env_village_house_b", "mv_cottage" };
            for (int i = 0; i < cottages.Length; i++)
            {
                if (StudioArtSpawner.TrySpawnEnvironment(cottageIds[i], root, cottages[i]) != null) continue;
                if (!string.IsNullOrEmpty(AssetOverrideRegistry.ResolveEnvironmentGlbPath(cottageIds[i]))) continue;
                var c = StudioPrims.Empty(root, "Cottage" + i, cottages[i]);
                ProceduralBuildingFactory.BuildCottage(c.transform, 1f);
            }

            if (StudioArtSpawner.TrySpawnEnvironment("env_stable", root, new Vector3(-13.5f, 0f, -8f)) == null
                && string.IsNullOrEmpty(AssetOverrideRegistry.ResolveEnvironmentGlbPath("env_stable")))
            {
                BuildStable(root, new Vector3(-13.5f, 0f, -8f));
            }
            if (StudioArtSpawner.TrySpawnEnvironment("prop_wooden_cart", root, new Vector3(5.2f, 0f, -3.4f)) == null
                && string.IsNullOrEmpty(AssetOverrideRegistry.ResolveEnvironmentGlbPath("prop_wooden_cart")))
            {
                BuildCart(root, new Vector3(5.2f, 0f, -3.4f));
            }
            if (StudioArtSpawner.TrySpawnEnvironment("cart", root, new Vector3(-4.8f, 0f, 3.2f)) == null
                && string.IsNullOrEmpty(AssetOverrideRegistry.ResolveEnvironmentGlbPath("cart")))
            {
                BuildCart(root, new Vector3(-4.8f, 0f, 3.2f));
            }

            var wood = StudioMaterials.Lit("prop_wood", new Color(0.48f, 0.32f, 0.16f), 0.03f, 0.2f);
            StudioPrims.Cyl(root, "BarrelA", new Vector3(2.4f, 0.4f, -1.2f), new Vector3(0.45f, 0.4f, 0.45f), wood);
            StudioPrims.Cyl(root, "BarrelB", new Vector3(2.9f, 0.4f, -1.0f), new Vector3(0.45f, 0.4f, 0.45f), wood);
            StudioPrims.Box(root, "CrateA", new Vector3(-2.6f, 0.3f, -1.4f), new Vector3(0.6f, 0.6f, 0.6f), wood);
            StudioPrims.Box(root, "CrateB", new Vector3(-3.2f, 0.25f, -1.1f), new Vector3(0.5f, 0.5f, 0.5f), wood);

            SpawnTorch(root, new Vector3(-2.2f, 0f, -0.4f));
            SpawnTorch(root, new Vector3(2.2f, 0f, -0.4f));
            SpawnTorch(root, new Vector3(-1.6f, 0f, 5.6f));
            SpawnTorch(root, new Vector3(1.6f, 0f, 5.6f));
            SpawnTorch(root, new Vector3(7.4f, 0f, 5.4f));
        }

        private static void BuildStable(Transform root, Vector3 pos)
        {
            var wood = StudioMaterials.Lit("stable_wood", new Color(0.46f, 0.30f, 0.16f), 0.03f, 0.2f);
            var roof = StudioMaterials.Lit("b_roof_terra", new Color(0.58f, 0.26f, 0.14f), 0.05f, 0.24f);
            var stable = StudioPrims.Empty(root, "Stable", pos);
            StudioPrims.Box(stable.transform, "Walls", new Vector3(0f, 1.1f, 0f), new Vector3(4.2f, 2.2f, 3.0f), wood);
            StudioPrims.Box(stable.transform, "Roof", new Vector3(0f, 2.4f, 0f), new Vector3(4.6f, 0.18f, 3.4f), roof);
            StudioPrims.Box(stable.transform, "Opening", new Vector3(0f, 0.9f, 1.52f), new Vector3(1.6f, 1.6f, 0.08f),
                StudioMaterials.Lit("stable_dark", new Color(0.12f, 0.08f, 0.05f), 0f, 0.1f));
        }

        private static void BuildCart(Transform root, Vector3 pos)
        {
            var wood = StudioMaterials.Lit("cart_wood", new Color(0.50f, 0.34f, 0.16f), 0.03f, 0.2f);
            var cart = StudioPrims.Empty(root, "Cart", pos);
            StudioPrims.Box(cart.transform, "Bed", new Vector3(0f, 0.55f, 0f), new Vector3(1.6f, 0.18f, 0.9f), wood);
            StudioPrims.Cyl(cart.transform, "WheelL", new Vector3(-0.55f, 0.32f, 0.5f), new Vector3(0.55f, 0.06f, 0.55f), wood).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            StudioPrims.Cyl(cart.transform, "WheelR", new Vector3(-0.55f, 0.32f, -0.5f), new Vector3(0.55f, 0.06f, 0.55f), wood).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        public static void SpawnTorch(Transform root, Vector3 pos)
        {
            var wood = StudioMaterials.Lit("torch_wood", new Color(0.36f, 0.22f, 0.10f), 0.03f, 0.2f);
            var torch = StudioPrims.Empty(root, "Torch", pos);
            StudioPrims.Cyl(torch.transform, "Post", new Vector3(0f, 0.7f, 0f), new Vector3(0.08f, 0.7f, 0.08f), wood);
            var flame = StudioPrims.Sphere(torch.transform, "Flame", new Vector3(0f, 1.5f, 0f), Vector3.one * 0.16f,
                StudioMaterials.Emissive("torch_flame", new Color(1f, 0.55f, 0.12f), new Color(1f, 0.42f, 0.08f), 0.85f));
            var lightGo = new GameObject("TorchLight");
            lightGo.transform.SetParent(torch.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.28f);
            light.range = 6.5f;
            light.intensity = 1.55f;
            light.shadows = LightShadows.None;
            var flicker = torch.AddComponent<TorchFlicker>();
            flicker.pointLight = light;
            flicker.flame = flame.transform;
            CombatVfx.CreateLooping(torch.transform, "TorchEmbers", new Vector3(0f, 1.55f, 0f), new Color(1f, 0.5f, 0.12f, 0.85f), 0.05f, 7f, 0.6f, new Vector3(0f, 0.6f, 0f));
        }

        private static void BuildParticles(Transform root)
        {
            CombatVfx.CreateLooping(root, "DustMotes", new Vector3(0f, 2.5f, -2f), new Color(1f, 0.92f, 0.7f, 0.35f), 0.06f, 8f, 4f, new Vector3(0.1f, 0.05f, 0.05f));
            CombatVfx.CreateLooping(root, "Fireflies", new Vector3(3f, 1.4f, 4f), new Color(0.78f, 0.68f, 0.32f, 0.55f), 0.05f, 5f, 3.2f, new Vector3(0.2f, 0.1f, 0.15f));
            var flock = StudioPrims.Empty(root, "BirdFlock", Vector3.zero).AddComponent<BirdFlock>();
            flock.Build(7);
        }

        private static void BuildStudioKits(Transform root)
        {
            TrySpawnEnv(root, "nature_kit", new Vector3(-18f, 0f, 2f));
            TrySpawnEnv(root, "props_kit", new Vector3(14f, 0f, -9f));
            TrySpawnEnv(root, "env_tavern", new Vector3(-15.5f, 0f, -12.5f));
            TrySpawnEnv(root, "env_bell_tower", new Vector3(15.2f, 0f, -12.8f));
            TrySpawnEnv(root, "mv_cottage", new Vector3(3.8f, 0f, -11.5f));
            TrySpawnEnv(root, "windmill", new Vector3(16.5f, 0f, 3.5f));
            TrySpawnEnv(root, "gazebo", new Vector3(4.8f, 0f, -14.2f));
            TrySpawnEnv(root, "prop_market_stall", new Vector3(2.8f, 0f, -6.4f));
            TrySpawnEnv(root, "prop_well_stone", new Vector3(-1.8f, 0f, -7.6f));
            TrySpawnEnv(root, "prop_anvil_forge", new Vector3(5.4f, 0f, -2.4f));
            TrySpawnEnv(root, "prop_blacksmith_workbench", new Vector3(6.2f, 0f, -3.6f));
            TrySpawnEnv(root, "prop_barrel_stack", new Vector3(2.6f, 0f, -1.1f));
            TrySpawnEnv(root, "prop_campfire", new Vector3(-5.4f, 0f, -8.8f));
            TrySpawnEnv(root, "prop_training_dummy", new Vector3(9.6f, 0f, -9.4f));
            TrySpawnEnv(root, "prop_war_banner", new Vector3(-0.8f, 0f, -4.8f));
            TrySpawnEnv(root, "prop_weapon_stand", new Vector3(4.2f, 0f, -4.6f));
            TrySpawnWeaponDisplay(root, "wpn_dagger", new Vector3(4.0f, 0.9f, -4.4f));
            TrySpawnWeaponDisplay(root, "wpn_crossbow", new Vector3(4.3f, 0.9f, -4.5f));
            TrySpawnWeaponDisplay(root, "wpn_golden_bow", new Vector3(4.6f, 0.9f, -4.6f));
            TrySpawnWeaponDisplay(root, "wpn_greatsword", new Vector3(4.15f, 0.9f, -4.8f));
            TrySpawnWeaponDisplay(root, "wpn_mace", new Vector3(4.45f, 0.9f, -4.85f));
            TrySpawnWeaponDisplay(root, "sword_0", new Vector3(3.9f, 0.9f, -4.7f));
            TrySpawnWeaponDisplay(root, "helmet_2", new Vector3(4.55f, 1.05f, -4.35f));
            TrySpawnWeaponDisplay(root, "pauldrons", new Vector3(4.7f, 1.0f, -4.55f));
            TrySpawnEnv(root, "stall", new Vector3(-6.6f, 0f, -6.8f));
            TrySpawnEnv(root, "crate", new Vector3(-2.6f, 0f, -1.4f));
            TrySpawnEnv(root, "hay", new Vector3(-12.4f, 0f, -9.2f));
            TrySpawnEnv(root, "fence", new Vector3(-9.4f, 0f, -18.6f));
            TrySpawnEnv(root, "well", new Vector3(1.6f, 0f, -8.8f));
            TrySpawnEnv(root, "rl_boat", new Vector3(10.4f, 0.05f, 8.6f));
            TrySpawnEnv(root, "boat", new Vector3(-9.6f, 0.05f, 8.8f));
            TrySpawnEnv(root, "rl_pine", new Vector3(-20f, 0f, -8f));
            TrySpawnEnv(root, "tree1", new Vector3(18.5f, 0f, -3f));
            TrySpawnEnv(root, "tree2", new Vector3(-17.2f, 0f, 6.5f));
            TrySpawnEnv(root, "tree3", new Vector3(17.8f, 0f, 6.2f));
            TrySpawnEnv(root, "rock1", new Vector3(-5.5f, 0f, 6.2f));
            TrySpawnEnv(root, "rl_camp", new Vector3(12.8f, 0f, 4.6f));
            TrySpawnEnv(root, "rl_mill", new Vector3(-16.4f, 0f, 4.2f));
            TrySpawnEnv(root, "rl_levee", new Vector3(13.6f, 0f, 5.8f));
            TrySpawnEnv(root, "rl_watchtower", new Vector3(-2.4f, 0f, -18.5f));
            TrySpawnEnv(root, "rl_well", new Vector3(7.4f, 0f, -12.6f));
            TrySpawnEnv(root, "env_stone_wall", new Vector3(-6.5f, 0f, -19.4f));
            TrySpawnEnv(root, "env_stone_gate", new Vector3(0f, 0f, -20.2f));
        }

        private static void TrySpawnWeaponDisplay(Transform root, string id, Vector3 pos)
        {
            var spawned = StudioArtSpawner.TrySpawnWeapon(id, root, pos);
            if (spawned != null)
            {
                spawned.transform.localRotation = Quaternion.Euler(0f, 25f, 12f);
                return;
            }
            string glb = AssetOverrideRegistry.ResolveWeaponGlbPath(id);
            if (!string.IsNullOrEmpty(glb))
            {
                StudioArtSpawner.SpawnGlbOrFallback(glb, id, root, pos, false, go =>
                {
                    if (go != null) go.transform.localRotation = Quaternion.Euler(0f, 25f, 12f);
                });
            }
        }

        private static void TrySpawnEnv(Transform root, string id, Vector3 pos)
        {
            var spawned = StudioArtSpawner.TrySpawnEnvironment(id, root, pos);
            if (spawned != null) return;
            string glb = AssetOverrideRegistry.ResolveEnvironmentGlbPath(id);
            if (!string.IsNullOrEmpty(glb))
            {
                StudioArtSpawner.SpawnGlbOrFallback(glb, id, root, pos, true, null);
            }
        }
    }
}
