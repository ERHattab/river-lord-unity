using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Characters;
using RiverLord.Combat;
using RiverLord.Core;
using RiverLord.Cutscenes;
using RiverLord.Presentation;
using RiverLord.World;

namespace RiverLord.Story
{
    /// <summary>
    /// Plays multi-era 3D camera/character cinematics with Atla skip and Sinematik replay.
    /// </summary>
    public sealed class SagaDirector : MonoBehaviour
    {
        public static SagaDirector Instance { get; private set; }

        private Transform _world;
        private VillageLifeDirector _life;
        private bool _playing;
        private readonly List<CharacterRig> _raiders = new List<CharacterRig>();
        private CharacterRig _lord;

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

        public void TryPlay(string sequenceId, System.Action onComplete = null)
        {
            var seq = StorySagaCatalog.Find(sequenceId);
            if (seq == null)
            {
                onComplete?.Invoke();
                return;
            }

            var save = SaveManager.Instance?.Data;
            if (seq.playOnce && save != null && save.CompletedCutsceneIds.Contains(seq.sequenceId))
            {
                onComplete?.Invoke();
                return;
            }

            if (_playing)
            {
                onComplete?.Invoke();
                return;
            }

            StartCoroutine(Run(seq, onComplete, markComplete: true));
        }

        public void Replay(string sequenceId)
        {
            var seq = StorySagaCatalog.Find(sequenceId) ?? StorySagaCatalog.OpeningRaid;
            if (_playing) return;
            StartCoroutine(Run(seq, null, markComplete: false));
        }

        private static bool Completed(string id)
        {
            var save = SaveManager.Instance?.Data;
            return save?.CompletedCutsceneIds != null && save.CompletedCutsceneIds.Contains(id);
        }

        public void ReplayLatest()
        {
            var save = SaveManager.Instance?.Data;
            string id = StorySagaCatalog.OpeningRaid.sequenceId;
            if (save?.CompletedCutsceneIds != null)
            {
                if (save.CompletedCutsceneIds.Contains(StorySagaCatalog.ImperialDecree.sequenceId)) id = StorySagaCatalog.ImperialDecree.sequenceId;
                else if (save.CompletedCutsceneIds.Contains(StorySagaCatalog.WyvernSovereign.sequenceId)) id = StorySagaCatalog.WyvernSovereign.sequenceId;
                else if (save.CompletedCutsceneIds.Contains(StorySagaCatalog.DamSiege.sequenceId)) id = StorySagaCatalog.DamSiege.sequenceId;
                else if (save.CompletedCutsceneIds.Contains(StorySagaCatalog.RiverBandits.sequenceId)) id = StorySagaCatalog.RiverBandits.sequenceId;
                else if (save.CompletedCutsceneIds.Contains(StorySagaCatalog.WatchtowerWolves.sequenceId)) id = StorySagaCatalog.WatchtowerWolves.sequenceId;
                else if (save.CompletedCutsceneIds.Contains(StorySagaCatalog.BridgeAndForge.sequenceId)) id = StorySagaCatalog.BridgeAndForge.sequenceId;
                else if (save.CompletedCutsceneIds.Contains(StorySagaCatalog.PierRestored.sequenceId)) id = StorySagaCatalog.PierRestored.sequenceId;
            }
            Replay(id);
        }

        public void EvaluateStoryTriggers()
        {
            var gm = GameManager.Instance;
            if (gm == null || _playing) return;
            int hq = gm.Buildings != null ? gm.Buildings.GetLevel("riverhold_inn") : 1;
            int camp = gm.Buildings != null ? gm.Buildings.GetLevel("camp") : 0;
            int forge = gm.Buildings != null ? gm.Buildings.GetLevel("forge") : 0;
            int tower = gm.Buildings != null ? gm.Buildings.GetLevel("watchtower") : 0;
            int expedition = gm.Expeditions != null ? gm.Expeditions.HighestClearedStage : 0;
            int territory = gm.Territory != null ? gm.Territory.CurrentStage : 0;

            if (camp >= 1 && !Completed(StorySagaCatalog.PierRestored.sequenceId))
                TryPlay(StorySagaCatalog.PierRestored.sequenceId);
            else if (forge >= 1 && !Completed(StorySagaCatalog.BridgeAndForge.sequenceId))
                TryPlay(StorySagaCatalog.BridgeAndForge.sequenceId);
            else if (tower >= 1 && !Completed(StorySagaCatalog.WatchtowerWolves.sequenceId))
                TryPlay(StorySagaCatalog.WatchtowerWolves.sequenceId);
            else if (expedition >= 3 && !Completed(StorySagaCatalog.RiverBandits.sequenceId))
                TryPlay(StorySagaCatalog.RiverBandits.sequenceId);
            else if ((territory >= 4 || expedition >= 10) && !Completed(StorySagaCatalog.DamSiege.sequenceId))
                TryPlay(StorySagaCatalog.DamSiege.sequenceId);
            else if (expedition >= 20 && !Completed(StorySagaCatalog.IronWarlords.sequenceId))
                TryPlay(StorySagaCatalog.IronWarlords.sequenceId);
            else if ((expedition >= 40 || hq >= 16) && !Completed(StorySagaCatalog.WyvernSovereign.sequenceId))
                TryPlay(StorySagaCatalog.WyvernSovereign.sequenceId);
            else if ((hq >= 18 || (gm.LordshipDay >= 30 && territory >= 6)) && !Completed(StorySagaCatalog.ImperialDecree.sequenceId))
                TryPlay(StorySagaCatalog.ImperialDecree.sequenceId);
        }

        private IEnumerator Run(SagaSequence sequence, System.Action onComplete, bool markComplete)
        {
            _playing = true;
            var overlay = EnsureOverlay();
            overlay.Show();
            GameManager.Instance?.SetCutsceneState(true);
            if (VillageCameraController.Instance != null) VillageCameraController.Instance.CinematicLock = true;
            GameEvents.RaiseCutsceneStarted(sequence.sequenceId);

            bool raid = false;
            for (int i = 0; i < sequence.beats.Length; i++)
            {
                if (sequence.beats[i].spawnRaiders) raid = true;
            }
            if (raid) SpawnRaidCast();

            bool opening = sequence.sequenceId == OpeningCinematicDirector.OpeningId;
            var storyOpening = opening ? WitheredRiverStory.FindScene(WitheredRiverStory.OpeningSceneId) : null;
            if (storyOpening != null)
            {
                // GDD opening: dialogue cards advance only on tap, no skip button.
                overlay.SetTapMode(true, WitheredRiverStory.Language == "tr" ? storyOpening.tapHintTr : storyOpening.tapHintEn);
                var cursor = new DialogueCardCursor(storyOpening);
                while (!cursor.Finished)
                {
                    overlay.ShowCard(storyOpening.titleEn, cursor.CurrentSpeaker, cursor.CurrentLine, PortraitFor(cursor.Current?.speakerId));
                    yield return null; // ignore the frame the card appeared
                    while (!overlay.ConsumeTap()) yield return null;
                    cursor.Tap();
                }
                overlay.SetTapMode(false, null);
            }
            else
            {
                for (int i = 0; i < sequence.beats.Length; i++)
                {
                    if (overlay.SkipRequested) break;
                    yield return PlayBeat(sequence.beats[i], overlay);
                }
            }

            CleanupRaid();
            overlay.Hide();

            if (markComplete)
            {
                var save = SaveManager.Instance?.Data;
                if (save != null && !save.CompletedCutsceneIds.Contains(sequence.sequenceId))
                {
                    save.CompletedCutsceneIds.Add(sequence.sequenceId);
                    save.StoryEra = Mathf.Max(save.StoryEra, (int)sequence.era);
                }
            }

            if (VillageCameraController.Instance != null)
            {
                VillageCameraController.Instance.CinematicLock = false;
                VillageCameraController.Instance.FocusOn(new Vector3(0f, 0f, -1f), true);
            }
            GameManager.Instance?.SetCutsceneState(false);
            GameManager.Instance?.Audio?.PlayVillageMusic();
            _playing = false;
            GameEvents.RaiseCutsceneFinished(sequence.sequenceId);
            onComplete?.Invoke();
            QuestGuidanceManager.Instance?.Refresh();
        }

        private IEnumerator PlayBeat(SagaBeat beat, CinematicOverlayController overlay)
        {
            overlay.ShowCard(beat.titleTr, beat.speakerTr, beat.dialogueTr, beat.portraitId);
            if (beat.lordCharge) GameManager.Instance?.Audio?.PlayBattleMusic();

            Transform actor = FindActor(beat.actorId);
            Vector3 actorStart = actor != null ? actor.position : Vector3.zero;
            float t = 0f;
            float duration = Mathf.Max(1.4f, beat.durationSeconds);
            var cam = Camera.main;
            Vector3 camStart = cam != null ? cam.transform.position : beat.cameraPosition;

            while (t < duration && !overlay.SkipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, t / duration);
                if (cam != null)
                {
                    cam.transform.position = Vector3.Lerp(camStart, beat.cameraPosition, u);
                    cam.transform.LookAt(beat.lookAt + Vector3.up * 1.2f);
                }
                if (actor != null && beat.actorMove.sqrMagnitude > 0.01f)
                {
                    actor.position = Vector3.Lerp(actorStart, beat.actorMove, u);
                }
                if (beat.lordCharge && _lord != null)
                {
                    _lord.animator?.SetLocomotion(5f);
                    if (_lord.mount != null) _lord.mount.moving = true;
                    if (t > 1.4f && t < 1.55f)
                    {
                        _lord.animator?.PlayAttack();
                        CombatVfx.PlaySlash(_lord.weapon);
                        VillageCameraController.Instance?.Shake(0.26f, 0.28f);
                        GameManager.Instance?.Audio?.PlaySfx("slash");
                    }
                }
                yield return null;
            }
        }

        private void SpawnRaidCast()
        {
            if (_world == null) return;
            CleanupRaid();
            _raiders.Add(ProceduralCharacterFactory.Spawn(_world, "axe_raider", new Vector3(7f, 0f, -7f)));
            _raiders.Add(ProceduralCharacterFactory.Spawn(_world, "enemy_dire_wolf", new Vector3(9f, 0f, -5.5f)));
            _raiders.Add(ProceduralCharacterFactory.Spawn(_world, "dam_guard", new Vector3(8.2f, 0f, -8.4f)));
            _raiders.Add(ProceduralCharacterFactory.Spawn(_world, "enemy_orc_warrior", new Vector3(11.2f, 0f, -6.1f)));
            for (int i = 0; i < _raiders.Count; i++)
            {
                _raiders[i].animator?.PlayAttack();
            }
            _lord = ProceduralCharacterFactory.Spawn(_world, "lord", new Vector3(-1f, 0f, -16f), mounted: false);
            _life?.SetRaidPanic(true);
            VillageCameraController.Instance?.Shake(0.22f, 0.55f);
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
                Destroy(_lord.gameObject);
                _lord = null;
            }
            _life?.SetRaidPanic(false);
        }

        private static string PortraitFor(string speakerId)
        {
            if (speakerId == "lord") return "lord";
            return string.IsNullOrEmpty(speakerId) ? "lord" : speakerId;
        }

        private Transform FindActor(string actorId)
        {
            if (string.IsNullOrEmpty(actorId)) return null;
            var marker = GameObject.Find("Char_" + actorId);
            if (marker != null) return marker.transform;
            var named = GameObject.Find("Actor_" + char.ToUpperInvariant(actorId[0]) + actorId.Substring(1));
            return named != null ? named.transform : null;
        }

        private CinematicOverlayController EnsureOverlay()
        {
            var overlay = CinematicOverlayController.Instance ?? GetComponent<CinematicOverlayController>();
            if (overlay == null) overlay = gameObject.AddComponent<CinematicOverlayController>();
            return overlay;
        }
    }
}
