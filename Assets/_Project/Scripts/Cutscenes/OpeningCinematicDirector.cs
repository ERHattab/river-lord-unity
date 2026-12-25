using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RiverLord.Art;
using RiverLord.Characters;
using RiverLord.Combat;
using RiverLord.Core;
using RiverLord.Presentation;
using RiverLord.World;

namespace RiverLord.Cutscenes
{
    /// <summary>
    /// First-launch live-world raid cinematic: fire, fleeing villagers, Turkish portrait cards,
    /// Lord Rowan charging on his warhorse, then seamless handoff to player control.
    /// </summary>
    public sealed class OpeningCinematicDirector : MonoBehaviour
    {
        public const string OpeningId = "cs_opening_raid";

        public static OpeningCinematicDirector Instance { get; private set; }

        private Canvas _canvas;
        private GameObject _overlay;
        private Text _speaker;
        private Text _dialogue;
        private Image _portrait;
        private Button _skip;
        private bool _skipRequested;
        private bool _playing;
        private VillageLifeDirector _life;
        private readonly List<CharacterRig> _raiders = new List<CharacterRig>();
        private CharacterRig _lord;
        private Transform _world;

        public bool IsPlaying => _playing;

        private void Awake()
        {
            Instance = this;
        }

        public void Bind(Transform world, VillageLifeDirector life)
        {
            _world = world;
            _life = life;
        }

        public void TryPlayOpening()
        {
            var saga = RiverLord.Story.SagaDirector.Instance ?? GameManager.Instance?.Saga;
            if (saga != null)
            {
                var save = SaveManager.Instance?.Data;
                if (save != null && save.CompletedCutsceneIds != null && save.CompletedCutsceneIds.Contains(OpeningId))
                {
                    GameEvents.RaiseToast("Yol açık — görev şeridine dokun, hedefe yürü.");
                    RiverLord.Story.QuestGuidanceManager.Instance?.Refresh();
                    return;
                }
                saga.TryPlay(OpeningId, () =>
                {
                    GameEvents.RaiseToast("İlk emir: Beylik Konağı'nı yükselt.");
                    Object.FindFirstObjectByType<UI.OneTapGuideRouter>()?.RouteToTarget("well", "Beylik Konağı");
                    RiverLord.Story.QuestGuidanceManager.Instance?.Refresh();
                });
                return;
            }

            var fallbackSave = SaveManager.Instance?.Data;
            if (fallbackSave != null && fallbackSave.CompletedCutsceneIds != null && fallbackSave.CompletedCutsceneIds.Contains(OpeningId))
            {
                GameEvents.RaiseToast("Beylik Konağı'nı yükselt — ilk taş senin elinde.");
                Object.FindFirstObjectByType<UI.UIPanelController>()?.OpenBuildingUpgradeCard("well");
                return;
            }
            ReplayOpening();
        }

        public void ReplayOpening()
        {
            var saga = RiverLord.Story.SagaDirector.Instance ?? GameManager.Instance?.Saga;
            if (saga != null)
            {
                saga.ReplayLatest();
                return;
            }
            if (_playing) return;
            StartCoroutine(RunOpening());
        }

        public void PlayMiniBeat(string title, string speaker, string line, string portraitId)
        {
            if (_playing) return;
            StartCoroutine(RunMini(title, speaker, line, portraitId));
        }

        private IEnumerator RunOpening()
        {
            _playing = true;
            _skipRequested = false;
            GameManager.Instance?.SetCutsceneState(true);
            if (VillageCameraController.Instance != null) VillageCameraController.Instance.CinematicLock = true;
            GameManager.Instance?.Audio?.PlayBattleMusic();
            EnsureOverlay();
            _overlay.SetActive(true);

            SpawnRaidCast();
            _life?.SetRaidPanic(true);
            VillageCameraController.Instance?.Shake(0.22f, 0.6f);

            yield return Beat("Köylü", "Yangın! Akıncılar kıyıyı yakıyor — yardım edin!", "mira", new Vector3(-6f, 14f, -16f), new Vector3(-4f, 0f, -8f), 3.4f);
            if (!_skipRequested)
                yield return Beat("Balta Akıncısı", "Nehir Beyi yokken bu kıyı bizimdir!", "boss", new Vector3(8f, 13f, -4f), new Vector3(6f, 0f, -6f), 3.2f);
            if (!_skipRequested)
                yield return ChargeBeat();
            if (!_skipRequested)
                yield return Beat("Lord Rowan", "Kılıcımı çektim. Bu vadi yeniden nefes alacak — Beylik burada kuruluyor!", "lord", new Vector3(0f, 12f, -14f), new Vector3(0f, 0f, -2f), 3.8f);
            if (!_skipRequested)
                yield return Beat("Rowan", "Atlılar dağıldı Beyim. İlk taş Beylik Konağı'na konmalı.", "rowan", new Vector3(-2f, 13f, -12f), new Vector3(-1f, 0f, -2f), 3.4f);

            CleanupRaid();
            FinishOpening();
        }

        private IEnumerator RunMini(string title, string speaker, string line, string portraitId)
        {
            _playing = true;
            _skipRequested = false;
            EnsureOverlay();
            _overlay.SetActive(true);
            yield return Beat(speaker, line, portraitId, Camera.main != null ? Camera.main.transform.position : Vector3.zero, Vector3.zero, 3.2f);
            _overlay.SetActive(false);
            _playing = false;
        }

        private IEnumerator Beat(string speaker, string line, string portraitId, Vector3 camPos, Vector3 look, float duration)
        {
            ShowCard(speaker, line, portraitId);
            float t = 0f;
            var cam = Camera.main;
            Vector3 start = cam != null ? cam.transform.position : camPos;
            while (t < duration && !_skipRequested)
            {
                t += Time.deltaTime;
                if (cam != null)
                {
                    cam.transform.position = Vector3.Lerp(start, camPos, Mathf.SmoothStep(0f, 1f, t / duration));
                    cam.transform.LookAt(look + Vector3.up * 1.3f);
                }
                yield return null;
            }
        }

        private IEnumerator ChargeBeat()
        {
            ShowCard("Lord Rowan", "Atımı sürüyorum — kıyıyı geri alacağız!", "lord");
            float t = 0f;
            Vector3 start = _lord != null ? _lord.transform.position : new Vector3(0f, 0f, -16f);
            Vector3 end = new Vector3(1.5f, 0f, -3f);
            while (t < 3.2f && !_skipRequested)
            {
                t += Time.deltaTime;
                if (_lord != null)
                {
                    _lord.transform.position = Vector3.Lerp(start, end, t / 3.2f);
                    _lord.transform.rotation = Quaternion.LookRotation((end - start).normalized);
                    _lord.animator?.SetLocomotion(5f);
                    if (_lord.mount != null) _lord.mount.moving = true;
                    if (t > 1.6f && t < 1.7f)
                    {
                        _lord.animator?.PlayAttack();
                        CombatVfx.PlaySlash(_lord.weapon);
                        CombatVfx.SpawnSparks(_lord.transform.position + Vector3.up * 1.4f + _lord.transform.forward);
                        VillageCameraController.Instance?.Shake(0.28f, 0.3f);
                        GameManager.Instance?.Audio?.PlaySfx("slash");
                    }
                }
                var cam = Camera.main;
                if (cam != null && _lord != null)
                {
                    cam.transform.position = Vector3.Lerp(cam.transform.position, _lord.transform.position + new Vector3(-4f, 8f, -8f), Time.deltaTime * 3f);
                    cam.transform.LookAt(_lord.transform.position + Vector3.up * 1.5f);
                }
                for (int i = 0; i < _raiders.Count; i++)
                {
                    if (_raiders[i] == null) continue;
                    _raiders[i].animator?.SetLocomotion(3.4f);
                    _raiders[i].transform.position += new Vector3(2.2f, 0f, -1.4f) * Time.deltaTime;
                }
                yield return null;
            }
            CombatVfx.StopSlash(_lord != null ? _lord.weapon : null);
        }

        private void SpawnRaidCast()
        {
            if (_world == null) return;
            _raiders.Clear();
            _raiders.Add(ProceduralCharacterFactory.Spawn(_world, "axe_raider", new Vector3(7f, 0f, -7f)));
            _raiders.Add(ProceduralCharacterFactory.Spawn(_world, "enemy_dire_wolf", new Vector3(9f, 0f, -5.5f)));
            _raiders.Add(ProceduralCharacterFactory.Spawn(_world, "dam_guard", new Vector3(8.2f, 0f, -8.4f)));
            _raiders.Add(ProceduralCharacterFactory.Spawn(_world, "beast", new Vector3(10.4f, 0f, -7.2f)));
            _raiders.Add(ProceduralCharacterFactory.Spawn(_world, "enemy_orc_warrior", new Vector3(11.2f, 0f, -6.1f)));
            for (int i = 0; i < _raiders.Count; i++)
            {
                _raiders[i].animator?.PlayAttack();
                CombatVfx.CreateLooping(_raiders[i].transform, "RaidFire", new Vector3(0f, 0.2f, 0.6f), new Color(1f, 0.4f, 0.08f, 0.9f), 0.22f, 12f, 0.7f, new Vector3(0f, 1.1f, 0f));
            }

            _lord = ProceduralCharacterFactory.Spawn(_world, "lord", new Vector3(-1f, 0f, -16f), mounted: true);
        }

        private void CleanupRaid()
        {
            for (int i = 0; i < _raiders.Count; i++)
            {
                if (_raiders[i] != null) Destroy(_raiders[i].gameObject);
            }
            _raiders.Clear();
            if (_lord != null)
            {
                _lord.transform.position = new Vector3(0f, 0f, -2.2f);
                if (_lord.mount != null) _lord.mount.moving = false;
                _lord.animator?.SetLocomotion(0f);
            }
            _life?.SetRaidPanic(false);
        }

        private void FinishOpening()
        {
            var save = SaveManager.Instance?.Data;
            if (save != null && !save.CompletedCutsceneIds.Contains(OpeningId))
            {
                save.CompletedCutsceneIds.Add(OpeningId);
            }
            if (_overlay != null) _overlay.SetActive(false);
            if (VillageCameraController.Instance != null)
            {
                VillageCameraController.Instance.CinematicLock = false;
                VillageCameraController.Instance.FocusOn(new Vector3(0f, 0f, -1f), true);
            }
            GameManager.Instance?.SetCutsceneState(false);
            GameManager.Instance?.Audio?.PlayVillageMusic();
            _playing = false;
            GameEvents.RaiseToast("İlk emir: Beylik Konağı'nı yükselt.");
            var hud = Object.FindFirstObjectByType<UI.UIPanelController>();
            hud?.OpenBuildingUpgradeCard("well");
            Object.FindFirstObjectByType<UI.OneTapGuideRouter>()?.RouteToTarget("well", "Beylik Konağı");
        }

        private void EnsureOverlay()
        {
            if (_overlay != null) return;
            _canvas = FindFirstObjectByType<Canvas>();
            if (_canvas == null) return;

            _overlay = new GameObject("CinematicOverlay", typeof(RectTransform));
            _overlay.transform.SetParent(_canvas.transform, false);
            var root = _overlay.GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            CreateBar(_overlay.transform, "LetterTop", new Vector2(0f, 0.90f), new Vector2(1f, 1f));
            CreateBar(_overlay.transform, "LetterBot", new Vector2(0f, 0f), new Vector2(1f, 0.12f));

            var card = new GameObject("DialogueCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_overlay.transform, false);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.06f, 0.13f);
            cardRect.anchorMax = new Vector2(0.94f, 0.34f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;
            card.GetComponent<Image>().color = new Color(0.08f, 0.07f, 0.06f, 0.88f);

            var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portraitGo.transform.SetParent(card.transform, false);
            var pRect = portraitGo.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.03f, 0.12f);
            pRect.anchorMax = new Vector2(0.24f, 0.88f);
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;
            _portrait = portraitGo.GetComponent<Image>();
            _portrait.preserveAspect = true;

            _speaker = CreateText(card.transform, "Speaker", 20, new Color(0.78f, 0.66f, 0.38f), new Vector2(0.27f, 0.62f), new Vector2(0.96f, 0.92f));
            _dialogue = CreateText(card.transform, "Line", 18, Color.white, new Vector2(0.27f, 0.10f), new Vector2(0.96f, 0.62f));

            var skipGo = new GameObject("SkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(_overlay.transform, false);
            var sRect = skipGo.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.78f, 0.91f);
            sRect.anchorMax = new Vector2(0.97f, 0.985f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;
            skipGo.GetComponent<Image>().color = new Color(0.16f, 0.12f, 0.08f, 0.92f);
            _skip = skipGo.GetComponent<Button>();
            _skip.onClick.AddListener(() => _skipRequested = true);
            CreateText(skipGo.transform, "SkipLabel", 18, new Color(0.80f, 0.72f, 0.50f), Vector2.zero, Vector2.one).text = "Atla";
        }

        private void ShowCard(string speaker, string line, string portraitId)
        {
            if (_speaker != null) _speaker.text = speaker;
            if (_dialogue != null) _dialogue.text = line;
            if (_portrait != null)
            {
                _portrait.sprite = AssetOverrideRegistry.LoadPortrait(portraitId);
                _portrait.color = _portrait.sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.15f);
            }
        }

        private static void CreateBar(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.02f, 0.92f);
            go.GetComponent<Image>().raycastTarget = false;
        }

        private static Text CreateText(Transform parent, string name, int size, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var txt = go.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }
    }
}
