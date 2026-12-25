using UnityEngine;
using UnityEngine.SceneManagement;
using RiverLord.Buildings;
using RiverLord.Presentation;
using RiverLord.Characters;
using RiverLord.Combat;
using RiverLord.Core;
using RiverLord.Cutscenes;
using RiverLord.Story;
using RiverLord.Territory;
using RiverLord.UI;

namespace RiverLord.World
{
    /// <summary>
    /// Rebuilds the graybox Village scene into the studio riverside valley at Play Mode,
    /// even if Setup Project has not been re-run yet.
    /// </summary>
    public sealed class VillageRuntimeBootstrap : MonoBehaviour
    {
        public static VillageRuntimeBootstrap Instance { get; private set; }
        private bool _built;

        public static void Ensure()
        {
            if (SceneManager.GetActiveScene().name != "Village") return;
            if (Instance != null)
            {
                Instance.BuildIfNeeded();
                return;
            }

            var host = GameManager.Instance != null ? GameManager.Instance.gameObject : new GameObject("VillageRuntimeBootstrap");
            var boot = host.GetComponent<VillageRuntimeBootstrap>() ?? host.AddComponent<VillageRuntimeBootstrap>();
            boot.BuildIfNeeded();
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            BuildIfNeeded();
        }

        public void BuildIfNeeded()
        {
            if (_built) return;
            if (SceneManager.GetActiveScene().name != "Village") return;
            _built = true;

            HideGraybox();
            VillagePostProcess.Ensure();
            var world = ValleyEnvironmentBuilder.Build(null);

            EnsureCameraRig();
            VillagePlotCatalog.EnsureRuntimeDefinitions(GameManager.Instance?.Buildings);
            GameManager.Instance?.Heroes?.EnsureRuntimeHeroes();
            EnsureBuildings();
            EnsureExtraPlots();
            EnsureHeroes(world);
            EnsureTerritoryMarkers();
            EnsureSystems(world);
            if (GameManager.Instance != null && SaveManager.Instance?.Data != null)
            {
                GameManager.Instance.Features?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Hospital?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Store?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Quests?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Vitals?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Vip?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Mail?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Bag?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Stars?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Raids?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.LiveOps?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Settings?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.Decrees?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.DailyLogin?.InitializeFromSave(SaveManager.Instance.Data);
                GameManager.Instance.WorldMap?.InitializeFromSave(SaveManager.Instance.Data);
            }
            PolishHud();

            var opening = GetComponent<OpeningCinematicDirector>() ?? gameObject.AddComponent<OpeningCinematicDirector>();
            var life = GetComponent<VillageLifeDirector>() ?? gameObject.AddComponent<VillageLifeDirector>();
            var saga = GetComponent<SagaDirector>() ?? gameObject.AddComponent<SagaDirector>();
            if (GetComponent<CinematicOverlayController>() == null) gameObject.AddComponent<CinematicOverlayController>();
            life.Populate(world);
            opening.Bind(world, life);
            saga.Bind(world, life);
            GameEvents.RaiseToast("Köy hazır — binalara dokun, kaynak topla, Sefer ile savaşa çık.");
            RiverLord.Story.QuestGuidanceManager.Instance?.Refresh();
        }

        private static void HideGraybox()
        {
            string[] names = { "VillageGround", "GreatRiver" };
            for (int i = 0; i < names.Length; i++)
            {
                var go = GameObject.Find(names[i]);
                if (go != null) go.SetActive(false);
            }

            var anchors = FindObjectsByType<BuildingVisualAnchor>(FindObjectsSortMode.None);
            for (int i = 0; i < anchors.Length; i++)
            {
                HidePrimitiveChildren(anchors[i].transform);
            }

            HideActorCapsule("Actor_Lord");
            HideActorCapsule("Actor_Rowan");
            HideActorCapsule("Actor_Lina");
            HideLegacyBorderPosts();
            HideStrayPrimitives();
        }

        private static void HideStrayPrimitives()
        {
            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                var rend = renderers[i];
                if (rend == null) continue;
                string n = rend.gameObject.name ?? string.Empty;
                bool strayActor = n.StartsWith("Actor_");
                bool strayBeacon = n.StartsWith("ExpansionBeacon_") && rend.GetComponent<MeshFilter>() != null
                    && rend.GetComponent<MeshFilter>().sharedMesh != null
                    && rend.GetComponent<MeshFilter>().sharedMesh.name.IndexOf("Cylinder", System.StringComparison.OrdinalIgnoreCase) >= 0;
                bool strayCapsule = rend.GetComponent<MeshFilter>() != null
                    && rend.GetComponent<MeshFilter>().sharedMesh != null
                    && rend.GetComponent<MeshFilter>().sharedMesh.name.IndexOf("Capsule", System.StringComparison.OrdinalIgnoreCase) >= 0
                    && (n.StartsWith("Actor_") || n.IndexOf("Placeholder", System.StringComparison.OrdinalIgnoreCase) >= 0);
                if (!strayActor && !strayBeacon && !strayCapsule) continue;
                rend.enabled = false;
                var col = rend.GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }
        }

        private static void HideActorCapsule(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.enabled = false;
            var filter = go.GetComponent<MeshFilter>();
            if (filter != null) filter.sharedMesh = null;
            var col = go.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            go.transform.localScale = Vector3.one * 0.01f;
        }

        private static void HideLegacyBorderPosts()
        {
            var roots = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int i = 0; i < roots.Length; i++)
            {
                var t = roots[i];
                if (t == null || string.IsNullOrEmpty(t.name) || !t.name.StartsWith("BorderPost_Stage")) continue;
                t.gameObject.SetActive(false);
            }
        }

        private static void HidePrimitiveChildren(Transform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i);
                if (child.GetComponent<BuildingVisualAnchor>() != null) continue;
                if (child.name == "VisualRoot")
                {
                    HidePrimitiveChildren(child);
                    continue;
                }
                if (child.GetComponent<MeshFilter>() != null)
                {
                    Object.Destroy(child.gameObject);
                    continue;
                }
                HidePrimitiveChildren(child);
            }
        }

        private void EnsureCameraRig()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (cam.GetComponent<VillageCameraController>() == null) cam.gameObject.AddComponent<VillageCameraController>();
            if (cam.GetComponent<VillageInteractionController>() == null) cam.gameObject.AddComponent<VillageInteractionController>();
            cam.fieldOfView = 32f;
            cam.transform.position = new Vector3(0f, 18.4f, -15.6f);
            cam.transform.LookAt(new Vector3(0f, 1.1f, -1.4f));
        }

        private void EnsureBuildings()
        {
            EnsureBuilding("well", new Vector3(-3.6f, 0f, -1.2f));
            EnsureBuilding("camp", new Vector3(6.8f, 0f, 4.2f));
            EnsureBuilding("mill", new Vector3(-7.4f, 0f, 3.8f));
            EnsureBuilding("levee", new Vector3(8.2f, 0f, -1.6f));
            EnsureBuilding("watchtower", new Vector3(0.2f, 0f, -8.4f));
            EnsureBuilding("forge", new Vector3(4.6f, 0f, -3.2f));
            EnsureForgeDefinition();
        }

        private static void EnsureForgeDefinition()
        {
            var buildings = GameManager.Instance?.Buildings;
            if (buildings == null || buildings.GetDefinition("forge") != null) return;
            var so = ScriptableObject.CreateInstance<BuildingDataSO>();
            so.buildingId = "forge";
            so.displayNameTr = "Demirci Ocağı";
            so.descriptionTr = "Kılıç, kalkan ve mızrak döver; kahraman teçhizatının kalbidir.";
            so.producedResource = RiverLord.Economy.ResourceType.Gold;
            so.baseProductionPerMin = 12f;
            so.baseGoldCost = 80;
            so.baseWoodCost = 40;
            so.baseStoneCost = 25;
            so.requiredTerritoryStage = 1;
            buildings.AddRuntimeDefinition(so);
        }

        private void EnsureBuilding(string id, Vector3 pos)
        {
            var existing = GameObject.Find("Building_" + id);
            GameObject root = existing != null ? existing : new GameObject("Building_" + id);
            root.transform.position = pos;
            var anchor = root.GetComponent<BuildingVisualAnchor>() ?? root.AddComponent<BuildingVisualAnchor>();
            anchor.buildingId = id;
            if (anchor.visualRoot == null)
            {
                var vis = new GameObject("VisualRoot");
                vis.transform.SetParent(root.transform, false);
                anchor.visualRoot = vis.transform;
            }

            if (root.GetComponent<BoxCollider>() == null)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.4f, 0f);
                box.size = new Vector3(3.6f, 3.2f, 3.6f);
            }

            if (root.GetComponent<GuideTargetMarker>() == null)
            {
                var marker = root.AddComponent<GuideTargetMarker>();
                marker.targetId = id;
            }

            int level = GameManager.Instance?.Buildings != null ? GameManager.Instance.Buildings.GetLevel(id) : (id == "well" ? 1 : 0);
            ProceduralBuildingFactory.Rebuild(anchor.visualRoot, id, Mathf.Max(1, level));
            GameManager.Instance?.Buildings?.RegisterVisualAnchor(anchor);

            var router = FindFirstObjectByType<OneTapGuideRouter>();
            router?.RegisterTarget(id, root.transform);
        }

        private void EnsureHeroes(Transform world)
        {
            PlaceHero(world, "lord", "Actor_Lord", new Vector3(0f, 0f, -2.2f), true);
            PlaceHero(world, "rowan", "Actor_Rowan", new Vector3(-2.4f, 0f, -2.6f), false);
            PlaceHero(world, "lina", "Actor_Lina", new Vector3(2.4f, 0f, -2.6f), false);
            ProceduralCharacterFactory.Spawn(world, "bram", new Vector3(3.6f, 0f, -4.2f));
            ProceduralCharacterFactory.Spawn(world, "sera", new Vector3(-3.8f, 0f, -4.4f));
            ProceduralCharacterFactory.Spawn(world, "alparslan", new Vector3(5.4f, 0f, -6.2f), mounted: true);
            ProceduralCharacterFactory.Spawn(world, "elara", new Vector3(-5.2f, 0f, -6.0f));
        }

        private void PlaceHero(Transform world, string id, string actorName, Vector3 pos, bool mounted)
        {
            var rig = ProceduralCharacterFactory.Spawn(world, id, pos, mounted);
            var actor = GameObject.Find(actorName);
            if (actor != null)
            {
                var marker = actor.GetComponent<CutsceneActorMarker>() ?? actor.AddComponent<CutsceneActorMarker>();
                marker.actorTag = id;
                actor.transform.position = pos;
                GameManager.Instance?.Cutscenes?.RegisterActor(id, rig.transform);
            }
            else
            {
                var marker = rig.gameObject.AddComponent<CutsceneActorMarker>();
                marker.actorTag = id;
                GameManager.Instance?.Cutscenes?.RegisterActor(id, rig.transform);
            }
        }

        private void EnsureTerritoryMarkers()
        {
            RestyleTerritoryMist();
            // Existing mist volumes remain; add clickable expansion beacons.
            CreateBeacon(1, "Kuzey Değirmen Kıyısı", new Vector3(-12f, 0f, 5f));
            CreateBeacon(2, "Doğu Taş Ocağı", new Vector3(12f, 0f, 5f));
            CreateBeacon(3, "Güney Gözcü Tepesi", new Vector3(0f, 0f, -16f));
            CreateBeacon(4, "Yukarı Baraj Kapısı", new Vector3(0f, 0f, 18f));
            CreateBeacon(5, "Demir Geçit", new Vector3(16f, 0f, 15.2f));
            CreateBeacon(6, "Gümüş Kanyon", new Vector3(-16f, 0f, 15.4f));
            CreateBeacon(7, "Vasal Kıyı", new Vector3(14f, 0f, -14f));
            CreateBeacon(8, "İmparatorluk Ucu", new Vector3(0f, 0f, 24f));
        }

        private static void RestyleTerritoryMist()
        {
            var roots = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int i = 0; i < roots.Length; i++)
            {
                var t = roots[i];
                if (t == null || string.IsNullOrEmpty(t.name) || !t.name.StartsWith("TerritoryMist_Stage")) continue;
                Vector3 pos = t.position;
                t.position = new Vector3(pos.x, 0.22f, pos.z);
                Vector3 scale = t.localScale;
                t.localScale = new Vector3(Mathf.Max(scale.x, 8f), 0.42f, Mathf.Max(scale.z, 6f));
                StudioMaterials.ApplyTerritoryMist(t.gameObject);
            }
        }

        private static void CreateBeacon(int stage, string name, Vector3 pos)
        {
            var go = StudioPrims.Empty(null, "ExpansionBeacon_" + stage, pos);
            var wood = StudioMaterials.Lit("beacon_wood", new Color(0.40f, 0.26f, 0.13f), 0.03f, 0.18f);
            var stone = StudioMaterials.Lit("beacon_stone", new Color(0.46f, 0.44f, 0.38f), 0.04f, 0.16f);
            var gold = StudioMaterials.Lit("beacon_gold", new Color(0.62f, 0.50f, 0.26f), 0.35f, 0.32f);
            var cloth = StudioMaterials.Lit("beacon_flag", new Color(0.48f, 0.18f, 0.14f), 0.04f, 0.22f);

            StudioPrims.Cyl(go.transform, "CairnBase", new Vector3(0f, 0.10f, 0f), new Vector3(0.72f, 0.10f, 0.72f), stone, true);
            StudioPrims.Cyl(go.transform, "CairnMid", new Vector3(0.04f, 0.26f, -0.02f), new Vector3(0.50f, 0.08f, 0.46f), stone);
            StudioPrims.Cyl(go.transform, "CairnTop", new Vector3(-0.03f, 0.40f, 0.03f), new Vector3(0.32f, 0.07f, 0.30f), stone);
            StudioPrims.Cyl(go.transform, "Post", new Vector3(0f, 0.95f, 0f), new Vector3(0.08f, 0.55f, 0.08f), wood);
            StudioPrims.Box(go.transform, "Arm", new Vector3(0.28f, 1.38f, 0f), new Vector3(0.56f, 0.06f, 0.06f), wood);
            StudioPrims.Box(go.transform, "Flag", new Vector3(0.42f, 1.22f, 0.01f), new Vector3(0.32f, 0.22f, 0.02f), cloth);
            StudioPrims.Sphere(go.transform, "Finial", new Vector3(0f, 1.52f, 0f), Vector3.one * 0.08f, gold);

            var marker = go.AddComponent<ExpansionClickMarker>();
            marker.stage = stage;
            marker.displayNameTr = name;
        }

        private void EnsureSystems(Transform world)
        {
            if (GetComponent<FeedbackVfxController>() == null) gameObject.AddComponent<FeedbackVfxController>();
            var boss = GetComponent<BossEncounterDirector>() ?? gameObject.AddComponent<BossEncounterDirector>();
            boss.BindWorld(world);
            if (GetComponent<VillageWorldFeedback>() == null) gameObject.AddComponent<VillageWorldFeedback>();
            if (GetComponent<VillagePlacementController>() == null) gameObject.AddComponent<VillagePlacementController>();
        }

        private void EnsureExtraPlots()
        {
            var save = SaveManager.Instance?.Data;
            if (save?.BuildingPlots == null) return;
            for (int i = 0; i < save.BuildingPlots.Count; i++)
            {
                var plot = save.BuildingPlots[i];
                if (plot == null || !plot.Placed) continue;
                EnsureBuilding(plot.Id, new Vector3(plot.X, 0f, plot.Z));
            }
        }

        private static void PolishHud()
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            var safe = canvas.transform.Find("SafeArea");
            if (safe == null)
            {
                var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
                go.transform.SetParent(canvas.transform, false);
                var rect = go.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                var children = new System.Collections.Generic.List<Transform>();
                for (int i = 0; i < canvas.transform.childCount; i++)
                {
                    var child = canvas.transform.GetChild(i);
                    if (child != go.transform) children.Add(child);
                }
                for (int i = 0; i < children.Count; i++) children[i].SetParent(go.transform, true);
            }

            var hud = canvas.GetComponent<UIPanelController>() ?? canvas.GetComponentInChildren<UIPanelController>();
            hud?.EnsureStudioChrome();
            var tracker = canvas.GetComponent<QuestTrackerHud>() ?? canvas.gameObject.AddComponent<QuestTrackerHud>();
            tracker.EnsureBuilt(canvas.transform);
            var store = canvas.GetComponent<StorefrontPanel>() ?? canvas.gameObject.AddComponent<StorefrontPanel>();
            store.EnsureBuilt(canvas.transform);
            var villageHud = canvas.GetComponent<VillageHudDirector>() ?? canvas.gameObject.AddComponent<VillageHudDirector>();
            villageHud.EnsureBuilt(canvas);
            var guide = canvas.GetComponent<VillageGuidanceDirector>() ?? canvas.gameObject.AddComponent<VillageGuidanceDirector>();
            var guideRoot = canvas.transform.Find("SafeArea");
            guide.EnsureBuilt(guideRoot != null ? guideRoot : canvas.transform);
            VillageWorldFeedback.Instance?.RefreshAll();
        }
    }
}
