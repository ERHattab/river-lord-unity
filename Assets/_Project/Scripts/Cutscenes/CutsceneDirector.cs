using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;

namespace RiverLord.Cutscenes
{
    public sealed class CutsceneActorMarker : MonoBehaviour
    {
        public string actorTag;

        private void Start()
        {
            GameManager.Instance?.Cutscenes?.RegisterActor(actorTag, transform);
        }
    }

    /// <summary>
    /// In-engine 3D cutscene director: drives cinematic letterbox bars, smooth camera dolly,
    /// 3D actors physically running to waypoints and turning to face each other, dramatic
    /// Turkish dialogues, and one-tap Skip.
    /// </summary>
    public sealed class CutsceneDirector : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float actorRunSpeed = 4.5f;
        [SerializeField] private float cameraLerpSpeed = 3.5f;

        private readonly Dictionary<string, Transform> _actors = new Dictionary<string, Transform>();
        private Coroutine _activeRoutine;
        private bool _skipRequested;
        private bool _advanceBeatRequested;

        public bool IsPlaying => _activeRoutine != null;

        public event Action<bool> OnLetterboxToggled;
        public event Action<CutsceneBeat> OnBeatDisplayed;

        public void RegisterActor(string actorTag, Transform actorTransform)
        {
            if (!string.IsNullOrEmpty(actorTag) && actorTransform != null)
            {
                _actors[actorTag] = actorTransform;
            }
        }

        public bool PlayCutscene(CutsceneSequenceSO sequence, Action onComplete = null)
        {
            if (sequence == null || sequence.beats == null || sequence.beats.Count == 0) return false;
            var save = SaveManager.Instance?.Data;
            if (sequence.playOnceOnly && save != null && save.CompletedCutsceneIds.Contains(sequence.cutsceneId))
            {
                onComplete?.Invoke();
                return false;
            }

            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _skipRequested = false;
            _advanceBeatRequested = false;
            _activeRoutine = StartCoroutine(RunSequenceRoutine(sequence, onComplete));
            return true;
        }

        public void RequestAdvanceBeat() => _advanceBeatRequested = true;
        public void RequestSkip() => _skipRequested = true;

        private IEnumerator RunSequenceRoutine(CutsceneSequenceSO sequence, Action onComplete)
        {
            targetCamera ??= Camera.main;
            Vector3 savedCamPos = targetCamera != null ? targetCamera.transform.position : Vector3.zero;
            Quaternion savedCamRot = targetCamera != null ? targetCamera.transform.rotation : Quaternion.identity;

            GameManager.Instance?.SetCutsceneState(true);
            OnLetterboxToggled?.Invoke(true);
            GameEvents.RaiseCutsceneStarted(sequence.cutsceneId);

            for (int i = 0; i < sequence.beats.Count; i++)
            {
                if (_skipRequested) break;
                _advanceBeatRequested = false;
                var beat = sequence.beats[i];
                OnBeatDisplayed?.Invoke(beat);

                Transform movingActor = !string.IsNullOrEmpty(beat.actorMoveTag) && _actors.TryGetValue(beat.actorMoveTag, out var a) ? a : null;
                Transform faceActor = !string.IsNullOrEmpty(beat.faceTargetTag) && _actors.TryGetValue(beat.faceTargetTag, out var f) ? f : null;
                Vector3 targetPos = movingActor != null ? movingActor.position + beat.actorTargetOffset : Vector3.zero;

                float elapsed = 0f;
                float maxTime = Mathf.Max(1.2f, beat.durationSeconds);

                while (elapsed < maxTime && !_skipRequested && !_advanceBeatRequested)
                {
                    elapsed += Time.deltaTime;

                    if (movingActor != null)
                    {
                        movingActor.position = RiverLord.World.WalkableBounds.ClampToWalkable(
                            Vector3.MoveTowards(movingActor.position, targetPos, actorRunSpeed * Time.deltaTime));
                        Vector3 lookDir = faceActor != null
                            ? (faceActor.position - movingActor.position)
                            : (targetPos - movingActor.position);
                        lookDir.y = 0f;
                        if (lookDir.sqrMagnitude > 0.01f)
                        {
                            Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized);
                            movingActor.rotation = Quaternion.Slerp(movingActor.rotation, targetRot, Time.deltaTime * 8f);
                        }
                    }

                    if (targetCamera != null)
                    {
                        Vector3 focusPoint = movingActor != null ? movingActor.position : Vector3.zero;
                        Vector3 desiredCamPos = focusPoint + beat.cameraOffset;
                        targetCamera.transform.position = Vector3.Lerp(targetCamera.transform.position, desiredCamPos, Time.deltaTime * cameraLerpSpeed);
                        targetCamera.transform.LookAt(focusPoint + Vector3.up * 1.1f);
                    }

                    yield return null;
                }
            }

            if (targetCamera != null)
            {
                targetCamera.transform.position = savedCamPos;
                targetCamera.transform.rotation = savedCamRot;
            }

            var save = SaveManager.Instance?.Data;
            if (save != null && !save.CompletedCutsceneIds.Contains(sequence.cutsceneId))
            {
                save.CompletedCutsceneIds.Add(sequence.cutsceneId);
            }

            OnLetterboxToggled?.Invoke(false);
            GameManager.Instance?.SetCutsceneState(false);
            _activeRoutine = null;
            GameEvents.RaiseCutsceneFinished(sequence.cutsceneId);
            onComplete?.Invoke();
        }
    }
}
