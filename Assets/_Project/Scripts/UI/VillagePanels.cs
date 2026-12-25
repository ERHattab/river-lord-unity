using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RiverLord.Buildings;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.LiveOps;
using RiverLord.Monetization;
using RiverLord.Presentation;
using RiverLord.Village;
using RiverLord.World;

namespace RiverLord.UI
{
    public sealed class VillagePanels : MonoBehaviour
    {
        private Transform _root;
        private bool _built;
        private GameObject _vip;
        private GameObject _mail;
        private GameObject _bag;
        private GameObject _stars;
        private GameObject _drawer;
        private GameObject _queue;
        private GameObject _radial;
        private GameObject _details;
        private GameObject _upgrade;
        private GameObject _workers;
        private GameObject _lord;
        private Transform _mailList;
        private Transform _bagList;
        private Transform _starList;
        private Transform _drawerList;
        private Text _vipBody;
        private Text _lordBody;
        private Text _detailsBody;
        private Text _upgradeBody;
        private Text _workersBody;
        private Text _queueBody;
        private BagTab _bagTab = BagTab.Speedups;
        private string _drawerTab = "Ekonomi";
        private string _buildingId = "well";
        private readonly Text[] _queueSlotText = new Text[4];
        private readonly Button[] _queueSlotBtn = new Button[4];
        private readonly Text[] _queueBtnLabel = new Text[4];
        private readonly GameObject[] _workerSlots = new GameObject[4];
        private readonly Text[] _workerSlotLabel = new Text[4];
        private GameObject _workerDot;

        public void EnsureBuilt(Transform root)
        {
            if (_built || root == null) return;
            _built = true;
            _root = root;
            _vip = Sheet("VipPanel", "VIP", out _vipBody);
            VillageUiKit.Button(_vip.transform, "VipClaim", "Günlük Sandık", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.16f), ClaimVip, VillageUiKit.Emerald);
            _mail = Sheet("MailPanel", "Posta", out _);
            VillageUiKit.Scroll(_mail.transform, "MailScroll", new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.82f), out var mailContent);
            _mailList = mailContent;
            VillageUiKit.Button(_mail.transform, "MailAll", "Tümünü Al", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.16f), () => { MailInboxManager.Instance?.ClaimAll(); RebuildMail(); }, VillageUiKit.Emerald);
            _bag = Sheet("BagPanel", "Çanta", out _);
            VillageUiKit.Button(_bag.transform, "TabSpd", "Hızlandırma", new Vector2(0.04f, 0.82f), new Vector2(0.27f, 0.88f), () => ShowBag(BagTab.Speedups), VillageUiKit.SkyBlue, 12);
            VillageUiKit.Button(_bag.transform, "TabRes", "Kaynaklar", new Vector2(0.28f, 0.82f), new Vector2(0.51f, 0.88f), () => ShowBag(BagTab.Resources), VillageUiKit.SkyBlue, 12);
            VillageUiKit.Button(_bag.transform, "TabShd", "Parçalar", new Vector2(0.52f, 0.82f), new Vector2(0.75f, 0.88f), () => ShowBag(BagTab.HeroShards), VillageUiKit.SkyBlue, 12);
            VillageUiKit.Button(_bag.transform, "TabPot", "İksirler", new Vector2(0.76f, 0.82f), new Vector2(0.96f, 0.88f), () => ShowBag(BagTab.Potions), VillageUiKit.SkyBlue, 12);
            VillageUiKit.Scroll(_bag.transform, "BagScroll", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.80f), out var bagContent);
            _bagList = bagContent;
            _stars = Sheet("StarsPanel", "Yıldızlar", out _);
            VillageUiKit.Scroll(_stars.transform, "StarScroll", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.82f), out var starContent);
            _starList = starContent;
            BuildDrawer();
            BuildQueue();
            BuildRadial();
            _details = Sheet("BuildingDetails", "Ayrıntılar", out _detailsBody);
            BuildWorkerSlots(_details.transform);
            VillageUiKit.Button(_details.transform, "QuickSend", "Hızlı Gönderim", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.15f), QuickSend, VillageUiKit.SkyBlue);
            _upgrade = Sheet("BuildingUpgradeModal", "Yükselt", out _upgradeBody);
            var upBar = VillageUiKit.StyledPanel(_upgrade.transform, "UpgradeProgress", new Vector2(0.08f, 0.20f), new Vector2(0.92f, 0.26f), "progress_bg");
            VillageUiKit.ProgressFill(upBar.transform, "Fill", "progress_gold", new Vector2(0.02f, 0.16f), new Vector2(0.98f, 0.84f), VillageUiKit.Gold).fillAmount = 0.62f;
            VillageUiKit.Button(_upgrade.transform, "DoUpgrade", "Yükselt", new Vector2(0.08f, 0.06f), new Vector2(0.48f, 0.16f), ConfirmUpgrade, VillageUiKit.Amber);
            VillageUiKit.Button(_upgrade.transform, "PlaceInstead", "Yerleştir", new Vector2(0.52f, 0.06f), new Vector2(0.92f, 0.16f), PlaceCurrent, VillageUiKit.SkyBlue);
            _workers = Sheet("WorkerPanel", "Köylüler", out _workersBody);
            BuildWorkerSlots(_workers.transform);
            VillageUiKit.Button(_workers.transform, "QuickSendW", "Hızlı Gönderim", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.15f), QuickSend, VillageUiKit.SkyBlue);
            _lord = Sheet("LordProfile", "Lord", out _lordBody);
            CloseAll();
        }

        public void CloseAll()
        {
            VillageUiKit.SetActive(_vip, false);
            VillageUiKit.SetActive(_mail, false);
            VillageUiKit.SetActive(_bag, false);
            VillageUiKit.SetActive(_stars, false);
            VillageUiKit.SetActive(_drawer, false);
            VillageUiKit.SetActive(_queue, false);
            VillageUiKit.SetActive(_radial, false);
            VillageUiKit.SetActive(_details, false);
            VillageUiKit.SetActive(_upgrade, false);
            VillageUiKit.SetActive(_workers, false);
            VillageUiKit.SetActive(_lord, false);
        }

        public void RefreshOpen()
        {
            if (_queue != null && _queue.activeSelf) RefreshQueue();
            if (_radial != null && _radial.activeSelf) RefreshRadial();
        }

        public void ShowVip()
        {
            CloseAll();
            VillageUiKit.SetActive(_vip, true);
            if (_vipBody != null) _vipBody.text = VipManager.Instance?.PerkSummaryTr() ?? "VIP hazırlanıyor.";
        }

        public void ShowMail()
        {
            CloseAll();
            VillageUiKit.SetActive(_mail, true);
            RebuildMail();
        }

        public void ShowBag(BagTab tab)
        {
            CloseAll();
            _bagTab = tab;
            VillageUiKit.SetActive(_bag, true);
            RebuildBag();
        }

        public void ShowStars()
        {
            CloseAll();
            VillageUiKit.SetActive(_stars, true);
            RebuildStars();
        }

        public void ShowBuildDrawer()
        {
            CloseAll();
            VillageUiKit.SetActive(_drawer, true);
            RebuildDrawer();
        }

        public void ShowConstructionQueue()
        {
            CloseAll();
            VillageUiKit.SetActive(_queue, true);
            RefreshQueue();
        }

        public void ShowBuildingRadial(string buildingId)
        {
            _buildingId = buildingId;
            CloseSheetsKeepRadial();
            VillageUiKit.SetActive(_radial, true);
            RefreshRadial();
            PlaceRadialNearBuilding();
        }

        private void CloseSheetsKeepRadial()
        {
            VillageUiKit.SetActive(_vip, false);
            VillageUiKit.SetActive(_mail, false);
            VillageUiKit.SetActive(_bag, false);
            VillageUiKit.SetActive(_stars, false);
            VillageUiKit.SetActive(_drawer, false);
            VillageUiKit.SetActive(_queue, false);
            VillageUiKit.SetActive(_details, false);
            VillageUiKit.SetActive(_upgrade, false);
            VillageUiKit.SetActive(_workers, false);
            VillageUiKit.SetActive(_lord, false);
        }

        public void ShowBuildingDetails(string buildingId)
        {
            _buildingId = buildingId;
            CloseAll();
            VillageUiKit.SetActive(_details, true);
            RefreshDetails();
        }

        public void ShowBuildingUpgrade(string buildingId)
        {
            _buildingId = buildingId;
            CloseAll();
            VillageUiKit.SetActive(_upgrade, true);
            RefreshUpgrade();
        }

        public void ShowWorkers(string buildingId)
        {
            _buildingId = buildingId;
            CloseAll();
            VillageUiKit.SetActive(_workers, true);
            RefreshWorkers();
        }

        public void ShowLordProfile()
        {
            CloseAll();
            VillageUiKit.SetActive(_lord, true);
            var v = LordVitalsManager.Instance;
            if (_lordBody != null && v != null)
            {
                _lordBody.text = $"Lord Sv.{v.LordLevel}\nEXP {v.LordExp}/{v.LordExpToNext}\nEnerji {v.Energy}/{v.MaxEnergy}\nSavaş Gücü {v.FormatPower()}\n\nBina yükseltmek Lord EXP ve savaş gücü kazandırır. Seviye atlayınca enerji dolar.";
            }
        }

        private void BuildDrawer()
        {
            _drawer = VillageUiKit.LightSheet(_root, "BuildDrawer", new Vector2(0.0f, 0.0f), new Vector2(1f, 0.46f));
            VillageUiKit.ModalHeaderBar(_drawer.transform, "Header", "İnşa", CloseAll);
            VillageUiKit.Button(_drawer.transform, "TabEco", "Ekonomi", new Vector2(0.02f, 0.62f), new Vector2(0.24f, 0.84f), () => { _drawerTab = "Ekonomi"; RebuildDrawer(); }, VillageUiKit.SkyBlue, 14);
            VillageUiKit.Button(_drawer.transform, "TabMil", "Askeriye", new Vector2(0.02f, 0.36f), new Vector2(0.24f, 0.58f), () => { _drawerTab = "Askeriye"; RebuildDrawer(); }, VillageUiKit.SkyBlue, 14);
            VillageUiKit.Scroll(_drawer.transform, "DrawerScroll", new Vector2(0.26f, 0.04f), new Vector2(0.98f, 0.86f), out var content);
            _drawerList = content;
        }

        private void BuildQueue()
        {
            _queue = Sheet("BuildQueueModal", "İnşaat Sırası", out _queueBody);
            for (int i = 0; i < 4; i++)
            {
                float yMax = 0.78f - i * 0.16f;
                float yMin = yMax - 0.14f;
                var row = VillageUiKit.StyledPanel(_queue.transform, "Slot" + (i + 1), new Vector2(0.06f, yMin), new Vector2(0.94f, yMax), "modal_card");
                _queueSlotText[i] = VillageUiKit.ModalLabel(row.transform, "Info", "", 13, new Vector2(0.04f, 0.08f), new Vector2(0.62f, 0.92f), TextAnchor.MiddleLeft);
                int slot = i;
                _queueSlotBtn[i] = VillageUiKit.Button(row.transform, "Act", "İnşa Et", new Vector2(0.64f, 0.16f), new Vector2(0.96f, 0.84f), () => OnQueueSlot(slot), VillageUiKit.SkyBlue, 13);
                _queueBtnLabel[i] = _queueSlotBtn[i].GetComponentInChildren<Text>();
            }
        }

        private void BuildRadial()
        {
            _radial = new GameObject("BuildingRadial", typeof(RectTransform));
            _radial.transform.SetParent(_root, false);
            var rect = _radial.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(320f, 210f);
            rect.anchoredPosition = Vector2.zero;

            VillageUiKit.Label(_radial.transform, "RadTitle", "", 18, new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.98f), TextAnchor.MiddleCenter, Color.white);
            VillageUiKit.CircleAction(_radial.transform, "RadDetails", "☰", "Ayrıntılar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-92f, -18f), 72f, () => ShowBuildingDetails(_buildingId));
            VillageUiKit.CircleAction(_radial.transform, "RadUpgrade", "▲", "Yükselt", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), 78f, OnRadialUpgrade, true);
            VillageUiKit.CircleAction(_radial.transform, "RadWorkers", "♟", "Görevlendir", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(92f, -18f), 72f, () => ShowWorkers(_buildingId));
            _radial.SetActive(false);
        }

        private void OnRadialUpgrade()
        {
            var b = GameManager.Instance?.Buildings;
            if (b != null && b.GetLevel(_buildingId) > 0)
            {
                if (b.TryStartUpgrade(_buildingId, out string reason))
                {
                    GameEvents.RaiseToast("İnşaat başladı.");
                    VillageUiKit.SetActive(_radial, false);
                    VillageWorldFeedback.Instance?.RefreshAll();
                    return;
                }
                if (!string.IsNullOrEmpty(reason)) GameEvents.RaiseToast(reason);
            }
            ShowBuildingUpgrade(_buildingId);
        }

        private void PlaceRadialNearBuilding()
        {
            if (_radial == null) return;
            var go = GameObject.Find("Building_" + _buildingId);
            var cam = Camera.main;
            var canvas = _root.GetComponentInParent<Canvas>();
            if (go == null || cam == null || canvas == null) return;
            Vector3 screen = cam.WorldToScreenPoint(go.transform.position + Vector3.up * 1.4f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root as RectTransform ?? _radial.transform.parent as RectTransform, screen, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cam, out Vector2 local);
            var rect = _radial.GetComponent<RectTransform>();
            rect.anchoredPosition = local + new Vector2(0f, -36f);
        }

        private void BuildWorkerSlots(Transform parent)
        {
            for (int i = 0; i < 4; i++)
            {
                float x0 = 0.08f + i * 0.22f;
                int slot = i;
                var box = VillageUiKit.Button(parent, parent.name + "W" + i, "+", new Vector2(x0, 0.18f), new Vector2(x0 + 0.18f, 0.38f), () => ToggleWorker(slot), VillageUiKit.Wood, 20);
                _workerSlots[i] = box.gameObject;
                _workerSlotLabel[i] = box.GetComponentInChildren<Text>();
            }
            _workerDot = VillageUiKit.DotBadge(parent, parent.name + "WDot", new Vector2(0.88f, 0.34f), new Vector2(0.96f, 0.42f));
        }

        private GameObject Sheet(string name, string title, out Text body)
        {
            var go = VillageUiKit.LightSheet(_root, name, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.86f));
            VillageUiKit.ModalHeaderBar(go.transform, "Header", title, CloseAll, true);
            body = VillageUiKit.ModalLabel(go.transform, "Body", "", 16, new Vector2(0.08f, 0.40f), new Vector2(0.92f, 0.88f), TextAnchor.UpperLeft);
            go.SetActive(false);
            return go;
        }

        private void ClaimVip()
        {
            string reason = "VIP sandığı alınamadı.";
            if (VipManager.Instance != null && VipManager.Instance.TryClaimDaily(out reason)) ShowVip();
            else GameEvents.RaiseToast(reason ?? "VIP sandığı alınamadı.");
        }

        private void RebuildMail()
        {
            VillageUiKit.ClearChildren(_mailList);
            var inbox = MailInboxManager.Instance?.Inbox;
            if (inbox == null) return;
            _mailList.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, Mathf.Max(400f, inbox.Count * 92f));
            for (int i = 0; i < inbox.Count; i++)
            {
                var mail = inbox[i];
                float yMax = 1f - i * 0.18f;
                var row = VillageUiKit.StyledPanel(_mailList, "M" + i, new Vector2(0.02f, yMax - 0.16f), new Vector2(0.98f, yMax), "modal_card");
                VillageUiKit.ModalLabel(row.transform, "T", mail.TitleTr + (mail.Claimed ? "  ✓" : ""), 14, new Vector2(0.04f, 0.48f), new Vector2(0.68f, 0.94f));
                VillageUiKit.Label(row.transform, "B", mail.BodyTr, 12, new Vector2(0.04f, 0.06f), new Vector2(0.68f, 0.50f), TextAnchor.UpperLeft, VillageUiKit.ModalMuted);
                string id = mail.Id;
                VillageUiKit.Button(row.transform, "Al", mail.Claimed ? "Okundu" : "Al", new Vector2(0.70f, 0.18f), new Vector2(0.96f, 0.82f), () =>
                {
                    if (!MailInboxManager.Instance.TryClaim(id, out string reason) && !string.IsNullOrEmpty(reason))
                        GameEvents.RaiseToast(reason);
                    RebuildMail();
                }, VillageUiKit.Green, 13);
            }
        }

        private void RebuildBag()
        {
            VillageUiKit.ClearChildren(_bagList);
            var items = BagInventoryManager.Instance?.List(_bagTab);
            if (items == null) return;
            _bagList.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, Mathf.Max(400f, items.Count * 88f));
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                float yMax = 1f - i * 0.16f;
                var row = VillageUiKit.StyledPanel(_bagList, "B" + i, new Vector2(0.02f, yMax - 0.14f), new Vector2(0.98f, yMax), "modal_card");
                VillageUiKit.ModalLabel(row.transform, "T", $"{item.TitleTr}  x{item.Count}", 14, new Vector2(0.04f, 0.50f), new Vector2(0.68f, 0.94f));
                VillageUiKit.Label(row.transform, "D", item.DetailTr, 12, new Vector2(0.04f, 0.06f), new Vector2(0.68f, 0.50f), TextAnchor.UpperLeft, VillageUiKit.ModalMuted);
                string id = item.Id;
                VillageUiKit.Button(row.transform, "Use", "Kullan", new Vector2(0.70f, 0.18f), new Vector2(0.96f, 0.82f), () =>
                {
                    if (!BagInventoryManager.Instance.TryUse(id, out string reason) && !string.IsNullOrEmpty(reason))
                        GameEvents.RaiseToast(reason);
                    RebuildBag();
                }, VillageUiKit.Green, 13);
            }
        }

        private void RebuildStars()
        {
            VillageUiKit.ClearChildren(_starList);
            var all = LordshipStarManager.Instance?.All;
            if (all == null) return;
            _starList.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, Mathf.Max(400f, all.Count * 86f));
            for (int i = 0; i < all.Count; i++)
            {
                var def = all[i];
                float yMax = 1f - i * 0.16f;
                var row = VillageUiKit.StyledPanel(_starList, "S" + i, new Vector2(0.02f, yMax - 0.14f), new Vector2(0.98f, yMax), "modal_card");
                bool claimed = LordshipStarManager.Instance.IsClaimed(def.Id);
                VillageUiKit.ModalLabel(row.transform, "T", def.TitleTr, 14, new Vector2(0.04f, 0.50f), new Vector2(0.68f, 0.94f));
                VillageUiKit.Label(row.transform, "D", def.DetailTr + $"  ·  {def.GemReward} elmas", 12, new Vector2(0.04f, 0.06f), new Vector2(0.68f, 0.50f), TextAnchor.UpperLeft, VillageUiKit.ModalMuted);
                string id = def.Id;
                VillageUiKit.Button(row.transform, "Al", claimed ? "Alındı" : "Topla", new Vector2(0.70f, 0.18f), new Vector2(0.96f, 0.82f), () =>
                {
                    if (!LordshipStarManager.Instance.TryClaim(id, out string reason) && !string.IsNullOrEmpty(reason))
                        GameEvents.RaiseToast(reason);
                    RebuildStars();
                }, claimed ? VillageUiKit.Slate : VillageUiKit.Green, 13);
            }
        }

        private void RebuildDrawer()
        {
            VillageUiKit.ClearChildren(_drawerList);
            var cards = new List<VillagePlotDef>();
            for (int i = 0; i < VillagePlotCatalog.All.Length; i++)
            {
                if (VillagePlotCatalog.All[i].Tab == _drawerTab) cards.Add(VillagePlotCatalog.All[i]);
            }
            _drawerList.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, Mathf.Max(360f, cards.Count * 92f));
            var res = GameManager.Instance?.Resources;
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                int built = VillagePlotCatalog.BuiltCount(card);
                string nextId = VillagePlotCatalog.NextCopyId(card);
                var def = GameManager.Instance?.Buildings?.GetDefinition(nextId) ?? GameManager.Instance?.Buildings?.GetDefinition(card.BuildingId);
                var cost = def != null ? def.GetUpgradeCost(Mathf.Max(1, (GameManager.Instance.Buildings.GetLevel(nextId) + 1))) : default;
                float yMax = 1f - i * 0.18f;
                var row = VillageUiKit.Button(_drawerList, "C" + card.CardId, "", new Vector2(0.02f, yMax - 0.16f), new Vector2(0.98f, yMax), () =>
                {
                    CloseAll();
                    VillagePlacementController.Instance?.BeginFromCard(card.CardId);
                }, VillageUiKit.Slate);
                VillageUiKit.Label(row.transform, "T", $"{card.TitleTr}  {built}/{card.MaxCopies}", 15, new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.94f), TextAnchor.MiddleLeft, Color.white);
                string costTr = $"Tahıl/Kereste: {ResourceManager.FormatCompact(cost.Food + cost.Wood)}   Taş {ResourceManager.FormatCompact(cost.Stone)}";
                if (res != null) costTr += "";
                VillageUiKit.Label(row.transform, "C", costTr, 12, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.50f), TextAnchor.UpperLeft, VillageUiKit.Muted);
            }
        }

        private void RefreshQueue()
        {
            var gm = GameManager.Instance;
            if (gm?.Timers == null) return;
            var builders = new List<ActiveTimer>();
            foreach (var t in gm.Timers.ActiveTimers)
            {
                if (t.QueueType == TimerQueueType.Builder) builders.Add(t);
            }

            int max = gm.Timers.MaxBuilderQueues;
            for (int i = 0; i < 4; i++)
            {
                if (i < builders.Count)
                {
                    var t = builders[i];
                    var def = gm.Buildings.GetDefinition(t.TargetId);
                    _queueSlotText[i].text = $"{i + 1}.  {(def != null ? def.displayNameTr : t.TargetId)}  Sv.{t.TargetLevel}\n{TimerManager.FormatCountdown(t.RemainingSeconds)}";
                    SetBtn(_queueSlotBtn[i], _queueBtnLabel[i], gm.Timers.CanFreeFinish(t) ? "Ücretsiz Bitir" : "Hızlandır");
                }
                else if (i < max)
                {
                    _queueSlotText[i].text = $"{i + 1}.  Boşta   🔨 zz";
                    SetBtn(_queueSlotBtn[i], _queueBtnLabel[i], "İnşa Et");
                }
                else if (i == 1)
                {
                    _queueSlotText[i].text = "2.  Sırayı kalıcı olarak açmak için paketi satın al";
                    SetBtn(_queueSlotBtn[i], _queueBtnLabel[i], "Sırayı Etkinleştir");
                }
                else if (i == 2)
                {
                    _queueSlotText[i].text = max >= 2 ? "3.  2. Kalıcı İnşa Sırası açık — kilidi kaldır" : "3.  2. Kalıcı İnşa Sırası gerekli";
                    SetBtn(_queueSlotBtn[i], _queueBtnLabel[i], "Kilidi Aç");
                }
                else
                {
                    _queueSlotText[i].text = max >= 3 ? "4.  3. Kalıcı İnşa Sırası açık — kilidi kaldır" : "4.  3. Kalıcı İnşa Sırası gerekli";
                    SetBtn(_queueSlotBtn[i], _queueBtnLabel[i], "Kilidi Aç");
                }
            }
        }

        private void OnQueueSlot(int slot)
        {
            var gm = GameManager.Instance;
            if (gm?.Timers == null) return;
            var builders = new List<ActiveTimer>();
            foreach (var t in gm.Timers.ActiveTimers)
            {
                if (t.QueueType == TimerQueueType.Builder) builders.Add(t);
            }

            if (slot < builders.Count)
            {
                var t = builders[slot];
                var go = GameObject.Find("Building_" + t.TargetId);
                if (go != null) VillageCameraController.Instance?.FocusOn(go.transform.position);
                if (gm.Timers.CanFreeFinish(t) && gm.Timers.TryFreeFinish(t.TimerId))
                {
                    GameEvents.RaiseToast("İnşaat tamamlandı.");
                    RefreshQueue();
                    return;
                }
                if (gm.SpeedUps.GetCount(SpeedUpKind.Min5) > 0 && gm.Timers.ApplySpeedUpCard(t.TimerId, SpeedUpKind.Min5))
                {
                    GameEvents.RaiseToast("5 dk hızlandırma uygulandı.");
                }
                else if (gm.SpeedUps.GetCount(SpeedUpKind.Min1) > 0 && gm.Timers.ApplySpeedUpCard(t.TimerId, SpeedUpKind.Min1))
                {
                    GameEvents.RaiseToast("1 dk hızlandırma uygulandı.");
                }
                else
                {
                    VillageHudDirector.Instance?.OpenBag();
                    GameEvents.RaiseToast("Hızlandırma kartı için Çanta'yı açtım.");
                }
                RefreshQueue();
                return;
            }

            int max = gm.Timers.MaxBuilderQueues;
            if (slot < max)
            {
                CloseAll();
                VillageHudDirector.Instance?.OpenBuildDrawer();
                return;
            }

            if (slot == 1)
            {
                VillageHudDirector.Instance?.OpenBuilderOffer();
                return;
            }

            var save = SaveManager.Instance?.Data;
            if (slot == 2)
            {
                if (max < 2)
                {
                    GameEvents.RaiseToast("Önce 2. kalıcı inşa sırasını aç.");
                    VillageHudDirector.Instance?.OpenBuilderOffer();
                    return;
                }
                if (gm.Resources.TrySpendSingle(ResourceType.Diamonds, 800))
                {
                    save.ThirdBuilderUnlocked = true;
                    GameEvents.RaiseToast("3. inşa sırası açıldı.");
                }
                else GameEvents.RaiseToast("3. sıra için 800 elmas gerekli.");
                RefreshQueue();
                return;
            }

            if (max < 3)
            {
                GameEvents.RaiseToast("Önce 3. kalıcı inşa sırasını aç.");
                return;
            }
            if (gm.Resources.TrySpendSingle(ResourceType.Diamonds, 1500))
            {
                save.FourthBuilderUnlocked = true;
                GameEvents.RaiseToast("4. inşa sırası açıldı.");
            }
            else GameEvents.RaiseToast("4. sıra için 1500 elmas gerekli.");
            RefreshQueue();
        }

        private void RefreshRadial()
        {
            var def = GameManager.Instance?.Buildings?.GetDefinition(_buildingId);
            int lvl = GameManager.Instance?.Buildings?.GetLevel(_buildingId) ?? 0;
            var title = _radial.transform.Find("RadTitle")?.GetComponent<Text>();
            if (title != null) title.text = $"Lv.{Mathf.Max(1, lvl)} {(def != null ? def.displayNameTr : _buildingId)}";
            PlaceRadialNearBuilding();
        }

        private void RefreshDetails()
        {
            var b = GameManager.Instance?.Buildings;
            if (b == null) return;
            float hourly = b.GetHourlyProduction(_buildingId);
            if (_detailsBody != null)
            {
                _detailsBody.text = $"{NameOf(_buildingId)}  Lv.{Mathf.Max(1, b.GetLevel(_buildingId))}\n\nSaatlik Üretim  +{hourly:0}\nMaksimum Üretim Süresi  3sa. 30dk\nKöylü  {b.GetAssignedWorkers(_buildingId)}/{b.GetUnlockedWorkerSlots(_buildingId)}";
            }
            RefreshWorkerVisuals();
        }

        private void RefreshUpgrade()
        {
            var b = GameManager.Instance?.Buildings;
            var def = b?.GetDefinition(_buildingId);
            if (b == null || def == null) return;
            int cur = b.GetLevel(_buildingId);
            int next = Mathf.Min(cur + 1, BuildingDataSO.MaxLevel);
            float now = def.GetProductionPerMin(Mathf.Max(1, cur), Mathf.Max(1, b.GetAssignedWorkers(_buildingId)));
            float nxt = def.GetProductionPerMin(next, Mathf.Max(1, b.GetAssignedWorkers(_buildingId)));
            var cost = def.GetUpgradeCost(next);
            double dur = TimerManager.CalculateUpgradeDurationSeconds(next, GameManager.Instance.Research?.GetBuildSpeedMultiplier() ?? 1f);
            if (_upgradeBody != null)
            {
                _upgradeBody.text =
                    $"{def.displayNameTr}  Lv.{cur} → Lv.{next}\n\n" +
                    $"Üretim: {now:0.#}/dk → {nxt:0.#}/dk\n" +
                    $"Saatlik: +{now * 60f:0} → +{nxt * 60f:0}\n" +
                    $"Maliyet: Tahıl {cost.Food}  Kereste {cost.Wood}  Taş {cost.Stone}  Altın {cost.Gold}\n" +
                    $"Süre: {TimerManager.FormatCountdown(dur)}\n\n" +
                    $"Tamamlanınca: +{b.PreviewUpgradeLordExp(_buildingId)} Lord EXP\n" +
                    $"+{b.PreviewUpgradePower(_buildingId)} Savaş Gücü";
            }
        }

        private void RefreshWorkers()
        {
            var b = GameManager.Instance?.Buildings;
            if (_workersBody != null && b != null)
            {
                _workersBody.text = $"{NameOf(_buildingId)}\nBoş köylü: {b.GetAvailableVillagers()}\nSaatlik üretim: +{b.GetHourlyProduction(_buildingId):0}";
            }
            RefreshWorkerVisuals();
        }

        private void RefreshWorkerVisuals()
        {
            var b = GameManager.Instance?.Buildings;
            if (b == null) return;
            int assigned = b.GetAssignedWorkers(_buildingId);
            int open = b.GetAvailableVillagers();
            PaintWorkerSlots(_details, assigned);
            PaintWorkerSlots(_workers, assigned);
            VillageUiKit.SetActive(_workerDot, open > 0 && b.HasOpenWorkerSlot(_buildingId));
            if (_details != null)
            {
                var dDot = _details.transform.Find(_details.name + "WDot");
                VillageUiKit.SetActive(dDot != null ? dDot.gameObject : null, open > 0 && b.HasOpenWorkerSlot(_buildingId));
            }
        }

        private static void PaintWorkerSlots(GameObject panel, int assigned)
        {
            if (panel == null) return;
            for (int i = 0; i < 4; i++)
            {
                var slot = panel.transform.Find(panel.name + "W" + i);
                var label = slot != null ? slot.GetComponentInChildren<Text>() : null;
                if (label != null) label.text = i < assigned ? "Köylü" : "+";
            }
        }

        private void ToggleWorker(int slot)
        {
            var b = GameManager.Instance?.Buildings;
            if (b == null) return;
            int assigned = b.GetAssignedWorkers(_buildingId);
            if (slot < assigned)
            {
                if (!b.TryAssignWorker(_buildingId, -1)) GameEvents.RaiseToast("Köylü geri alınamadı.");
            }
            else if (!b.TryAssignWorker(_buildingId, 1))
            {
                GameEvents.RaiseToast(b.GetAvailableVillagers() <= 0 ? "Boş köylü yok." : "Bu yuva henüz açık değil.");
            }
            RefreshDetails();
            RefreshWorkers();
        }

        private void QuickSend()
        {
            int n = GameManager.Instance?.Buildings?.QuickAssignWorkers(_buildingId) ?? 0;
            GameEvents.RaiseToast(n > 0 ? $"{n} köylü gönderildi." : "Gönderilecek boş yuva veya köylü yok.");
            RefreshDetails();
            RefreshWorkers();
        }

        private void ConfirmUpgrade()
        {
            var b = GameManager.Instance?.Buildings;
            if (b == null) return;
            if (b.GetLevel(_buildingId) <= 0)
            {
                PlaceCurrent();
                return;
            }
            if (b.TryStartUpgrade(_buildingId, out string reason))
            {
                GameEvents.RaiseToast("İnşaat başladı.");
                CloseAll();
                VillageWorldFeedback.Instance?.RefreshAll();
            }
            else GameEvents.RaiseToast(reason);
        }

        private void PlaceCurrent()
        {
            CloseAll();
            var card = VillagePlotCatalog.FindByBuilding(_buildingId);
            VillagePlacementController.Instance?.BeginFromCard(card != null ? card.CardId : _buildingId);
        }

        private static void SetBtn(Button btn, Text label, string text)
        {
            if (label != null) label.text = text;
        }

        private static string NameOf(string id)
        {
            return GameManager.Instance?.Buildings?.GetDefinition(id)?.displayNameTr ?? id;
        }
    }
}
