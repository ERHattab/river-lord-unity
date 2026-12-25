using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.World;

namespace RiverLord.Territory
{
    [Serializable]
    public sealed class TerritoryZoneBinding
    {
        public int unlockStage; // 1..4 (Stage 0 is starting shoreline)
        public string displayNameTr;
        public Transform mistCloudRoot;
        public Transform borderPostsRoot;
        public Transform cameraFocusPoint;
    }

    /// <summary>
    /// Progressive map expansion (Stages 0..4) inspired by Last Asylum:
    /// warm sunlit mist clouds smoothly retract and wooden border posts sink away
    /// while the camera reveals the newly unlocked river valley zone.
    /// </summary>
    public sealed class TerritoryExpansionManager : MonoBehaviour
    {
        [SerializeField] private List<TerritoryZoneBinding> zones = new List<TerritoryZoneBinding>();
        [SerializeField] private float retractDuration = 1.6f;

        public int CurrentStage { get; private set; }

        public void SetZones(List<TerritoryZoneBinding> bindings)
        {
            zones = bindings ?? new List<TerritoryZoneBinding>();
        }

        public void ApplyStage(int stage, bool instant)
        {
            CurrentStage = Mathf.Clamp(stage, 0, 8);
            if (SaveManager.Instance?.Data != null)
            {
                SaveManager.Instance.Data.TerritoryStage = CurrentStage;
            }

            for (int i = 0; i < zones.Count; i++)
            {
                var zone = zones[i];
                if (zone.mistCloudRoot != null) StudioMaterials.ApplyTerritoryMist(zone.mistCloudRoot.gameObject);
                bool unlocked = CurrentStage >= zone.unlockStage;
                if (instant)
                {
                    if (zone.mistCloudRoot != null) zone.mistCloudRoot.gameObject.SetActive(!unlocked);
                    if (zone.borderPostsRoot != null) zone.borderPostsRoot.gameObject.SetActive(!unlocked);
                }
                else if (unlocked && zone.mistCloudRoot != null && zone.mistCloudRoot.gameObject.activeSelf)
                {
                    StartCoroutine(RetractMistCoroutine(zone));
                }
            }
        }

        public void ExpandToStage(int newStage)
        {
            int clamped = Mathf.Clamp(newStage, 0, 8);
            if (clamped <= CurrentStage) return;

            CurrentStage = clamped;
            if (SaveManager.Instance?.Data != null)
            {
                SaveManager.Instance.Data.TerritoryStage = CurrentStage;
            }

            string unlockedName = $"Bölge {CurrentStage}";
            for (int i = 0; i < zones.Count; i++)
            {
                var zone = zones[i];
                if (zone.unlockStage <= CurrentStage)
                {
                    if (zone.unlockStage == CurrentStage && !string.IsNullOrEmpty(zone.displayNameTr))
                    {
                        unlockedName = zone.displayNameTr;
                    }
                    if (zone.mistCloudRoot != null && zone.mistCloudRoot.gameObject.activeSelf)
                    {
                        StartCoroutine(RetractMistCoroutine(zone));
                    }
                }
            }

            GameManager.Instance?.Audio?.PlaySfx("water");
            GameEvents.RaiseTerritoryExpanded(CurrentStage, unlockedName);
            GameEvents.RaiseToast($"Yeni Bölge Açıldı: {unlockedName}!");
            UnityEngine.Object.FindFirstObjectByType<Cutscenes.OpeningCinematicDirector>()?.PlayMiniBeat(
                unlockedName, "Bram", $"{unlockedName} pusu çekildi. Yeni ocaklar seni bekliyor Beyim.", "bram");
        }

        private IEnumerator RetractMistCoroutine(TerritoryZoneBinding zone)
        {
            Vector3 startMistScale = zone.mistCloudRoot != null ? zone.mistCloudRoot.localScale : Vector3.one;
            Vector3 startPostPos = zone.borderPostsRoot != null ? zone.borderPostsRoot.position : Vector3.zero;
            float elapsed = 0f;

            while (elapsed < retractDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / retractDuration));

                if (zone.mistCloudRoot != null)
                {
                    zone.mistCloudRoot.localScale = Vector3.Lerp(startMistScale, startMistScale * 0.05f, t);
                    zone.mistCloudRoot.position += Vector3.up * (Time.deltaTime * 1.4f);
                }
                if (zone.borderPostsRoot != null)
                {
                    zone.borderPostsRoot.position = Vector3.Lerp(startPostPos, startPostPos + Vector3.down * 2.2f, t);
                }

                yield return null;
            }

            if (zone.mistCloudRoot != null) zone.mistCloudRoot.gameObject.SetActive(false);
            if (zone.borderPostsRoot != null) zone.borderPostsRoot.gameObject.SetActive(false);
        }
    }
}
