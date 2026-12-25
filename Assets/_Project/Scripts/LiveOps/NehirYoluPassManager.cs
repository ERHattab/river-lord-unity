using System;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.LiveOps
{
    /// <summary>
    /// 30-tier monthly 2-track Battle Pass ("Nehir Yolu"): Free Track & Premium Track.
    /// </summary>
    public sealed class NehirYoluPassManager : MonoBehaviour
    {
        public const int TotalTiers = 30;
        public const int PointsPerTier = 100;

        private RiverLordSaveData _save;

        public int TotalPoints => _save?.NehirYoluPoints ?? 0;
        public int CurrentTier => Mathf.Clamp(TotalPoints / PointsPerTier, 0, TotalTiers);
        public bool IsPremiumUnlocked => _save != null && _save.NehirYoluPremiumUnlocked;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
        }

        public void AddPoints(int points)
        {
            if (_save == null || points <= 0) return;
            _save.NehirYoluPoints += points;
            GameEvents.RaisePassPointsAdded(_save.NehirYoluPoints);
        }

        public void UnlockPremiumPass()
        {
            if (_save == null) return;
            _save.NehirYoluPremiumUnlocked = true;
            GameEvents.RaiseToast("Nehir Yolu Kraliyet Bileti açıldı!");
        }

        public ResourceBundle GetTierReward(int tier, bool premiumTrack)
        {
            int t = Mathf.Clamp(tier, 1, TotalTiers);
            if (!premiumTrack)
            {
                return new ResourceBundle(
                    gold: 100L * t,
                    wood: 40L * t,
                    diamonds: t % 5 == 0 ? 25 : 5,
                    heroShards: t % 10 == 0 ? 5 : 0
                );
            }
            return new ResourceBundle(
                gold: 250L * t,
                diamonds: t % 5 == 0 ? 75 : 20,
                forgeStones: 4L * t,
                heroShards: t % 5 == 0 ? 8 : 2
            );
        }

        public bool TryClaimTier(int tier, bool premiumTrack)
        {
            if (_save == null || tier < 1 || tier > CurrentTier) return false;
            if (premiumTrack && !_save.NehirYoluPremiumUnlocked) return false;

            var list = premiumTrack ? _save.ClaimedPremiumPassTiers : _save.ClaimedFreePassTiers;
            if (list.Contains(tier)) return false;

            list.Add(tier);
            var reward = GetTierReward(tier, premiumTrack);
            GameManager.Instance.Resources.AddBundle(reward);
            GameManager.Instance.Audio?.PlaySfx("coin");
            return true;
        }
    }
}
