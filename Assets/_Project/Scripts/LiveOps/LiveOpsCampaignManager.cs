using System;
using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.Heroes;
using RiverLord.Monetization;
using RiverLord.Village;

namespace RiverLord.LiveOps
{
    public sealed class PowerMilestoneDef
    {
        public int Power;
        public string RewardTr;
        public int Tickets;
        public int SpeedupMin5;
        public int EnergyPotions;
        public int ResourceChests;
    }

    public sealed class NewcomerTaskDef
    {
        public string Id;
        public int Day;
        public string Group;
        public string TitleTr;
        public int Points;
        public Func<bool> Complete;
    }

    /// <summary>
    /// Right-rail live-ops: Nehir Şafağı, İlk Yükleme, builder carousel, Değerli Etkinlik, 7-day path.
    /// </summary>
    public sealed class LiveOpsCampaignManager : MonoBehaviour
    {
        public static LiveOpsCampaignManager Instance { get; private set; }

        public static readonly int[] PowerMarks = { 32000, 95000, 190000, 480000, 800000, 1150000, 4600000 };
        public const int PowerGoal = 4600000;

        private RiverLordSaveData _save;
        private readonly List<NewcomerTaskDef> _tasks = new List<NewcomerTaskDef>();

        public static readonly string[] BuilderCarouselSkus =
        {
            IAPCatalog.TwinDragonBrooch,
            IAPCatalog.BuilderQueue,
            IAPCatalog.BuilderHammer
        };

        public static readonly string[] ValuableSkus =
        {
            IAPCatalog.ValuableSpecial,
            IAPCatalog.ValuablePrecious,
            IAPCatalog.ValuableMagnificent
        };

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            if (_save.PowerEventEndUtcTicks <= UtcClock.UtcTicks)
            {
                _save.PowerEventEndUtcTicks = UtcClock.Now.AddDays(7).UtcTicks;
            }
            TickNewcomerLogin();
            BuildTasks();
        }

        public double PowerEventRemaining => _save == null ? 0 : UtcClock.RemainingSeconds(_save.PowerEventEndUtcTicks);

        public PowerMilestoneDef GetPowerMilestone(int power)
        {
            return power switch
            {
                32000 => new PowerMilestoneDef { Power = power, RewardTr = "2 Çağrı Bileti", Tickets = 2 },
                95000 => new PowerMilestoneDef { Power = power, RewardTr = "2× 5dk İnşa Hızlandırma", SpeedupMin5 = 2 },
                190000 => new PowerMilestoneDef { Power = power, RewardTr = "50 Enerji İksiri", EnergyPotions = 1 },
                480000 => new PowerMilestoneDef { Power = power, RewardTr = "Kaynak Sandığı", ResourceChests = 1 },
                800000 => new PowerMilestoneDef { Power = power, RewardTr = "4 Çağrı Bileti + Sandık", Tickets = 4, ResourceChests = 1 },
                1150000 => new PowerMilestoneDef { Power = power, RewardTr = "3× 5dk Hızlandırma + İksir", SpeedupMin5 = 3, EnergyPotions = 1 },
                _ => new PowerMilestoneDef { Power = power, RewardTr = "Büyük kahraman sandığı", Tickets = 10, ResourceChests = 3, SpeedupMin5 = 4 }
            };
        }

        public bool IsPowerClaimed(int power) => _save?.ClaimedPowerMilestones != null && _save.ClaimedPowerMilestones.Contains(power);

        public bool TryClaimPower(int power, out string reason)
        {
            reason = null;
            int current = LordVitalsManager.Instance?.GetCombatPower() ?? 0;
            if (current < power)
            {
                reason = "Bu güç eşiği henüz aşılmadı.";
                return false;
            }
            if (IsPowerClaimed(power))
            {
                reason = "Bu eşik ödülü alındı.";
                return false;
            }

            var def = GetPowerMilestone(power);
            _save.ClaimedPowerMilestones.Add(power);
            GrantLiveReward(def.Tickets, def.SpeedupMin5, def.EnergyPotions, def.ResourceChests, 0, 0);
            GameEvents.RaiseToast($"Nehir Şafağı: {def.RewardTr} alındı.");
            return true;
        }

        public bool FirstPurchaseOwned => StoreManager.Instance != null && StoreManager.Instance.HasPurchased(IAPCatalog.StarterLord);

        public int FirstPurchaseUnlockedDay
        {
            get
            {
                if (_save == null || string.IsNullOrEmpty(_save.FirstPurchaseUtcDate)) return FirstPurchaseOwned ? 1 : 0;
                if (!DateTime.TryParse(_save.FirstPurchaseUtcDate, out var start)) return 1;
                int days = (int)(UtcClock.Now.UtcDateTime.Date - start.Date).TotalDays + 1;
                return Mathf.Clamp(days, 1, 3);
            }
        }

        public bool IsFirstPurchaseDayClaimed(int day) =>
            _save?.ClaimedFirstPurchaseDays != null && _save.ClaimedFirstPurchaseDays.Contains(day);

        public bool TryBuyFirstPurchase(Action onDone)
        {
            StoreManager.Instance?.Purchase(IAPCatalog.StarterLord, (ok, _) =>
            {
                if (ok) NoteFirstPurchase();
                onDone?.Invoke();
            });
            return true;
        }

        public void NoteFirstPurchase()
        {
            if (_save == null) return;
            if (string.IsNullOrEmpty(_save.FirstPurchaseUtcDate))
            {
                _save.FirstPurchaseUtcDate = UtcClock.TodayKey;
            }
            TryClaimFirstPurchaseDay(1, out _);
        }

        public bool TryClaimFirstPurchaseDay(int day, out string reason)
        {
            reason = null;
            if (!FirstPurchaseOwned)
            {
                reason = "Önce İlk Yükleme paketini al.";
                return false;
            }
            if (day > FirstPurchaseUnlockedDay)
            {
                reason = $"Gün {day} ödülü henüz açılmadı.";
                return false;
            }
            if (IsFirstPurchaseDayClaimed(day))
            {
                reason = "Bu günün hediyesi alındı.";
                return false;
            }

            _save.ClaimedFirstPurchaseDays.Add(day);
            var heroes = GameManager.Instance.Heroes;
            if (day == 1)
            {
                heroes?.EnsureRuntimeHeroes();
                UnlockHero("alparslan");
                GameManager.Instance.Resources.Add(ResourceType.Diamonds, 100);
                GameEvents.RaiseToast("Gün 1: UR Lord ve 100 elmas indi.");
            }
            else if (day == 2)
            {
                _save.SummonTickets += 10;
                _save.AvatarFrameUnlocked = true;
                GameEvents.RaiseToast("Gün 2: 10 çağrı bileti ve avatar çerçevesi.");
            }
            else
            {
                _save.HeroXp += 100000;
                GameEvents.RaiseToast("Gün 3: 100K EXP iksiri.");
            }
            GameManager.Instance.Audio?.PlaySfx("coin");
            return true;
        }

        public bool ValuableOwned => !string.IsNullOrEmpty(_save?.ValuableBundleChosenSku);

        public bool TryBuyValuable(string sku, Action onDone)
        {
            if (ValuableOwned && _save.ValuableBundleChosenSku != sku)
            {
                GameEvents.RaiseToast("Dikkatli seç! Yalnızca bir Paket satın alabilirsin.");
                onDone?.Invoke();
                return false;
            }
            StoreManager.Instance?.Purchase(sku, (ok, _) =>
            {
                if (ok)
                {
                    _save.ValuableBundleChosenSku = sku;
                    TryClaimValuableDay(1, out string _);
                }
                onDone?.Invoke();
            });
            return true;
        }

        public int ValuableUnlockedDay
        {
            get
            {
                if (!ValuableOwned) return 0;
                return FirstPurchaseUnlockedDay > 0 ? Mathf.Clamp(GameManager.Instance?.LordshipDay ?? 1, 1, 3) : 1;
            }
        }

        public bool TryClaimValuableDay(int day, out string reason)
        {
            reason = null;
            if (!ValuableOwned)
            {
                reason = "Önce bir Değerli paket seç.";
                return false;
            }
            if (_save.ClaimedValuableBundleDays.Contains(day))
            {
                reason = "Bu gün alındı.";
                return false;
            }
            _save.ClaimedValuableBundleDays.Add(day);
            int gems = day == 1 ? 200 : 80;
            GameManager.Instance.Resources.Add(ResourceType.Diamonds, gems);
            GameManager.Instance.Resources.Add(ResourceType.Wood, 10000);
            GameManager.Instance.Resources.Add(ResourceType.Food, 10000);
            _save.SummonTickets += day == 1 ? 5 : 2;
            _save.HeroXp += 8000;
            VipManager.Instance?.AddXp(80);
            if (day == 1) UnlockHero("alparslan");
            GameEvents.RaiseToast($"Değerli Etkinlik {day}. gün ödülü alındı.");
            return true;
        }

        public void TickNewcomerLogin()
        {
            if (_save == null) return;
            if (_save.LastNewcomerLoginDate == UtcClock.TodayKey) return;
            _save.LastNewcomerLoginDate = UtcClock.TodayKey;
            _save.NewcomerLoginDays = Mathf.Min(7, _save.NewcomerLoginDays + 1);
            _save.NewcomerPathDay = Mathf.Clamp(_save.NewcomerLoginDays, 1, 7);
            _save.NewcomerPathPoints += 10;
        }

        public IReadOnlyList<NewcomerTaskDef> Tasks
        {
            get
            {
                if (_tasks.Count == 0) BuildTasks();
                return _tasks;
            }
        }

        public bool IsNewcomerTaskClaimed(string id) =>
            _save?.ClaimedNewcomerTasks != null && _save.ClaimedNewcomerTasks.Contains(id);

        public bool TryClaimNewcomerTask(string id, out string reason)
        {
            reason = null;
            var task = FindTask(id);
            if (task == null)
            {
                reason = "Görev yok.";
                return false;
            }
            if (task.Day > (_save?.NewcomerPathDay ?? 1))
            {
                reason = $"Gün {task.Day} henüz kilitli.";
                return false;
            }
            if (IsNewcomerTaskClaimed(id))
            {
                reason = "Görev alındı.";
                return false;
            }
            if (task.Complete == null || !task.Complete())
            {
                reason = "Görev henüz bitmedi.";
                return false;
            }
            _save.ClaimedNewcomerTasks.Add(id);
            _save.NewcomerPathPoints += task.Points;
            GameManager.Instance.Resources.Add(ResourceType.Diamonds, 8);
            GameEvents.RaiseToast($"+{task.Points} Nehir Yolu puanı");
            return true;
        }

        public bool TryClaimNewcomerMilestone(int mark, out string reason)
        {
            reason = null;
            if ((_save?.NewcomerPathPoints ?? 0) < mark)
            {
                reason = "Puan henüz yetmedi.";
                return false;
            }
            if (_save.ClaimedNewcomerMilestones.Contains(mark))
            {
                reason = "Bu sandık alındı.";
                return false;
            }
            _save.ClaimedNewcomerMilestones.Add(mark);
            if (mark >= 700)
            {
                UnlockHero("alparslan");
                _save.SummonTickets += 5;
                GameEvents.RaiseToast("Büyük kahraman sandığı açıldı!");
            }
            else
            {
                GameManager.Instance.Resources.Add(ResourceType.Diamonds, mark / 5);
                _save.HeroXp += mark * 20;
                GameEvents.RaiseToast($"Nehir Yolu {mark} sandığı alındı.");
            }
            return true;
        }

        public int NewcomerPoints => _save?.NewcomerPathPoints ?? 0;
        public int NewcomerDay => Mathf.Clamp(_save?.NewcomerPathDay ?? 1, 1, 7);

        public bool RightRailVisible(string id)
        {
            int hq = GameManager.Instance?.Buildings?.GetLevel("riverhold_inn") ?? 1;
            return id switch
            {
                "first" => !FirstPurchaseOwned || FirstPurchaseUnlockedDay < 3 || !IsFirstPurchaseDayClaimed(3),
                "special" => true,
                "valuable" => hq >= 2 || FirstPurchaseOwned,
                "path" => hq >= 2,
                _ => true
            };
        }

        private void BuildTasks()
        {
            _tasks.Clear();
            for (int day = 1; day <= 7; day++)
            {
                int d = day;
                _tasks.Add(Task($"login_{d}", d, "login", $"Gün {d} giriş yap", 10, () => (_save?.NewcomerLoginDays ?? 0) >= d));
                _tasks.Add(Task($"hq_{d}", d, "build", $"Beylik Konağı Sv.{d + 1}", 20, () => (GameManager.Instance?.Buildings?.GetLevel("riverhold_inn") ?? 0) >= d + 1));
                _tasks.Add(Task($"adv_{d}", d, "adventure", d == 1 ? "Bir binayı yükselt" : $"Sefer {d} veya kahraman güçlendir", 15,
                    () => (GameManager.Instance?.Expeditions?.HighestClearedStage ?? 0) >= Math.Max(0, d - 1)
                          || (GameManager.Instance?.Heroes?.GetTotalSquadPower() ?? 0) >= 40 + d * 4));
            }
        }

        private NewcomerTaskDef FindTask(string id)
        {
            var all = Tasks;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Id == id) return all[i];
            }
            return null;
        }

        private static NewcomerTaskDef Task(string id, int day, string group, string title, int points, Func<bool> complete)
        {
            return new NewcomerTaskDef { Id = id, Day = day, Group = group, TitleTr = title, Points = points, Complete = complete };
        }

        private void GrantLiveReward(int tickets, int speed5, int energyPots, int chests, int gems, int xp)
        {
            if (_save == null) return;
            _save.SummonTickets += tickets;
            _save.EnergyPotions += energyPots;
            _save.ResourceChests += chests;
            _save.HeroXp += xp;
            if (speed5 > 0) GameManager.Instance.SpeedUps.Add(SpeedUpKind.Min5, speed5);
            if (gems > 0) GameManager.Instance.Resources.Add(ResourceType.Diamonds, gems);
        }

        private static void UnlockHero(string heroId)
        {
            var heroes = GameManager.Instance?.Heroes;
            heroes?.EnsureRuntimeHeroes();
            var entry = heroes?.GetEntry(heroId);
            if (entry == null) return;
            if (!entry.Unlocked)
            {
                entry.Unlocked = true;
                GameEvents.RaiseHeroUpdated(heroId, entry.Level, entry.Stars);
            }
        }
    }
}
