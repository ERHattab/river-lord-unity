using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RiverLord.Core;
using RiverLord.WorldMap;

namespace RiverLord.UI
{
    /// <summary>
    /// Scrollable valley & world map with fogged territories, squad dispatch, decrees, and live UTC timers.
    /// </summary>
    public sealed class WorldMapScreen : MonoBehaviour
    {
        public static WorldMapScreen Instance { get; private set; }

        private Transform _root;
        private bool _built;
        private GameObject _map;
        private GameObject _dispatch;
        private GameObject _decrees;
        private RectTransform _mapContent;
        private Text _status;
        private Text _dispatchBody;
        private Text _decreeBody;
        private string _nodeId = "node_farm";
        private readonly List<string> _squad = new List<string>();
        private Transform _heroPick;
        private float _refresh;

        private void Awake() => Instance = this;

        public void EnsureBuilt(Transform root)
        {
            if (root == null) return;
            Instance = this;
            if (_built) return;
            _built = true;
            _root = root;
            BuildMap();
            BuildDispatch();
            BuildDecrees();
            CloseAll();
        }

        public bool IsOpen => _map != null && _map.activeSelf;

        public void CloseAll()
        {
            VillageUiKit.SetActive(_map, false);
            VillageUiKit.SetActive(_dispatch, false);
            VillageUiKit.SetActive(_decrees, false);
        }

        public void ToggleMap()
        {
            if (IsOpen) CloseAll();
            else ShowMap();
        }

        public void ShowMap()
        {
            CloseAll();
            VillageHudDirector.Instance?.CloseSheetsPublic();
            VillageUiKit.SetActive(_map, true);
            RebuildNodes();
            RefreshStatus();
        }

        public void ShowDecrees()
        {
            VillageUiKit.SetActive(_dispatch, false);
            VillageUiKit.SetActive(_decrees, true);
            RefreshDecrees();
        }

        private void Update()
        {
            if (!IsOpen && (_dispatch == null || !_dispatch.activeSelf) && (_decrees == null || !_decrees.activeSelf)) return;
            _refresh += Time.unscaledDeltaTime;
            if (_refresh < 0.25f) return;
            _refresh = 0f;
            RefreshStatus();
            if (_dispatch != null && _dispatch.activeSelf) RefreshDispatch();
            if (_decrees != null && _decrees.activeSelf) RefreshDecrees();
        }

        private void BuildMap()
        {
            _map = VillageUiKit.Panel(_root, "WorldMapView", new Vector2(0.0f, 0.0f), new Vector2(1f, 1f), new Color(0.09f, 0.11f, 0.12f, 0.97f));
            VillageUiKit.Label(_map.transform, "Title", "Dünya Haritası", 22, new Vector2(0.04f, 0.93f), new Vector2(0.52f, 0.99f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(_map.transform, "DecreeBtn", "Fermanlar", new Vector2(0.54f, 0.935f), new Vector2(0.76f, 0.988f), ShowDecrees, VillageUiKit.Gold, 14);
            VillageUiKit.Button(_map.transform, "Close", "Köy", new Vector2(0.78f, 0.935f), new Vector2(0.97f, 0.988f), CloseAll, VillageUiKit.Wood, 14);
            _status = VillageUiKit.Label(_map.transform, "Status", "", 13, new Vector2(0.04f, 0.885f), new Vector2(0.96f, 0.93f), TextAnchor.MiddleLeft, VillageUiKit.Muted);

            var scroll = VillageUiKit.Scroll(_map.transform, "MapScroll", new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.88f), out _mapContent);
            scroll.horizontal = true;
            scroll.vertical = true;
            _mapContent.sizeDelta = new Vector2(0f, 1400f);
            scroll.horizontal = false;
            VillageUiKit.Panel(_mapContent, "RiverBand", new Vector2(0.42f, 0.08f), new Vector2(0.58f, 0.92f), new Color(0.16f, 0.28f, 0.30f, 0.85f));
            VillageUiKit.Label(_mapContent, "ValleyLbl", "Nehir Vadisi", 16, new Vector2(0.30f, 0.02f), new Vector2(0.70f, 0.08f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            _map.SetActive(false);
        }

        private void BuildDispatch()
        {
            _dispatch = VillageUiKit.Panel(_root, "WorldDispatchModal", new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f), VillageUiKit.SlateDeep);
            VillageUiKit.Label(_dispatch.transform, "Title", "Sefer Birliği", 20, new Vector2(0.06f, 0.90f), new Vector2(0.70f, 0.98f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(_dispatch.transform, "Close", "Geri", new Vector2(0.74f, 0.90f), new Vector2(0.96f, 0.98f), ShowMap, VillageUiKit.Wood, 14);
            _dispatchBody = VillageUiKit.Label(_dispatch.transform, "Body", "", 14, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.89f), TextAnchor.UpperLeft);
            var pick = VillageUiKit.Panel(_dispatch.transform, "HeroPick", new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.69f), new Color(0.10f, 0.11f, 0.12f, 0.45f));
            _heroPick = pick.transform;
            VillageUiKit.Button(_dispatch.transform, "Send", "Birliği Gönder", new Vector2(0.10f, 0.05f), new Vector2(0.90f, 0.18f), Dispatch, VillageUiKit.Green, 20);
            _dispatch.SetActive(false);
        }

        private void BuildDecrees()
        {
            _decrees = VillageUiKit.Panel(_root, "DecreeModal", new Vector2(0.07f, 0.18f), new Vector2(0.93f, 0.84f), VillageUiKit.SlateDeep);
            VillageUiKit.Label(_decrees.transform, "Title", "Beylik Fermanları", 20, new Vector2(0.06f, 0.88f), new Vector2(0.70f, 0.98f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(_decrees.transform, "Close", "Geri", new Vector2(0.74f, 0.89f), new Vector2(0.96f, 0.97f), ShowMap, VillageUiKit.Wood, 14);
            _decreeBody = VillageUiKit.Label(_decrees.transform, "Body", "", 14, new Vector2(0.08f, 0.70f), new Vector2(0.92f, 0.87f), TextAnchor.UpperLeft);
            for (int i = 0; i < LordshipDecreeManager.Catalog.Length; i++)
            {
                var def = LordshipDecreeManager.Catalog[i];
                float yMax = 0.66f - i * 0.18f;
                string id = def.Id;
                VillageUiKit.Button(_decrees.transform, "Decree_" + id, def.TitleTr + "  " + def.DetailTr,
                    new Vector2(0.08f, yMax - 0.15f), new Vector2(0.92f, yMax), () => Enact(id), VillageUiKit.Blue, 15);
            }
            _decrees.SetActive(false);
        }

        private void RebuildNodes()
        {
            if (_mapContent == null) return;
            for (int i = _mapContent.childCount - 1; i >= 0; i--)
            {
                var child = _mapContent.GetChild(i);
                if (child.name.StartsWith("Node_") || child.name.StartsWith("Fog_"))
                {
                    Destroy(child.gameObject);
                }
            }

            var world = WorldMapManager.Instance;
            for (int i = 0; i < WorldMapManager.Nodes.Length; i++)
            {
                var node = WorldMapManager.Nodes[i];
                bool unlocked = world == null || world.IsUnlocked(node);
                float x0 = Mathf.Clamp01(node.MapX - 0.12f);
                float y0 = Mathf.Clamp01(node.MapY - 0.045f);
                if (!unlocked)
                {
                    var fog = VillageUiKit.Panel(_mapContent, "Fog_" + node.Id, new Vector2(x0 - 0.04f, y0 - 0.03f), new Vector2(x0 + 0.28f, y0 + 0.12f), new Color(0.55f, 0.56f, 0.54f, 0.55f));
                    VillageUiKit.Label(fog.transform, "F", "Sis", 12, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);
                }

                Color color = node.Kind == WorldNodeKind.Boss ? VillageUiKit.Danger
                    : node.Kind == WorldNodeKind.Fortress ? VillageUiKit.Wood
                    : node.Kind == WorldNodeKind.Bandit ? VillageUiKit.Blue
                    : VillageUiKit.Green;
                if (!unlocked) color = VillageUiKit.Slate;
                string id = node.Id;
                string mark = world != null && world.IsCleared(node.Id) ? " ✓" : "";
                VillageUiKit.Button(_mapContent, "Node_" + node.Id, node.TitleTr + mark,
                    new Vector2(x0, y0), new Vector2(Mathf.Min(0.98f, x0 + 0.26f), y0 + 0.08f),
                    () => OpenNode(id), color, 12);
            }
        }

        private void OpenNode(string nodeId)
        {
            var node = WorldMapManager.Find(nodeId);
            var world = WorldMapManager.Instance;
            if (node == null)
            {
                GameEvents.RaiseToast("Hedef bulunamadı.");
                return;
            }
            if (world != null && !world.IsUnlocked(node))
            {
                GameEvents.RaiseToast("Bu bölge sis altında. Vadiyi genişlet.");
                return;
            }

            _nodeId = nodeId;
            SeedSquad();
            VillageUiKit.SetActive(_map, true);
            VillageUiKit.SetActive(_dispatch, true);
            VillageUiKit.SetActive(_decrees, false);
            RefreshDispatch();
        }

        private void SeedSquad()
        {
            _squad.Clear();
            var heroes = GameManager.Instance?.Heroes;
            var save = SaveManager.Instance?.Data;
            if (heroes == null || save?.Heroes == null) return;
            for (int i = 0; i < save.Heroes.Count && _squad.Count < 5; i++)
            {
                if (save.Heroes[i].Unlocked) _squad.Add(save.Heroes[i].Id);
            }
        }

        private void RefreshDispatch()
        {
            var node = WorldMapManager.Find(_nodeId);
            var world = WorldMapManager.Instance;
            if (node == null || _dispatchBody == null) return;
            int power = world != null ? world.ComputeSquadPower(_squad) : 0;
            string compare = power >= node.RecommendedPower ? "Birlik hazır" : "Güç önerinin altında";
            _dispatchBody.text =
                $"{node.TitleTr}\n{node.DetailTr}\n" +
                $"Birlik Gücü {power}   /   Önerilen {node.RecommendedPower}\n" +
                $"{compare}   Enerji {node.EnergyCost}\n" +
                (world != null ? world.MarchStatusTr() : "");

            if (_heroPick == null) return;
            VillageUiKit.ClearChildren(_heroPick);
            var save = SaveManager.Instance?.Data;
            var heroes = GameManager.Instance?.Heroes;
            if (save?.Heroes == null || heroes == null) return;
            int shown = 0;
            for (int i = 0; i < save.Heroes.Count; i++)
            {
                var entry = save.Heroes[i];
                if (!entry.Unlocked) continue;
                var def = heroes.GetDefinition(entry.Id);
                int col = shown % 4;
                int row = shown / 4;
                float x0 = 0.03f + col * 0.24f;
                float y1 = 0.96f - row * 0.32f;
                bool selected = _squad.Contains(entry.Id);
                string id = entry.Id;
                VillageUiKit.Button(_heroPick, "H" + id, (def != null ? def.displayNameTr : id) + (selected ? " ✓" : ""),
                    new Vector2(x0, y1 - 0.28f), new Vector2(x0 + 0.22f, y1),
                    () => ToggleHero(id), selected ? VillageUiKit.Green : VillageUiKit.Wood, 12);
                shown++;
            }
        }

        private void ToggleHero(string heroId)
        {
            if (_squad.Contains(heroId)) _squad.Remove(heroId);
            else if (_squad.Count < 5) _squad.Add(heroId);
            else GameEvents.RaiseToast("Birlik en fazla 5 kahraman alır.");
            RefreshDispatch();
        }

        private void Dispatch()
        {
            string reason = "Sefer başlatılamadı.";
            if (WorldMapManager.Instance != null && WorldMapManager.Instance.TryDispatch(_nodeId, _squad, out reason))
            {
                ShowMap();
            }
            else GameEvents.RaiseToast(reason ?? "Sefer başlatılamadı.");
        }

        private void RefreshStatus()
        {
            if (_status == null) return;
            string march = WorldMapManager.Instance != null ? WorldMapManager.Instance.MarchStatusTr() : "";
            string decree = LordshipDecreeManager.Instance != null ? LordshipDecreeManager.Instance.ActiveSummaryTr() : "";
            _status.text = march + "   ·   " + decree;
        }

        private void RefreshDecrees()
        {
            if (_decreeBody == null) return;
            var d = LordshipDecreeManager.Instance;
            _decreeBody.text = d != null
                ? d.ActiveSummaryTr() + "\nSüre 30 dk, ardından 2 saat soğuma. Aynı anda tek ferman yürür."
                : "Ferman divanı hazırlanıyor.";
        }

        private void Enact(string id)
        {
            string reason = "Ferman okunamadı.";
            if (LordshipDecreeManager.Instance != null && LordshipDecreeManager.Instance.TryEnact(id, out reason))
            {
                RefreshDecrees();
                RefreshStatus();
            }
            else GameEvents.RaiseToast(reason ?? "Ferman okunamadı.");
        }
    }
}
