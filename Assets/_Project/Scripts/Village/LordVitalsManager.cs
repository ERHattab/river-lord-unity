using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Village
{
    /// <summary>
    /// Lord energy regen and live combat power from buildings, heroes, research, and territory.
    /// </summary>
    public sealed class LordVitalsManager : MonoBehaviour
    {
        public const int EnergyRegenSeconds = 180;

        public static LordVitalsManager Instance { get; private set; }

        private RiverLordSaveData _save;
        private float _tick;

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            TickEnergy();
        }

        private void Update()
        {
            _tick += Time.unscaledDeltaTime;
            if (_tick < 1f) return;
            _tick = 0f;
            TickEnergy();
        }

        public int Energy => _save != null ? _save.Energy : 120;
        public int MaxEnergy => _save != null ? Mathf.Max(1, _save.MaxEnergy) : 120;
        public int LordLevel => _save != null ? Mathf.Max(1, _save.LordLevel) : 1;
        public int LordExp => _save?.LordExp ?? 0;
        public int LordExpToNext => 80 + LordLevel * 40;

        public int AddLordExp(int amount)
        {
            if (_save == null || amount <= 0) return 0;
            _save.LordExp += amount;
            int gained = 0;
            while (_save.LordExp >= LordExpToNext && _save.LordLevel < 60)
            {
                _save.LordExp -= LordExpToNext;
                _save.LordLevel++;
                _save.MaxEnergy += 2;
                _save.Energy = _save.MaxEnergy;
                gained++;
            }
            return gained;
        }

        public void TickEnergy()
        {
            if (_save == null) return;
            if (_save.Energy >= _save.MaxEnergy)
            {
                _save.LastEnergyRegenUtcTicks = UtcClock.UtcTicks;
                return;
            }

            double elapsed = UtcClock.SecondsSince(_save.LastEnergyRegenUtcTicks);
            int gained = (int)(elapsed / EnergyRegenSeconds);
            if (gained <= 0) return;
            _save.Energy = Mathf.Min(_save.MaxEnergy, _save.Energy + gained);
            _save.LastEnergyRegenUtcTicks = UtcClock.Now.AddSeconds(-(elapsed % EnergyRegenSeconds)).UtcTicks;
        }

        public bool TrySpendEnergy(int amount, out string reason)
        {
            reason = null;
            TickEnergy();
            if (_save == null)
            {
                reason = "Enerji kaydı hazır değil.";
                return false;
            }
            if (_save.Energy < amount)
            {
                reason = "Yetersiz enerji. Çanta'dan enerji iksiri kullan.";
                return false;
            }
            _save.Energy -= amount;
            return true;
        }

        public void AddEnergy(int amount)
        {
            if (_save == null || amount <= 0) return;
            TickEnergy();
            _save.Energy = Mathf.Min(_save.MaxEnergy + 80, _save.Energy + amount);
        }

        public int GetCombatPower()
        {
            var gm = GameManager.Instance;
            if (gm == null) return 0;

            int power = 0;
            if (gm.Buildings != null)
            {
                string[] ids = { "well", "camp", "mill", "levee", "watchtower", "forge" };
                for (int i = 0; i < ids.Length; i++)
                {
                    int lvl = gm.Buildings.GetLevel(ids[i]);
                    int workers = gm.Buildings.GetAssignedWorkers(ids[i]);
                    power += lvl * 4200 + workers * 380;
                }
            }

            if (gm.Heroes != null)
            {
                power += gm.Heroes.GetTotalSquadPower() * 180;
            }

            if (gm.Research != null)
            {
                var catalog = gm.Research.Catalog;
                for (int i = 0; i < catalog.Count; i++)
                {
                    if (catalog[i] == null) continue;
                    power += gm.Research.GetLevel(catalog[i].techId) * 860;
                }
            }

            if (gm.Territory != null) power += gm.Territory.CurrentStage * 2600;
            return Mathf.Max(0, power);
        }

        public string FormatPower()
        {
            return GetCombatPower().ToString("N0");
        }
    }
}
