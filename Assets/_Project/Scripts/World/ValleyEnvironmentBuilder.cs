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
            BuildTerrain(root);
            BuildRiver(root);
            BuildBridgeAndDock(root);
            BuildRoads(root);
            BuildNature(root);
            BuildPalisade(root);
            BuildVillageDressing(root);
            BuildParticles(root);
            TrySpawnKit(root, "nature_kit", new Vector3(-16f, 0f, -8f), 1f);
            TrySpawnKit(root, "props_kit", new Vector3(8f, 0f, -4f), 1f);
            return root;
        }

        public static void ApplyAtmosphere()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.86f, 0.74f, 0.52f);
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 78f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.70f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.52f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.26f, 0.16f);

            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.color = new Color(1f, 0.86f, 0.62f);
                sun.intensity = 1.42f;
                sun.transform.rotation = Quaternion.Euler(38f, -48f, 0f);
                sun.shadows = LightShadows.Hard;
            }

            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.78f, 0.68f, 0.48f);
                cam.farClipPlane = 120f;
            }
        }

        private static void BuildTerrain(Transform root)
        {
            var grass = StudioPrims.Prim(PrimitiveType.Plane, root, "ValleyGrass", Vector3.zero, new Vector3(9.5f, 1f, 9.5f), StudioMaterials.GroundGrass(), true);
            grass.layer = 0;

            // Gentle valley walls
            var earth = StudioMaterials.GroundDirt();
            StudioPrims.Box(root, "WestRise", new Vector3(-28f, 1.4f, 0f), new Vector3(10f, 2.8f, 70f), earth);
            StudioPrims.Box(root, "EastRise", new Vector3(28f, 1.4f, 0f), new Vector3(10f, 2.8f, 70f), earth);
            StudioPrims.Box(root, "SouthRise", new Vector3(0f, 1.1f, -32f), new Vector3(70f, 2.2f, 8f), earth);

            var stone = StudioMaterials.Lit("embankment", new Color(0.55f, 0.52f, 0.46f), 0.05f, 0.2f);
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
            var cobble = StudioMaterials.GroundPebble();
            var dirt = StudioMaterials.GroundDirt();
            StudioPrims.Box(root, "MainRoad", new Vector3(0f, 0.03f, -1f), new Vector3(3.2f, 0.04f, 22f), cobble);
            StudioPrims.Box(root, "CrossRoad", new Vector3(0f, 0.03f, -2f), new Vector3(22f, 0.04f, 2.6f), cobble);
            StudioPrims.Box(root, "RiverPath", new Vector3(4f, 0.03f, 5.4f), new Vector3(14f, 0.04f, 1.6f), dirt);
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
            var leaf = StudioMaterials.Lit("pine_leaf", new Color(0.22f, 0.42f, 0.22f), 0.02f, 0.16f);
            StudioPrims.Cyl(tree.transform, "Trunk", new Vector3(0f, 0.9f, 0f), new Vector3(0.22f, 0.9f, 0.22f), bark);
            var crown = StudioPrims.Empty(tree.transform, "Crown", new Vector3(0f, 1.8f, 0f));
            StudioPrims.Sphere(crown.transform, "C1", new Vector3(0f, 0.4f, 0f), new Vector3(1.5f, 1.3f, 1.5f), leaf);
            StudioPrims.Sphere(crown.transform, "C2", new Vector3(0f, 1.2f, 0f), new Vector3(1.1f, 1.1f, 1.1f), leaf);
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

        private static void BuildPalisade(Transform root)
        {
            var wood = StudioMaterials.Lit("palisade", new Color(0.42f, 0.28f, 0.14f), 0.03f, 0.18f);
            for (int i = 0; i < 16; i++)
            {
                float x = -10f + i * 1.3f;
                StudioPrims.Cyl(root, "StakeS" + i, new Vector3(x, 0.85f, -20f), new Vector3(0.16f, 0.85f, 0.16f), wood);
            }
        }

        private static void BuildVillageDressing(Transform root)
        {
            Vector3[] cottages =
            {
                new Vector3(-8.5f, 0f, -4.5f), new Vector3(-11f, 0f, -1.5f), new Vector3(8.8f, 0f, -5.2f),
                new Vector3(11.2f, 0f, -2.0f), new Vector3(-3.5f, 0f, -11f), new Vector3(3.8f, 0f, -11.5f)
            };
            for (int i = 0; i < cottages.Length; i++)
            {
                var c = StudioPrims.Empty(root, "Cottage" + i, cottages[i]);
                ProceduralBuildingFactory.BuildCottage(c.transform, 1f);
            }

            BuildStable(root, new Vector3(-13.5f, 0f, -8f));
            BuildCart(root, new Vector3(5.2f, 0f, -3.4f));
            BuildCart(root, new Vector3(-4.8f, 0f, 3.2f));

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
                StudioMaterials.Emissive("torch_flame", new Color(1f, 0.55f, 0.12f), new Color(1f, 0.42f, 0.08f), 3.6f));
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
            CombatVfx.CreateLooping(root, "Fireflies", new Vector3(3f, 1.4f, 4f), new Color(0.85f, 1f, 0.45f, 0.7f), 0.05f, 5f, 3.2f, new Vector3(0.2f, 0.1f, 0.15f));
            var flock = StudioPrims.Empty(root, "BirdFlock", Vector3.zero).AddComponent<BirdFlock>();
            flock.Build(7);
        }

        private static void TrySpawnKit(Transform root, string id, Vector3 pos, float scale)
        {
            var prefab = AssetOverrideRegistry.LoadEnvironmentModel(id);
            if (prefab != null)
            {
                GltfModelSpawner.TryInstantiatePrefab(prefab, root, pos, scale);
                return;
            }
            string glb = AssetOverrideRegistry.ResolveEnvironmentGlbPath(id);
            if (!string.IsNullOrEmpty(glb))
            {
                GltfModelSpawner.SpawnGlbAsync(glb, root, pos, scale, null);
            }
        }
    }
}
