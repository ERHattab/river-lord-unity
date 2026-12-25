using UnityEngine;
using UnityEngine.UI;
using RiverLord.Buildings;
using RiverLord.Core;
using RiverLord.Story;
using RiverLord.UI;
using RiverLord.World;

namespace RiverLord.Presentation
{
    /// <summary>
    /// Auto-placement preview with isometric diamond footprint and world-anchored İptal / Tamam.
    /// </summary>
    public sealed class VillagePlacementController : MonoBehaviour
    {
        public static VillagePlacementController Instance { get; private set; }

        private GameObject _preview;
        private GameObject _diamond;
        private Canvas _worldUi;
        private Text _cancelLabel;
        private Text _okLabel;
        private string _cardId;
        private string _buildingId;
        private bool _active;
        private bool _dragging;
        private Material _okMat;
        private Material _badMat;

        private void Awake() => Instance = this;

        public bool IsPlacing => _active;

        public void BeginFromCard(string cardId)
        {
            var card = VillagePlotCatalog.FindCard(cardId) ?? VillagePlotCatalog.FindByBuilding(cardId);
            if (card == null)
            {
                GameEvents.RaiseToast("Bu yapı kartı bulunamadı.");
                return;
            }

            VillagePlotCatalog.EnsureRuntimeDefinitions(GameManager.Instance?.Buildings);
            int built = VillagePlotCatalog.BuiltCount(card);
            if (built >= card.MaxCopies && card.MaxCopies <= 1 && (GameManager.Instance?.Buildings?.GetLevel(card.BuildingId) ?? 0) > 0)
            {
                VillageHudDirector.Instance?.OpenBuildingUpgrade(card.BuildingId);
                return;
            }

            _cardId = card.CardId;
            _buildingId = VillagePlotCatalog.NextCopyId(card);
            Vector3 spot = card.UniqueWorld ? card.DefaultPos : VillagePlotCatalog.FindOpenSpot(card.DefaultPos);
            if (VillagePlotCatalog.TryGetPlot(_buildingId, out var saved)) spot = saved;
            if (card.UniqueWorld)
            {
                var existing = GameObject.Find("Building_" + _buildingId);
                if (existing != null) spot = existing.transform.position;
            }

            VillageCameraController.Instance?.FocusOn(spot);
            EnsurePreview();
            _preview.transform.position = spot;
            _active = true;
            RefreshFootprint();
            GameEvents.RaiseToast($"{card.TitleTr} için yer seç. Sürükleyerek kaydırabilirsin.");
        }

        public void Cancel()
        {
            _active = false;
            if (_preview != null) _preview.SetActive(false);
            GameEvents.RaiseToast("Yerleştirme iptal edildi.");
        }

        public void Confirm()
        {
            if (!_active) return;
            Vector3 pos = _preview.transform.position;
            if (VillagePlotCatalog.IsBlocked(pos) && !IsOwnBuildingSpot(pos))
            {
                GameEvents.RaiseToast("Bu zemin dolu. Yeşil alana kaydır.");
                return;
            }

            var buildings = GameManager.Instance?.Buildings;
            VillagePlotCatalog.EnsureRuntimeDefinitions(buildings);
            EnsureWorldBuilding(_buildingId, pos);
            VillagePlotCatalog.RememberPlot(_buildingId, pos);

            if (buildings.TryStartUpgrade(_buildingId, out string reason))
            {
                RiverLord.Feel.GameFeelManager.Instance?.PlaceBuilding();
                GameEvents.RaiseToast("İnşaat başladı.");
                _active = false;
                if (_preview != null) _preview.SetActive(false);
                VillageWorldFeedback.Instance?.RefreshAll();
                QuestGuidanceManager.Instance?.Refresh();
                VillageHudDirector.Instance?.Refresh();
            }
            else
            {
                GameEvents.RaiseToast(reason);
            }
        }

        private void Update()
        {
            if (!_active || _preview == null) return;
            HandleDrag();
            RefreshFootprint();
            Billboard(_worldUi != null ? _worldUi.transform : null);
        }

        private void HandleDrag()
        {
            Vector2 pos = Vector2.zero;
            bool pressed = false;
            bool held = false;
            bool released = false;
            if (UnityEngine.InputSystem.Touchscreen.current != null)
            {
                var t = UnityEngine.InputSystem.Touchscreen.current.primaryTouch;
                pos = t.position.ReadValue();
                pressed = t.press.wasPressedThisFrame;
                held = t.press.isPressed;
                released = t.press.wasReleasedThisFrame;
            }
            if (UnityEngine.InputSystem.Mouse.current != null)
            {
                pos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
                pressed |= UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame;
                held |= UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
                released |= UnityEngine.InputSystem.Mouse.current.leftButton.wasReleasedThisFrame;
            }

            if (pressed && !PointerOverUi())
            {
                _dragging = true;
            }
            if (released) _dragging = false;
            if (!_dragging || !held) return;

            var cam = Camera.main;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(pos);
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (plane.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                hit.y = 0f;
                hit.x = Mathf.Clamp(hit.x, -16f, 16f);
                hit.z = Mathf.Clamp(hit.z, -14f, 12f);
                _preview.transform.position = hit;
            }
        }

        private void RefreshFootprint()
        {
            bool blocked = VillagePlotCatalog.IsBlocked(_preview.transform.position) && !IsOwnBuildingSpot(_preview.transform.position);
            if (_diamond != null)
            {
                var rend = _diamond.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = blocked ? _badMat : _okMat;
            }
        }

        private bool IsOwnBuildingSpot(Vector3 pos)
        {
            var go = GameObject.Find("Building_" + _buildingId);
            if (go == null) return false;
            Vector3 d = go.transform.position - pos;
            d.y = 0f;
            return d.sqrMagnitude < 2.5f;
        }

        private void EnsurePreview()
        {
            if (_preview != null)
            {
                _preview.SetActive(true);
                return;
            }

            _okMat = StudioMaterials.Lit("place_ok", new Color(0.32f, 0.52f, 0.30f, 0.85f), 0.02f, 0.2f);
            _badMat = StudioMaterials.Lit("place_bad", new Color(0.52f, 0.22f, 0.18f, 0.85f), 0.02f, 0.2f);
            _preview = new GameObject("PlacementPreview");
            _diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _diamond.name = "DiamondFootprint";
            _diamond.transform.SetParent(_preview.transform, false);
            _diamond.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            _diamond.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            _diamond.transform.localScale = new Vector3(2.6f, 0.06f, 2.6f);
            Object.Destroy(_diamond.GetComponent<Collider>());

            var ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ghost.name = "GhostBuilding";
            ghost.transform.SetParent(_preview.transform, false);
            ghost.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            ghost.transform.localScale = new Vector3(2.1f, 2.0f, 2.1f);
            StudioMaterials.TintRenderer(ghost.GetComponent<Renderer>(), StudioMaterials.Lit("place_ghost", new Color(0.55f, 0.48f, 0.34f, 0.55f), 0.02f, 0.2f));
            Object.Destroy(ghost.GetComponent<Collider>());

            var uiGo = new GameObject("PlaceButtons", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            uiGo.transform.SetParent(_preview.transform, false);
            uiGo.transform.localPosition = new Vector3(0f, 0.4f, -2.2f);
            uiGo.transform.localScale = Vector3.one * 0.012f;
            _worldUi = uiGo.GetComponent<Canvas>();
            _worldUi.renderMode = RenderMode.WorldSpace;
            var rect = uiGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(420f, 90f);

            var cancel = VillageUiKit.Button(uiGo.transform, "CancelPlace", "✕ İptal", new Vector2(0.02f, 0.1f), new Vector2(0.48f, 0.9f), Cancel, VillageUiKit.Danger, 22);
            _cancelLabel = cancel.GetComponentInChildren<Text>();
            var ok = VillageUiKit.Button(uiGo.transform, "ConfirmPlace", "✓ Tamam", new Vector2(0.52f, 0.1f), new Vector2(0.98f, 0.9f), Confirm, VillageUiKit.Green, 22);
            _okLabel = ok.GetComponentInChildren<Text>();
        }

        private static void EnsureWorldBuilding(string id, Vector3 pos)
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
            int level = GameManager.Instance?.Buildings != null ? Mathf.Max(1, GameManager.Instance.Buildings.GetLevel(id)) : 1;
            ProceduralBuildingFactory.Rebuild(anchor.visualRoot, FallbackVisualId(id), level);
            GameManager.Instance?.Buildings?.RegisterVisualAnchor(anchor);
        }

        private static string FallbackVisualId(string id)
        {
            if (id.StartsWith("warehouse") || id.StartsWith("mill")) return "mill";
            if (id.StartsWith("farm") || id.StartsWith("garden") || id.StartsWith("camp")) return "camp";
            if (id.StartsWith("house") || id.StartsWith("well")) return "well";
            if (id.StartsWith("barracks") || id.StartsWith("watchtower")) return "watchtower";
            if (id.StartsWith("levee")) return "levee";
            if (id.StartsWith("forge")) return "forge";
            return "well";
        }

        private static bool PointerOverUi()
        {
            return UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }

        private static void Billboard(Transform t)
        {
            if (t == null || Camera.main == null) return;
            t.rotation = Quaternion.LookRotation(t.position - Camera.main.transform.position);
        }
    }
}
