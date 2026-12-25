using System;
using System.Collections;
using UnityEngine;
using RiverLord.Core;

namespace RiverLord.Combat
{
    /// <summary>
    /// Renders a 1.4s filling red ground AoE telegraph ring before a giant boss slam,
    /// and fires the mid-boss 50% HP dramatic rescue beat once per encounter.
    /// </summary>
    public sealed class BossTelegraphController : MonoBehaviour
    {
        public const float TelegraphDurationSeconds = 1.4f;

        [SerializeField] private string bossId = "source_keeper";
        [SerializeField] private Transform outerRingTransform;
        [SerializeField] private Transform innerFillTransform;
        [SerializeField] private float maxRadius = 4.5f;

        private bool _midBossBeatTriggered;
        private bool _isTelegraphing;

        public void ResetEncounter(string newBossId)
        {
            bossId = newBossId;
            _midBossBeatTriggered = false;
            _isTelegraphing = false;
            SetRingsVisible(false);
        }

        public void ReportBossHealthNormalized(float normalizedHp)
        {
            if (!_midBossBeatTriggered && normalizedHp <= 0.5f && normalizedHp > 0f)
            {
                _midBossBeatTriggered = true;
                GameEvents.RaiseBossMidBattleTrigger(bossId);
                GameEvents.RaiseToast("Bram & Sera takviye getirdi! Baraj savaşı dönüyor!");
            }
        }

        public void TriggerGroundAoeTelegraph(Vector3 worldCenter, Action onImpact)
        {
            if (_isTelegraphing) return;
            StartCoroutine(TelegraphRoutine(worldCenter, onImpact));
        }

        private IEnumerator TelegraphRoutine(Vector3 center, Action onImpact)
        {
            _isTelegraphing = true;
            transform.position = center;
            SetRingsVisible(true);

            if (outerRingTransform != null)
            {
                outerRingTransform.localPosition = new Vector3(0f, 0.04f, 0f);
                outerRingTransform.localScale = new Vector3(maxRadius * 2f, 0.015f, maxRadius * 2f);
            }

            float elapsed = 0f;
            while (elapsed < TelegraphDurationSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / TelegraphDurationSeconds);
                if (innerFillTransform != null)
                {
                    float d = Mathf.Lerp(0.2f, maxRadius * 2f, t);
                    innerFillTransform.localPosition = new Vector3(0f, 0.045f, 0f);
                    innerFillTransform.localScale = new Vector3(d, 0.012f, d);
                }
                yield return null;
            }

            SetRingsVisible(false);
            _isTelegraphing = false;
            GameManager.Instance?.Audio?.PlaySfx("hit");
            onImpact?.Invoke();
        }

        private void Awake()
        {
            if (outerRingTransform == null)
            {
                var outer = transform.Find("OuterRing");
                if (outer != null) outerRingTransform = outer;
            }
            if (innerFillTransform == null)
            {
                var inner = transform.Find("InnerFill");
                if (inner != null) innerFillTransform = inner;
            }
        }

        private void SetRingsVisible(bool visible)
        {
            if (outerRingTransform != null) outerRingTransform.gameObject.SetActive(visible);
            if (innerFillTransform != null) innerFillTransform.gameObject.SetActive(visible);
        }
    }
}
