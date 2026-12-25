using UnityEngine;
using UnityEngine.UI;
using RiverLord.Art;
using RiverLord.Buildings;
using RiverLord.Combat;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.Heroes;
using RiverLord.LiveOps;
using RiverLord.Monetization;
using RiverLord.Presentation;
using RiverLord.Story;
using RiverLord.Village;

namespace RiverLord.UI
{
    /// <summary>
    /// Last Asylum-style floating village HUD: edge-hugging square badges, no bottom dock,
    /// portrait-first 1080x1920 scaling, and a dedicated Sefer button that launches joystick combat.
    /// </summary>
    public sealed class VillageHudDirector : MonoBehaviour
    {
        public static VillageHudDirector Instance { get; private set; }

        private Canvas _canvas;
        private Transform _root;
        private GameObject _hudRoot;
        private bool _built;
        private bool _combatOverlay;
        private float _refresh;
        private int _lastW;
        private int _lastH;

        private Text _energyText;
        private Image _energyFill;
        private Text _powerText;
        private Text _foodText;
        private Text _woodText;
        private Text _stoneText;
        private Text _gemText;
        private GameObject _gemNew;
        private Text _vipText;
        private GameObject _vipDot;
        private Text _builderText;
        private GameObject _builderDot;
        private GameObject _raidRoot;
        private Text _raidText;
        private GameObject _questRoot;
        private Text _questText;
        private GameObject _questCheck;
        private GameObject _questBadgeRoot;
        private Text _questBadge;
        private GameObject _heroDot;
        private GameObject _buildBadgeRoot;
        private Text _buildBadge;
        private GameObject _mailBadgeRoot;
        private Text _mailBadge;
        private GameObject _starBadgeRoot;
        private Text _starBadge;
        private GameObject _seferDot;
        private GameObject _firstRail;
        private GameObject _specialRail;
        private GameObject _valuableRail;
        private GameObject _dailyRail;
        private GameObject _dailyDot;
        private Text _firstTimer;
        private Text _specialTimer;
        private Text _valuableTimer;
        private Text _dailyTimer;
        private Text _floatA;
        private Text _floatB;
        private float _floatTimer;

        private VillagePanels _panels;
        private HeroRosterScreen _heroes;
        private LiveOpsScreens _live;
        private RetentionScreens _retention;
        private WorldMapScreen _world;

        private void Awake() => Instance = this;

        public void EnsureBuilt(Canvas canvas)
        {
            if (canvas == null) return;
            _canvas = canvas;
            Instance = this;
            VillageUiKit.EnsureCanvasScaling(canvas);
            _lastW = Screen.width;
            _lastH = Screen.height;
            if (_built) return;
            _built = true;

            var safe = canvas.transform.Find("SafeArea");
            _root = safe != null ? safe : canvas.transform;
            HideLegacyChrome();
            BuildHudRoot();
            BuildTopLeft();
            BuildTopRight();
            BuildLeftRail();
            BuildRightRail();
            BuildBottomLeft();
            BuildBottomRight();
            BuildFloaters();

            _panels = gameObject.GetComponent<VillagePanels>() ?? gameObject.AddComponent<VillagePanels>();
            _heroes = gameObject.GetComponent<HeroRosterScreen>() ?? gameObject.AddComponent<HeroRosterScreen>();
            _live = gameObject.GetComponent<LiveOpsScreens>() ?? gameObject.AddComponent<LiveOpsScreens>();
            _retention = gameObject.GetComponent<RetentionScreens>() ?? gameObject.AddComponent<RetentionScreens>();
            _world = gameObject.GetComponent<WorldMapScreen>() ?? gameObject.AddComponent<WorldMapScreen>();
            _panels.EnsureBuilt(_root);
            _heroes.EnsureBuilt(_root);
            _live.EnsureBuilt(_root);
            _retention.EnsureBuilt(_root);
            _world.EnsureBuilt(_root);
            Refresh();
            _retention.TryAutoPrompt();
        }

        private void Update()
        {
            if (!_built) return;

            if (Screen.width != _lastW || Screen.height != _lastH)
            {
                _lastW = Screen.width;
                _lastH = Screen.height;
                VillageUiKit.EnsureCanvasScaling(_canvas);
            }

            _refresh += Time.unscaledDeltaTime;
            if (_refresh >= 0.25f)
            {
                _refresh = 0f;
                Refresh();
            }

            if (_floatTimer > 0f)
            {
                _floatTimer -= Time.unscaledDeltaTime;
                float y = 0.44f + (1.6f - _floatTimer) * 0.04f;
                if (_floatA != null) VillageUiKit.Stretch(_floatA.rectTransform, new Vector2(0.24f, y), new Vector2(0.76f, y + 0.045f));
                if (_floatTimer <= 0f)
                {
                    if (_floatA != null) _floatA.text = "";
                    if (_floatB != null) _floatB.text = "";
                }
            }
        }

        public void Refresh()
        {
            if (_combatOverlay) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            var res = gm.Resources;
            if (_foodText != null) _foodText.text = ResourceManager.FormatCompact(res.Get(ResourceType.Food));
            if (_woodText != null) _woodText.text = ResourceManager.FormatCompact(res.Get(ResourceType.Wood));
            if (_stoneText != null) _stoneText.text = ResourceManager.FormatCompact(res.Get(ResourceType.Stone));
            if (_gemText != null) _gemText.text = ResourceManager.FormatCompact(res.Get(ResourceType.Diamonds));
            VillageUiKit.SetActive(_gemNew, SaveManager.Instance?.Data != null && !SaveManager.Instance.Data.StoreOpenedOnce);

            var vitals = LordVitalsManager.Instance;
            if (vitals != null)
            {
                vitals.TickEnergy();
                if (_energyText != null) _energyText.text = vitals.Energy.ToString();
                if (_energyFill != null) _energyFill.fillAmount = vitals.Energy / (float)Mathf.Max(1, vitals.MaxEnergy);
                if (_powerText != null) _powerText.text = vitals.FormatPower();
            }

            if (_vipText != null) _vipText.text = "VIP " + (VipManager.Instance?.Level ?? 1);
            VillageUiKit.SetActive(_vipDot, VipManager.Instance != null && VipManager.Instance.HasNotice);

            int active = gm.Timers != null ? gm.Timers.GetActiveCount(TimerQueueType.Builder) : 0;
            int max = gm.Timers != null ? gm.Timers.MaxBuilderQueues : 1;
            if (_builderText != null) _builderText.text = $"{active}/{max}";
            VillageUiKit.SetActive(_builderDot, active < max);

            bool raid = VillageRaidDirector.Instance != null && VillageRaidDirector.Instance.IsActive;
            VillageUiKit.SetActive(_raidRoot, raid);
            if (raid && _raidText != null) _raidText.text = "Yardım!";

            var quests = QuestGuidanceManager.Instance;
            if (_questText != null) _questText.text = quests != null ? quests.TrackerLabelTr() : "Beylik Konağı'nı yükselt (1/2)";
            VillageUiKit.SetActive(_questCheck, quests != null && quests.IsReadyToClaim);
            int qClaim = quests?.ClaimableCount ?? 0;
            VillageUiKit.SetActive(_questBadgeRoot, qClaim > 0);
            if (_questBadge != null) _questBadge.text = qClaim.ToString();

            VillageUiKit.SetActive(_heroDot, gm.Heroes != null && gm.Heroes.AnyHeroNeedsAttention());
            int builds = VillagePlotCatalog.AffordableCount(null);
            VillageUiKit.SetActive(_buildBadgeRoot, builds > 0);
            if (_buildBadge != null) _buildBadge.text = builds.ToString();

            int unreadMail = MailInboxManager.Instance?.UnreadCount ?? 0;
            VillageUiKit.SetActive(_mailBadgeRoot, unreadMail > 0);
            if (_mailBadge != null) _mailBadge.text = unreadMail.ToString();

            int stars = LordshipStarManager.Instance?.ClaimableCount ?? 0;
            VillageUiKit.SetActive(_starBadgeRoot, stars > 0);
            if (_starBadge != null) _starBadge.text = stars.ToString();

            var live = LiveOpsCampaignManager.Instance;
            VillageUiKit.SetActive(_firstRail, live == null || live.RightRailVisible("first"));
            VillageUiKit.SetActive(_valuableRail, live != null && live.RightRailVisible("valuable"));
            VillageUiKit.SetActive(_specialRail, live == null || live.RightRailVisible("special"));
            string week = FormatLong(live?.PowerEventRemaining ?? 0);
            if (_specialTimer != null) _specialTimer.text = week;
            if (_firstTimer != null) _firstTimer.text = live != null && live.FirstPurchaseOwned ? "Hediye" : "$0.99";
            if (_valuableTimer != null) _valuableTimer.text = "3 gün";
            if (_dailyTimer != null) _dailyTimer.text = "Bugün";

            VillageUiKit.SetActive(_dailyDot, RiverLord.Retention.DailyLoginManager.Instance != null && RiverLord.Retention.DailyLoginManager.Instance.HasUnclaimed);
            VillageUiKit.SetActive(_seferDot, VillageRaidDirector.Instance != null && VillageRaidDirector.Instance.IsActive);

            _panels?.RefreshOpen();
            _heroes?.RefreshOpen();
            _live?.RefreshOpen();
            _retention?.RefreshOpen();
        }

        public void OpenStore()
        {
            Click();
            if (SaveManager.Instance?.Data != null) SaveManager.Instance.Data.StoreOpenedOnce = true;
            var store = GetComponent<StorefrontPanel>() ?? gameObject.AddComponent<StorefrontPanel>();
            store.EnsureBuilt(_canvas.transform);
            store.ToggleStore();
        }

        public void OpenLordProfile() { Click(); CloseSheets(); _retention?.ShowSettings(); }
        public void OpenLordProfileFromSettings() { CloseSheets(); _panels?.ShowLordProfile(); }
        public void OpenDailyLogin() { Click(); CloseSheets(); _retention?.ShowDaily(); }
        public void OpenWorldMap() { Click(); CloseSheets(); _world?.ToggleMap(); }
        public void CloseSheetsPublic() => CloseSheets();
        public void OpenConstructionQueue() { Click(); CloseSheets(); _panels?.ShowConstructionQueue(); }
        public void OpenBuildingRadial(string buildingId) { Click(); _panels?.ShowBuildingRadial(buildingId); }
        public void OpenBuildingDetails(string buildingId) { Click(); CloseSheets(); _panels?.ShowBuildingDetails(buildingId); }
        public void OpenBuildingUpgrade(string buildingId) { Click(); CloseSheets(); _panels?.ShowBuildingUpgrade(buildingId); }
        public void OpenWorkers(string buildingId) { Click(); CloseSheets(); _panels?.ShowWorkers(buildingId); }
        public void OpenVip() { Click(); CloseSheets(); _panels?.ShowVip(); }
        public void OpenMail() { Click(); CloseSheets(); _panels?.ShowMail(); }
        public void OpenBag() { Click(); CloseSheets(); _panels?.ShowBag(BagTab.Speedups); }
        public void OpenBagPotions() { Click(); CloseSheets(); _panels?.ShowBag(BagTab.Potions); }
        public void OpenStars() { Click(); CloseSheets(); _panels?.ShowStars(); }
        public void OpenBuildDrawer() { Click(); CloseSheets(); _panels?.ShowBuildDrawer(); }
        public void OpenHeroRoster() { Click(); CloseSheets(); _heroes?.ShowRoster(); }
        public void OpenHeroDetail(string heroId) { Click(); CloseSheets(); _heroes?.ShowDetail(heroId); }
        public void OpenRecruitment() { Click(); CloseSheets(); _heroes?.ShowRecruitment(); }
        public void OpenFirstPurchase() { Click(); CloseSheets(); _live?.ShowFirstPurchase(); }
        public void OpenValuable() { Click(); CloseSheets(); _live?.ShowValuable(); }
        public void OpenPowerEvent() { Click(); CloseSheets(); _live?.ShowPowerEvent(); }
        public void OpenNewcomerPath() { Click(); CloseSheets(); _live?.ShowNewcomer(); }
        public void OpenBuilderOffer() { Click(); CloseSheets(); _live?.ShowBuilderCarousel(); }

        public void LaunchSefer()
        {
            Click();
            CloseSheets();
            var boss = BossEncounterDirector.Instance ?? FindFirstObjectByType<BossEncounterDirector>();
            if (boss != null && boss.IsFighting) return;
            int stage = Mathf.Max(1, (GameManager.Instance?.Expeditions?.HighestClearedStage ?? 0) + 1);
            if (boss != null)
            {
                boss.StartEncounter(stage);
                return;
            }
            GameManager.Instance?.Expeditions?.RunExpeditionOrEncounter(stage);
        }

        public void BeginPlacementForQuest(string buildingId)
        {
            var def = VillagePlotCatalog.FindByBuilding(buildingId) ?? VillagePlotCatalog.FindCard(buildingId);
            string card = def != null ? def.CardId : buildingId;
            VillagePlacementController.Instance?.BeginFromCard(card);
        }

        public void ShowFloatingReward(string a, string b)
        {
            if (_floatA != null) _floatA.text = a;
            if (_floatB != null) _floatB.text = b;
            _floatTimer = 1.6f;
        }

        public RectTransform QuestStripRect => _questRoot != null ? _questRoot.GetComponent<RectTransform>() : null;
        public RectTransform BuildButtonRect { get; private set; }

        public void SetCombatOverlay(bool combatActive)
        {
            _combatOverlay = combatActive;
            if (!_built) return;
            VillageUiKit.SetActive(_hudRoot, !combatActive);

            var tracker = _canvas != null
                ? (_canvas.GetComponent<QuestTrackerHud>() ?? _canvas.GetComponentInChildren<QuestTrackerHud>(true))
                : null;
            tracker?.SetCombatHidden(combatActive);
            VillageGuidanceDirector.Instance?.SetCombatHidden(combatActive);
            _panels?.CloseAll();

            if (!combatActive) Refresh();
        }

        private void CloseSheets()
        {
            _panels?.CloseAll();
            _heroes?.CloseAll();
            _live?.CloseAll();
            _retention?.CloseAll();
            _world?.CloseAll();
            GetComponent<StorefrontPanel>()?.CloseAll();
        }

        private void HideLegacyChrome()
        {
            string[] names =
            {
                "TopResourceBar", "BuilderQueuePill", "SpeedUpButton", "ForgeButton", "SummonButton",
                "NehirYoluButton", "PowerButton", "BannerIcon", "BossPortrait", "QuestTracker",
                "QuestPill", "StorePill", "ResearchPill", "ReplayButton", "HeroCard",
                "GemStorePill", "BuildHammerBtn", "KahramanBtn", "WorldMapBtn", "StarsBtn", "MailBtn", "BagBtn",
                "PortraitTopBar", "BottomNavDock", "AlwaysOnQuestStrip", "VipBadge", "BuilderQueueBtn",
                "RailFirst", "RailValuable", "RailSpecial", "RailPath", "RailDaily"
            };
            for (int i = 0; i < names.Length; i++)
            {
                var found = FindDeep(_canvas.transform, names[i]);
                if (found != null) found.gameObject.SetActive(false);
            }
        }

        private void BuildHudRoot()
        {
            var existing = _root.Find("VillageHudRoot");
            _hudRoot = existing != null ? existing.gameObject : new GameObject("VillageHudRoot", typeof(RectTransform));
            if (existing == null) _hudRoot.transform.SetParent(_root, false);
            VillageUiKit.Stretch(_hudRoot.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        }

        private Transform Hud => _hudRoot.transform;

        private void BuildTopLeft()
        {
            var avatar = VillageUiKit.StyledPanel(Hud, "LordAvatar", Vector2.zero, Vector2.one, "hud_circle");
            VillageUiKit.PinSquare(avatar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -16f), 92f);
            var avatarBtn = avatar.GetComponent<Button>() ?? avatar.AddComponent<Button>();
            avatarBtn.targetGraphic = avatar.GetComponent<Image>();
            avatarBtn.onClick.RemoveAllListeners();
            avatarBtn.onClick.AddListener(OpenLordProfile);
            var portrait = VillageUiKit.Image(avatar.transform, "Portrait", new Vector2(0.12f, 0.12f), new Vector2(0.88f, 0.88f), Color.white);
            portrait.sprite = AssetOverrideRegistry.LoadPortrait("lord")
                              ?? AssetOverrideRegistry.LoadPortrait("alparslan")
                              ?? AssetOverrideRegistry.LoadPortrait("rowan");
            portrait.preserveAspect = true;
            portrait.color = portrait.sprite != null ? Color.white : VillageUiKit.Parchment;
            var frame = VillageUiKit.Image(avatar.transform, "AvatarFrame", Vector2.zero, Vector2.one, Color.white);
            var frameSp = VillageUiKit.GetUiSprite("avatar_frame");
            if (frameSp != null)
            {
                frame.sprite = frameSp;
                frame.preserveAspect = true;
            }

            var energy = VillageUiKit.StyledPanel(Hud, "EnergyBar", Vector2.zero, Vector2.one, "hud_pill");
            var energyRect = energy.GetComponent<RectTransform>();
            energyRect.anchorMin = new Vector2(0f, 1f);
            energyRect.anchorMax = new Vector2(0f, 1f);
            energyRect.pivot = new Vector2(0f, 1f);
            energyRect.anchoredPosition = new Vector2(18f, -112f);
            energyRect.sizeDelta = new Vector2(92f, 22f);
            var energyBtn = energy.GetComponent<Button>() ?? energy.AddComponent<Button>();
            energyBtn.targetGraphic = energy.GetComponent<Image>();
            energyBtn.onClick.RemoveAllListeners();
            energyBtn.onClick.AddListener(OpenBagPotions);
            _energyFill = VillageUiKit.ProgressFill(energy.transform, "Fill", "progress_green", new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.82f), VillageUiKit.GreenBar);
            _energyText = VillageUiKit.Label(energy.transform, "EnergyTxt", "120", 12, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);

            ResourceChip("FoodChip", "icon_food", "Tahıl", new Vector2(122f, -18f), out _foodText);
            ResourceChip("WoodChip", "icon_wood", "Odun", new Vector2(248f, -18f), out _woodText);
            ResourceChip("StoneChip", "icon_stone", "Taş", new Vector2(374f, -18f), out _stoneText);

            var power = VillageUiKit.StyledPanel(Hud, "PowerBadge", Vector2.zero, Vector2.one, "hud_pill");
            var powerRect = power.GetComponent<RectTransform>();
            powerRect.anchorMin = new Vector2(0f, 1f);
            powerRect.anchorMax = new Vector2(0f, 1f);
            powerRect.pivot = new Vector2(0f, 1f);
            powerRect.anchoredPosition = new Vector2(122f, -62f);
            powerRect.sizeDelta = new Vector2(168f, 36f);
            var powerBtn = power.GetComponent<Button>() ?? power.AddComponent<Button>();
            powerBtn.targetGraphic = power.GetComponent<Image>();
            powerBtn.onClick.RemoveAllListeners();
            powerBtn.onClick.AddListener(OpenStars);
            VillageUiKit.Icon(power.transform, "PIcon", "power", new Vector2(0.04f, 0.12f), new Vector2(0.28f, 0.88f));
            _powerText = VillageUiKit.Label(power.transform, "PowerTxt", "181,036", 14, new Vector2(0.28f, 0.08f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleCenter, VillageUiKit.Amber);
        }

        private void ResourceChip(string name, string iconKey, string caption, Vector2 anchored, out Text value)
        {
            var chip = VillageUiKit.StyledPanel(Hud, name, Vector2.zero, Vector2.one, "hud_pill");
            var rect = chip.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchored;
            rect.sizeDelta = new Vector2(118f, 38f);
            var btn = chip.GetComponent<Button>() ?? chip.AddComponent<Button>();
            btn.targetGraphic = chip.GetComponent<Image>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OpenBag);
            VillageUiKit.Icon(chip.transform, "Icon", iconKey, new Vector2(0.04f, 0.16f), new Vector2(0.32f, 0.84f));
            VillageUiKit.Label(chip.transform, "Cap", caption, 10, new Vector2(0.32f, 0.52f), new Vector2(0.96f, 0.96f), TextAnchor.MiddleLeft, VillageUiKit.Muted);
            value = VillageUiKit.Label(chip.transform, "Val", "0", 14, new Vector2(0.32f, 0.04f), new Vector2(0.96f, 0.58f), TextAnchor.MiddleLeft, Color.white);
        }

        private void BuildTopRight()
        {
            var gem = VillageUiKit.StyledPanel(Hud, "GemStoreBtn", Vector2.zero, Vector2.one, "btn_gold");
            var rect = gem.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-16f, -16f);
            rect.sizeDelta = new Vector2(148f, 52f);
            var btn = gem.GetComponent<Button>() ?? gem.AddComponent<Button>();
            btn.targetGraphic = gem.GetComponent<Image>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OpenStore);
            VillageUiKit.Icon(gem.transform, "GIcon", "diamond", new Vector2(0.06f, 0.18f), new Vector2(0.32f, 0.82f));
            _gemText = VillageUiKit.Label(gem.transform, "GemTxt", "290", 18, new Vector2(0.32f, 0.12f), new Vector2(0.96f, 0.88f), TextAnchor.MiddleCenter, new Color(0.22f, 0.16f, 0.06f, 1f));
            _gemNew = VillageUiKit.DotBadge(gem.transform, "Yeni", new Vector2(0.72f, 0.62f), new Vector2(1.08f, 1.18f));
            VillageUiKit.Label(_gemNew.transform, "YeniTxt", "NEW", 10, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
        }

        private void BuildLeftRail()
        {
            var vip = VillageUiKit.HudBadge(Hud, "VipBadge", null, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -156f), 64f, OpenVip);
            _vipText = VillageUiKit.Label(vip.transform, "VipTxt", "VIP 1", 12, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), TextAnchor.MiddleCenter, Color.white);
            _vipDot = VillageUiKit.DotBadge(vip.transform, "VipDot", new Vector2(0.68f, 0.68f), new Vector2(1.02f, 1.02f));

            var builder = VillageUiKit.HudBadge(Hud, "BuilderQueueBtn", null, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -232f), 64f, OnBuilderTap, "forge");
            _builderText = VillageUiKit.Label(builder.transform, "BQ", "0/1", 12, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.36f), TextAnchor.MiddleCenter, Color.white);
            _builderDot = VillageUiKit.DotBadge(builder.transform, "BDot", new Vector2(0.68f, 0.68f), new Vector2(1.02f, 1.02f));

            _raidRoot = VillageUiKit.StyledPanel(Hud, "RaidBanner", Vector2.zero, Vector2.one, "btn_crimson");
            var raidRect = _raidRoot.GetComponent<RectTransform>();
            raidRect.anchorMin = new Vector2(0f, 1f);
            raidRect.anchorMax = new Vector2(0f, 1f);
            raidRect.pivot = new Vector2(0f, 1f);
            raidRect.anchoredPosition = new Vector2(18f, -308f);
            raidRect.sizeDelta = new Vector2(118f, 36f);
            var raidBtn = _raidRoot.GetComponent<Button>() ?? _raidRoot.AddComponent<Button>();
            raidBtn.onClick.RemoveAllListeners();
            raidBtn.onClick.AddListener(() => { RiverLord.Feel.GameFeelManager.Instance?.Tap(); VillageRaidDirector.Instance?.HandleBannerTap(); });
            _raidText = VillageUiKit.Label(_raidRoot.transform, "RaidTxt", "Yardım!", 14, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
            _raidRoot.SetActive(false);
        }

        private void BuildRightRail()
        {
            _firstRail = EventBadge("RailFirst", "İlk Yükleme", new Vector2(-92f, -86f), OpenFirstPurchase, out _firstTimer, out _);
            _specialRail = EventBadge("RailSpecial", "Etkinlik", new Vector2(-16f, -86f), OpenPowerEvent, out _specialTimer, out _);
            _valuableRail = EventBadge("RailValuable", "Özel Etkinlik", new Vector2(-92f, -178f), OpenValuable, out _valuableTimer, out _);
            _dailyRail = EventBadge("RailDaily", "Günlük", new Vector2(-16f, -178f), OpenDailyLogin, out _dailyTimer, out _dailyDot);
        }

        private GameObject EventBadge(string name, string title, Vector2 anchored, UnityEngine.Events.UnityAction action, out Text timer, out GameObject dot)
        {
            var btn = VillageUiKit.HudBadge(Hud, name, null, new Vector2(1f, 1f), new Vector2(1f, 1f), anchored, 68f, action);
            VillageUiKit.Label(btn.transform, "T", title, 10, new Vector2(-0.22f, -0.42f), new Vector2(1.22f, -0.04f), TextAnchor.MiddleCenter, Color.white);
            timer = VillageUiKit.Label(btn.transform, "C", "", 10, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.32f), TextAnchor.MiddleCenter, VillageUiKit.Amber);
            dot = VillageUiKit.DotBadge(btn.transform, "Dot", new Vector2(0.68f, 0.68f), new Vector2(1.04f, 1.04f));
            return btn.gameObject;
        }

        private void BuildBottomLeft()
        {
            var build = VillageUiKit.HudBadge(Hud, "BuildHammerBtn", "İnşa", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 168f), 72f, OpenBuildDrawer, "village");
            BuildButtonRect = build.GetComponent<RectTransform>();
            _buildBadgeRoot = VillageUiKit.DotBadge(build.transform, "Badge", new Vector2(0.68f, 0.68f), new Vector2(1.04f, 1.04f));
            _buildBadge = VillageUiKit.Label(_buildBadgeRoot.transform, "N", "0", 11, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
            VillageUiKit.Label(Hud, "BuildCap", "İnşa", 12, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
            PinCaption("BuildCap", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 146f), 72f);

            _questRoot = VillageUiKit.StyledPanel(Hud, "AlwaysOnQuestStrip", Vector2.zero, Vector2.one, "quest_pill");
            var qRect = _questRoot.GetComponent<RectTransform>();
            qRect.anchorMin = new Vector2(0f, 0f);
            qRect.anchorMax = new Vector2(0f, 0f);
            qRect.pivot = new Vector2(0f, 0f);
            qRect.anchoredPosition = new Vector2(18f, 108f);
            qRect.sizeDelta = new Vector2(268f, 46f);
            var qBtn = _questRoot.GetComponent<Button>() ?? _questRoot.AddComponent<Button>();
            qBtn.onClick.RemoveAllListeners();
            qBtn.onClick.AddListener(() => { RiverLord.Feel.GameFeelManager.Instance?.Tap(); OnQuestTap(); });
            VillageUiKit.Icon(_questRoot.transform, "QuestIcon", "quests", new Vector2(0.03f, 0.16f), new Vector2(0.16f, 0.84f));
            _questBadgeRoot = VillageUiKit.DotBadge(_questRoot.transform, "QBadge", new Vector2(0.12f, 0.62f), new Vector2(0.22f, 0.98f));
            _questBadge = VillageUiKit.Label(_questBadgeRoot.transform, "Qn", "0", 11, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
            _questText = VillageUiKit.Label(_questRoot.transform, "QTxt", "Beylik Konağı'nı yükselt (1/2)", 13, new Vector2(0.18f, 0.08f), new Vector2(0.86f, 0.92f), TextAnchor.MiddleLeft, Color.white);
            _questCheck = VillageUiKit.StyledPanel(_questRoot.transform, "QCheck", new Vector2(0.86f, 0.16f), new Vector2(0.98f, 0.84f), "btn_emerald");
            VillageUiKit.Label(_questCheck.transform, "Ok", "✓", 16, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);

            var hero = VillageUiKit.StyledPanel(Hud, "KahramanBtn", Vector2.zero, Vector2.one, "btn_sky");
            var heroRect = hero.GetComponent<RectTransform>();
            heroRect.anchorMin = new Vector2(0f, 0f);
            heroRect.anchorMax = new Vector2(0f, 0f);
            heroRect.pivot = new Vector2(0f, 0f);
            heroRect.anchoredPosition = new Vector2(16f, 16f);
            heroRect.sizeDelta = new Vector2(118f, 86f);
            var heroBtn = hero.GetComponent<Button>() ?? hero.AddComponent<Button>();
            heroBtn.targetGraphic = hero.GetComponent<Image>();
            heroBtn.onClick.RemoveAllListeners();
            heroBtn.onClick.AddListener(OpenHeroRoster);
            VillageUiKit.Icon(hero.transform, "Icon", "heroes", new Vector2(0.22f, 0.34f), new Vector2(0.78f, 0.92f));
            VillageUiKit.Label(hero.transform, "Label", "Kahraman", 14, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.34f), TextAnchor.MiddleCenter, Color.white);
            _heroDot = VillageUiKit.DotBadge(hero.transform, "HeroDot", new Vector2(0.78f, 0.72f), new Vector2(1.02f, 1.04f));
        }

        private void BuildBottomRight()
        {
            PlaceAction("SeferBtn", "Sefer", "battle", new Vector2(-18f, 292f), LaunchSefer, out _seferDot, out _);
            PlaceAction("StarsBtn", "Yıldızlar", "quests", new Vector2(-18f, 200f), OpenStars, out _starBadgeRoot, out _starBadge);
            PlaceAction("MailBtn", "Posta", "shop", new Vector2(-18f, 108f), OpenMail, out _mailBadgeRoot, out _mailBadge);
            PlaceAction("BagBtn", "Çanta", "bag", new Vector2(-18f, 16f), OpenBag, out var bagBadge, out _);
            if (bagBadge != null) bagBadge.SetActive(false);
        }

        private void PlaceAction(string name, string caption, string icon, Vector2 anchored, UnityEngine.Events.UnityAction action, out GameObject badgeRoot, out Text badgeText)
        {
            var btn = VillageUiKit.HudBadge(Hud, name, null, new Vector2(1f, 0f), new Vector2(1f, 0f), anchored, 78f, action, icon);
            VillageUiKit.Label(btn.transform, "Cap", caption, 12, new Vector2(-0.16f, -0.34f), new Vector2(1.16f, 0.02f), TextAnchor.MiddleCenter, Color.white);
            badgeRoot = VillageUiKit.DotBadge(btn.transform, "Badge", new Vector2(0.70f, 0.70f), new Vector2(1.04f, 1.04f));
            badgeText = VillageUiKit.Label(badgeRoot.transform, "N", "0", 11, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
        }

        private void PinCaption(string name, Vector2 anchor, Vector2 pivot, Vector2 anchored, float width)
        {
            var t = Hud.Find(name) as RectTransform;
            if (t == null) return;
            t.anchorMin = anchor;
            t.anchorMax = anchor;
            t.pivot = pivot;
            t.anchoredPosition = anchored;
            t.sizeDelta = new Vector2(width, 20f);
        }

        private void BuildFloaters()
        {
            _floatA = VillageUiKit.Label(Hud, "FloatA", "", 20, new Vector2(0.24f, 0.46f), new Vector2(0.76f, 0.51f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            _floatB = VillageUiKit.Label(Hud, "FloatB", "", 18, new Vector2(0.24f, 0.41f), new Vector2(0.76f, 0.46f), TextAnchor.MiddleCenter, VillageUiKit.GreenBar);
        }

        private void OnQuestTap()
        {
            Click();
            QuestGuidanceManager.Instance?.TapCurrentObjective();
            Refresh();
        }

        private void OnBuilderTap() => OpenConstructionQueue();

        private static void Click()
        {
            if (RiverLord.Feel.GameFeelManager.Instance == null)
            {
                GameManager.Instance?.Audio?.PlaySfx("click");
            }
        }

        private static string FormatLong(double seconds)
        {
            if (seconds <= 0) return "Bitti";
            var ts = System.TimeSpan.FromSeconds(seconds);
            if (ts.TotalDays >= 1) return $"{(int)ts.TotalDays}g {ts.Hours:00}s";
            return $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var f = FindDeep(root.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }
    }
}
