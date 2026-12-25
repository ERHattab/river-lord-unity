using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;

namespace RiverLord.Economy
{
    public enum SpeedUpKind
    {
        Min1 = 0,
        Min5 = 1,
        Min15 = 2,
        Hour1 = 3,
        Hour3 = 4,
        Hour8 = 5
    }

    /// <summary>
    /// Manages 1m, 5m, 15m, 1h, 3h, and 8h speed-up cards with single and bulk consumption.
    /// </summary>
    public sealed class SpeedUpInventory : MonoBehaviour
    {
        private RiverLordSaveData _save;

        public void SyncFromSave(RiverLordSaveData save)
        {
            _save = save;
            foreach (SpeedUpKind kind in Enum.GetValues(typeof(SpeedUpKind)))
            {
                if (FindEntry(kind) == null)
                {
                    _save.SpeedUps.Add(new SpeedUpSaveEntry { Kind = kind, Count = 0 });
                }
            }
        }

        public static double GetDurationSeconds(SpeedUpKind kind)
        {
            return kind switch
            {
                SpeedUpKind.Min1 => 60.0,
                SpeedUpKind.Min5 => 300.0,
                SpeedUpKind.Min15 => 900.0,
                SpeedUpKind.Hour1 => 3600.0,
                SpeedUpKind.Hour3 => 10800.0,
                SpeedUpKind.Hour8 => 28800.0,
                _ => 60.0
            };
        }

        public static string GetDisplayName(SpeedUpKind kind)
        {
            return kind switch
            {
                SpeedUpKind.Min1 => "1 dk Hızlandırma",
                SpeedUpKind.Min5 => "5 dk Hızlandırma",
                SpeedUpKind.Min15 => "15 dk Hızlandırma",
                SpeedUpKind.Hour1 => "1 sa Hızlandırma",
                SpeedUpKind.Hour3 => "3 sa Hızlandırma",
                SpeedUpKind.Hour8 => "8 sa Hızlandırma",
                _ => "Hızlandırma"
            };
        }

        public int GetCount(SpeedUpKind kind)
        {
            var entry = FindEntry(kind);
            return entry != null ? entry.Count : 0;
        }

        public void Add(SpeedUpKind kind, int amount)
        {
            if (_save == null || amount <= 0) return;
            var entry = FindEntry(kind);
            if (entry == null)
            {
                entry = new SpeedUpSaveEntry { Kind = kind, Count = 0 };
                _save.SpeedUps.Add(entry);
            }
            entry.Count += amount;
            GameEvents.RaiseSpeedUpChanged(kind, entry.Count);
        }

        public bool TryConsume(SpeedUpKind kind, int quantity, out double totalSecondsRemoved)
        {
            totalSecondsRemoved = 0.0;
            if (_save == null || quantity <= 0) return false;
            var entry = FindEntry(kind);
            if (entry == null || entry.Count < quantity) return false;

            entry.Count -= quantity;
            totalSecondsRemoved = GetDurationSeconds(kind) * quantity;
            GameEvents.RaiseSpeedUpChanged(kind, entry.Count);
            return true;
        }

        /// <summary>
        /// Bulk-uses cards from largest to smallest without wasting big cards unnecessarily,
        /// returning total seconds shaved off.
        /// </summary>
        public double ConsumeOptimalBulk(double remainingSeconds)
        {
            if (_save == null || remainingSeconds <= 0.0) return 0.0;
            double removed = 0.0;
            SpeedUpKind[] descending =
            {
                SpeedUpKind.Hour8, SpeedUpKind.Hour3, SpeedUpKind.Hour1,
                SpeedUpKind.Min15, SpeedUpKind.Min5, SpeedUpKind.Min1
            };

            foreach (var kind in descending)
            {
                double cardSec = GetDurationSeconds(kind);
                int available = GetCount(kind);
                if (available <= 0) continue;

                int needed = (int)Math.Floor((remainingSeconds - removed) / cardSec);
                if (needed <= 0) continue;

                int toUse = Math.Min(available, needed);
                if (TryConsume(kind, toUse, out double shaved))
                {
                    removed += shaved;
                }
            }

            // If still remaining and we have a small card, consume 1 smallest available card
            if (remainingSeconds - removed > 0.0)
            {
                for (int i = descending.Length - 1; i >= 0; i--)
                {
                    if (GetCount(descending[i]) > 0 && TryConsume(descending[i], 1, out double shaved))
                    {
                        removed += shaved;
                        break;
                    }
                }
            }

            return removed;
        }

        private SpeedUpSaveEntry FindEntry(SpeedUpKind kind)
        {
            if (_save?.SpeedUps == null) return null;
            for (int i = 0; i < _save.SpeedUps.Count; i++)
            {
                if (_save.SpeedUps[i].Kind == kind) return _save.SpeedUps[i];
            }
            return null;
        }
    }
}
