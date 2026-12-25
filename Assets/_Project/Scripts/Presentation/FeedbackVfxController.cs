using UnityEngine;
using UnityEngine.UI;
using RiverLord.Buildings;
using RiverLord.Combat;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Presentation
{
    public sealed class FeedbackVfxController : MonoBehaviour
    {
        public static FeedbackVfxController Instance { get; private set; }

        private Canvas _canvas;

        private void Awake() => Instance = this;

        public static void SpawnDamageNumber(Vector3 world, string text, Color color)
        {
            var host = Instance ?? FindFirstObjectByType<FeedbackVfxController>();
            host?.SpawnFloater(world, text, color);
        }

        private void OnEnable()
        {
            GameEvents.OnBuildingUpgraded += HandleBuildingUpgraded;
            GameEvents.OnResourceChanged += HandleResourceChanged;
            GameEvents.OnTerritoryExpanded += HandleTerritory;
        }

        private void OnDisable()
        {
            GameEvents.OnBuildingUpgraded -= HandleBuildingUpgraded;
            GameEvents.OnResourceChanged -= HandleResourceChanged;
            GameEvents.OnTerritoryExpanded -= HandleTerritory;
        }

        private void HandleBuildingUpgraded(string buildingId, int newLevel, int visualTier)
        {
            var anchors = FindObjectsByType<BuildingVisualAnchor>(FindObjectsSortMode.None);
            for (int i = 0; i < anchors.Length; i++)
            {
                if (anchors[i] != null && anchors[i].buildingId == buildingId)
                {
                    CombatVfx.SpawnBuildBurst(anchors[i].transform.position);
                    SpawnFloater(anchors[i].transform.position + Vector3.up * 3f, $"Sv.{newLevel}", new Color(1f, 0.86f, 0.32f));
                    VillageCameraController.Instance?.FocusOn(anchors[i].transform.position);
                    break;
                }
            }
        }

        private void HandleResourceChanged(ResourceType type, long oldVal, long newVal)
        {
            long delta = newVal - oldVal;
            if (delta == 0) return;
            string label = type switch
            {
                ResourceType.Gold => "Altın",
                ResourceType.Wood => "Odun",
                ResourceType.Stone => "Taş",
                ResourceType.Food => "Erzak",
                ResourceType.Diamonds => "Elmas",
                _ => type.ToString()
            };
            SpawnFloater(new Vector3(0f, 3.2f, -1f), $"{(delta > 0 ? "+" : "")}{delta} {label}", delta > 0 ? new Color(0.95f, 0.86f, 0.4f) : new Color(1f, 0.55f, 0.4f));
        }

        private void HandleTerritory(int stage, string name)
        {
            VillageCameraController.Instance?.Shake(0.18f, 0.35f);
            GameEvents.RaiseToast($"Ufuk açıldı: {name}");
        }

        public void SpawnFloater(Vector3 world, string text, Color color)
        {
            _canvas ??= FindFirstObjectByType<Canvas>();
            if (_canvas == null || Camera.main == null) return;
            var go = new GameObject("Floater", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_canvas.transform, false);
            var txt = go.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 22;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.text = text;
            txt.raycastTarget = false;
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(280f, 40f);
            var follower = go.AddComponent<WorldFloater>();
            follower.world = world;
        }
    }

    public sealed class WorldFloater : MonoBehaviour
    {
        public Vector3 world;
        private float _life = 1.3f;
        private Text _text;

        private void Awake() => _text = GetComponent<Text>();

        private void Update()
        {
            _life -= Time.deltaTime;
            world += Vector3.up * Time.deltaTime * 0.8f;
            if (Camera.main != null)
            {
                Vector3 sp = Camera.main.WorldToScreenPoint(world);
                transform.position = sp;
            }
            if (_text != null)
            {
                var c = _text.color;
                c.a = Mathf.Clamp01(_life / 0.4f);
                _text.color = c;
            }
            if (_life <= 0f) Destroy(gameObject);
        }
    }
}
