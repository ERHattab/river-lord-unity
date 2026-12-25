using System.Text;
using UnityEngine;
using UnityEngine.UI;
using RiverLord.Buildings;
using RiverLord.Core;
using RiverLord.Economy;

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
        private float _toastClearTimer;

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
            ApplyIcon(goldIcon, "RiverLordArt/icon_gold");
            ApplyIcon(waterIcon, "RiverLordArt/icon_water");
            ApplyIcon(diamondIcon, "RiverLordArt/icon_diamond");
            ApplyIcon(powerIcon, "RiverLordArt/icon_power");
            ApplyIcon(forgeIcon, "RiverLordArt/icon_forge");
            ApplyIcon(speedUpIcon, "RiverLordArt/icon_speedup");
            ApplyIcon(summonIcon, "RiverLordArt/icon_summon");
            ApplyIcon(riverPassIcon, "RiverLordArt/icon_river_pass");
            ApplyIcon(bannerIcon, "RiverLordArt/icon_banner");
            ApplyIcon(bossPortrait, "RiverLordArt/boss");
        }

        private static void ApplyIcon(Image target, string resourcePath)
        {
            if (target == null) return;
            if (target.sprite == null)
            {
                target.sprite = Resources.Load<Sprite>(resourcePath);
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
            if (squadPowerText != null) squadPowerText.text = $"Ordu Gücü: {GameManager.Instance.Heroes.GetTotalSquadPower():N0}";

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
            var result = GameManager.Instance.Expeditions.RunExpeditionSimulation(nextStage);
            string outcome = result.Victory ? "ZAFER!" : "GÜÇ YETERSİZ — Kahramanları geliştir!";
            GameEvents.RaiseToast($"Aşama {result.StageNumber} ({result.ValleyNameTr}): {outcome}");
            RefreshAllHud();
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
        private void HandleHeroUpdated(string id, int lvl, int stars) => RefreshAllHud();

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
