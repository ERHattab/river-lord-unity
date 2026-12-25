using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using RiverLord.Audio;
using RiverLord.Buildings;
using RiverLord.Combat;
using RiverLord.Core.AddressablesFlow;
using RiverLord.Cutscenes;
using RiverLord.Economy;
using RiverLord.Heroes;
using RiverLord.LiveOps;
using RiverLord.Monetization;
using RiverLord.Progression;
using RiverLord.Research;
using RiverLord.Story;
using RiverLord.Territory;
using RiverLord.Village;
using RiverLord.World;
using RiverLord.Feel;
using RiverLord.Retention;
using RiverLord.WorldMap;

namespace RiverLord.Core
{
    public enum GameFlowState
    {
        Boot,
        Village,
        Battle,
        Cutscene
    }

    /// <summary>
    /// Persistent singleton bootstrapper orchestrating Boot -> Village -> Battle without
    /// ever presenting a dead-end "New Chapter" wall.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene Names")]
        [SerializeField] private string bootSceneName = "Boot";
        [SerializeField] private string villageSceneName = "Village";
        [SerializeField] private string battleSceneName = "Battle";

        [Header("Core Managers")]
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private ResourceManager resourceManager;
        [SerializeField] private TimerManager timerManager;
        [SerializeField] private SpeedUpInventory speedUpInventory;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private ResearchManager researchManager;
        [SerializeField] private TerritoryExpansionManager territoryManager;
        [SerializeField] private HeroRosterManager heroRosterManager;
        [SerializeField] private ExpeditionManager expeditionManager;
        [SerializeField] private CutsceneDirector cutsceneDirector;
        [SerializeField] private NehirYoluPassManager passManager;
        [SerializeField] private WeeklyEventScheduler weeklyEventScheduler;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private FeatureUnlockManager featureUnlockManager;
        [SerializeField] private QuestGuidanceManager questGuidanceManager;
        [SerializeField] private SagaDirector sagaDirector;
        [SerializeField] private StoreManager storeManager;
        [SerializeField] private AddressablesDownloadManager addressablesDownloadManager;
        [SerializeField] private HospitalDirector hospitalDirector;
        [SerializeField] private LordVitalsManager lordVitalsManager;
        [SerializeField] private MailInboxManager mailInboxManager;
        [SerializeField] private BagInventoryManager bagInventoryManager;
        [SerializeField] private VipManager vipManager;
        [SerializeField] private LordshipStarManager lordshipStarManager;
        [SerializeField] private VillageRaidDirector villageRaidDirector;
        [SerializeField] private LiveOpsCampaignManager liveOpsCampaignManager;
        [SerializeField] private GameFeelManager gameFeelManager;
        [SerializeField] private GameSettingsManager gameSettingsManager;
        [SerializeField] private OfflineCatchUpManager offlineCatchUpManager;
        [SerializeField] private DailyLoginManager dailyLoginManager;
        [SerializeField] private WorldMapManager worldMapManager;
        [SerializeField] private LordshipDecreeManager lordshipDecreeManager;

        public GameFlowState CurrentState { get; private set; } = GameFlowState.Boot;

        public SaveManager Save => saveManager;
        public ResourceManager Resources => resourceManager;
        public TimerManager Timers => timerManager;
        public SpeedUpInventory SpeedUps => speedUpInventory;
        public BuildingManager Buildings => buildingManager;
        public ResearchManager Research => researchManager;
        public TerritoryExpansionManager Territory => territoryManager;
        public HeroRosterManager Heroes => heroRosterManager;
        public ExpeditionManager Expeditions => expeditionManager;
        public CutsceneDirector Cutscenes => cutsceneDirector;
        public NehirYoluPassManager Pass => passManager;
        public WeeklyEventScheduler WeeklyEvents => weeklyEventScheduler;
        public AudioManager Audio => audioManager;
        public FeatureUnlockManager Features => featureUnlockManager;
        public QuestGuidanceManager Quests => questGuidanceManager;
        public SagaDirector Saga => sagaDirector;
        public StoreManager Store => storeManager;
        public AddressablesDownloadManager Addressables => addressablesDownloadManager;
        public HospitalDirector Hospital => hospitalDirector;
        public LordVitalsManager Vitals => lordVitalsManager;
        public MailInboxManager Mail => mailInboxManager;
        public BagInventoryManager Bag => bagInventoryManager;
        public VipManager Vip => vipManager;
        public LordshipStarManager Stars => lordshipStarManager;
        public VillageRaidDirector Raids => villageRaidDirector;
        public LiveOpsCampaignManager LiveOps => liveOpsCampaignManager;
        public GameFeelManager Feel => gameFeelManager;
        public GameSettingsManager Settings => gameSettingsManager;
        public OfflineCatchUpManager OfflineCatchUp => offlineCatchUpManager;
        public DailyLoginManager DailyLogin => dailyLoginManager;
        public WorldMapManager WorldMap => worldMapManager;
        public LordshipDecreeManager Decrees => lordshipDecreeManager;

        public int LordshipDay
        {
            get
            {
                long start = saveManager?.Data?.FirstSessionUtcTicks ?? 0;
                if (start <= 0) return 1;
                double days = UtcClock.SecondsSince(start) / 86400.0;
                return Math.Max(1, (int)Math.Floor(days) + 1);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            AutoWireManagers();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == villageSceneName)
            {
                CurrentState = GameFlowState.Village;
                VillageRuntimeBootstrap.Ensure();
            }
        }

        private void Start()
        {
            InitializeSession();
        }

        private void AutoWireManagers()
        {
            saveManager ??= GetComponentInChildren<SaveManager>() ?? gameObject.AddComponent<SaveManager>();
            resourceManager ??= GetComponentInChildren<ResourceManager>() ?? gameObject.AddComponent<ResourceManager>();
            speedUpInventory ??= GetComponentInChildren<SpeedUpInventory>() ?? gameObject.AddComponent<SpeedUpInventory>();
            timerManager ??= GetComponentInChildren<TimerManager>() ?? gameObject.AddComponent<TimerManager>();
            buildingManager ??= GetComponentInChildren<BuildingManager>() ?? gameObject.AddComponent<BuildingManager>();
            researchManager ??= GetComponentInChildren<ResearchManager>() ?? gameObject.AddComponent<ResearchManager>();
            territoryManager ??= GetComponentInChildren<TerritoryExpansionManager>() ?? gameObject.AddComponent<TerritoryExpansionManager>();
            heroRosterManager ??= GetComponentInChildren<HeroRosterManager>() ?? gameObject.AddComponent<HeroRosterManager>();
            expeditionManager ??= GetComponentInChildren<ExpeditionManager>() ?? gameObject.AddComponent<ExpeditionManager>();
            cutsceneDirector ??= GetComponentInChildren<CutsceneDirector>() ?? gameObject.AddComponent<CutsceneDirector>();
            passManager ??= GetComponentInChildren<NehirYoluPassManager>() ?? gameObject.AddComponent<NehirYoluPassManager>();
            weeklyEventScheduler ??= GetComponentInChildren<WeeklyEventScheduler>() ?? gameObject.AddComponent<WeeklyEventScheduler>();
            audioManager ??= GetComponentInChildren<AudioManager>() ?? gameObject.AddComponent<AudioManager>();
            featureUnlockManager ??= GetComponentInChildren<FeatureUnlockManager>() ?? gameObject.AddComponent<FeatureUnlockManager>();
            questGuidanceManager ??= GetComponentInChildren<QuestGuidanceManager>() ?? gameObject.AddComponent<QuestGuidanceManager>();
            sagaDirector ??= GetComponentInChildren<SagaDirector>() ?? gameObject.AddComponent<SagaDirector>();
            storeManager ??= GetComponentInChildren<StoreManager>() ?? gameObject.AddComponent<StoreManager>();
            addressablesDownloadManager ??= GetComponentInChildren<AddressablesDownloadManager>() ?? gameObject.AddComponent<AddressablesDownloadManager>();
            hospitalDirector ??= GetComponentInChildren<HospitalDirector>() ?? gameObject.AddComponent<HospitalDirector>();
            lordVitalsManager ??= GetComponentInChildren<LordVitalsManager>() ?? gameObject.AddComponent<LordVitalsManager>();
            mailInboxManager ??= GetComponentInChildren<MailInboxManager>() ?? gameObject.AddComponent<MailInboxManager>();
            bagInventoryManager ??= GetComponentInChildren<BagInventoryManager>() ?? gameObject.AddComponent<BagInventoryManager>();
            vipManager ??= GetComponentInChildren<VipManager>() ?? gameObject.AddComponent<VipManager>();
            lordshipStarManager ??= GetComponentInChildren<LordshipStarManager>() ?? gameObject.AddComponent<LordshipStarManager>();
            villageRaidDirector ??= GetComponentInChildren<VillageRaidDirector>() ?? gameObject.AddComponent<VillageRaidDirector>();
            liveOpsCampaignManager ??= GetComponentInChildren<LiveOpsCampaignManager>() ?? gameObject.AddComponent<LiveOpsCampaignManager>();
            gameFeelManager ??= GetComponentInChildren<GameFeelManager>() ?? gameObject.AddComponent<GameFeelManager>();
            gameSettingsManager ??= GetComponentInChildren<GameSettingsManager>() ?? gameObject.AddComponent<GameSettingsManager>();
            offlineCatchUpManager ??= GetComponentInChildren<OfflineCatchUpManager>() ?? gameObject.AddComponent<OfflineCatchUpManager>();
            dailyLoginManager ??= GetComponentInChildren<DailyLoginManager>() ?? gameObject.AddComponent<DailyLoginManager>();
            worldMapManager ??= GetComponentInChildren<WorldMapManager>() ?? gameObject.AddComponent<WorldMapManager>();
            lordshipDecreeManager ??= GetComponentInChildren<LordshipDecreeManager>() ?? gameObject.AddComponent<LordshipDecreeManager>();
        }

        public void InitializeSession()
        {
            if (saveManager == null) return;

            resourceManager.SyncFromSave(saveManager.Data);
            speedUpInventory.SyncFromSave(saveManager.Data);
            RiverLord.Buildings.VillagePlotCatalog.EnsureRuntimeDefinitions(buildingManager);
            buildingManager.InitializeFromSave(saveManager.Data);
            researchManager.InitializeFromSave(saveManager.Data);
            heroRosterManager.InitializeFromSave(saveManager.Data);
            territoryManager.ApplyStage(saveManager.Data.TerritoryStage, instant: true);
            passManager.InitializeFromSave(saveManager.Data);
            weeklyEventScheduler.RefreshSchedule(saveManager.Data);
            featureUnlockManager.InitializeFromSave(saveManager.Data);
            hospitalDirector.InitializeFromSave(saveManager.Data);
            storeManager.InitializeFromSave(saveManager.Data);
            questGuidanceManager.InitializeFromSave(saveManager.Data);
            lordVitalsManager.InitializeFromSave(saveManager.Data);
            vipManager.InitializeFromSave(saveManager.Data);
            mailInboxManager.InitializeFromSave(saveManager.Data);
            bagInventoryManager.InitializeFromSave(saveManager.Data);
            lordshipStarManager.InitializeFromSave(saveManager.Data);
            villageRaidDirector.InitializeFromSave(saveManager.Data);
            liveOpsCampaignManager.InitializeFromSave(saveManager.Data);
            gameSettingsManager?.InitializeFromSave(saveManager.Data);
            lordshipDecreeManager?.InitializeFromSave(saveManager.Data);
            dailyLoginManager?.InitializeFromSave(saveManager.Data);
            offlineCatchUpManager?.InitializeFromSave(saveManager.Data);
            offlineCatchUpManager?.SnapshotTimersBeforeProcess();
            timerManager.InitializeFromSave(saveManager.Data);
            worldMapManager?.InitializeFromSave(saveManager.Data);
            offlineCatchUpManager?.PrepareOnReturn();
            resourceManager.SyncFromSave(saveManager.Data);

            if (SceneManager.GetActiveScene().name == villageSceneName)
            {
                CurrentState = GameFlowState.Village;
                audioManager?.PlayVillageMusic();
                VillageRuntimeBootstrap.Ensure();
            }
        }

        public void EnterVillage()
        {
            CurrentState = GameFlowState.Village;
            if (SceneManager.GetActiveScene().name != villageSceneName && Application.CanStreamedLevelBeLoaded(villageSceneName))
            {
                SceneManager.LoadScene(villageSceneName);
            }
            audioManager?.PlayVillageMusic();
            if (SceneManager.GetActiveScene().name == villageSceneName)
            {
                VillageRuntimeBootstrap.Ensure();
            }
        }

        public void EnterBattle(int stageNumber)
        {
            CurrentState = GameFlowState.Battle;
            audioManager?.PlayBattleMusic();
            if (Application.CanStreamedLevelBeLoaded(battleSceneName))
            {
                SceneManager.LoadScene(battleSceneName);
            }
            else
            {
                // Seamless in-scene expedition fallback when Battle scene is not separately loaded
                expeditionManager.RunExpeditionSimulation(stageNumber);
                CurrentState = GameFlowState.Village;
                audioManager?.PlayVillageMusic();
            }
        }

        public void SetCutsceneState(bool active)
        {
            CurrentState = active ? GameFlowState.Cutscene : GameFlowState.Village;
        }
    }
}
