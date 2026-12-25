using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RiverLord.Buildings;
using RiverLord.Characters;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.Heroes;
using RiverLord.Presentation;
using RiverLord.Story;
using RiverLord.UI;

namespace RiverLord.World
{
    /// <summary>
    /// Live village readability: scaffolds, timers, level tags, worker bubbles, hero pins, quest bubbles.
    /// </summary>
    public sealed class VillageWorldFeedback : MonoBehaviour
    {
        public static VillageWorldFeedback Instance { get; private set; }

        private readonly Dictionary<string, Overlay> _buildings = new Dictionary<string, Overlay>();
        private readonly List<HeroPin> _pins = new List<HeroPin>();
        private readonly List<WorldBubble> _bubbles = new List<WorldBubble>();
        private float _refresh;

        private sealed class Overlay
        {
            public Transform root;
            public Text timer;
            public Text level;
            public GameObject arrow;
            public GameObject worker;
            public GameObject check;
            public GameObject scaffold;
        }

        private sealed class HeroPin
        {
            public Transform follow;
            public GameObject root;
            public string heroId;
        }

        private sealed class WorldBubble
        {
            public Transform follow;
            public GameObject root;
            public string action;
            public string payload;
        }

        private void Awake() => Instance = this;

        public void RefreshAll()
        {
            EnsureBuildingOverlays();
            EnsureHeroPins();
            EnsureQuestBubbles();
            TickVisuals();
        }

        private void LateUpdate()
        {
            _refresh += Time.unscaledDeltaTime;
            if (_refresh >= 0.2f)
            {
                _refresh = 0f;
                RefreshAll();
            }
            BillboardAll();
        }

        private void EnsureBuildingOverlays()
        {
            var anchors = FindObjectsByType<BuildingVisualAnchor>(FindObjectsSortMode.None);
            for (int i = 0; i < anchors.Length; i++)
            {
                var anchor = anchors[i];
                if (anchor == null || string.IsNullOrEmpty(anchor.buildingId)) continue;
                if (!_buildings.ContainsKey(anchor.buildingId))
                {
                    _buildings[anchor.buildingId] = CreateOverlay(anchor);
                }
            }
        }

        private Overlay CreateOverlay(BuildingVisualAnchor anchor)
        {
            var overlay = new Overlay { root = anchor.transform };
            overlay.scaffold = anchor.scaffoldObject;
            if (overlay.scaffold == null)
            {
                overlay.scaffold = new GameObject("Scaffold3D");
                overlay.scaffold.transform.SetParent(anchor.transform, false);
                ProceduralBuildingFactory.BuildScaffold(overlay.scaffold.transform);
                overlay.scaffold.SetActive(false);
                anchor.scaffoldObject = overlay.scaffold;
            }

            var canvas = MakeWorldCanvas(anchor.transform, "BuildOverlay", new Vector3(0f, 3.35f, 0f), new Vector2(220f, 110f));
            overlay.timer = MakeWorldLabel(canvas.transform, "Timer", "", new Vector2(0.22f, 0.62f), new Vector2(0.98f, 0.98f));
            overlay.arrow = MakeCircleBubble(canvas.transform, "Arrow", "▲", new Vector2(0.70f, 0.08f), new Vector2(0.98f, 0.58f), VillageUiKit.SkyBlue, () =>
            {
                VillageHudDirector.Instance?.OpenBuildingUpgrade(anchor.buildingId);
            });
            overlay.worker = MakeCircleBubble(canvas.transform, "Worker", "♟", new Vector2(0.36f, 0.08f), new Vector2(0.64f, 0.58f), VillageUiKit.SkyBlue, () =>
            {
                VillageHudDirector.Instance?.OpenWorkers(anchor.buildingId);
            });
            overlay.check = MakeCircleBubble(canvas.transform, "Check", "✓", new Vector2(0.02f, 0.08f), new Vector2(0.30f, 0.58f), VillageUiKit.Emerald, () =>
            {
                var timer = GameManager.Instance?.Timers?.GetTimerForTarget(TimerQueueType.Builder, anchor.buildingId);
                if (timer != null && GameManager.Instance.Timers.CanFreeFinish(timer))
                {
                    GameManager.Instance.Timers.TryFreeFinish(timer.TimerId);
                    GameEvents.RaiseToast("İnşaat ücretsiz tamamlandı.");
                }
                else CollectOrOpen(anchor.buildingId);
            });

            var sign = MakeWorldCanvas(anchor.transform, "LevelSign", new Vector3(1.15f, 0.85f, 1.05f), new Vector2(54f, 64f));
            var post = VillageUiKit.Image(sign.transform, "Post", new Vector2(0.42f, 0.00f), new Vector2(0.58f, 0.42f), new Color(0.40f, 0.26f, 0.13f, 1f));
            post.raycastTarget = false;
            var board = VillageUiKit.StyledPanel(sign.transform, "Board", new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.96f), "btn_bronze");
            overlay.level = MakeWorldLabel(board.transform, "Lv", "1", Vector2.zero, Vector2.one);
            return overlay;
        }

        private void TickVisuals()
        {
            var buildings = GameManager.Instance?.Buildings;
            var timers = GameManager.Instance?.Timers;
            if (buildings == null) return;

            foreach (var kv in _buildings)
            {
                var overlay = kv.Value;
                int level = buildings.GetLevel(kv.Key);
                if (overlay.level != null) overlay.level.text = Mathf.Max(0, level).ToString();
                var timer = timers?.GetTimerForTarget(TimerQueueType.Builder, kv.Key);
                bool constructing = timer != null;
                if (overlay.scaffold != null)
                {
                    if (constructing && overlay.scaffold.transform.childCount == 0)
                        ProceduralBuildingFactory.BuildScaffold(overlay.scaffold.transform);
                    overlay.scaffold.SetActive(constructing);
                }
                if (overlay.timer != null)
                {
                    overlay.timer.text = constructing ? "-" + FormatShort(timer.RemainingSeconds) : "";
                }
                bool free = constructing && timers.CanFreeFinish(timer);
                bool collectReady = !constructing && buildings.GetLevel(kv.Key) > 0 && buildings.GetHourlyProduction(kv.Key) > 0.1f;
                VillageUiKit.SetActive(overlay.check, (constructing && (free || timer.IsFinished)) || collectReady);
                VillageUiKit.SetActive(overlay.arrow, !constructing && buildings.CanAffordUpgrade(kv.Key));
                VillageUiKit.SetActive(overlay.worker, !constructing && buildings.HasOpenWorkerSlot(kv.Key));
            }
        }

        private void EnsureHeroPins()
        {
            var rigs = FindObjectsByType<CharacterRig>(FindObjectsSortMode.None);
            var heroes = GameManager.Instance?.Heroes;
            for (int i = 0; i < rigs.Length; i++)
            {
                var rig = rigs[i];
                if (rig == null || heroes?.GetDefinition(rig.characterId) == null) continue;
                if (FindPin(rig) != null) continue;
                var canvas = MakeWorldCanvas(rig.transform, "HeroPin", new Vector3(0f, 2.4f, 0f), new Vector2(70f, 70f));
                string id = rig.characterId;
                MakeWorldButton(canvas.transform, "Pin", "●", Vector2.zero, Vector2.one, () =>
                {
                    VillageHudDirector.Instance?.OpenHeroDetail(id);
                });
                _pins.Add(new HeroPin { follow = rig.transform, root = canvas.gameObject, heroId = id });
            }

            for (int i = 0; i < _pins.Count; i++)
            {
                var pin = _pins[i];
                if (pin.root == null) continue;
                var entry = heroes?.GetEntry(pin.heroId);
                bool show = entry != null && entry.Unlocked && (heroes.CanLevelUp(pin.heroId) || heroes.CanStarUp(pin.heroId) || entry.Wounded);
                pin.root.SetActive(show);
            }
        }

        private HeroPin FindPin(CharacterRig rig)
        {
            for (int i = 0; i < _pins.Count; i++)
            {
                if (_pins[i].follow == rig.transform) return _pins[i];
            }
            return null;
        }

        private void EnsureQuestBubbles()
        {
            if (_bubbles.Count > 0)
            {
                TickBubbles();
                return;
            }

            var villagers = FindObjectsByType<CharacterRig>(FindObjectsSortMode.None);
            int made = 0;
            for (int i = 0; i < villagers.Length && made < 3; i++)
            {
                if (villagers[i] == null) continue;
                if (GameManager.Instance?.Heroes?.GetDefinition(villagers[i].characterId) != null) continue;
                var canvas = MakeWorldCanvas(villagers[i].transform, "QuestBubble", new Vector3(0f, 2.3f, 0f), new Vector2(64f, 64f));
                MakeWorldButton(canvas.transform, "Q", "?", Vector2.zero, Vector2.one, () =>
                {
                    QuestGuidanceManager.Instance?.TapCurrentObjective();
                });
                _bubbles.Add(new WorldBubble { follow = villagers[i].transform, root = canvas.gameObject, action = "quest" });
                made++;
            }

            var hall = GameObject.Find("Building_well");
            if (hall != null)
            {
                var gift = MakeWorldCanvas(hall.transform, "GiftBubble", new Vector3(-1.2f, 3.6f, 0f), new Vector2(64f, 64f));
                MakeWorldButton(gift.transform, "G", "🎁", Vector2.zero, Vector2.one, () => VillageHudDirector.Instance?.OpenMail());
                _bubbles.Add(new WorldBubble { follow = hall.transform, root = gift.gameObject, action = "gift" });

                var heal = MakeWorldCanvas(hall.transform, "HealBubble", new Vector3(1.2f, 3.6f, 0f), new Vector2(64f, 64f));
                MakeWorldButton(heal.transform, "H", "🏥", Vector2.zero, Vector2.one, () =>
                {
                    VillageHudDirector.Instance?.OpenHeroRoster();
                });
                _bubbles.Add(new WorldBubble { follow = hall.transform, root = heal.gameObject, action = "heal" });
            }
            TickBubbles();
        }

        private void TickBubbles()
        {
            bool claim = QuestGuidanceManager.Instance != null && QuestGuidanceManager.Instance.IsReadyToClaim;
            bool mail = (MailCount() > 0);
            bool wounded = false;
            var heroes = GameManager.Instance?.Heroes;
            if (heroes != null)
            {
                for (int i = 0; i < heroes.Catalog.Count; i++)
                {
                    var e = heroes.Catalog[i] != null ? heroes.GetEntry(heroes.Catalog[i].heroId) : null;
                    if (e != null && e.Wounded) wounded = true;
                }
            }

            for (int i = 0; i < _bubbles.Count; i++)
            {
                var b = _bubbles[i];
                if (b.root == null) continue;
                if (b.action == "gift") b.root.SetActive(claim || mail);
                else if (b.action == "heal") b.root.SetActive(wounded);
                else b.root.SetActive(QuestGuidanceManager.Instance?.Current != null);
            }
        }

        private static int MailCount() => RiverLord.Village.MailInboxManager.Instance?.UnreadCount ?? 0;

        private void BillboardAll()
        {
            if (Camera.main == null) return;
            foreach (var kv in _buildings)
            {
                var canvas = kv.Value.root != null ? kv.Value.root.Find("BuildOverlay") : null;
                Face(canvas);
                Face(kv.Value.root != null ? kv.Value.root.Find("LevelSign") : null);
            }
            for (int i = 0; i < _pins.Count; i++) Face(_pins[i].root != null ? _pins[i].root.transform : null);
            for (int i = 0; i < _bubbles.Count; i++) Face(_bubbles[i].root != null ? _bubbles[i].root.transform : null);
        }

        private static void Face(Transform t)
        {
            if (t == null || Camera.main == null) return;
            t.rotation = Quaternion.LookRotation(t.position - Camera.main.transform.position);
        }

        private static Canvas MakeWorldCanvas(Transform parent, string name, Vector3 local, Vector2 size)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (existing == null) go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = Vector3.one * 0.012f;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            return canvas;
        }

        private static Text MakeWorldLabel(Transform parent, string name, string text, Vector2 min, Vector2 max)
        {
            return VillageUiKit.Label(parent, name, text, 18, min, max, TextAnchor.MiddleCenter, VillageUiKit.Parchment);
        }

        private static GameObject MakeWorldButton(Transform parent, string name, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            return VillageUiKit.Button(parent, name, label, min, max, action, VillageUiKit.Wood, 18).gameObject;
        }

        private static GameObject MakeCircleBubble(Transform parent, string name, string label, Vector2 min, Vector2 max, Color color, UnityEngine.Events.UnityAction action)
        {
            var btn = VillageUiKit.Button(parent, name, label, min, max, action, color, 18);
            var img = btn.GetComponent<UnityEngine.UI.Image>();
            img.sprite = VillageUiKit.GetUiSprite("hud_circle");
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            return btn.gameObject;
        }

        private static void CollectOrOpen(string buildingId)
        {
            var buildings = GameManager.Instance?.Buildings;
            var res = GameManager.Instance?.Resources;
            var def = buildings?.GetDefinition(buildingId);
            if (buildings != null && res != null && def != null && buildings.GetLevel(buildingId) > 0)
            {
                float hourly = buildings.GetHourlyProduction(buildingId);
                int grant = Mathf.Max(1, Mathf.RoundToInt(hourly / 12f));
                res.Add(def.producedResource, grant);
                VillageHudDirector.Instance?.ShowFloatingReward("+" + grant, def.displayNameTr);
                GameEvents.RaiseToast(def.displayNameTr + " kaynağı toplandı.");
                return;
            }
            VillageHudDirector.Instance?.OpenBuildingRadial(buildingId);
        }

        private static string FormatShort(double seconds)
        {
            var ts = System.TimeSpan.FromSeconds(System.Math.Max(0, seconds));
            return $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
        }
    }
}
