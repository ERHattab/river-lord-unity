using UnityEngine;
using UnityEngine.UI;
using RiverLord.Art;
using RiverLord.Buildings;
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
    /// Portrait-first medieval village HUD with 9-slice stone/bronze chrome,
    /// clean non-overlapping top resource bar, compact side rails, quest strip,
    /// and a 6-button bottom navigation dock leaving the 3D village unobstructed.
    /// </summary>
    public sealed class VillageHudDirector : MonoBehaviour
    {
        public static VillageHudDirector Instance { get; private set; }

        private Canvas _canvas;
        private Transform _root;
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
        private Text _goldText;
        private Text _gemText;
        private GameObject _gemNew;
        private Text _vipText;
        private GameObject _vipDot;
        private Text _builderText;
        private GameObject _builderDot;
        private GameObject _raidRoot;
        private Text _raidText;
        private Text _raidTimer;
        private Image _raidPortrait;
        private GameObject _questRoot;
        private Text _questText;
        private GameObject _questCheck;
        private GameObject _questBadgeRoot;
        private Text _questBadge;
        private Text _heroBadge;
        private GameObject _heroDot;
        private GameObject _buildBadgeRoot;
        private Text _buildBadge;
        private GameObject _mailBadgeRoot;
        private Text _mailBadge;
        private GameObject _starBadgeRoot;
        private Text _starBadge;
        private GameObject _firstRail;
        private GameObject _valuableRail;
        private GameObject _specialRail;
        private GameObject _pathRail;
        private Text _firstTimer;
        private Text _valuableTimer;
        private Text _specialTimer;
        private Text _pathTimer;
        private Text _floatA;
        private Text _floatB;
        private float _floatTimer;

        private VillagePanels _panels;
        private HeroRosterScreen _heroes;
        private LiveOpsScreens _live;
        private RetentionScreens _retention;
        private WorldMapScreen _world;
        private GameObject _dailyRail;
        private GameObject _dailyDot;
        private GameObject _worldBadgeRoot;
        private Text _worldBadge;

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
            BuildTopBar();
            BuildLeftRail();
            BuildRightRail();
            BuildQuestStrip();
            BuildBottomDock();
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
            if (_goldText != null) _goldText.text = ResourceManager.FormatCompact(res.Get(ResourceType.Gold));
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
            if (raid && _raidTimer != null) _raidTimer.text = VillageRaidDirector.Instance.CountdownLabel;
            if (raid && _raidPortrait != null)
            {
                _raidPortrait.sprite = AssetOverrideRegistry.LoadPortrait(VillageRaidDirector.Instance.HeroId);
                _raidPortrait.color = _raidPortrait.sprite != null ? Color.white : VillageUiKit.Parchment;
            }

            var quests = QuestGuidanceManager.Instance;
            if (_questText != null) _questText.text = quests != null ? quests.TrackerLabelTr() : "Yol hazırlanıyor...";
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
            VillageUiKit.SetActive(_specialRail, live != null && live.RightRailVisible("special"));
            VillageUiKit.SetActive(_pathRail, live != null && live.RightRailVisible("path"));
            string week = FormatLong(live?.PowerEventRemaining ?? 0);
            if (_specialTimer != null) _specialTimer.text = week;
            if (_firstTimer != null) _firstTimer.text = live != null && live.FirstPurchaseOwned ? "Hediye" : "$0.99";
            if (_valuableTimer != null) _valuableTimer.text = "3 gün";
            if (_pathTimer != null) _pathTimer.text = "Gün " + (live?.NewcomerDay ?? 1);

            VillageUiKit.SetActive(_dailyDot, RiverLord.Retention.DailyLoginManager.Instance != null && RiverLord.Retention.DailyLoginManager.Instance.HasUnclaimed);
            VillageUiKit.SetActive(_worldBadgeRoot, RiverLord.WorldMap.WorldMapManager.Instance?.ActiveMarch != null);
            if (_worldBadge != null) _worldBadge.text = "!";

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
            if (!_built || _root == null) return;
            bool villageVisible = !combatActive;
            SetNamedActive("PortraitTopBar", villageVisible);
            SetNamedActive("VipBadge", villageVisible);
            SetNamedActive("BuilderQueueBtn", villageVisible);
            SetNamedActive("RaidBanner", villageVisible && VillageRaidDirector.Instance != null && VillageRaidDirector.Instance.IsActive);
            SetNamedActive("RailFirst", villageVisible);
            SetNamedActive("RailValuable", villageVisible);
            SetNamedActive("RailSpecial", villageVisible);
            SetNamedActive("RailPath", villageVisible);
            SetNamedActive("RailDaily", villageVisible);
            SetNamedActive("AlwaysOnQuestStrip", villageVisible);
            SetNamedActive("BottomNavDock", villageVisible);
            SetNamedActive("FloatA", villageVisible);
            SetNamedActive("FloatB", villageVisible);

            var tracker = _canvas != null
                ? (_canvas.GetComponent<QuestTrackerHud>() ?? _canvas.GetComponentInChildren<QuestTrackerHud>(true))
                : null;
            tracker?.SetCombatHidden(combatActive);
            VillageGuidanceDirector.Instance?.SetCombatHidden(combatActive);

            if (!combatActive) Refresh();
        }

        private void SetNamedActive(string name, bool active)
        {
            if (_root == null) return;
            var found = _root.Find(name) ?? FindDeep(_root, name);
            if (found != null) found.gameObject.SetActive(active);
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
                "GemStorePill", "BuildHammerBtn", "KahramanBtn", "WorldMapBtn", "StarsBtn", "MailBtn", "BagBtn"
            };
            for (int i = 0; i < names.Length; i++)
            {
                var found = FindDeep(_canvas.transform, names[i]);
                if (found != null) found.gameObject.SetActive(false);
            }
        }

        private void BuildTopBar()
        {
            var bar = VillageUiKit.StyledPanel(_root, "PortraitTopBar", new Vector2(0.00f, 0.922f), new Vector2(1.00f, 0.996f), "top_bar");

            // Lord Avatar + Energy Pill (left)
            var avatar = VillageUiKit.Button(bar.transform, "LordAvatar", "", new Vector2(0.012f, 0.28f), new Vector2(0.102f, 0.94f), OpenLordProfile, VillageUiKit.Wood);
            var portrait = VillageUiKit.Image(avatar.transform, "Portrait", new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f), Color.white);
            portrait.sprite = AssetOverrideRegistry.LoadPortrait("rowan") ?? AssetOverrideRegistry.LoadPortrait("lord");
            portrait.preserveAspect = true;
            portrait.color = portrait.sprite != null ? Color.white : VillageUiKit.Parchment;
            var frame = VillageUiKit.Image(avatar.transform, "AvatarFrame", Vector2.zero, Vector2.one, Color.white);
            var frameSp = VillageUiKit.GetUiSprite("avatar_frame");
            if (frameSp != null)
            {
                frame.sprite = frameSp;
                frame.preserveAspect = true;
                frame.color = Color.white;
            }
            VillageUiKit.Icon(avatar.transform, "SettingsIcon", "settings", new Vector2(0.62f, 0.02f), new Vector2(0.98f, 0.34f));

            var energy = VillageUiKit.Button(bar.transform, "EnergyBar", "", new Vector2(0.012f, 0.06f), new Vector2(0.248f, 0.25f), OpenBagPotions, VillageUiKit.SlateDeep);
            var energyImg = energy.GetComponent<Image>();
            var progressBg = VillageUiKit.GetUiSprite("progress_bg") ?? VillageUiKit.GetUiSprite("pill_bar");
            if (progressBg != null) { energyImg.sprite = progressBg; energyImg.type = Image.Type.Sliced; energyImg.color = Color.white; }
            _energyFill = VillageUiKit.ProgressFill(energy.transform, "Fill", "progress_green", new Vector2(0.02f, 0.16f), new Vector2(0.98f, 0.84f), VillageUiKit.GreenBar);
            _energyText = VillageUiKit.Label(energy.transform, "EnergyTxt", "120", 12, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);

            // Power Crest
            var power = VillageUiKit.Button(bar.transform, "PowerBadge", "", new Vector2(0.108f, 0.30f), new Vector2(0.248f, 0.92f), OpenStars, VillageUiKit.Wood);
            VillageUiKit.Icon(power.transform, "PIcon", "power", new Vector2(0.04f, 0.16f), new Vector2(0.34f, 0.84f));
            _powerText = VillageUiKit.Label(power.transform, "PowerTxt", "0", 14, new Vector2(0.34f, 0.10f), new Vector2(0.96f, 0.90f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);

            // Compact Resource Chips
            ResourceChip(bar.transform, "FoodChip", "icon_food", new Vector2(0.254f, 0.14f), new Vector2(0.392f, 0.90f), out _foodText, OpenBag);
            ResourceChip(bar.transform, "WoodChip", "icon_wood", new Vector2(0.396f, 0.14f), new Vector2(0.534f, 0.90f), out _woodText, OpenBag);
            ResourceChip(bar.transform, "StoneChip", "icon_stone", new Vector2(0.538f, 0.14f), new Vector2(0.676f, 0.90f), out _stoneText, OpenBag);
            ResourceChip(bar.transform, "GoldChip", "icon_gold", new Vector2(0.680f, 0.14f), new Vector2(0.818f, 0.90f), out _goldText, OpenBag);

            // Integrated Gem & Store Button (right side of TopBar — zero floating overlap!)
            var gem = VillageUiKit.Button(bar.transform, "GemStoreBtn", "", new Vector2(0.822f, 0.14f), new Vector2(0.988f, 0.90f), OpenStore, VillageUiKit.Gold);
            VillageUiKit.Icon(gem.transform, "GIcon", "diamond", new Vector2(0.04f, 0.42f), new Vector2(0.32f, 0.90f));
            VillageUiKit.Icon(gem.transform, "ShopIcon", "shop", new Vector2(0.04f, 0.08f), new Vector2(0.32f, 0.46f));
            _gemText = VillageUiKit.Label(gem.transform, "GemTxt", "250", 14, new Vector2(0.32f, 0.42f), new Vector2(0.96f, 0.94f), TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);
            VillageUiKit.Label(gem.transform, "StoreLbl", "Mağaza", 11, new Vector2(0.32f, 0.06f), new Vector2(0.96f, 0.46f), TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);

            _gemNew = VillageUiKit.DotBadge(gem.transform, "Yeni", new Vector2(0.82f, 0.68f), new Vector2(0.99f, 0.99f));
            VillageUiKit.Label(_gemNew.transform, "YeniTxt", "!", 11, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
        }

        private void ResourceChip(Transform parent, string name, string iconKey, Vector2 min, Vector2 max, out Text value, UnityEngine.Events.UnityAction tap)
        {
            var chip = VillageUiKit.Button(parent, name, "", min, max, tap, VillageUiKit.Slate);
            VillageUiKit.Icon(chip.transform, "Icon", iconKey, new Vector2(0.04f, 0.18f), new Vector2(0.38f, 0.86f));
            value = VillageUiKit.Label(chip.transform, "Val", "0", 14, new Vector2(0.36f, 0.08f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleCenter, VillageUiKit.Ink);
        }

        private void BuildLeftRail()
        {
            var vip = VillageUiKit.Button(_root, "VipBadge", "", new Vector2(0.015f, 0.855f), new Vector2(0.155f, 0.905f), OpenVip, VillageUiKit.Gold);
            _vipText = VillageUiKit.Label(vip.transform, "VipTxt", "VIP 1", 13, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);
            _vipDot = VillageUiKit.DotBadge(vip.transform, "VipDot", new Vector2(0.80f, 0.64f), new Vector2(0.99f, 0.99f));

            var builder = VillageUiKit.Button(_root, "BuilderQueueBtn", "", new Vector2(0.015f, 0.795f), new Vector2(0.155f, 0.848f), OnBuilderTap, VillageUiKit.Wood);
            VillageUiKit.Icon(builder.transform, "ForgeIcon", "forge", new Vector2(0.04f, 0.18f), new Vector2(0.36f, 0.86f));
            VillageUiKit.Label(builder.transform, "Ham", "İnşa", 12, new Vector2(0.34f, 0.48f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            _builderText = VillageUiKit.Label(builder.transform, "BQ", "0/1", 13, new Vector2(0.34f, 0.06f), new Vector2(0.96f, 0.50f), TextAnchor.MiddleCenter, VillageUiKit.Ink);
            _builderDot = VillageUiKit.DotBadge(builder.transform, "BDot", new Vector2(0.80f, 0.64f), new Vector2(0.99f, 0.99f));

            _raidRoot = VillageUiKit.StyledPanel(_root, "RaidBanner", new Vector2(0.015f, 0.690f), new Vector2(0.265f, 0.785f), "btn_crimson");
            var raidBtn = _raidRoot.GetComponent<Button>() ?? _raidRoot.AddComponent<Button>();
            raidBtn.onClick.RemoveAllListeners();
            raidBtn.onClick.AddListener(() => { RiverLord.Feel.GameFeelManager.Instance?.Tap(); VillageRaidDirector.Instance?.HandleBannerTap(); });
            VillageUiKit.Icon(_raidRoot.transform, "BattleIcon", "battle", new Vector2(0.04f, 0.14f), new Vector2(0.28f, 0.86f));
            _raidPortrait = VillageUiKit.Image(_raidRoot.transform, "RaidFace", new Vector2(0.06f, 0.18f), new Vector2(0.30f, 0.82f), VillageUiKit.Parchment);
            _raidText = VillageUiKit.Label(_raidRoot.transform, "RaidTxt", "Baskın!", 13, new Vector2(0.35f, 0.48f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleLeft, Color.white);
            _raidTimer = VillageUiKit.Label(_raidRoot.transform, "RaidTime", "00:45", 12, new Vector2(0.35f, 0.08f), new Vector2(0.96f, 0.48f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            _raidRoot.SetActive(false);
        }

        private void BuildRightRail()
        {
            _firstRail = RailButton("RailFirst", "İlk Yükleme", new Vector2(0.835f, 0.848f), new Vector2(0.985f, 0.905f), OpenFirstPurchase, out _firstTimer);
            _valuableRail = RailButton("RailValuable", "Değerli", new Vector2(0.835f, 0.782f), new Vector2(0.985f, 0.839f), OpenValuable, out _valuableTimer);
            _specialRail = RailButton("RailSpecial", "Etkinlik", new Vector2(0.835f, 0.716f), new Vector2(0.985f, 0.773f), OpenPowerEvent, out _specialTimer);
            _pathRail = RailButton("RailPath", "Nehir Yolu", new Vector2(0.835f, 0.650f), new Vector2(0.985f, 0.707f), OpenNewcomerPath, out _pathTimer);
            _dailyRail = RailButton("RailDaily", "Günlük", new Vector2(0.835f, 0.584f), new Vector2(0.985f, 0.641f), OpenDailyLogin, out _);
            _dailyDot = VillageUiKit.DotBadge(_dailyRail.transform, "DailyDot", new Vector2(0.80f, 0.64f), new Vector2(0.99f, 0.99f));
        }

        private GameObject RailButton(string name, string title, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action, out Text timer)
        {
            var btn = VillageUiKit.Button(_root, name, "", min, max, action, VillageUiKit.Slate);
            VillageUiKit.Label(btn.transform, "T", title, 12, new Vector2(0.06f, 0.46f), new Vector2(0.94f, 0.94f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            timer = VillageUiKit.Label(btn.transform, "C", "", 11, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.46f), TextAnchor.MiddleCenter, VillageUiKit.Muted);
            return btn.gameObject;
        }

        private void BuildQuestStrip()
        {
            _questRoot = VillageUiKit.StyledPanel(_root, "AlwaysOnQuestStrip", new Vector2(0.015f, 0.106f), new Vector2(0.720f, 0.164f), "panel_parchment");
            var qBtn = _questRoot.GetComponent<Button>() ?? _questRoot.AddComponent<Button>();
            qBtn.onClick.RemoveAllListeners();
            qBtn.onClick.AddListener(() => { RiverLord.Feel.GameFeelManager.Instance?.Tap(); OnQuestTap(); });

            VillageUiKit.Icon(_questRoot.transform, "QuestIcon", "quests", new Vector2(0.02f, 0.14f), new Vector2(0.12f, 0.86f));
            VillageUiKit.Label(_questRoot.transform, "Quill", "GÖREV", 12, new Vector2(0.12f, 0.12f), new Vector2(0.22f, 0.88f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            _questBadgeRoot = VillageUiKit.DotBadge(_questRoot.transform, "QBadge", new Vector2(0.20f, 0.56f), new Vector2(0.26f, 0.94f));
            _questBadge = VillageUiKit.Label(_questBadgeRoot.transform, "Qn", "0", 11, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
            _questText = VillageUiKit.Label(_questRoot.transform, "QTxt", "", 14, new Vector2(0.26f, 0.08f), new Vector2(0.87f, 0.92f), TextAnchor.MiddleLeft, VillageUiKit.Ink);
            _questCheck = VillageUiKit.StyledPanel(_questRoot.transform, "QCheck", new Vector2(0.88f, 0.16f), new Vector2(0.98f, 0.84f), "btn_emerald");
            VillageUiKit.Label(_questCheck.transform, "Ok", "✓", 16, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
        }

        private void BuildBottomDock()
        {
            var dock = VillageUiKit.StyledPanel(_root, "BottomNavDock", new Vector2(0.00f, 0.004f), new Vector2(1.00f, 0.096f), "bottom_bar");

            // 6 evenly spaced medieval dock buttons — zero overlap on any aspect ratio
            var hero = DockButton(dock.transform, "DockHero", "Kahraman", "heroes", 0, 6, OpenHeroRoster, VillageUiKit.Wood, out _heroDot, out _heroBadge);
            if (_heroBadge != null) _heroBadge.text = "!";

            var build = DockButton(dock.transform, "DockBuild", "İnşa", "village", 1, 6, OpenBuildDrawer, VillageUiKit.Green, out _buildBadgeRoot, out _buildBadge);
            BuildButtonRect = build.GetComponent<RectTransform>();

            DockButton(dock.transform, "DockWorld", "Dünya", "map", 2, 6, OpenWorldMap, VillageUiKit.Blue, out _worldBadgeRoot, out _worldBadge);
            if (_worldBadgeRoot != null) _worldBadgeRoot.SetActive(false);

            DockButton(dock.transform, "DockStars", "Yıldızlar", "quests", 3, 6, OpenStars, VillageUiKit.Slate, out _starBadgeRoot, out _starBadge);
            DockButton(dock.transform, "DockMail", "Posta", "battle", 4, 6, OpenMail, VillageUiKit.Slate, out _mailBadgeRoot, out _mailBadge);
            DockButton(dock.transform, "DockBag", "Çanta", "bag", 5, 6, OpenBag, VillageUiKit.Slate, out var bagBadgeRoot, out _);
            if (bagBadgeRoot != null) bagBadgeRoot.SetActive(false);
        }

        private static Button DockButton(Transform parent, string name, string label, string iconKey, int index, int total,
            UnityEngine.Events.UnityAction action, Color color, out GameObject badgeRoot, out Text badgeText)
        {
            float pad = 0.012f;
            float slot = (1f - pad * (total + 1)) / total;
            float x0 = pad + index * (slot + pad);
            var btn = VillageUiKit.Button(parent, name, "", new Vector2(x0, 0.12f), new Vector2(x0 + slot, 0.88f), action, color, 14);
            VillageUiKit.Icon(btn.transform, "Icon", iconKey, new Vector2(0.18f, 0.38f), new Vector2(0.82f, 0.92f));
            VillageUiKit.Label(btn.transform, "Label", label, 12, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.38f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            badgeRoot = VillageUiKit.DotBadge(btn.transform, "Badge", new Vector2(0.74f, 0.62f), new Vector2(0.98f, 0.98f));
            badgeText = VillageUiKit.Label(badgeRoot.transform, "N", "0", 11, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
            return btn;
        }

        private void BuildFloaters()
        {
            _floatA = VillageUiKit.Label(_root, "FloatA", "", 20, new Vector2(0.24f, 0.46f), new Vector2(0.76f, 0.51f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            _floatB = VillageUiKit.Label(_root, "FloatB", "", 18, new Vector2(0.24f, 0.41f), new Vector2(0.76f, 0.46f), TextAnchor.MiddleCenter, VillageUiKit.GreenBar);
        }

        private void OnQuestTap()
        {
            Click();
            QuestGuidanceManager.Instance?.TapCurrentObjective();
            Refresh();
        }

        private void OnBuilderTap()
        {
            OpenConstructionQueue();
        }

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
