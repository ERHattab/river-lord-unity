#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RiverLord.Art;
using RiverLord.Audio;
using RiverLord.Buildings;
using RiverLord.Core;
using RiverLord.Cutscenes;
using RiverLord.Economy;
using RiverLord.Heroes;
using RiverLord.Research;
using RiverLord.Territory;
using RiverLord.UI;
using RiverLord.World;
using UnityEngine.InputSystem.UI;

namespace RiverLord.EditorTools
{
    /// <summary>
    /// One-click Unity 6 Editor Bootstrapper:
    /// River Lord -> Setup Project (One-Click)
    /// Generates all ScriptableObjects (5 Buildings, 6 Heroes, 9 Research Techs, 4 Cutscenes),
    /// wires real portraits & audio clips, creates playable Boot and Village scenes,
    /// and configures Build Settings automatically.
    /// </summary>
    public static class RiverLordProjectSetup
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string ScenesRoot = "Assets/_Project/Scenes";
        private const string ArtHeroesRoot = "Assets/_Project/Art/Portraits/Heroes";
        private const string ArtPortraitsRoot = "Assets/_Project/Art/Portraits/NPCs";
        private const string AudioRoot = "Assets/_Project/Audio";
        private const string StudioArtRoot = "Assets/RiverLordArt";
        private const string TeammateArtRoot = "Assets/_Project/Art";
        private const string KeyArtPath = "Assets/_Project/Art/UI/Splash/keyart_splash_9x16.jpg";
        private const string HudIconRoot = "Assets/_Project/Art/UI/Icons";
        private const string BossPortraitPath = "Assets/_Project/Art/Portraits/boss_kaynak_bekcisi.jpg";
        private const string AppIconPath = "Assets/_Project/Art/Store/app_icon_1024.png";
        private const string RuntimeArtRoot = "Assets/_Project/Resources/RiverLordArt";

        [MenuItem("River Lord/Setup Project (One-Click)", priority = 0)]
        public static void RunOneClickSetup()
        {
            EnsureFolder(DataRoot);
            EnsureFolder($"{DataRoot}/Buildings");
            EnsureFolder($"{DataRoot}/Heroes");
            EnsureFolder($"{DataRoot}/Research");
            EnsureFolder($"{DataRoot}/Cutscenes");
            EnsureFolder($"{DataRoot}/Progression");
            EnsureFolder("Assets/_Project/Resources/RiverLord");
            EnsureFolder(ScenesRoot);
            CreateYearEconomyAsset();
            WriteStoreCatalogDocs();

            // Import settings only — never rewrite teammate art bytes under Assets/_Project/Art/.
            ImportSpritesAs2D(TeammateArtRoot + "/Portraits");
            ImportSpritesAs2D(TeammateArtRoot + "/Portraits/Heroes");
            ImportSpritesAs2D(TeammateArtRoot + "/Portraits/NPCs");
            ImportSpritesAs2D(TeammateArtRoot + "/UI/Icons");
            ImportSpritesAs2D(TeammateArtRoot + "/UI/Frames");
            ImportSpritesAs2D(TeammateArtRoot + "/UI/Splash");
            ImportSpritesAs2D(TeammateArtRoot + "/Store");
            ImportSpritesAs2D(StudioArtRoot + "/Portraits");
            ImportSpritesAs2D(StudioArtRoot + "/Portraits/Heroes");
            ImportSpritesAs2D(StudioArtRoot + "/Portraits/NPCs");
            ImportSpritesAs2D(StudioArtRoot + "/UI/Icons");
            ImportSpritesAs2D(StudioArtRoot + "/UI/Splash");
            ImportSpritesAs2D(StudioArtRoot + "/Store");
            ImportSpritesAs2D(RuntimeArtRoot);
            MirrorStudioUiKitToResources();
            ConfigureWorldTextures(TeammateArtRoot + "/Textures");
            ConfigureWorldTextures(StudioArtRoot + "/Textures");
            ApplyDefaultAppIcon();
            ApplyAndroidPlayerSettings();
            EnsureUrpPipelineAsset();
            ApplyLowRamMobileQuality();
            EnsureAlwaysIncludedShaders();
            EnsureFallbackShaderMaterials();
            EnsureWaterAssets();
            PopulateArtCatalog();

            var buildings = CreateBuildingAssets();
            var heroes = CreateHeroAssets();
            var techs = CreateResearchAssets();
            var cutscenes = CreateCutsceneAssets();
            RepairBrokenSpriteGuids();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string bootPath = BuildBootScene();
            string villagePath = BuildVillageScene(buildings, heroes, techs, cutscenes);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(bootPath, true),
                new EditorBuildSettingsScene(villagePath, true),
            };

            EditorSceneManager.OpenScene(villagePath, OpenSceneMode.Single);
            Debug.Log("[River Lord] One-Click Setup complete! Buildings, heroes, research, cutscenes, water shader, art catalog, Boot & Village scenes are ready. Press Play!");
            EditorUtility.DisplayDialog(
                "River Lord — Kurulum Tamamlandı",
                "Beylik binaları, kahramanlar, araştırma, su shader'ı, sanat kataloğu ve oynanabilir Boot + Village sahneleri hazır.\n\nPlay tuşuna bas: açılış sinematiği canlı vadide başlar.",
                "Harika!");
        }

        private static void CreateYearEconomyAsset()
        {
            const string path = "Assets/_Project/Resources/RiverLord/YearEconomyConfig.asset";
            var so = LoadOrCreate<RiverLord.Progression.YearEconomyConfig>(path);
            EditorUtility.SetDirty(so);
        }

        private static void WriteStoreCatalogDocs()
        {
            // Canonical catalog lives at repo root for Play Console import; Setup keeps a copy in Streaming-less docs.
        }

        private static List<BuildingDataSO> CreateBuildingAssets()
        {
            var defs = new (string id, string name, string desc, ResourceType res, float prod, long g, long w, long s, int stage)[]
            {
                ("well", "Beylik Konağı / Ocak", "Nehir Beyliği'nin kalbi. Seviye yükseldikçe vadi genişler ve ocak güçlenir.", ResourceType.Gold, 16f, 35, 15, 0, 0),
                ("camp", "Nehir Balıkhanesi & İskele", "İskeleden erzak ve balık geliri sağlar; rıhtım hayatı köyü besler.", ResourceType.Food, 18f, 45, 25, 5, 0),
                ("mill", "Kereste Atölyesi", "Su çarklı atölye kereste üretir ve köy yapılarını ayakta tutar.", ResourceType.Wood, 15f, 65, 35, 15, 1),
                ("levee", "Taş Ocağı", "Bram'ın ocağı taş çıkarır; setler ve surlar bu taşla yükselir.", ResourceType.Stone, 14f, 90, 50, 30, 2),
                ("watchtower", "Gözetleme Kulesi", "Sera'nın kulesi vadi ticaretini ve savunmasını büyütür.", ResourceType.Gold, 28f, 130, 70, 45, 3),
                ("forge", "Demirci Ocağı", "Kılıç, kalkan ve mızrak döver; kahraman teçhizatının kalbidir.", ResourceType.Gold, 12f, 80, 40, 25, 1),
            };

            var list = new List<BuildingDataSO>();
            foreach (var d in defs)
            {
                string path = $"{DataRoot}/Buildings/Building_{d.id}.asset";
                var so = LoadOrCreate<BuildingDataSO>(path);
                so.buildingId = d.id;
                so.displayNameTr = d.name;
                so.descriptionTr = d.desc;
                so.producedResource = d.res;
                so.baseProductionPerMin = d.prod;
                so.baseGoldCost = d.g;
                so.baseWoodCost = d.w;
                so.baseStoneCost = d.s;
                so.requiredTerritoryStage = d.stage;
                so.icon = LoadBuildingIcon(d.id) ?? so.icon;
                EditorUtility.SetDirty(so);
                list.Add(so);
            }
            return list;
        }

        private static List<HeroDataSO> CreateHeroAssets()
        {
            var defs = new (string id, string name, string title, HeroRarity rarity, HeroRole role, bool free, int pwr, string bonus, Color aura)[]
            {
                ("rowan", "Rowan", "Kayıkçı", HeroRarity.R, HeroRole.Vanguard, true, 26, "Balık & Kıyı Üretimi +%15", new Color(0.32f, 0.42f, 0.46f)),
                ("lina", "Lina", "Pınar Ustası", HeroRarity.R, HeroRole.Healer, true, 25, "Temiz Su & Ocak Verimi +%20", new Color(0.34f, 0.46f, 0.38f)),
                ("bram", "Bram", "Set Ustası", HeroRarity.SR, HeroRole.Guardian, false, 38, "Taş Bendi & Savunma +%22", new Color(0.42f, 0.36f, 0.40f)),
                ("sera", "Sera", "Kıyı Okçusu", HeroRarity.SR, HeroRole.Ranger, false, 40, "Sefer Ganimeti +%18", new Color(0.46f, 0.32f, 0.30f)),
                ("alparslan", "Lord", "Nehir Komutanı", HeroRarity.SSR, HeroRole.Commander, false, 58, "Tüm Ordu Saldırısı +%28", new Color(0.62f, 0.50f, 0.26f)),
                ("elara", "Elara", "Pınar Kâhini", HeroRarity.SSR, HeroRole.Arcanist, false, 56, "Araştırma & İnşa Hızı +%25", new Color(0.58f, 0.50f, 0.32f)),
            };

            var list = new List<HeroDataSO>();
            foreach (var d in defs)
            {
                string path = $"{DataRoot}/Heroes/Hero_{d.id}.asset";
                var so = LoadOrCreate<HeroDataSO>(path);
                so.heroId = d.id;
                so.displayNameTr = d.name;
                so.titleTr = d.title;
                so.rarity = d.rarity;
                so.role = d.role;
                so.unlockedByDefault = d.free;
                so.basePower = d.pwr;
                so.villageBonusLabelTr = d.bonus;
                so.baseVillageBonusPct = BonusPctFromLabel(d.bonus);
                so.rarityAuraColor = d.aura;
                so.cardArt = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtHeroesRoot}/{d.id}.jpg");
                so.portrait = LoadSprite($"{ArtPortraitsRoot}/{d.id}.jpg")
                    ?? LoadSprite($"{ArtHeroesRoot}/{d.id}.jpg")
                    ?? so.cardArt;
                so.cardArt = LoadSprite($"{ArtHeroesRoot}/{d.id}.jpg") ?? so.cardArt;
                EditorUtility.SetDirty(so);
                list.Add(so);
            }
            return list;
        }

        private static List<TechNodeSO> CreateResearchAssets()
        {
            var defs = new (string id, string name, string desc, ResearchBranch branch, TechModifierType mod, int maxLvl, float bonus, string prereq)[]
            {
                ("eco_waterwheel", "Su Çarkı Dişlileri", "Tüm köy binalarının dakikalık üretimini artırır.", ResearchBranch.Economy, TechModifierType.ProductionPct, 15, 0.06f, ""),
                ("eco_caravan", "Nehir Kervanı Rotaları", "Sefer ve ticaret ganimetlerini büyütür.", ResearchBranch.Economy, TechModifierType.MarchLootPct, 15, 0.05f, "eco_waterwheel"),
                ("eco_treasury", "İmparatorluk Hazinesi", "Altın ve taş üretimini katlar.", ResearchBranch.Economy, TechModifierType.ProductionPct, 20, 0.07f, "eco_caravan"),

                ("cmb_steel", "Baraj Çeliği", "Tüm kahramanların savaş saldırı gücünü artırır.", ResearchBranch.Combat, TechModifierType.HeroAttackPct, 15, 0.06f, ""),
                ("cmb_shields", "Kalkan Duvarı", "Kahramanların dayanıklılığını yükseltir.", ResearchBranch.Combat, TechModifierType.HeroHpPct, 15, 0.06f, "cmb_steel"),
                ("cmb_tactics", "Nehir Beyi Taktikleri", "Dev Boss savaşlarında tüm ekip hasarını artırır.", ResearchBranch.Combat, TechModifierType.HeroAttackPct, 20, 0.08f, "cmb_shields"),

                ("bld_masonry", "Usta Taşçılık", "Bina inşaat ve yükseltme sürelerini kısaltır.", ResearchBranch.BuildAndScience, TechModifierType.BuildSpeedPct, 15, 0.05f, ""),
                ("bld_scribes", "Vadi Kâtipleri", "İmparatorluk araştırma sürelerini hızlandırır.", ResearchBranch.BuildAndScience, TechModifierType.ResearchSpeedPct, 15, 0.05f, "bld_masonry"),
                ("bld_grand_arch", "Büyük Mimari", "Yüksek seviyeli 24-48 saatlik inşaatları ciddi oranda kısaltır.", ResearchBranch.BuildAndScience, TechModifierType.BuildSpeedPct, 20, 0.07f, "bld_scribes"),
            };

            var list = new List<TechNodeSO>();
            foreach (var d in defs)
            {
                string path = $"{DataRoot}/Research/Tech_{d.id}.asset";
                var so = LoadOrCreate<TechNodeSO>(path);
                so.techId = d.id;
                so.displayNameTr = d.name;
                so.descriptionTr = d.desc;
                so.branch = d.branch;
                so.modifierType = d.mod;
                so.maxLevel = d.maxLvl;
                so.bonusPerLevel = d.bonus;
                so.prerequisiteTechId = d.prereq;
                EditorUtility.SetDirty(so);
                list.Add(so);
            }
            return list;
        }

        private static List<CutsceneSequenceSO> CreateCutsceneAssets()
        {
            var list = new List<CutsceneSequenceSO>();

            var cs1 = LoadOrCreate<CutsceneSequenceSO>($"{DataRoot}/Cutscenes/Cutscene_01_DryRiver.asset");
            cs1.cutsceneId = "cs_01_dry_river";
            cs1.titleTr = "Nehrin Andı";
            cs1.beats = new List<CutsceneBeat>
            {
                new CutsceneBeat
                {
                    speakerId = "rowan",
                    speakerNameTr = "Rowan — Kayıkçı",
                    speakerPortrait = LoadPortraitSprite("rowan"),
                    dialogueTr = "Beyim! Kara Baraj Lordları yukarı vadiden suyu kesti... Teknelerimiz çamura saplandı!",
                    actorMoveTag = "rowan",
                    actorTargetOffset = new Vector3(-2.5f, 0f, 1.5f),
                    faceTargetTag = "lord",
                    durationSeconds = 4.5f
                },
                new CutsceneBeat
                {
                    speakerId = "lord",
                    speakerNameTr = "Nehir Beyi",
                    speakerPortrait = LoadPortraitSprite("lord"),
                    dialogueTr = "Korkma Rowan. Önce Temiz Su Kuyusu'nu açacağız, sonra o barajı başlarına yıkıp nehri yeniden akıtacağız!",
                    actorMoveTag = "lord",
                    actorTargetOffset = new Vector3(1.5f, 0f, 0f),
                    faceTargetTag = "rowan",
                    durationSeconds = 4.5f
                }
            };
            EditorUtility.SetDirty(cs1);
            list.Add(cs1);

            var cs2 = LoadOrCreate<CutsceneSequenceSO>($"{DataRoot}/Cutscenes/Cutscene_02_FirstSpring.asset");
            cs2.cutsceneId = "cs_02_first_spring";
            cs2.titleTr = "İlk Pınar";
            cs2.beats = new List<CutsceneBeat>
            {
                new CutsceneBeat
                {
                    speakerId = "lina",
                    speakerNameTr = "Lina — Pınar Ustası",
                    speakerPortrait = LoadPortraitSprite("lina"),
                    dialogueTr = "Su fışkırdı! Büyük Nehir Ocağı'nı şimdi yakabiliriz, köylüler umutla geri dönüyor.",
                    actorMoveTag = "lina",
                    actorTargetOffset = new Vector3(2f, 0f, -1f),
                    faceTargetTag = "lord",
                    durationSeconds = 4.2f
                }
            };
            EditorUtility.SetDirty(cs2);
            list.Add(cs2);

            var cs3 = LoadOrCreate<CutsceneSequenceSO>($"{DataRoot}/Cutscenes/Cutscene_03_TerritoryReveal.asset");
            cs3.cutsceneId = "cs_03_territory_reveal";
            cs3.titleTr = "Vadi Pusu Çekiliyor";
            cs3.beats = new List<CutsceneBeat>
            {
                new CutsceneBeat
                {
                    speakerId = "bram",
                    speakerNameTr = "Bram — Set Ustası",
                    speakerPortrait = LoadPortraitSprite("bram"),
                    dialogueTr = "Kuzey sınırı açıldı Beyim! Taş ocağı ve eski değirmen temelleri artık emrinde.",
                    actorMoveTag = "lord",
                    actorTargetOffset = new Vector3(0f, 0f, 2f),
                    faceTargetTag = "rowan",
                    durationSeconds = 4.0f
                }
            };
            EditorUtility.SetDirty(cs3);
            list.Add(cs3);

            var cs4 = LoadOrCreate<CutsceneSequenceSO>($"{DataRoot}/Cutscenes/Cutscene_04_DamBoss.asset");
            cs4.cutsceneId = "cs_04_dam_boss";
            cs4.titleTr = "Kaynak Bekçisi'ne Meydan Okuma";
            cs4.beats = new List<CutsceneBeat>
            {
                new CutsceneBeat
                {
                    speakerId = "keeper",
                    speakerNameTr = "Kaynak Bekçisi",
                    speakerPortrait = LoadSprite(BossPortraitPath)
                        ?? LoadPortraitSprite("keeper")
                        ?? LoadPortraitSprite("boss"),
                    dialogueTr = "Bu nehir artık Kara Baraj'a aittir! Tek bir damla bile vadine inmeyecek!",
                    actorMoveTag = "lord",
                    actorTargetOffset = new Vector3(0f, 0f, 1.5f),
                    faceTargetTag = "rowan",
                    durationSeconds = 4.5f
                }
            };
            EditorUtility.SetDirty(cs4);
            list.Add(cs4);

            return list;
        }

        private static string BuildBootScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.16f, 1f);
            camGo.AddComponent<AudioListener>();

            var canvasGo = CreateCanvas("BootCanvas");
            var bg = CreatePanel(canvasGo.transform, "Background", new Color(0.09f, 0.13f, 0.19f, 1f), Vector2.zero, Vector2.one);
            var keyArt = CreatePanel(canvasGo.transform, "KeyArtBackground", Color.white, Vector2.zero, Vector2.one);
            var keyArtImage = keyArt.GetComponent<Image>();
            Sprite keyArtSprite = LoadSprite(KeyArtPath) ?? LoadSprite(StudioArtRoot + "/UI/Splash/keyart_splash_9x16.jpg");
            if (keyArtSprite != null)
            {
                keyArtImage.sprite = keyArtSprite;
                keyArtImage.color = Color.white;
                keyArtImage.preserveAspect = false;
                keyArtImage.type = Image.Type.Simple;
            }
            keyArt.transform.SetAsFirstSibling();
            bg.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.18f);
            bg.transform.SetSiblingIndex(1);

            CreateLabel(bg.transform, "Title", "RIVER LORD\nNEHRİN ANDI", 44, TextAnchor.MiddleCenter,
                new Color(0.78f, 0.66f, 0.38f, 1f), new Vector2(0.1f, 0.62f), new Vector2(0.9f, 0.84f));

            var statusText = CreateLabel(bg.transform, "StatusText", "Katalog doğrulanıyor...", 20, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.1f, 0.25f), new Vector2(0.9f, 0.31f));

            var mbText = CreateLabel(bg.transform, "MbProgressText", "0.0 MB / 102.0 MB (%0)", 18, TextAnchor.MiddleCenter,
                new Color(0.78f, 0.74f, 0.64f, 1f), new Vector2(0.1f, 0.19f), new Vector2(0.9f, 0.24f));

            var loreText = CreateLabel(bg.transform, "LoreTipText", "Nehir Vadisi yükleniyor...", 16, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.88f, 0.72f, 1f), new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.15f));

            var sliderGo = new GameObject("ProgressSlider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(bg.transform, false);
            var sRect = sliderGo.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.12f, 0.32f);
            sRect.anchorMax = new Vector2(0.88f, 0.36f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;

            var track = CreatePanel(sliderGo.transform, "Track", new Color(0.18f, 0.22f, 0.28f, 1f), Vector2.zero, Vector2.one);
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(track.transform, false);
            var faRect = fillArea.GetComponent<RectTransform>();
            faRect.anchorMin = Vector2.zero;
            faRect.anchorMax = Vector2.one;
            faRect.offsetMin = Vector2.zero;
            faRect.offsetMax = Vector2.zero;

            var fill = CreatePanel(fillArea.transform, "Fill", new Color(0.62f, 0.50f, 0.26f, 1f), Vector2.zero, Vector2.one);
            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;

            var bootCtrlGo = new GameObject("BootLoader");
            var bootCtrl = bootCtrlGo.AddComponent<BootLoaderController>();
            bootCtrl.ConfigureUI(slider, statusText, mbText, loreText);
            bootCtrl.ConfigureKeyArt(keyArtImage, keyArtSprite);
            bootCtrlGo.AddComponent<RiverLord.Core.AddressablesFlow.AddressablesDownloadManager>();
            bootCtrlGo.AddComponent<RiverLord.Core.AddressablesFlow.AddressablesDownloadOverlay>();

            string bootPath = $"{ScenesRoot}/Boot.unity";
            EditorSceneManager.SaveScene(scene, bootPath);
            return bootPath;
        }

        private static string BuildVillageScene(
            List<BuildingDataSO> buildings,
            List<HeroDataSO> heroes,
            List<TechNodeSO> techs,
            List<CutsceneSequenceSO> cutscenes)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Warm sunlit directional light
            var lightGo = new GameObject("Sun Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.88f, 0.68f, 1f);
            light.intensity = 1.28f;
            lightGo.transform.rotation = Quaternion.Euler(38f, -48f, 0f);

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.56f, 0.44f, 1f);
            var camData = cam.GetUniversalAdditionalCameraData();
            if (camData != null) camData.renderPostProcessing = true;
            camGo.transform.position = new Vector3(0f, 18f, -20f);
            camGo.transform.LookAt(Vector3.zero);
            camGo.AddComponent<AudioListener>();

            // Ground & River
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.86f, 0.74f, 0.52f);
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 78f;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "VillageGround";
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            TintObject(ground, new Color(0.38f, 0.44f, 0.28f, 1f));

            var river = GameObject.CreatePrimitive(PrimitiveType.Cube);
            river.name = "GreatRiver";
            river.transform.position = new Vector3(0f, 0.05f, 9f);
            river.transform.localScale = new Vector3(60f, 0.1f, 7f);
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/RiverLordWater.mat");
            if (waterMat != null) river.GetComponent<Renderer>().sharedMaterial = waterMat;
            else TintObject(river, new Color(0.10f, 0.24f, 0.26f, 1f));

            RiverLord.World.VillagePostProcess.Ensure();

            // GameManager & Core Systems
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            var save = gmGo.AddComponent<SaveManager>();
            var res = gmGo.AddComponent<ResourceManager>();
            var speedUps = gmGo.AddComponent<SpeedUpInventory>();
            var timers = gmGo.AddComponent<TimerManager>();
            var bMgr = gmGo.AddComponent<BuildingManager>();
            var rMgr = gmGo.AddComponent<ResearchManager>();
            var tMgr = gmGo.AddComponent<TerritoryExpansionManager>();
            var hMgr = gmGo.AddComponent<HeroRosterManager>();
            var eMgr = gmGo.AddComponent<RiverLord.Combat.ExpeditionManager>();
            var cDir = gmGo.AddComponent<CutsceneDirector>();
            var pass = gmGo.AddComponent<RiverLord.LiveOps.NehirYoluPassManager>();
            var events = gmGo.AddComponent<RiverLord.LiveOps.WeeklyEventScheduler>();
            var audio = gmGo.AddComponent<AudioManager>();
            gmGo.AddComponent<RiverLord.World.VillageRuntimeBootstrap>();
            gmGo.AddComponent<RiverLord.Progression.FeatureUnlockManager>();
            gmGo.AddComponent<RiverLord.Story.QuestGuidanceManager>();
            gmGo.AddComponent<RiverLord.Story.SagaDirector>();
            gmGo.AddComponent<RiverLord.Cutscenes.CinematicOverlayController>();
            gmGo.AddComponent<RiverLord.Monetization.StoreManager>();
            gmGo.AddComponent<RiverLord.Core.AddressablesFlow.AddressablesDownloadManager>();
            gmGo.AddComponent<RiverLord.Combat.HospitalDirector>();
            gmGo.AddComponent<RiverLord.Village.LordVitalsManager>();
            gmGo.AddComponent<RiverLord.Village.MailInboxManager>();
            gmGo.AddComponent<RiverLord.Village.BagInventoryManager>();
            gmGo.AddComponent<RiverLord.Village.VipManager>();
            gmGo.AddComponent<RiverLord.Village.LordshipStarManager>();
            gmGo.AddComponent<RiverLord.Village.VillageRaidDirector>();
            gmGo.AddComponent<RiverLord.LiveOps.LiveOpsCampaignManager>();
            gmGo.AddComponent<RiverLord.Feel.GameFeelManager>();
            gmGo.AddComponent<RiverLord.Feel.GameSettingsManager>();
            gmGo.AddComponent<RiverLord.Retention.OfflineCatchUpManager>();
            gmGo.AddComponent<RiverLord.Retention.DailyLoginManager>();
            gmGo.AddComponent<RiverLord.WorldMap.WorldMapManager>();
            gmGo.AddComponent<RiverLord.WorldMap.LordshipDecreeManager>();

            bMgr.SetCatalog(buildings);
            hMgr.SetCatalog(heroes);
            rMgr.SetCatalog(techs);

            audio.AssignClips(
                LoadAudio("bgm_village.mp3"), LoadAudio("bgm_battle.mp3"), LoadAudio("bgm_hearth.mp3"),
                LoadAudio("sfx_click.mp3"), LoadAudio("sfx_build.mp3"), LoadAudio("sfx_coin.mp3"),
                LoadAudio("sfx_levelup.mp3"), LoadAudio("sfx_forge.mp3"), LoadAudio("sfx_slash.mp3"),
                LoadAudio("sfx_hit.mp3"), LoadAudio("sfx_water.mp3"), LoadAudio("sfx_victory.mp3"));

            // 5 Building Visual Anchors with 3D scaffolds & swinging hammers
            var guideGo = new GameObject("OneTapGuideRouter");
            var line = guideGo.AddComponent<LineRenderer>();
            line.startColor = new Color(0.72f, 0.60f, 0.32f, 0.90f);
            line.endColor = new Color(0.58f, 0.40f, 0.20f, 0.80f);
            line.enabled = false;
            var guideRouter = guideGo.AddComponent<OneTapGuideRouter>();

            var buildingPositions = new (string id, Vector3 pos, Color color)[]
            {
                ("well", new Vector3(-3.6f, 0f, -1.2f), new Color(0.42f, 0.40f, 0.34f)),
                ("camp", new Vector3(6.8f, 0f, 4.2f), new Color(0.50f, 0.36f, 0.22f)),
                ("mill", new Vector3(-7.4f, 0f, 3.8f), new Color(0.48f, 0.38f, 0.24f)),
                ("levee", new Vector3(8.2f, 0f, -1.6f), new Color(0.46f, 0.45f, 0.40f)),
                ("watchtower", new Vector3(0.2f, 0f, -8.4f), new Color(0.46f, 0.36f, 0.26f)),
                ("forge", new Vector3(4.6f, 0f, -3.2f), new Color(0.42f, 0.28f, 0.18f)),
            };

            foreach (var bp in buildingPositions)
            {
                var root = new GameObject($"Building_{bp.id}");
                root.transform.position = bp.pos;
                var anchor = root.AddComponent<BuildingVisualAnchor>();
                anchor.buildingId = bp.id;

                var vis = new GameObject("VisualRoot");
                vis.transform.SetParent(root.transform, false);
                anchor.visualRoot = vis.transform;

                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(vis.transform, false);
                body.transform.localPosition = new Vector3(0f, 1.1f, 0f);
                body.transform.localScale = new Vector3(2.4f, 2.2f, 2.4f);
                TintObject(body, bp.color);

                var scaffold = GameObject.CreatePrimitive(PrimitiveType.Cube);
                scaffold.name = "Scaffold3D";
                scaffold.transform.SetParent(root.transform, false);
                scaffold.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                scaffold.transform.localScale = new Vector3(2.9f, 2.7f, 2.9f);
                TintObject(scaffold, new Color(0.72f, 0.54f, 0.30f, 0.6f));
                scaffold.SetActive(false);
                anchor.scaffoldObject = scaffold;

                var hammer = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hammer.name = "HammerPivot";
                hammer.transform.SetParent(scaffold.transform, false);
                hammer.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                hammer.transform.localScale = new Vector3(0.35f, 0.15f, 0.15f);
                TintObject(hammer, new Color(0.58f, 0.48f, 0.28f));
                anchor.hammerPivot = hammer.transform;

                var gMarker = root.AddComponent<GuideTargetMarker>();
                gMarker.targetId = bp.id;
                guideRouter.RegisterTarget(bp.id, root.transform);
            }

            // 3D Cutscene Actors (Lord, Rowan, Lina)
            var lordActor = CreateActor("Actor_Lord", new Vector3(0f, 0f, -2f), new Color(0.52f, 0.40f, 0.24f));
            var rowanActor = CreateActor("Actor_Rowan", new Vector3(-2.5f, 0f, -2.5f), new Color(0.32f, 0.40f, 0.44f));
            var linaActor = CreateActor("Actor_Lina", new Vector3(2.5f, 0f, -2.5f), new Color(0.34f, 0.44f, 0.36f));
            lordActor.AddComponent<CutsceneActorMarker>().actorTag = "lord";
            rowanActor.AddComponent<CutsceneActorMarker>().actorTag = "rowan";
            linaActor.AddComponent<CutsceneActorMarker>().actorTag = "lina";
            cDir.RegisterActor("lord", lordActor.transform);
            cDir.RegisterActor("rowan", rowanActor.transform);
            cDir.RegisterActor("lina", linaActor.transform);
            guideRouter.SetReferences(line, lordActor.transform);

            // Progressive Territory Mist Stages (Stages 1..4)
            var zoneBindings = new List<TerritoryZoneBinding>();
            var zoneDefs = new (int stage, string name, Vector3 pos)[]
            {
                (1, "Kuzey Değirmen Kıyısı", new Vector3(-11f, 1.5f, 5f)),
                (2, "Doğu Taş Bendi", new Vector3(11f, 1.5f, 5f)),
                (3, "Güney Gözcü Tepesi", new Vector3(0f, 1.5f, -12f)),
                (4, "Yukarı Baraj Kapısı", new Vector3(0f, 1.5f, 15f)),
            };

            foreach (var zd in zoneDefs)
            {
                var mist = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mist.name = $"TerritoryMist_Stage{zd.stage}";
                mist.transform.position = new Vector3(zd.pos.x, 0.22f, zd.pos.z);
                mist.transform.localScale = new Vector3(10f, 0.42f, 8f);
                StudioMaterials.ApplyTerritoryMist(mist);

                var post = new GameObject($"BorderPost_Stage{zd.stage}");
                post.transform.position = zd.pos + new Vector3(0f, 0f, -3.5f);
                var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shaft.name = "Stake";
                shaft.transform.SetParent(post.transform, false);
                shaft.transform.localPosition = new Vector3(0f, 0.7f, 0f);
                shaft.transform.localScale = new Vector3(0.12f, 0.7f, 0.12f);
                TintObject(shaft, new Color(0.42f, 0.28f, 0.14f));
                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cap.name = "Sign";
                cap.transform.SetParent(post.transform, false);
                cap.transform.localPosition = new Vector3(0.22f, 1.22f, 0f);
                cap.transform.localScale = new Vector3(0.42f, 0.22f, 0.04f);
                TintObject(cap, new Color(0.50f, 0.34f, 0.16f));

                zoneBindings.Add(new TerritoryZoneBinding
                {
                    unlockStage = zd.stage,
                    displayNameTr = zd.name,
                    mistCloudRoot = mist.transform,
                    borderPostsRoot = post.transform
                });
            }
            tMgr.SetZones(zoneBindings);

            // Royal-Fantasy Canvas HUD
            var canvasGo = CreateCanvas("VillageHUD");
            var hudCtrl = canvasGo.AddComponent<UIPanelController>();
            canvasGo.AddComponent<VillageHudDirector>();
            canvasGo.AddComponent<VillageGuidanceDirector>();
            canvasGo.AddComponent<RetentionScreens>();
            canvasGo.AddComponent<WorldMapScreen>();

            var topBar = CreatePanel(canvasGo.transform, "TopResourceBar", new Color(0.10f, 0.13f, 0.20f, 0.88f),
                new Vector2(0f, 0.92f), new Vector2(1f, 1f));
            var goldTxt = CreateLabel(topBar.transform, "GoldTxt", "Altın: 350", 16, TextAnchor.MiddleLeft,
                new Color(0.78f, 0.66f, 0.36f), new Vector2(0.02f, 0f), new Vector2(0.22f, 1f));
            var woodTxt = CreateLabel(topBar.transform, "WoodTxt", "Odun: 180", 16, TextAnchor.MiddleLeft,
                new Color(0.86f, 0.72f, 0.48f), new Vector2(0.23f, 0f), new Vector2(0.42f, 1f));
            var stoneTxt = CreateLabel(topBar.transform, "StoneTxt", "Taş: 120", 16, TextAnchor.MiddleLeft,
                new Color(0.80f, 0.84f, 0.90f), new Vector2(0.43f, 0f), new Vector2(0.61f, 1f));
            var diaTxt = CreateLabel(topBar.transform, "DiaTxt", "Elmas: 250", 16, TextAnchor.MiddleLeft,
                new Color(0.52f, 0.62f, 0.64f), new Vector2(0.62f, 0f), new Vector2(0.80f, 1f));
            var pwrTxt = CreateLabel(topBar.transform, "PowerTxt", "Ordu Gücü: 51", 16, TextAnchor.MiddleRight,
                new Color(0.74f, 0.58f, 0.34f), new Vector2(0.80f, 0f), new Vector2(0.98f, 1f));

            var pill = CreatePanel(canvasGo.transform, "BuilderQueuePill", new Color(0.14f, 0.19f, 0.28f, 0.9f),
                new Vector2(0.02f, 0.84f), new Vector2(0.58f, 0.90f));
            var pillTxt = CreateLabel(pill.transform, "BuilderQueueTxt", "Usta: 0/1 (Boşta)", 15, TextAnchor.MiddleLeft,
                Color.white, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));

            var toastTxt = CreateLabel(canvasGo.transform, "ToastBanner", "", 18, TextAnchor.MiddleCenter,
                new Color(0.82f, 0.74f, 0.52f), new Vector2(0.10f, 0.75f), new Vector2(0.90f, 0.82f));

            // Upgrade Card Panel
            var upgCard = CreatePanel(canvasGo.transform, "UpgradeCard", new Color(0.11f, 0.15f, 0.22f, 0.95f),
                new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.44f));
            var upgTitle = CreateLabel(upgCard.transform, "Title", "Temiz Su Kuyusu (Sv.1 → Sv.2)", 20, TextAnchor.MiddleCenter,
                new Color(0.76f, 0.64f, 0.36f), new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.94f));
            var upgDelta = CreateLabel(upgCard.transform, "Delta", "Üretim: 16/dk → 18/dk", 16, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.05f, 0.38f), new Vector2(0.95f, 0.72f));
            var upgTimer = CreateLabel(upgCard.transform, "Timer", "Süre: 5sn", 16, TextAnchor.MiddleCenter,
                new Color(0.52f, 0.62f, 0.48f), new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.34f));

            // Speed-Up Drawer
            var speedDrawer = CreatePanel(canvasGo.transform, "SpeedUpDrawer", new Color(0.12f, 0.16f, 0.24f, 0.95f),
                new Vector2(0.10f, 0.46f), new Vector2(0.90f, 0.68f));
            var speedTxt = CreateLabel(speedDrawer.transform, "SpeedUpSummary", "Hızlandırma Kartları", 16, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));

            hudCtrl.BindWidgets(
                goldTxt, woodTxt, stoneTxt, diaTxt, pwrTxt,
                pillTxt, toastTxt,
                upgCard, upgTitle, upgDelta, upgTimer,
                speedDrawer, speedTxt);

            var goldIcon = CreateIcon(topBar.transform, "GoldIcon", LoadHudIcon("icon_gold.png"),
                new Vector2(0.005f, 0.12f), new Vector2(0.045f, 0.88f));
            var waterIcon = CreateIcon(topBar.transform, "WaterIcon", LoadHudIcon("icon_water.png"),
                new Vector2(0.215f, 0.12f), new Vector2(0.255f, 0.88f));
            var diamondIcon = CreateIcon(topBar.transform, "DiamondIcon", LoadHudIcon("icon_diamond.png"),
                new Vector2(0.605f, 0.12f), new Vector2(0.645f, 0.88f));
            var powerIcon = CreateIcon(topBar.transform, "PowerIcon", LoadHudIcon("icon_power.png"),
                new Vector2(0.785f, 0.12f), new Vector2(0.825f, 0.88f));

            var bannerIcon = CreateIcon(canvasGo.transform, "BannerIcon", LoadHudIcon("icon_banner.png"),
                new Vector2(0.42f, 0.845f), new Vector2(0.50f, 0.915f));
            var bossPortrait = CreateIcon(canvasGo.transform, "BossPortrait", LoadSprite(BossPortraitPath) ?? LoadSprite(StudioArtRoot + "/Portraits/NPCs/boss.jpg"),
                new Vector2(0.86f, 0.74f), new Vector2(0.98f, 0.90f));

            var speedBtn = CreateIconButton(canvasGo.transform, "SpeedUpButton", LoadHudIcon("icon_speedup.png"),
                "Hızlandır", new Vector2(0.02f, 0.02f), new Vector2(0.20f, 0.12f));
            var forgeBtn = CreateIconButton(canvasGo.transform, "ForgeButton", LoadHudIcon("icon_forge.png"),
                "Demirhane", new Vector2(0.21f, 0.02f), new Vector2(0.39f, 0.12f));
            var summonBtn = CreateIconButton(canvasGo.transform, "SummonButton", LoadHudIcon("icon_summon.png"),
                "Çağır", new Vector2(0.40f, 0.02f), new Vector2(0.58f, 0.12f));
            var passBtn = CreateIconButton(canvasGo.transform, "NehirYoluButton", LoadHudIcon("icon_river_pass.png"),
                "Nehir Yolu", new Vector2(0.59f, 0.02f), new Vector2(0.78f, 0.12f));
            var powerBtn = CreateIconButton(canvasGo.transform, "PowerButton", LoadHudIcon("icon_power.png"),
                "Güç", new Vector2(0.79f, 0.02f), new Vector2(0.98f, 0.12f));

            hudCtrl.BindHudIcons(
                goldIcon, waterIcon, diamondIcon, powerIcon,
                forgeBtn, speedBtn, summonBtn, passBtn,
                bannerIcon, bossPortrait);

            string villagePath = $"{ScenesRoot}/Village.unity";
            EditorSceneManager.SaveScene(scene, villagePath);
            return villagePath;
        }

        private static GameObject CreateActor(string name, Vector3 pos, Color color)
        {
            // Invisible cutscene marker only. Runtime bootstrap spawns the real GLB hero
            // instead of a raw placeholder capsule.
            var go = new GameObject(name);
            go.transform.position = pos;
            _ = color;
            return go;
        }

        private static GameObject CreateCanvas(string name)
        {
            var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.28f;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<InputSystemUIInputModule>();
            }
            return canvasGo;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Text CreateLabel(Transform parent, string name, string content, int fontSize,
            TextAnchor align, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var txt = go.GetComponent<Text>();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return txt;
        }

        private static void EnsureWaterAssets()
        {
            EnsureFolder("Assets/_Project/Materials");
            EnsureFolder("Assets/_Project/Resources/RiverLord");
            var shader = Shader.Find("RiverLord/Water");
            if (shader == null)
            {
                Debug.LogWarning("[River Lord] RiverLord/Water shader henüz derlenmedi; kurulum materyali sonra bağlanacak.");
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/RiverLordWater.mat");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, "Assets/_Project/Materials/RiverLordWater.mat");
            }
            else mat.shader = shader;

            BindWaterMaterial(mat);

            var resMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Resources/RiverLord/RiverLordWater.mat");
            if (resMat == null)
            {
                AssetDatabase.CopyAsset("Assets/_Project/Materials/RiverLordWater.mat", "Assets/_Project/Resources/RiverLord/RiverLordWater.mat");
                resMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Resources/RiverLord/RiverLordWater.mat");
            }

            if (resMat != null) BindWaterMaterial(resMat);
            EditorUtility.SetDirty(mat);
        }

        private static void BindWaterMaterial(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", new Color(0.16f, 0.34f, 0.32f, 0.78f));
            if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", new Color(0.07f, 0.16f, 0.18f, 0.92f));
            if (mat.HasProperty("_FoamColor")) mat.SetColor("_FoamColor", new Color(0.78f, 0.76f, 0.68f, 1f));
            if (mat.HasProperty("_SpecularTint")) mat.SetColor("_SpecularTint", new Color(0.86f, 0.78f, 0.58f, 1f));
            AssignTex(mat, "_NormalMap", TeammateArtRoot + "/Textures/Water/water_normal_1024.png");
            AssignTex(mat, "_FoamMap", TeammateArtRoot + "/Textures/Water/water_foam_1024.png");
            AssignTex(mat, "_CausticsMap", TeammateArtRoot + "/Textures/Water/water_caustics_1024.png");
            EditorUtility.SetDirty(mat);
        }

        private static void AssignTex(Material mat, string property, string path)
        {
            if (mat == null || !mat.HasProperty(property)) return;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) mat.SetTexture(property, tex);
        }

        private static void PopulateArtCatalog()
        {
            EnsureFolder("Assets/_Project/Resources");
            const string catalogPath = "Assets/_Project/Resources/RiverLordArtCatalog.asset";
            var catalog = LoadOrCreate<RiverLordArtCatalog>(catalogPath);

            string[] characterIds =
            {
                "lord", "rowan", "lina", "bram", "sera", "alparslan", "elara", "keeper", "mira",
                "villager_cc0", "worker_cc0", "warrior_cc0", "dam_guard", "beast", "axe_raider",
                "char_female_casual", "char_female_dress", "char_male_long", "char_male_shirt"
            };
            for (int i = 0; i < characterIds.Length; i++)
            {
                var prefab = LoadPrefabOverride(AssetOverrideRegistry.CharacterCandidates(characterIds[i]));
                if (prefab != null) catalog.UpsertCharacter(characterIds[i], prefab);
            }

            string[] enemyIds =
            {
                "boss_wyvern", "boss_yeti", "boss_dragon", "boss_demon_lord", "boss_demon_warlord",
                "enemy_dire_wolf", "enemy_orc_warrior", "enemy_skeleton_knight", "enemy_skeleton_mage"
            };
            for (int i = 0; i < enemyIds.Length; i++)
            {
                var prefab = LoadPrefabOverride(AssetOverrideRegistry.EnemyCandidates(enemyIds[i]));
                if (prefab != null)
                {
                    catalog.UpsertEnemy(enemyIds[i], prefab);
                    catalog.UpsertCharacter(enemyIds[i], prefab);
                }
            }

            string[] mountIds = { "mount_warhorse_black", "mount_warhorse_brown", "mount_warhorse_white", "mount_donkey_grey" };
            for (int i = 0; i < mountIds.Length; i++)
            {
                var prefab = LoadPrefabOverride(AssetOverrideRegistry.MountCandidates(mountIds[i]));
                if (prefab != null) catalog.UpsertMount(mountIds[i], prefab);
            }

            string[] weaponIds =
            {
                "wpn_arming_sword", "wpn_battleaxe", "wpn_claymore", "wpn_crossbow", "wpn_dagger",
                "wpn_double_battleaxe", "wpn_golden_bow", "wpn_greatsword", "wpn_heater_shield",
                "wpn_kite_shield", "wpn_longbow", "wpn_longsword", "wpn_mace", "wpn_round_shield",
                "wpn_royal_shield", "wpn_royal_sword", "wpn_spear", "wpn_staff", "wpn_tower_shield",
                "wpn_warhammer", "sword_0", "helmet_2", "pauldrons"
            };
            for (int i = 0; i < weaponIds.Length; i++)
            {
                var prefab = LoadPrefabOverride(AssetOverrideRegistry.WeaponCandidates(weaponIds[i]));
                if (prefab != null) catalog.UpsertWeapon(weaponIds[i], prefab);
            }

            string[] envIds =
            {
                "mv_hall", "mv_cottage", "mv_baker", "mv_watchtower", "nature_kit", "props_kit",
                "rl_mill", "rl_levee", "rl_watchtower", "rl_well", "rl_camp", "rl_pine", "rl_boat",
                "house_a", "house_b", "well", "windmill", "gazebo", "stall", "fence", "hay", "crate",
                "cart", "boat", "tree1", "tree2", "tree3", "rock1",
                "env_barracks", "env_bell_tower", "env_blacksmith", "env_sawmill", "env_stable",
                "env_stone_gate", "env_stone_wall", "env_tavern", "env_village_house_a", "env_village_house_b",
                "prop_anvil_forge", "prop_barrel_stack", "prop_blacksmith_workbench", "prop_campfire",
                "prop_market_stall", "prop_training_dummy", "prop_war_banner", "prop_weapon_stand",
                "prop_well_stone", "prop_wooden_cart"
            };
            for (int i = 0; i < envIds.Length; i++)
            {
                var prefab = LoadPrefabOverride(AssetOverrideRegistry.EnvironmentCandidates(envIds[i]));
                if (prefab != null) catalog.UpsertEnvironment(envIds[i], prefab);
            }

            string[] portraits = { "alparslan", "bram", "elara", "lina", "rowan", "sera", "lord", "mira", "beast", "keeper", "orin", "boss", "boss_kaynak_bekcisi" };
            for (int i = 0; i < portraits.Length; i++)
            {
                var sprite = LoadSpriteOverride(AssetOverrideRegistry.PortraitCandidates(portraits[i]));
                if (sprite != null) catalog.UpsertPortrait(portraits[i], sprite);
            }

            string[] icons = { "water", "gold", "diamond", "power", "forge", "speedup", "summon", "river_pass", "banner", "research", "helmet", "boots", "quest", "chest", "village", "energy", "star", "settings" };
            for (int i = 0; i < icons.Length; i++)
            {
                var sprite = LoadSpriteOverride(AssetOverrideRegistry.IconCandidates(icons[i]));
                if (sprite != null) catalog.UpsertIcon("icon_" + icons[i], sprite);
            }

            string[] frames = { "frame_sr_turquoise", "frame_ssr_crimson", "frame_ur_gold" };
            for (int i = 0; i < frames.Length; i++)
            {
                var sprite = LoadSpriteOverride(AssetOverrideRegistry.FrameCandidates(frames[i]));
                if (sprite != null) catalog.UpsertFrame(frames[i], sprite);
            }

            string[] textures =
            {
                "dirt_color", "dirt_normal", "dirt_rough", "grass_color", "grass_normal", "grass_rough",
                "pebbles_color", "pebbles_normal", "pebbles_rough", "cobble_color", "cobble_normal", "cobble_rough",
                "mud_color", "mud_normal", "mud_rough",
                "water_normal_1024", "water_foam_1024", "water_caustics_1024"
            };
            for (int i = 0; i < textures.Length; i++)
            {
                var tex = LoadTextureOverride(AssetOverrideRegistry.TextureCandidates(textures[i]));
                if (tex != null) catalog.UpsertTexture(textures[i], tex);
            }

            string[] audio = { "bgm_village", "bgm_battle", "bgm_hearth", "sfx_build", "sfx_click", "sfx_coin", "sfx_forge", "sfx_hit", "sfx_levelup", "sfx_slash", "sfx_victory", "sfx_water" };
            for (int i = 0; i < audio.Length; i++)
            {
                var clip = LoadAudioOverride(AssetOverrideRegistry.AudioCandidates(audio[i]));
                if (clip != null) catalog.UpsertAudio(audio[i], clip);
            }

            EditorUtility.SetDirty(catalog);
            AssetOverrideRegistry.BindCatalog(catalog);
        }

        private static GameObject LoadPrefabOverride(string[] paths)
        {
            if (paths == null) return null;
            for (int i = 0; i < paths.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                if (prefab != null) return prefab;
            }
            return null;
        }

        private static Sprite LoadSpriteOverride(string[] paths)
        {
            if (paths == null) return null;
            for (int i = 0; i < paths.Length; i++)
            {
                // Read-only lookup: never reimport or rewrite teammate art under Assets/_Project/Art/.
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
                if (sprite != null) return sprite;
            }
            return null;
        }

        private static Texture2D LoadTextureOverride(string[] paths)
        {
            if (paths == null) return null;
            for (int i = 0; i < paths.Length; i++)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(paths[i]);
                if (tex != null) return tex;
            }
            return null;
        }

        private static AudioClip LoadAudioOverride(string[] paths)
        {
            if (paths == null) return null;
            for (int i = 0; i < paths.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[i]);
                if (clip != null) return clip;
            }
            return null;
        }

        private static void EnsureUrpPipelineAsset(){
            if(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset) return;
            EnsureFolder("Assets/_Project/Settings");
            var urp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/_Project/Settings/RiverLord_URP.asset");
            if(urp==null){var rd=ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd,"Assets/_Project/Settings/RiverLord_URP_Renderer.asset"); urp=UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(urp,"Assets/_Project/Settings/RiverLord_URP.asset"); AssetDatabase.SaveAssets();}
            GraphicsSettings.defaultRenderPipeline=urp; QualitySettings.renderPipeline=urp;
        }
        private static void TintObject(GameObject go, Color color)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return;
            var mat = new Material(shader);
            mat.color = color; if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            renderer.sharedMaterial = mat;
        }

        private static AudioClip LoadAudio(string fileName)
        {
            string id = Path.GetFileNameWithoutExtension(fileName);
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{TeammateArtRoot}/Audio/BGM/{fileName}")
                ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{TeammateArtRoot}/Audio/SFX/{fileName}")
                ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{StudioArtRoot}/Audio/BGM/{fileName}")
                ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{StudioArtRoot}/Audio/SFX/{fileName}")
                ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{fileName}")
                ?? LoadAudioOverride(AssetOverrideRegistry.AudioCandidates(id));
        }

        private static Sprite LoadHudIcon(string fileName)
        {
            return LoadSprite($"{HudIconRoot}/{fileName}") ?? LoadSprite($"{StudioArtRoot}/UI/Icons/{fileName}");
        }

        private static Sprite LoadPortraitSprite(string id)
        {
            return LoadSprite($"{ArtPortraitsRoot}/{id}.jpg")
                ?? LoadSprite($"{ArtHeroesRoot}/{id}.jpg")
                ?? LoadSprite($"{TeammateArtRoot}/Portraits/{id}.jpg")
                ?? LoadSprite($"{StudioArtRoot}/Portraits/NPCs/{id}.jpg")
                ?? LoadSprite($"{StudioArtRoot}/Portraits/Heroes/{id}.jpg");
        }

        private static void ConfigureWorldTextures(string folderPath)
        {
            if (!Directory.Exists(folderPath)) return;
            string[] files = Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories);
            foreach (string file in files)
            {
                string assetPath = file.Replace("\\", "/");
                if (!(assetPath.EndsWith(".jpg") || assetPath.EndsWith(".png"))) continue;
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
                {
                    bool changed = false;
                    bool isNormal = assetPath.IndexOf("_normal", System.StringComparison.OrdinalIgnoreCase) >= 0
                                    || assetPath.IndexOf("water_normal", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isNormal && importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        changed = true;
                    }
                    if (!isNormal && importer.textureType != TextureImporterType.Default)
                    {
                        importer.textureType = TextureImporterType.Default;
                        changed = true;
                    }
                    if (importer.wrapMode != TextureWrapMode.Repeat)
                    {
                        importer.wrapMode = TextureWrapMode.Repeat;
                        changed = true;
                    }
                    if (changed) importer.SaveAndReimport();
                }
            }
        }

        private static Sprite LoadSprite(string assetPath)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite != null) return sprite;
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Image CreateIcon(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static Image CreateIconButton(Transform parent, string name, Sprite sprite, string label,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = CreatePanel(parent, name, new Color(0.10f, 0.13f, 0.20f, 0.90f), anchorMin, anchorMax);
            go.AddComponent<Button>();
            var icon = CreateIcon(go.transform, name + "Icon", sprite, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.96f));
            CreateLabel(go.transform, name + "Label", label, 14, TextAnchor.MiddleCenter,
                new Color(0.80f, 0.72f, 0.52f, 1f), new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.30f));
            return icon;
        }

        private static void ApplyDefaultAppIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath)
                ?? AssetDatabase.LoadAssetAtPath<Texture2D>(StudioArtRoot + "/Store/app_icon_1024.png");
            if (icon == null) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
        }

        [MenuItem("River Lord/Apply Low-RAM Mobile Quality (M1 8 GB)", priority = 20)]
        public static void ApplyLowRamMobileQuality()
        {
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Low;
            QualitySettings.shadowDistance = 28f;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.lodBias = 1f;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.skinWeights = SkinWeights.TwoBones;
            QualitySettings.particleRaycastBudget = 64;

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = 1f;
                urp.msaaSampleCount = 1;
                urp.shadowDistance = 28f;
                urp.supportsHDR = false;
                EditorUtility.SetDirty(urp);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/_Project/Settings/RiverLord_URP.asset");
            if (urpAsset != null)
            {
                urpAsset.renderScale = 1f;
                urpAsset.shadowDistance = 28f;
                EditorUtility.SetDirty(urpAsset);
            }

            Debug.Log("[River Lord] Mobile quality applied: full-res textures, render scale 1.0, MSAA off, shadow distance 28.");
        }

        private static void ApplyAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "Novera Studio";
            PlayerSettings.productName = "River Lord";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ender.riverlord3d");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }

        private static void EnsureAlwaysIncludedShaders()
        {
            string[] shaderNames =
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Sprites/Default",
                "RiverLord/Water"
            };

            var graphics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphics == null || graphics.Length == 0) return;
            var so = new SerializedObject(graphics[0]);
            var array = so.FindProperty("m_AlwaysIncludedShaders");
            if (array == null || !array.isArray) return;

            for (int i = array.arraySize - 1; i >= 0; i--)
            {
                var existingShader = array.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (existingShader != null && existingShader.name == "Universal Render Pipeline/Particles/Unlit")
                {
                    array.DeleteArrayElementAtIndex(i);
                }
            }

            for (int s = 0; s < shaderNames.Length; s++)
            {
                var shader = Shader.Find(shaderNames[s]);
                if (shader == null) continue;
                bool present = false;
                for (int i = 0; i < array.arraySize; i++)
                {
                    if (array.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        present = true;
                        break;
                    }
                }
                if (present) continue;
                array.InsertArrayElementAtIndex(array.arraySize);
                array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = shader;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFallbackShaderMaterials()
        {
            EnsureFolder("Assets/_Project/Resources/RiverLord");
            CreateFallbackMaterial("Assets/_Project/Resources/RiverLord/FallbackLit.mat", "Universal Render Pipeline/Lit");
            CreateFallbackMaterial("Assets/_Project/Resources/RiverLord/FallbackUnlit.mat", "Universal Render Pipeline/Unlit");
            CreateFallbackMaterial("Assets/_Project/Resources/RiverLord/FallbackParticles.mat", "Universal Render Pipeline/Unlit");
        }

        private static void CreateFallbackMaterial(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName) ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            if (shader == null) return;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
        }

        private static void RepairBrokenSpriteGuids()
        {
            string[] heroGuids = AssetDatabase.FindAssets("t:HeroDataSO", new[] { DataRoot + "/Heroes" });
            for (int i = 0; i < heroGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(heroGuids[i]);
                var hero = AssetDatabase.LoadAssetAtPath<HeroDataSO>(path);
                if (hero == null || string.IsNullOrEmpty(hero.heroId)) continue;
                var portrait = LoadSpriteReadOnly($"{ArtPortraitsRoot}/{hero.heroId}.jpg")
                    ?? LoadSpriteReadOnly($"{ArtHeroesRoot}/{hero.heroId}.jpg")
                    ?? LoadSpriteReadOnly($"{TeammateArtRoot}/Portraits/{hero.heroId}.jpg")
                    ?? LoadSpriteReadOnly($"{TeammateArtRoot}/Portraits/{hero.heroId}.png");
                var card = LoadSpriteReadOnly($"{ArtHeroesRoot}/{hero.heroId}.jpg")
                    ?? LoadSpriteReadOnly($"{ArtHeroesRoot}/{hero.heroId}.png")
                    ?? portrait;
                if (portrait != null) hero.portrait = portrait;
                if (card != null) hero.cardArt = card;
                EditorUtility.SetDirty(hero);
            }

            string[] buildingGuids = AssetDatabase.FindAssets("t:BuildingDataSO", new[] { DataRoot + "/Buildings" });
            for (int i = 0; i < buildingGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(buildingGuids[i]);
                var building = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(path);
                if (building == null) continue;
                var icon = LoadBuildingIcon(building.buildingId);
                if (icon != null) building.icon = icon;
                EditorUtility.SetDirty(building);
            }

            string[] cutsceneGuids = AssetDatabase.FindAssets("t:CutsceneSequenceSO", new[] { DataRoot + "/Cutscenes" });
            for (int i = 0; i < cutsceneGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(cutsceneGuids[i]);
                var cutscene = AssetDatabase.LoadAssetAtPath<CutsceneSequenceSO>(path);
                if (cutscene == null || cutscene.beats == null) continue;
                for (int b = 0; b < cutscene.beats.Count; b++)
                {
                    var beat = cutscene.beats[b];
                    if (beat == null) continue;
                    var sprite = LoadPortraitSpriteReadOnly(beat.speakerId);
                    if (sprite != null) beat.speakerPortrait = sprite;
                }
                EditorUtility.SetDirty(cutscene);
            }

            AssetDatabase.SaveAssets();
        }

        private static Sprite LoadBuildingIcon(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return null;
            return LoadSpriteReadOnly($"{HudIconRoot}/icon_{buildingId}.png")
                ?? LoadSpriteReadOnly($"{HudIconRoot}/{buildingId}.png")
                ?? LoadSpriteReadOnly($"{TeammateArtRoot}/UI/Icons/icon_{buildingId}.png")
                ?? LoadSpriteReadOnly($"{StudioArtRoot}/UI/Icons/icon_{buildingId}.png")
                ?? (buildingId == "well" ? LoadSpriteReadOnly($"{HudIconRoot}/icon_water.png") : null)
                ?? (buildingId == "forge" ? LoadSpriteReadOnly($"{HudIconRoot}/icon_forge.png") : null)
                ?? (buildingId == "camp" ? LoadSpriteReadOnly($"{HudIconRoot}/icon_village.png") : null)
                ?? LoadSpriteReadOnly($"{HudIconRoot}/icon_village.png");
        }

        private static Sprite LoadPortraitSpriteReadOnly(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (id == "keeper" || id == "boss")
            {
                return LoadSpriteReadOnly(BossPortraitPath)
                    ?? LoadSpriteReadOnly($"{ArtPortraitsRoot}/keeper.jpg")
                    ?? LoadSpriteReadOnly($"{ArtPortraitsRoot}/boss.jpg");
            }
            return LoadSpriteReadOnly($"{ArtPortraitsRoot}/{id}.jpg")
                ?? LoadSpriteReadOnly($"{ArtHeroesRoot}/{id}.jpg")
                ?? LoadSpriteReadOnly($"{TeammateArtRoot}/Portraits/{id}.jpg")
                ?? LoadSpriteReadOnly($"{TeammateArtRoot}/Portraits/{id}.png");
        }

        private static Sprite LoadSpriteReadOnly(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite != null) return sprite;
            var assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite found) return found;
            }
            return null;
        }

        private static float BonusPctFromLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return 0.15f;
            int pct = label.LastIndexOf('%');
            if (pct < 0) return 0.15f;
            int start = pct - 1;
            while (start >= 0 && char.IsDigit(label[start])) start--;
            string digits = label.Substring(start + 1, pct - start - 1);
            if (int.TryParse(digits, out int value)) return value / 100f;
            return 0.15f;
        }

        private static void MirrorStudioUiKitToResources()
        {
            const string kitSrc = TeammateArtRoot + "/UI/Kit";
            const string iconSrc = TeammateArtRoot + "/UI/Icons";
            const string kitDst = "Assets/_Project/Resources/RiverLordUI/Kit";
            const string iconDst = "Assets/_Project/Resources/RiverLordUI/Icons";
            if (!Directory.Exists(kitSrc) || !Directory.Exists(iconSrc)) return;

            EnsureFolder("Assets/_Project/Resources");
            EnsureFolder("Assets/_Project/Resources/RiverLordUI");
            EnsureFolder(kitDst);
            EnsureFolder(iconDst);
            CopyPngFolder(kitSrc, kitDst);
            CopyPngFolder(iconSrc, iconDst);
            AssetDatabase.Refresh();
            ConfigureStudioUiSprites(kitDst, true);
            ConfigureStudioUiSprites(iconDst, false);
        }

        private static void CopyPngFolder(string srcFolder, string dstFolder)
        {
            string[] files = Directory.GetFiles(srcFolder, "*.png");
            for (int i = 0; i < files.Length; i++)
            {
                string fileName = Path.GetFileName(files[i]);
                string dst = (dstFolder + "/" + fileName).Replace("\\", "/");
                File.Copy(files[i], dst, true);
            }
        }

        private static void ConfigureStudioUiSprites(string folderPath, bool applyKitBorders)
        {
            if (!Directory.Exists(folderPath)) return;
            string[] files = Directory.GetFiles(folderPath, "*.png");
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                {
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                    importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                }
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                if (applyKitBorders)
                {
                    importer.spriteBorder = KitSpriteBorder(Path.GetFileNameWithoutExtension(assetPath));
                }
                else
                {
                    importer.spriteBorder = Vector4.zero;
                }
                importer.SaveAndReimport();
            }
        }

        private static Vector4 KitSpriteBorder(string spriteName)
        {
            switch (spriteName)
            {
                case "ui_panel_dark": return new Vector4(40f, 40f, 40f, 40f);
                case "ui_panel_parchment": return new Vector4(40f, 40f, 40f, 40f);
                case "ui_card_slate": return new Vector4(28f, 28f, 28f, 28f);
                case "ui_topbar_bg": return new Vector4(32f, 20f, 32f, 16f);
                case "ui_resource_pill": return new Vector4(24f, 14f, 24f, 14f);
                case "ui_header_ribbon": return new Vector4(72f, 20f, 72f, 20f);
                case "ui_bottom_dock": return new Vector4(32f, 16f, 32f, 24f);
                case "ui_progress_bg": return new Vector4(16f, 10f, 16f, 10f);
                case "ui_progress_fill_gold": return new Vector4(16f, 10f, 16f, 10f);
                case "ui_progress_fill_green": return new Vector4(16f, 10f, 16f, 10f);
                case "ui_progress_fill_red": return new Vector4(16f, 10f, 16f, 10f);
                case "ui_btn_bronze": return new Vector4(32f, 20f, 32f, 20f);
                case "ui_btn_emerald": return new Vector4(32f, 20f, 32f, 20f);
                case "ui_btn_crimson": return new Vector4(32f, 20f, 32f, 20f);
                case "ui_btn_slate": return new Vector4(32f, 20f, 32f, 20f);
                case "ui_btn_close": return Vector4.zero;
                case "ui_avatar_frame": return Vector4.zero;
                case "ui_badge_red": return Vector4.zero;
                default: return Vector4.zero;
            }
        }

        private static void ImportSpritesAs2D(string folderPath)
        {
            if (!Directory.Exists(folderPath)) return;
            string[] patterns = { "*.jpg", "*.png" };
            foreach (string pattern in patterns)
            {
                string[] files = Directory.GetFiles(folderPath, pattern);
                foreach (string file in files)
                {
                    string assetPath = file.Replace("\\", "/");
                    if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
                    {
                        bool changed = false;
                        if (importer.textureType != TextureImporterType.Sprite)
                        {
                            importer.textureType = TextureImporterType.Sprite;
                            changed = true;
                        }
                        if (importer.spriteImportMode != SpriteImportMode.Single)
                        {
                            importer.spriteImportMode = SpriteImportMode.Single;
                            changed = true;
                        }
                        if (assetPath.EndsWith(".png") && !importer.alphaIsTransparency)
                        {
                            importer.alphaIsTransparency = true;
                            changed = true;
                        }
                        if (changed) importer.SaveAndReimport();
                    }
                }
            }
        }

        private static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null) return existing;
            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, assetPath);
            return created;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
            string name = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
#endif
