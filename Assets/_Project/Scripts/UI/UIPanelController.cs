using System.Text;
using UnityEngine;
using UnityEngine.UI;
using RiverLord.Art;
using RiverLord.Buildings;
using RiverLord.Combat;
using RiverLord.Core;
using RiverLord.Cutscenes;
using RiverLord.Economy;
using RiverLord.Heroes;
using RiverLord.Monetization;
using RiverLord.Presentation;
using RiverLord.Progression;
using RiverLord.Research;
using RiverLord.Story;

namespace RiverLord.UI
{
    /// <summary>
    /// Royal-fantasy HUD controller: Resource bar, Builder Queue pill, Speed-Up Drawer,
    /// Building Upgrade Card (before -> after stat delta & timer badge), Hero Squad Power badge,
    /// and Toast banner.
    /// </summary>
    public sealed class UIPanelController : MonoBehaviour
    {
        [Header("Top Bar")]
        [SerializeField] private Text goldText;
        [SerializeField] private Text woodText;
        [SerializeField] private Text stoneText;
        [SerializeField] private Text diamondText;
        [SerializeField] private Text squadPowerText;

        [Header("Builder Queue Pill & Toast")]
        [SerializeField] private Text builderQueueText;
        [SerializeField] private Text toastText;

        [Header("Upgrade Card Panel")]
        [SerializeField] private GameObject upgradeCardRoot;
        [SerializeField] private Text upgradeTitleText;
        [SerializeField] private Text upgradeDeltaText;
        [SerializeField] private Text upgradeTimerBadgeText;

        [Header("Speed-Up Drawer")]
        [SerializeField] private GameObject speedUpDrawerRoot;
        [SerializeField] private Text speedUpSummaryText;

        [Header("Studio HUD Icons")]
        [SerializeField] private Image goldIcon;
        [SerializeField] private Image waterIcon;
        [SerializeField] private Image diamondIcon;
        [SerializeField] private Image powerIcon;
        [SerializeField] private Image forgeIcon;
        [SerializeField] private Image speedUpIcon;
        [SerializeField] private Image summonIcon;
        [SerializeField] private Image riverPassIcon;
        [SerializeField] private Image bannerIcon;
        [SerializeField] private Image bossPortrait;

        private string _selectedBuildingId = "well";
        private string _selectedHeroId = "lord";
        private float _toastClearTimer;
        private GameObject _heroCardRoot;
        private Text _heroCardText;
        private Image _heroPortrait;
        private Image _heroFrame;
        private Image _heroStarIcon;
        private Image _researchIcon;
        private Image _questIcon;
        private Image _settingsIcon;
        private GameObject _questPillRoot;
        private Text _questPillText;
        private GameObject _researchRoot;
        private Text _researchText;
        private bool _chromeReady;

        public void BindWidgets(
            Text gold, Text wood, Text stone, Text diamond, Text power,
            Text builderPill, Text toast,
            GameObject upgradeCard, Text upgTitle, Text upgDelta, Text upgTimer,
            GameObject speedDrawer, Text speedSummary)
        {
            goldText = gold;
            woodText = wood;
            stoneText = stone;
            diamondText = diamond;
            squadPowerText = power;
            builderQueueText = builderPill;
            toastText = toast;
            upgradeCardRoot = upgradeCard;
            upgradeTitleText = upgTitle;
            upgradeDeltaText = upgDelta;
            upgradeTimerBadgeText = upgTimer;
            speedUpDrawerRoot = speedDrawer;
            speedUpSummaryText = speedSummary;
        }

        public void BindHudIcons(
            Image gold, Image water, Image diamond, Image power,
            Image forge, Image speedUp, Image summon, Image riverPass,
            Image banner, Image boss)
        {
            goldIcon = gold;
            waterIcon = water;
            diamondIcon = diamond;
            powerIcon = power;
            forgeIcon = forge;
            speedUpIcon = speedUp;
            summonIcon = summon;
            riverPassIcon = riverPass;
            bannerIcon = banner;
            bossPortrait = boss;
            ApplyHudIcons();
        }

        private void Awake()
        {
            ApplyHudIcons();
        }

        private void ApplyHudIcons()
        {
            ApplyIcon(goldIcon, "gold");
            ApplyIcon(waterIcon, "water");
            ApplyIcon(diamondIcon, "diamond");
            ApplyIcon(powerIcon, "power");
            ApplyIcon(forgeIcon, "forge");
            ApplyIcon(speedUpIcon, "speedup");
            ApplyIcon(summonIcon, "summon");
            ApplyIcon(riverPassIcon, "river_pass");
            ApplyIcon(bannerIcon, "banner");
            ApplyIcon(bossPortrait, "boss");
        }

        private static void ApplyIcon(Image target, string iconId)
        {
            if (target == null) return;
            if (target.sprite == null)
            {
                target.sprite = AssetOverrideRegistry.LoadIcon(iconId)
                    ?? Resources.Load<Sprite>("RiverLordArt/" + (iconId == "boss" ? "boss" : "icon_" + iconId));
            }
            if (target.sprite != null)
            {
                target.color = Color.white;
                target.preserveAspect = true;
                target.raycastTarget = false;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnResourceChanged += HandleResourceChanged;
            GameEvents.OnTimerUpdated += HandleTimerChanged;
            GameEvents.OnTimerStarted += HandleTimerChanged;
            GameEvents.OnTimerCompleted += HandleTimerChanged;
            GameEvents.OnHeroUpdated += HandleHeroUpdated;
            GameEvents.OnToastRequested += HandleToast;
        }

        private void OnDisable()
        {
            GameEvents.OnResourceChanged -= HandleResourceChanged;
            GameEvents.OnTimerUpdated -= HandleTimerChanged;
            GameEvents.OnTimerStarted -= HandleTimerChanged;
            GameEvents.OnTimerCompleted -= HandleTimerChanged;
            GameEvents.OnHeroUpdated -= HandleHeroUpdated;
            GameEvents.OnToastRequested -= HandleToast;
        }

        private void Start()
        {
            RefreshAllHud();
            if (upgradeCardRoot != null) upgradeCardRoot.SetActive(false);
            if (speedUpDrawerRoot != null) speedUpDrawerRoot.SetActive(false);
            EnsureStudioChrome();
            WireHudButtons();
        }

        private void Update()
        {
            if (_toastClearTimer > 0f)
            {
                _toastClearTimer -= Time.unscaledDeltaTime;
                if (_toastClearTimer <= 0f && toastText != null)
                {
                    toastText.text = string.Empty;
                }
            }
        }

        public void RefreshAllHud()
        {
            if (GameManager.Instance == null) return;
            var res = GameManager.Instance.Resources;
            if (goldText != null) goldText.text = $"Altın: {ResourceManager.FormatCompact(res.Get(ResourceType.Gold))}";
            if (woodText != null) woodText.text = $"Odun: {ResourceManager.FormatCompact(res.Get(ResourceType.Wood))}";
            if (stoneText != null) stoneText.text = $"Taş: {ResourceManager.FormatCompact(res.Get(ResourceType.Stone))}";
            if (diamondText != null) diamondText.text = $"Elmas: {ResourceManager.FormatCompact(res.Get(ResourceType.Diamonds))}";
            if (squadPowerText != null) squadPowerText.text = $"Güç: {GameManager.Instance.Heroes.GetTotalSquadPower():N0}";
            GameManager.Instance.Features?.Recalculate();
            RefreshFeatureVisibility();
            RefreshQuestPill();
            QuestGuidanceManager.Instance?.Refresh();
            SagaDirector.Instance?.EvaluateStoryTriggers();

            RefreshBuilderQueuePill();
            if (upgradeCardRoot != null && upgradeCardRoot.activeSelf)
            {
                OpenBuildingUpgradeCard(_selectedBuildingId);
            }
        }

        public void OpenBuildingUpgradeCard(string buildingId)
        {
            _selectedBuildingId = buildingId;
            var def = GameManager.Instance.Buildings.GetDefinition(buildingId);
            if (def == null) return;

            int curLvl = GameManager.Instance.Buildings.GetLevel(buildingId);
            int nextLvl = Mathf.Min(curLvl + 1, BuildingDataSO.MaxLevel);
            float curProd = def.GetProductionPerMin(curLvl, 1);
            float nextProd = def.GetProductionPerMin(nextLvl, 1);
            var cost = def.GetUpgradeCost(nextLvl);
            double dur = TimerManager.CalculateUpgradeDurationSeconds(nextLvl, GameManager.Instance.Research.GetBuildSpeedMultiplier());

            if (upgradeCardRoot != null) upgradeCardRoot.SetActive(true);
            if (upgradeTitleText != null) upgradeTitleText.text = $"{def.displayNameTr}  (Sv.{curLvl} → Sv.{nextLvl})";
            if (upgradeDeltaText != null)
            {
                upgradeDeltaText.text = $"Üretim: {curProd:0.#}/dk → {nextProd:0.#}/dk\nMaliyet: {cost.Gold} Altın, {cost.Wood} Odun, {cost.Stone} Taş";
            }
            if (upgradeTimerBadgeText != null)
            {
                upgradeTimerBadgeText.text = $"Süre: {TimerManager.FormatCountdown(dur)}";
            }
        }

        public void OnClickUpgradeSelectedBuilding()
        {
            if (GameManager.Instance.Buildings.TryStartUpgrade(_selectedBuildingId, out string reason))
            {
                GameEvents.RaiseToast("İnşaat başladı!");
                RefreshAllHud();
            }
            else if (!string.IsNullOrEmpty(reason))
            {
                GameEvents.RaiseToast(reason);
            }
        }

        public void OnClickQuickExpedition()
        {
            int nextStage = GameManager.Instance.Expeditions.HighestClearedStage + 1;
            GameManager.Instance.Expeditions.RunExpeditionOrEncounter(nextStage);
            RefreshAllHud();
        }

        public void PulseSelection()
        {
            GameManager.Instance?.Audio?.PlaySfx("click");
        }

        public void OpenHeroCard(string heroId)
        {
            _selectedHeroId = string.IsNullOrEmpty(heroId) ? "rowan" : heroId;
            if (VillageHudDirector.Instance != null)
            {
                VillageHudDirector.Instance.OpenHeroDetail(_selectedHeroId);
                return;
            }
            EnsureStudioChrome();
            if (_heroCardRoot != null) _heroCardRoot.SetActive(true);
            RefreshHeroCard();
        }

        public void EnsureStudioChrome()
        {
            if (_chromeReady) return;
            _chromeReady = true;

            var canvas = GetComponent<Canvas>() ?? GetComponentInParent<Canvas>();
            if (canvas == null) return;

            if (upgradeCardRoot != null)
            {
                EnsureCardButton(upgradeCardRoot.transform, "UpgradeConfirm", "Yükselt", new Vector2(0.08f, 0.04f), new Vector2(0.48f, 0.18f), OnClickUpgradeSelectedBuilding);
                EnsureCardButton(upgradeCardRoot.transform, "UpgradeClose", "Kapat", new Vector2(0.52f, 0.04f), new Vector2(0.92f, 0.18f), () => upgradeCardRoot.SetActive(false));
            }

            _heroCardRoot = CreateChromePanel(canvas.transform, "HeroCard", new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.46f));
            _heroFrame = CreateHudImage(_heroCardRoot.transform, "HeroFrame", new Vector2(0.03f, 0.26f), new Vector2(0.28f, 0.94f));
            _heroPortrait = CreateHudImage(_heroCardRoot.transform, "HeroPortrait", new Vector2(0.06f, 0.32f), new Vector2(0.25f, 0.88f));
            _heroStarIcon = CreateHudImage(_heroCardRoot.transform, "HeroStarIcon", new Vector2(0.30f, 0.78f), new Vector2(0.38f, 0.94f));
            ApplyIcon(_heroStarIcon, "star");
            _heroCardText = CreateChromeLabel(_heroCardRoot.transform, "HeroBody", 16);
            var heroBodyRect = _heroCardText.GetComponent<RectTransform>();
            heroBodyRect.anchorMin = new Vector2(0.30f, 0.26f);
            heroBodyRect.anchorMax = new Vector2(0.96f, 0.94f);
            EnsureCardButton(_heroCardRoot.transform, "HeroLevel", "Seviye", new Vector2(0.06f, 0.06f), new Vector2(0.36f, 0.22f), OnClickLevelHero);
            EnsureCardButton(_heroCardRoot.transform, "HeroStar", "Yıldız", new Vector2(0.38f, 0.06f), new Vector2(0.64f, 0.22f), OnClickStarHero);
            EnsureCardButton(_heroCardRoot.transform, "HeroClose", "Kapat", new Vector2(0.66f, 0.06f), new Vector2(0.94f, 0.22f), () => _heroCardRoot.SetActive(false));
            _heroCardRoot.SetActive(false);

            _researchRoot = CreateChromePanel(canvas.transform, "ResearchCard", new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.50f));
            _researchIcon = CreateHudImage(_researchRoot.transform, "ResearchIcon", new Vector2(0.04f, 0.78f), new Vector2(0.14f, 0.96f));
            ApplyIcon(_researchIcon, "research");
            _researchText = CreateChromeLabel(_researchRoot.transform, "ResearchBody", 16);
            EnsureCardButton(_researchRoot.transform, "ResearchStart", "Araştır", new Vector2(0.08f, 0.06f), new Vector2(0.48f, 0.20f), OnClickStartResearch);
            EnsureCardButton(_researchRoot.transform, "ResearchClose", "Kapat", new Vector2(0.52f, 0.06f), new Vector2(0.92f, 0.20f), () => _researchRoot.SetActive(false));
            _researchRoot.SetActive(false);

            _questPillRoot = CreateChromePanel(canvas.transform, "QuestPill", new Vector2(0.60f, 0.84f), new Vector2(0.98f, 0.90f));
            _questIcon = CreateHudImage(_questPillRoot.transform, "QuestIcon", new Vector2(0.02f, 0.12f), new Vector2(0.16f, 0.88f));
            ApplyIcon(_questIcon, "quest");
            _questPillText = CreateChromeLabel(_questPillRoot.transform, "QuestText", 14);
            var questBtn = _questPillRoot.GetComponent<Button>() ?? _questPillRoot.AddComponent<Button>();
            questBtn.onClick.AddListener(OnClickQuestPill);

            var settings = CreateChromePanel(canvas.transform, "ReplayButton", new Vector2(0.78f, 0.90f), new Vector2(0.98f, 0.915f));
            _settingsIcon = CreateHudImage(settings.transform, "SettingsIcon", new Vector2(0.02f, 0.12f), new Vector2(0.22f, 0.88f));
            ApplyIcon(_settingsIcon, "settings");
            CreateChromeLabel(settings.transform, "ReplayLabel", 13).text = "Sinematik";
            var settingsBtn = settings.GetComponent<Button>() ?? settings.AddComponent<Button>();
            settingsBtn.onClick.AddListener(() => OpeningCinematicDirector.Instance?.ReplayOpening());

            var researchBtn = CreateChromePanel(canvas.transform, "ResearchPill", new Vector2(0.02f, 0.78f), new Vector2(0.28f, 0.83f));
            CreateChromeLabel(researchBtn.transform, "ResearchPillLabel", 14).text = "Araştırma";
            var rBtn = researchBtn.GetComponent<Button>() ?? researchBtn.AddComponent<Button>();
            rBtn.onClick.AddListener(OpenResearchCard);

            var storeBtn = CreateChromePanel(canvas.transform, "StorePill", new Vector2(0.70f, 0.78f), new Vector2(0.98f, 0.83f));
            CreateChromeLabel(storeBtn.transform, "StorePillLabel", 14).text = "Mağaza";
            var storeButton = storeBtn.GetComponent<Button>() ?? storeBtn.AddComponent<Button>();
            storeButton.onClick.AddListener(OnClickStore);

            EnsureSpeedUpButtons();
            RefreshFeatureVisibility();

            var tracker = canvas.GetComponent<QuestTrackerHud>() ?? canvas.gameObject.AddComponent<QuestTrackerHud>();
            tracker.EnsureBuilt(canvas.transform);
            var store = canvas.GetComponent<StorefrontPanel>() ?? canvas.gameObject.AddComponent<StorefrontPanel>();
            store.EnsureBuilt(canvas.transform);

            BindLooseIcon(_heroCardRoot.transform, "HelmetIcon", "helmet", new Vector2(0.30f, 0.26f), new Vector2(0.38f, 0.40f));
            BindLooseIcon(_heroCardRoot.transform, "BootsIcon", "boots", new Vector2(0.39f, 0.26f), new Vector2(0.47f, 0.40f));
            BindLooseIcon(_heroCardRoot.transform, "ChestIcon", "chest", new Vector2(0.48f, 0.26f), new Vector2(0.56f, 0.40f));
        }

        private static void BindLooseIcon(Transform parent, string name, string iconId, Vector2 min, Vector2 max)
        {
            if (parent == null) return;
            var image = CreateHudImage(parent, name, min, max);
            ApplyIcon(image, iconId);
        }

        private void WireHudButtons()
        {
            BindNamedButton("SpeedUpButton", ToggleSpeedUpDrawer);
            BindNamedButton("ForgeButton", OnClickForge);
            BindNamedButton("SummonButton", OnClickSummon);
            BindNamedButton("NehirYoluButton", OnClickPass);
            BindNamedButton("PowerButton", OnClickQuickExpedition);
            BindNamedButton("BuilderQueuePill", OnClickBuilderPill);
        }

        private void BindNamedButton(string objectName, UnityEngine.Events.UnityAction action)
        {
            var go = GameObject.Find(objectName);
            if (go == null) return;
            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.onClick.RemoveListener(action);
            btn.onClick.AddListener(action);
        }

        private void OnClickForge()
        {
            GameManager.Instance?.Audio?.PlaySfx("click");
            OpenHeroCard("bram");
            if (GameManager.Instance.Heroes.TryForgeGear(_selectedHeroId == "lord" ? "rowan" : _selectedHeroId, GearSlot.Weapon, out string reason))
            {
                GameEvents.RaiseToast("Silah dövüldü — metalik parıltı arttı!");
            }
            else GameEvents.RaiseToast(reason);
            RefreshAllHud();
        }

        private void OnClickStore()
        {
            GameManager.Instance?.Audio?.PlaySfx("click");
            var panel = GetComponent<StorefrontPanel>() ?? gameObject.AddComponent<StorefrontPanel>();
            panel.ToggleStore();
        }

        private void OnClickSummon()
        {
            GameManager.Instance?.Audio?.PlaySfx("click");
            var features = GameManager.Instance?.Features;
            if (features != null && !features.IsUnlocked(FeatureId.HeroRecruitment))
            {
                GameEvents.RaiseToast(features.LockedReasonTr(FeatureId.HeroRecruitment));
                Object.FindFirstObjectByType<OneTapGuideRouter>()?.RouteToTarget("well", "Kahraman Çağrısı");
                return;
            }
            string[] locked = { "bram", "sera", "alparslan", "elara" };
            for (int i = 0; i < locked.Length; i++)
            {
                var entry = GameManager.Instance.Heroes.GetEntry(locked[i]);
                if (entry != null && !entry.Unlocked)
                {
                    if (GameManager.Instance.Heroes.TryStarUpHero(locked[i], out string reason))
                    {
                        OpenHeroCard(locked[i]);
                        RefreshAllHud();
                        return;
                    }
                    GameEvents.RaiseToast(reason);
                    Object.FindFirstObjectByType<OneTapGuideRouter>()?.RouteToTarget("watchtower", "Kahraman Çağrısı");
                    return;
                }
            }
            GameEvents.RaiseToast("Tüm yoldaşlar saflarda. Yıldız yükseltmek için kahramana dokun.");
            OpenHeroCard("alparslan");
        }

        private void OnClickPass()
        {
            GameManager.Instance?.Audio?.PlaySfx("click");
            var features = GameManager.Instance?.Features;
            if (features != null && !features.IsUnlocked(FeatureId.RiverPass))
            {
                GameEvents.RaiseToast(features.LockedReasonTr(FeatureId.RiverPass));
                Object.FindFirstObjectByType<OneTapGuideRouter>()?.RouteToTarget("well", "Nehir Pass");
                return;
            }
            var panel = GetComponent<StorefrontPanel>() ?? gameObject.AddComponent<StorefrontPanel>();
            panel.TogglePass();
            RefreshAllHud();
        }

        private void OnClickBuilderPill()
        {
            GameManager.Instance?.Audio?.PlaySfx("click");
            var timers = GameManager.Instance.Timers;
            foreach (var t in timers.ActiveTimers)
            {
                if (t.QueueType != TimerQueueType.Builder) continue;
                if (timers.CanFreeFinish(t) && timers.TryFreeFinish(t.TimerId))
                {
                    GameEvents.RaiseToast("İnşaat ücretsiz tamamlandı!");
                    return;
                }
                OpenBuildingUpgradeCard(t.TargetId);
                GameEvents.RaiseToast("İnşaat sürüyor — hızlandırmak için Hızlandır'a dokun.");
                return;
            }
            OpenBuildingUpgradeCard(_selectedBuildingId);
        }

        private void OnClickQuestPill()
        {
            GameManager.Instance?.Audio?.PlaySfx("click");
            if (QuestGuidanceManager.Instance != null)
            {
                QuestGuidanceManager.Instance.TapCurrentObjective();
                RefreshAllHud();
                return;
            }
            GameEvents.RaiseToast("Görev yolu hazırlanıyor.");
        }

        private void OnClickLevelHero()
        {
            string id = _selectedHeroId == "lord" ? "rowan" : _selectedHeroId;
            if (GameManager.Instance.Heroes.TryLevelUpHero(id, out string reason))
            {
                GameEvents.RaiseToast("Kahraman güçlendi!");
                RefreshHeroCard();
                RefreshAllHud();
            }
            else GameEvents.RaiseToast(reason);
        }

        private void OnClickStarHero()
        {
            string id = _selectedHeroId == "lord" ? "rowan" : _selectedHeroId;
            if (GameManager.Instance.Heroes.TryStarUpHero(id, out string reason))
            {
                RefreshHeroCard();
                RefreshAllHud();
            }
            else GameEvents.RaiseToast(reason);
        }

        private void OnClickStartResearch()
        {
            var catalog = GameManager.Instance.Research.Catalog;
            for (int i = 0; i < catalog.Count; i++)
            {
                var tech = catalog[i];
                if (tech == null) continue;
                if (GameManager.Instance.Research.GetLevel(tech.techId) >= tech.maxLevel) continue;
                if (GameManager.Instance.Research.TryStartResearch(tech.techId, out string reason))
                {
                    GameEvents.RaiseToast($"{tech.displayNameTr} araştırması başladı.");
                    if (_researchRoot != null) _researchRoot.SetActive(false);
                    return;
                }
                GameEvents.RaiseToast(reason);
                return;
            }
            GameEvents.RaiseToast("Tüm araştırmalar tamamlandı.");
        }

        public void OpenResearchCard()
        {
            EnsureStudioChrome();
            var features = GameManager.Instance?.Features;
            if (features != null && !features.IsUnlocked(FeatureId.Research))
            {
                GameEvents.RaiseToast(features.LockedReasonTr(FeatureId.Research));
                Object.FindFirstObjectByType<OneTapGuideRouter>()?.RouteToTarget("well", "Araştırma");
                return;
            }
            if (_researchRoot == null) return;
            _researchRoot.SetActive(true);
            if (_researchText != null)
            {
                _researchText.text = "İmparatorluk Araştırması\nUygun ilk teknolojiyi başlatmak için Araştır'a dokun.\nErken seviyeler saniyeler içinde biter.";
            }
        }

        private void RefreshHeroCard()
        {
            if (_heroCardText == null || GameManager.Instance == null) return;
            string id = _selectedHeroId == "lord" ? "rowan" : _selectedHeroId;
            var def = GameManager.Instance.Heroes.GetDefinition(id);
            var entry = GameManager.Instance.Heroes.GetEntry(id);
            if (def == null || entry == null)
            {
                _heroCardText.text = "Bu yoldaş henüz köyde değil.";
                return;
            }
            _heroCardText.text = $"{def.displayNameTr} — {def.titleTr}\n{HeroRarityFrames.LabelTr(def.rarity)}  Sv.{entry.Level}  {entry.Stars}★  Güç {GameManager.Instance.Heroes.GetHeroPower(id)}\n{def.villageBonusLabelTr}";
            if (_heroPortrait != null)
            {
                _heroPortrait.sprite = def.cardArt ?? def.portrait ?? AssetOverrideRegistry.LoadPortrait(id);
                _heroPortrait.color = _heroPortrait.sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.12f);
                _heroPortrait.preserveAspect = true;
            }
            if (_heroFrame != null)
            {
                var frame = HeroRarityFrames.LoadFrame(def.rarity);
                _heroFrame.sprite = frame;
                _heroFrame.color = frame != null ? Color.white : HeroRarityFrames.FallbackPlate(def.rarity);
                _heroFrame.preserveAspect = true;
            }
        }

        private static Image CreateHudImage(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        private void RefreshQuestPill()
        {
            if (_questPillText == null) return;
            if (QuestGuidanceManager.Instance != null)
            {
                _questPillText.text = QuestGuidanceManager.Instance.Current != null
                    ? "Görev: " + QuestGuidanceManager.Instance.Current.titleTr
                    : "Yol açık";
                return;
            }
            if (GameManager.Instance?.WeeklyEvents == null) return;
            var weekly = GameManager.Instance.WeeklyEvents;
            var save = SaveManager.Instance?.Data;
            for (int i = 0; i < weekly.DailyQuests.Count; i++)
            {
                var q = weekly.DailyQuests[i];
                if (save != null && save.CompletedDailyQuestIds.Contains(q.QuestId)) continue;
                _questPillText.text = "Görev: " + q.TitleTr;
                return;
            }
            _questPillText.text = weekly.ActiveEventTitleTr;
        }

        private void RefreshFeatureVisibility()
        {
            var features = GameManager.Instance?.Features;
            SetHudActive("ResearchPill", features == null || features.IsUnlocked(FeatureId.Research));
            SetHudActive("SummonButton", features == null || features.IsUnlocked(FeatureId.HeroRecruitment));
            SetHudActive("NehirYoluButton", features == null || features.IsUnlocked(FeatureId.RiverPass));
            SetHudActive("ForgeButton", features == null || features.IsUnlocked(FeatureId.Forge) || (GameManager.Instance?.Buildings?.GetLevel("forge") ?? 0) >= 1);
            GetComponent<QuestTrackerHud>()?.Refresh();
        }

        private void SetHudActive(string objectName, bool active)
        {
            var canvas = GetComponent<Canvas>() ?? GetComponentInParent<Canvas>();
            Transform found = canvas != null ? FindDeep(canvas.transform, objectName) : null;
            if (found == null)
            {
                var go = GameObject.Find(objectName);
                if (go != null) go.SetActive(active);
                return;
            }
            found.gameObject.SetActive(active);
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private void EnsureSpeedUpButtons()
        {
            if (speedUpDrawerRoot == null) return;
            EnsureCardButton(speedUpDrawerRoot.transform, "UseMin1", "1 dk kullan", new Vector2(0.06f, 0.08f), new Vector2(0.36f, 0.28f), () => ApplySpeedUp(SpeedUpKind.Min1));
            EnsureCardButton(speedUpDrawerRoot.transform, "UseMin5", "5 dk kullan", new Vector2(0.38f, 0.08f), new Vector2(0.64f, 0.28f), () => ApplySpeedUp(SpeedUpKind.Min5));
            EnsureCardButton(speedUpDrawerRoot.transform, "CloseSpeed", "Kapat", new Vector2(0.66f, 0.08f), new Vector2(0.94f, 0.28f), () => speedUpDrawerRoot.SetActive(false));
        }

        private void ApplySpeedUp(SpeedUpKind kind)
        {
            var timers = GameManager.Instance?.Timers;
            if (timers == null) return;
            foreach (var t in timers.ActiveTimers)
            {
                if (timers.ApplySpeedUpCard(t.TimerId, kind))
                {
                    GameEvents.RaiseToast("Hızlandırma uygulandı.");
                    ToggleSpeedUpDrawer();
                    RefreshAllHud();
                    return;
                }
            }
            GameEvents.RaiseToast("Hızlandırılacak bir iş yok veya kartın kalmadı.");
        }

        private static GameObject CreateChromePanel(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.10f, 0.08f, 0.06f, 0.92f);
            return go;
        }

        private static Text CreateChromeLabel(Transform parent, string name, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.05f, 0.24f);
            rect.anchorMax = new Vector2(0.95f, 0.94f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var txt = go.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = size;
            txt.color = new Color(0.80f, 0.72f, 0.52f);
            txt.alignment = TextAnchor.UpperLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            return txt;
        }

        private static void EnsureCardButton(Transform parent, string name, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            if (existing == null) go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.42f, 0.28f, 0.10f, 0.95f);
            var btn = go.GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
            var textT = go.transform.Find("Label");
            Text txt;
            if (textT == null)
            {
                var tgo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                tgo.transform.SetParent(go.transform, false);
                var tr = tgo.GetComponent<RectTransform>();
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = Vector2.zero;
                tr.offsetMax = Vector2.zero;
                txt = tgo.GetComponent<Text>();
            }
            else txt = textT.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = 16;
            txt.color = new Color(0.80f, 0.72f, 0.52f);
            txt.text = label;
        }

        public void ToggleSpeedUpDrawer()
        {
            if (speedUpDrawerRoot == null) return;
            bool next = !speedUpDrawerRoot.activeSelf;
            speedUpDrawerRoot.SetActive(next);
            if (next && speedUpSummaryText != null)
            {
                var inv = GameManager.Instance.SpeedUps;
                var sb = new StringBuilder();
                sb.AppendLine("Hızlandırma Kartları:");
                sb.AppendLine($"1dk: x{inv.GetCount(SpeedUpKind.Min1)} | 5dk: x{inv.GetCount(SpeedUpKind.Min5)} | 15dk: x{inv.GetCount(SpeedUpKind.Min15)}");
                sb.Append($"1sa: x{inv.GetCount(SpeedUpKind.Hour1)} | 3sa: x{inv.GetCount(SpeedUpKind.Hour3)} | 8sa: x{inv.GetCount(SpeedUpKind.Hour8)}");
                speedUpSummaryText.text = sb.ToString();
            }
        }

        private void RefreshBuilderQueuePill()
        {
            if (builderQueueText == null || GameManager.Instance == null) return;
            var timers = GameManager.Instance.Timers;
            int active = timers.GetActiveCount(TimerQueueType.Builder);
            int max = timers.MaxBuilderQueues;

            if (active == 0)
            {
                builderQueueText.text = $"Usta: {active}/{max} (Boşta)";
                return;
            }

            foreach (var t in timers.ActiveTimers)
            {
                if (t.QueueType == TimerQueueType.Builder)
                {
                    string freeHint = timers.CanFreeFinish(t) ? " [ÜCRETSİZ BİTİR]" : "";
                    builderQueueText.text = $"Usta {active}/{max}: {t.TargetId} Sv.{t.TargetLevel} — {TimerManager.FormatCountdown(t.RemainingSeconds)}{freeHint}";
                    return;
                }
            }
        }

        private void HandleResourceChanged(ResourceType type, long oldVal, long newVal) => RefreshAllHud();
        private void HandleTimerChanged(ActiveTimer timer) => RefreshBuilderQueuePill();
        private void HandleHeroUpdated(string id, int lvl, int stars)
        {
            GameManager.Instance?.Features?.Recalculate();
            RefreshFeatureVisibility();
            RefreshAllHud();
        }

        private void HandleToast(string message)
        {
            if (toastText != null)
            {
                toastText.text = message;
                _toastClearTimer = 3.5f;
            }
        }
    }
}
