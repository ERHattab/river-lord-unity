using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;
using RiverLord.Economy;

namespace RiverLord.Village
{
    public sealed class MailInboxManager : MonoBehaviour
    {
        public static MailInboxManager Instance { get; private set; }

        private RiverLordSaveData _save;

        private void Awake() => Instance = this;

        private void OnEnable()
        {
            GameEvents.OnExpeditionFinished += HandleExpedition;
            GameEvents.OnBuildingMilestoneReached += HandleMilestone;
        }

        private void OnDisable()
        {
            GameEvents.OnExpeditionFinished -= HandleExpedition;
            GameEvents.OnBuildingMilestoneReached -= HandleMilestone;
        }

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            EnsureWelcomeMail();
        }

        public IReadOnlyList<MailSaveEntry> Inbox => _save?.Mail;

        public int UnreadCount
        {
            get
            {
                if (_save?.Mail == null) return 0;
                int n = 0;
                for (int i = 0; i < _save.Mail.Count; i++)
                {
                    if (!_save.Mail[i].Read || !_save.Mail[i].Claimed && HasReward(_save.Mail[i])) n++;
                }
                return n;
            }
        }

        public void EnsureWelcomeMail()
        {
            if (_save == null) return;
            if (Find("mail_welcome") != null) return;
            Push(new MailSaveEntry
            {
                Id = "mail_welcome",
                TitleTr = "Nehir Beyliği'ne hoş geldin",
                BodyTr = "Ocak yandı. Bu hediye ilk gününü ayakta tutsun.",
                Kind = "system",
                Gold = 180,
                Wood = 80,
                Food = 90,
                Diamonds = 40,
                HeroXp = 800,
                SummonTickets = 1,
                CreatedUtcTicks = UtcClock.UtcTicks
            });
        }

        public void PushBattleReport(int stage, bool victory)
        {
            if (_save == null) return;
            Push(new MailSaveEntry
            {
                Id = "mail_battle_" + stage + "_" + UtcClock.UtcTicks,
                TitleTr = victory ? $"Sefer {stage} zafer raporu" : $"Sefer {stage} geri çekilme",
                BodyTr = victory
                    ? "Birliklerin vadiyi tuttu. Ganimet sandığı postaya düştü."
                    : "Yaralılar şifa ocağına alındı. Toparlanıp yeniden dene.",
                Kind = "battle",
                Gold = victory ? 120 + stage * 8 : 30,
                Wood = victory ? 40 : 10,
                Diamonds = victory ? 8 : 0,
                HeroXp = victory ? 220 : 60,
                CreatedUtcTicks = UtcClock.UtcTicks
            });
        }

        public void PushWorldBattleReport(RiverLord.WorldMap.WorldNodeDef node, bool victory, ResourceBundle loot, string reportBody)
        {
            if (_save == null || node == null) return;
            Push(new MailSaveEntry
            {
                Id = "mail_world_" + node.Id + "_" + UtcClock.UtcTicks,
                TitleTr = victory ? $"Savaş Raporu — {node.TitleTr}" : $"Savaş Raporu — {node.TitleTr} çekilmesi",
                BodyTr = string.IsNullOrEmpty(reportBody)
                    ? (victory ? "Birlik zaferle döndü. Ganimet postada." : "Birlik geri çekildi. Yaralılar toparlanıyor.")
                    : reportBody,
                Kind = node.Kind == RiverLord.WorldMap.WorldNodeKind.Boss ? "boss" : "battle",
                Gold = loot.Gold,
                Wood = loot.Wood,
                Stone = loot.Stone,
                Food = loot.Food,
                Diamonds = loot.Diamonds,
                HeroShards = loot.HeroShards,
                SummonTickets = victory && node.Kind == RiverLord.WorldMap.WorldNodeKind.Boss ? 1 : 0,
                SpeedupMin5 = victory && node.Kind == RiverLord.WorldMap.WorldNodeKind.Fortress ? 1 : 0,
                CreatedUtcTicks = UtcClock.UtcTicks
            });
        }

        public void PushBossLoot(int stage)
        {
            if (_save == null) return;
            Push(new MailSaveEntry
            {
                Id = "mail_boss_" + stage + "_" + UtcClock.UtcTicks,
                TitleTr = "Boss ganimeti",
                BodyTr = "Kaynak bekçisi düştü. Sandık ve çağrı bileti seni bekliyor.",
                Kind = "boss",
                Diamonds = 25,
                HeroShards = 6,
                SummonTickets = 1,
                SpeedupMin5 = 1,
                CreatedUtcTicks = UtcClock.UtcTicks
            });
        }

        public void PushSystem(string title, string body, ResourceBundle reward)
        {
            if (_save == null) return;
            Push(new MailSaveEntry
            {
                Id = "mail_sys_" + UtcClock.UtcTicks,
                TitleTr = title,
                BodyTr = body,
                Kind = "system",
                Gold = reward.Gold,
                Wood = reward.Wood,
                Stone = reward.Stone,
                Food = reward.Food,
                Diamonds = reward.Diamonds,
                HeroShards = reward.HeroShards,
                CreatedUtcTicks = UtcClock.UtcTicks
            });
        }

        public bool TryClaim(string mailId, out string reason)
        {
            reason = null;
            var mail = Find(mailId);
            if (mail == null)
            {
                reason = "Mektup bulunamadı.";
                return false;
            }
            mail.Read = true;
            if (mail.Claimed)
            {
                reason = "Bu mektubun ödülü alındı.";
                return false;
            }
            Grant(mail);
            mail.Claimed = true;
            RiverLord.Feel.GameFeelManager.Instance?.Collect();
            return true;
        }

        public int ClaimAll()
        {
            if (_save?.Mail == null) return 0;
            int claimed = 0;
            for (int i = 0; i < _save.Mail.Count; i++)
            {
                var mail = _save.Mail[i];
                mail.Read = true;
                if (mail.Claimed || !HasReward(mail)) continue;
                Grant(mail);
                mail.Claimed = true;
                claimed++;
            }
            if (claimed > 0)
            {
                RiverLord.Feel.GameFeelManager.Instance?.Collect();
                GameEvents.RaiseToast($"{claimed} mektup ödülü alındı.");
            }
            else GameEvents.RaiseToast("Alınacak posta ödülü yok.");
            return claimed;
        }

        public void MarkRead(string mailId)
        {
            var mail = Find(mailId);
            if (mail != null) mail.Read = true;
        }

        private void HandleExpedition(int stage, bool victory)
        {
            PushBattleReport(stage, victory);
            if (victory && stage % 10 == 0) PushBossLoot(stage);
        }

        private void HandleMilestone(string buildingId, int level)
        {
            PushSystem(
                "İnşa dönüm noktası",
                $"{buildingId} Sv.{level} oldu. Beylik sandığı postaya düştü.",
                new ResourceBundle(gold: 80, diamonds: 10));
        }

        private void Push(MailSaveEntry mail)
        {
            _save.Mail.Insert(0, mail);
            if (_save.Mail.Count > 40) _save.Mail.RemoveAt(_save.Mail.Count - 1);
        }

        private MailSaveEntry Find(string id)
        {
            if (_save?.Mail == null) return null;
            for (int i = 0; i < _save.Mail.Count; i++)
            {
                if (_save.Mail[i].Id == id) return _save.Mail[i];
            }
            return null;
        }

        public static bool HasReward(MailSaveEntry mail)
        {
            if (mail == null) return false;
            return mail.Gold > 0 || mail.Wood > 0 || mail.Stone > 0 || mail.Food > 0
                || mail.Diamonds > 0 || mail.HeroShards > 0 || mail.SummonTickets > 0
                || mail.HeroXp > 0 || mail.Energy > 0 || mail.SpeedupMin5 > 0;
        }

        private static void Grant(MailSaveEntry mail)
        {
            var gm = GameManager.Instance;
            if (gm == null || mail == null) return;
            gm.Resources?.AddBundle(new ResourceBundle(
                gold: mail.Gold, wood: mail.Wood, stone: mail.Stone, food: mail.Food,
                diamonds: mail.Diamonds, heroShards: mail.HeroShards));
            if (mail.SummonTickets > 0 && SaveManager.Instance?.Data != null)
                SaveManager.Instance.Data.SummonTickets += mail.SummonTickets;
            if (mail.HeroXp > 0 && SaveManager.Instance?.Data != null)
                SaveManager.Instance.Data.HeroXp += mail.HeroXp;
            if (mail.Energy > 0) LordVitalsManager.Instance?.AddEnergy(mail.Energy);
            if (mail.SpeedupMin5 > 0) gm.SpeedUps?.Add(SpeedUpKind.Min5, mail.SpeedupMin5);
        }
    }
}
