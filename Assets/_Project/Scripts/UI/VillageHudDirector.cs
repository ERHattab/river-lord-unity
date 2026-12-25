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
    /// Portrait-first village HUD. Every badge, tab, and bubble opens a real screen or action.
    /// </summary>
    public sealed class VillageHudDirector : MonoBehaviour
    {
        public static VillageHudDirector Instance { get; private set; }

        private Canvas _canvas;
        private Transform _root;
        private bool _built;
        private float _refresh;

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
        private Text _raidTimer;
        private Image _raidPortrait;
        private GameObject _questRoot;
        private Text _questText;
        private GameObject _questCheck;
        private Text _questBadge;
        private Text _heroBadge;
        private GameObject _heroDot;
        private Text _buildBadge;
        private Text _mailBadge;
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
            if (_built) return;
            _built = true;

            var safe = canvas.transform.Find("SafeArea");
            _root = safe != null ? safe : canvas.transform;
            HideLegacyChrome();
            BuildTopBar();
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
            _refresh += Time.unscaledDeltaTime;
            if (_refresh >= 0.25f)
            {
                _refresh = 0f;
                Refresh();
            }

            if (_floatTimer > 0f)
            {
                _floatTimer -= Time.unscaledDeltaTime;
                float y = 0.42f + (1.6f - _floatTimer) * 0.04f;
                if (_floatA != null) VillageUiKit.Stretch(_floatA.rectTransform, new Vector2(0.28f, y), new Vector2(0.72f, y + 0.04f));
                if (_floatTimer <= 0f)
                {
                    if (_floatA != null) _floatA.text = "";
                    if (_floatB != null) _floatB.text = "";
                }
            }
        }

        public void Refresh()
        {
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
            if (raid && _raidTimer != null) _raidTimer.text = VillageRaidDirector.Instance.CountdownLabel;
            if (raid && _raidPortrait != null)
            {
                _raidPortrait.sprite = AssetOverrideRegistry.LoadPortrait(VillageRaidDirector.Instance.HeroId);
                _raidPortrait.color = _raidPortrait.sprite != null ? Color.white : VillageUiKit.Parchment;
            }

            var quests = QuestGuidanceManager.Instance;
            if (_questText != null) _questText.text = quests != null ? quests.TrackerLabelTr() : "Yol hazırlanıyor...";
            VillageUiKit.SetActive(_questCheck, quests != null && quests.IsReadyToClaim);
            if (_questBadge != null) _questBadge.text = (quests?.ClaimableCount ?? 0).ToString();

            VillageUiKit.SetActive(_heroDot, gm.Heroes != null && gm.Heroes.AnyHeroNeedsAttention());
            int builds = VillagePlotCatalog.AffordableCount(null);
            if (_buildBadge != null) _buildBadge.text = builds.ToString();
            if (_mailBadge != null) _mailBadge.text = (MailInboxManager.Instance?.UnreadCount ?? 0).ToString();
            if (_starBadge != null) _starBadge.text = (LordshipStarManager.Instance?.ClaimableCount ?? 0).ToString();

            var live = LiveOpsCampaignManager.Instance;
            VillageUiKit.SetActive(_firstRail, live == null || live.RightRailVisible("first"));
            VillageUiKit.SetActive(_valuableRail, live != null && live.RightRailVisible("valuable"));
            VillageUiKit.SetActive(_specialRail, live == null || live.RightRailVisible("special"));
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
                "QuestPill", "StorePill", "ResearchPill", "ReplayButton", "HeroCard"
            };
            for (int i = 0; i < names.Length; i++)
            {
                var found = FindDeep(_canvas.transform, names[i]);
                if (found != null) found.gameObject.SetActive(false);
            }
        }

        private void BuildTopBar()
        {
            var bar = VillageUiKit.Panel(_root, "PortraitTopBar", new Vector2(0.02f, 0.915f), new Vector2(0.98f, 0.995f), VillageUiKit.SlateDeep);

            var avatar = VillageUiKit.Button(bar.transform, "LordAvatar", "", new Vector2(0.01f, 0.28f), new Vector2(0.16f, 0.96f), OpenLordProfile, VillageUiKit.Wood);
            var portrait = VillageUiKit.Image(avatar.transform, "Portrait", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), Color.white);
            portrait.sprite = AssetOverrideRegistry.LoadPortrait("rowan") ?? AssetOverrideRegistry.LoadPortrait("lord");
            portrait.preserveAspect = true;
            portrait.color = portrait.sprite != null ? Color.white : VillageUiKit.Parchment;

            var energy = VillageUiKit.Button(bar.transform, "EnergyBar", "", new Vector2(0.01f, 0.04f), new Vector2(0.28f, 0.26f), OpenBagPotions, new Color(0.14f, 0.16f, 0.14f, 0.95f));
            _energyFill = VillageUiKit.Image(energy.transform, "Fill", new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.82f), VillageUiKit.GreenBar);
            _energyFill.type = Image.Type.Filled;
            _energyFill.fillMethod = Image.FillMethod.Horizontal;
            _energyText = VillageUiKit.Label(energy.transform, "EnergyTxt", "120", 13, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            var power = VillageUiKit.Button(bar.transform, "PowerBadge", "", new Vector2(0.17f, 0.34f), new Vector2(0.40f, 0.92f), OpenStars, VillageUiKit.Wood);
            _powerText = VillageUiKit.Label(power.transform, "PowerTxt", "0", 14, new Vector2(0.06f, 0.1f), new Vector2(0.94f, 0.9f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);

            ResourceChip(bar.transform, "FoodChip", "Tahıl", new Vector2(0.41f, 0.22f), new Vector2(0.58f, 0.88f), out _foodText, OpenBag);
            ResourceChip(bar.transform, "WoodChip", "Kereste", new Vector2(0.585f, 0.22f), new Vector2(0.755f, 0.88f), out _woodText, OpenBag);
            ResourceChip(bar.transform, "StoneChip", "Taş", new Vector2(0.76f, 0.22f), new Vector2(0.90f, 0.88f), out _stoneText, OpenBag);

            var gem = VillageUiKit.Button(_root, "GemStorePill", "", new Vector2(0.70f, 0.855f), new Vector2(0.98f, 0.912f), OpenStore, VillageUiKit.Gold);
            _gemText = VillageUiKit.Label(gem.transform, "GemTxt", "250", 16, new Vector2(0.08f, 0.1f), new Vector2(0.62f, 0.9f), TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);
            VillageUiKit.Label(gem.transform, "StoreLbl", "Mağaza", 13, new Vector2(0.58f, 0.1f), new Vector2(0.96f, 0.9f), TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);
            _gemNew = VillageUiKit.DotBadge(gem.transform, "Yeni", new Vector2(0.78f, 0.62f), new Vector2(0.98f, 0.98f));
            VillageUiKit.Label(_gemNew.transform, "YeniTxt", "YENİ", 10, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
        }

        private void ResourceChip(Transform parent, string name, string caption, Vector2 min, Vector2 max, out Text value, UnityEngine.Events.UnityAction tap)
        {
            var chip = VillageUiKit.Button(parent, name, "", min, max, tap, VillageUiKit.Slate);
            VillageUiKit.Label(chip.transform, "Cap", caption, 11, new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.96f), TextAnchor.MiddleCenter, VillageUiKit.Muted);
            value = VillageUiKit.Label(chip.transform, "Val", "0", 15, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.56f), TextAnchor.MiddleCenter);
        }

        private void BuildLeftRail()
        {
            var vip = VillageUiKit.Button(_root, "VipBadge", "", new Vector2(0.02f, 0.80f), new Vector2(0.18f, 0.85f), OpenVip, VillageUiKit.Gold);
            _vipText = VillageUiKit.Label(vip.transform, "VipTxt", "VIP 1", 14, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);
            _vipDot = VillageUiKit.DotBadge(vip.transform, "VipDot", new Vector2(0.78f, 0.62f), new Vector2(0.98f, 0.98f));

            var builder = VillageUiKit.Button(_root, "BuilderQueueBtn", "", new Vector2(0.02f, 0.735f), new Vector2(0.18f, 0.792f), OnBuilderTap, VillageUiKit.Wood);
            VillageUiKit.Label(builder.transform, "Ham", "🔨", 16, new Vector2(0.04f, 0.1f), new Vector2(0.38f, 0.9f), TextAnchor.MiddleCenter);
            _builderText = VillageUiKit.Label(builder.transform, "BQ", "0/1", 14, new Vector2(0.38f, 0.1f), new Vector2(0.96f, 0.9f), TextAnchor.MiddleCenter);
            _builderDot = VillageUiKit.DotBadge(builder.transform, "BDot", new Vector2(0.78f, 0.62f), new Vector2(0.98f, 0.98f));

            _raidRoot = VillageUiKit.Panel(_root, "RaidBanner", new Vector2(0.02f, 0.62f), new Vector2(0.28f, 0.725f), VillageUiKit.Danger);
            var raidBtn = _raidRoot.GetComponent<Button>() ?? _raidRoot.AddComponent<Button>();
            raidBtn.onClick.RemoveAllListeners();
            raidBtn.onClick.AddListener(() => { RiverLord.Feel.GameFeelManager.Instance?.Tap(); VillageRaidDirector.Instance?.HandleBannerTap(); });
            _raidPortrait = VillageUiKit.Image(_raidRoot.transform, "RaidFace", new Vector2(0.04f, 0.18f), new Vector2(0.32f, 0.88f), VillageUiKit.Parchment);
            _raidText = VillageUiKit.Label(_raidRoot.transform, "RaidTxt", "Yardım edin!", 13, new Vector2(0.34f, 0.48f), new Vector2(0.98f, 0.92f), TextAnchor.MiddleLeft, Color.white);
            _raidTimer = VillageUiKit.Label(_raidRoot.transform, "RaidTime", "00:00:45", 13, new Vector2(0.34f, 0.08f), new Vector2(0.98f, 0.48f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            _raidRoot.SetActive(false);
        }

        private void BuildRightRail()
        {
            _firstRail = RailButton("RailFirst", "İlk Yükleme", new Vector2(0.80f, 0.78f), new Vector2(0.98f, 0.848f), OpenFirstPurchase, out _firstTimer);
            _valuableRail = RailButton("RailValuable", "Değerli Etkinlik", new Vector2(0.80f, 0.705f), new Vector2(0.98f, 0.772f), OpenValuable, out _valuableTimer);
            _specialRail = RailButton("RailSpecial", "Özel Etkinlik", new Vector2(0.80f, 0.63f), new Vector2(0.98f, 0.697f), OpenPowerEvent, out _specialTimer);
            _pathRail = RailButton("RailPath", "Nehir Yolu", new Vector2(0.80f, 0.555f), new Vector2(0.98f, 0.622f), OpenNewcomerPath, out _pathTimer);
            _dailyRail = RailButton("RailDaily", "Günlük Giriş", new Vector2(0.80f, 0.480f), new Vector2(0.98f, 0.547f), OpenDailyLogin, out _);
            _dailyDot = VillageUiKit.DotBadge(_dailyRail.transform, "DailyDot", new Vector2(0.82f, 0.62f), new Vector2(0.98f, 0.96f));
        }

        private GameObject RailButton(string name, string title, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action, out Text timer)
        {
            var btn = VillageUiKit.Button(_root, name, "", min, max, action, VillageUiKit.Slate);
            VillageUiKit.Label(btn.transform, "T", title, 12, new Vector2(0.06f, 0.48f), new Vector2(0.94f, 0.94f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            timer = VillageUiKit.Label(btn.transform, "C", "", 11, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.48f), TextAnchor.MiddleCenter, VillageUiKit.Muted);
            return btn.gameObject;
        }

        private void BuildBottomLeft()
        {
            var build = VillageUiKit.Button(_root, "BuildHammerBtn", "", new Vector2(0.02f, 0.195f), new Vector2(0.16f, 0.265f), OpenBuildDrawer, VillageUiKit.Wood);
            BuildButtonRect = build.GetComponent<RectTransform>();
            VillageUiKit.Label(build.transform, "HamI", "🔨", 22, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            var badge = VillageUiKit.Panel(build.transform, "BuildCount", new Vector2(0.62f, 0.62f), new Vector2(0.98f, 0.98f), VillageUiKit.Danger);
            _buildBadge = VillageUiKit.Label(badge.transform, "N", "0", 12, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);

            _questRoot = VillageUiKit.Panel(_root, "AlwaysOnQuestStrip", new Vector2(0.02f, 0.125f), new Vector2(0.62f, 0.188f), new Color(0.42f, 0.34f, 0.22f, 0.94f));
            var qBtn = _questRoot.GetComponent<Button>() ?? _questRoot.AddComponent<Button>();
            qBtn.onClick.RemoveAllListeners();
            qBtn.onClick.AddListener(() => { RiverLord.Feel.GameFeelManager.Instance?.Tap(); OnQuestTap(); });
            VillageUiKit.Label(_questRoot.transform, "Quill", "✒", 18, new Vector2(0.02f, 0.1f), new Vector2(0.12f, 0.9f), TextAnchor.MiddleCenter);
            var qb = VillageUiKit.Panel(_questRoot.transform, "QBadge", new Vector2(0.10f, 0.58f), new Vector2(0.18f, 0.96f), VillageUiKit.Danger);
            _questBadge = VillageUiKit.Label(qb.transform, "Qn", "0", 11, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
            _questText = VillageUiKit.Label(_questRoot.transform, "QTxt", "", 13, new Vector2(0.20f, 0.08f), new Vector2(0.86f, 0.92f), TextAnchor.MiddleLeft, VillageUiKit.SlateDeep);
            _questCheck = VillageUiKit.Panel(_questRoot.transform, "QCheck", new Vector2(0.88f, 0.22f), new Vector2(0.98f, 0.78f), VillageUiKit.Green);
            VillageUiKit.Label(_questCheck.transform, "Ok", "✓", 16, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);

            var hero = VillageUiKit.Button(_root, "KahramanBtn", "", new Vector2(0.02f, 0.02f), new Vector2(0.28f, 0.118f), OpenHeroRoster, VillageUiKit.Wood);
            VillageUiKit.Label(hero.transform, "HLbl", "Kahraman", 18, new Vector2(0.08f, 0.1f), new Vector2(0.92f, 0.9f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            _heroDot = VillageUiKit.DotBadge(hero.transform, "HDot", new Vector2(0.86f, 0.68f), new Vector2(0.98f, 0.96f));
            _heroBadge = VillageUiKit.Label(_heroDot.transform, "Hn", "!", 12, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
        }

        private void BuildBottomRight()
        {
            var world = VillageUiKit.Button(_root, "WorldMapBtn", "Dünya", new Vector2(0.78f, 0.210f), new Vector2(0.98f, 0.272f), OpenWorldMap, VillageUiKit.Blue, 15);
            _worldBadgeRoot = VillageUiKit.Panel(world.transform, "Badge", new Vector2(0.78f, 0.58f), new Vector2(0.98f, 0.96f), VillageUiKit.Danger);
            _worldBadge = VillageUiKit.Label(_worldBadgeRoot.transform, "N", "!", 11, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
            _worldBadgeRoot.SetActive(false);
            StackBtn("StarsBtn", "Yıldızlar", new Vector2(0.78f, 0.145f), new Vector2(0.98f, 0.205f), OpenStars, out _starBadge);
            StackBtn("MailBtn", "Posta", new Vector2(0.78f, 0.082f), new Vector2(0.98f, 0.140f), OpenMail, out _mailBadge);
            StackBtn("BagBtn", "Çanta", new Vector2(0.78f, 0.02f), new Vector2(0.98f, 0.077f), OpenBag, out _);
        }

        private void StackBtn(string name, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action, out Text badge)
        {
            var btn = VillageUiKit.Button(_root, name, label, min, max, action, VillageUiKit.Slate, 15);
            var b = VillageUiKit.Panel(btn.transform, "Badge", new Vector2(0.78f, 0.58f), new Vector2(0.98f, 0.96f), VillageUiKit.Danger);
            badge = VillageUiKit.Label(b.transform, "N", "0", 11, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
        }

        private void BuildFloaters()
        {
            _floatA = VillageUiKit.Label(_root, "FloatA", "", 20, new Vector2(0.28f, 0.46f), new Vector2(0.72f, 0.50f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            _floatB = VillageUiKit.Label(_root, "FloatB", "", 18, new Vector2(0.28f, 0.42f), new Vector2(0.72f, 0.46f), TextAnchor.MiddleCenter, VillageUiKit.GreenBar);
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
            // VillageUiKit.Button already fires tap feel; keep a safe fallback for non-kit callers.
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
