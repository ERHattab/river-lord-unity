using UnityEngine;
using UnityEngine.UI;
using RiverLord.Art;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.LiveOps;
using RiverLord.Monetization;
using RiverLord.Presentation;
using RiverLord.Story;
using RiverLord.UI;

namespace RiverLord.UI
{
    public sealed class LiveOpsScreens : MonoBehaviour
    {
        private Transform _root;
        private bool _built;
        private GameObject _power;
        private GameObject _first;
        private GameObject _builder;
        private GameObject _valuable;
        private GameObject _path;
        private Transform _powerList;
        private Text _powerHead;
        private Text _firstBody;
        private Text _builderBody;
        private Text _valuableBody;
        private Text _pathBody;
        private Transform _pathList;
        private Image _firstHero;
        private Image _valuableHero;
        private int _firstDay = 1;
        private int _builderIndex = 1;
        private int _valuableIndex;
        private int _valuableDay = 1;
        private int _pathTop;
        private int _pathDay = 1;
        private string _pathGroup = "login";
        private Text _firstBuyLabel;
        private Text _builderBuyLabel;
        private Text _valuableBuyLabel;

        public void EnsureBuilt(Transform root)
        {
            if (_built || root == null) return;
            _built = true;
            _root = root;
            BuildPower();
            BuildFirst();
            BuildBuilder();
            BuildValuable();
            BuildPath();
            CloseAll();
        }

        public void CloseAll()
        {
            VillageUiKit.SetActive(_power, false);
            VillageUiKit.SetActive(_first, false);
            VillageUiKit.SetActive(_builder, false);
            VillageUiKit.SetActive(_valuable, false);
            VillageUiKit.SetActive(_path, false);
        }

        public void RefreshOpen()
        {
            if (_power != null && _power.activeSelf) RefreshPower();
            if (_builder != null && _builder.activeSelf) RefreshBuilder();
            if (_path != null && _path.activeSelf) RefreshPath();
        }

        public void ShowPowerEvent() { CloseAll(); VillageUiKit.SetActive(_power, true); RefreshPower(); }
        public void ShowFirstPurchase() { CloseAll(); VillageUiKit.SetActive(_first, true); RefreshFirst(); }
        public void ShowBuilderCarousel() { CloseAll(); VillageUiKit.SetActive(_builder, true); RefreshBuilder(); }
        public void ShowValuable() { CloseAll(); VillageUiKit.SetActive(_valuable, true); RefreshValuable(); }
        public void ShowNewcomer() { CloseAll(); VillageUiKit.SetActive(_path, true); RefreshPath(); }

        private void BuildPower()
        {
            _power = Sheet("PowerEvent", "Nehir Şafağı", out _powerHead);
            VillageUiKit.Scroll(_power.transform, "PowerScroll", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.70f), out var content);
            _powerList = content;
        }

        private void BuildFirst()
        {
            _first = Sheet("FirstPurchase", "İlk Yükleme", out _firstBody);
            _firstHero = VillageUiKit.Image(_first.transform, "UR", new Vector2(0.08f, 0.42f), new Vector2(0.42f, 0.86f), HeroFallback());
            VillageUiKit.Button(_first.transform, "D1", "GÜN 1", new Vector2(0.46f, 0.74f), new Vector2(0.92f, 0.84f), () => { _firstDay = 1; RefreshFirst(); }, VillageUiKit.Wood, 13);
            VillageUiKit.Button(_first.transform, "D2", "GÜN 2 (Hediye)", new Vector2(0.46f, 0.62f), new Vector2(0.92f, 0.72f), () => { _firstDay = 2; RefreshFirst(); }, VillageUiKit.Wood, 13);
            VillageUiKit.Button(_first.transform, "D3", "GÜN 3 (Hediye)", new Vector2(0.46f, 0.50f), new Vector2(0.92f, 0.60f), () => { _firstDay = 3; RefreshFirst(); }, VillageUiKit.Wood, 13);
            var buy = VillageUiKit.Button(_first.transform, "Buy", "$0.99 / ₺52,99", new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.20f), BuyOrClaimFirst, VillageUiKit.Gold, 16);
            _firstBuyLabel = buy.GetComponentInChildren<Text>();
        }

        private void BuildBuilder()
        {
            _builder = Sheet("BuilderCarousel", "SSR İnşaatçı Paketi", out _builderBody);
            VillageUiKit.Button(_builder.transform, "Prev", "<", new Vector2(0.06f, 0.46f), new Vector2(0.16f, 0.58f), () => { _builderIndex = (_builderIndex + 2) % 3; RefreshBuilder(); }, VillageUiKit.Wood, 20);
            VillageUiKit.Button(_builder.transform, "Next", ">", new Vector2(0.84f, 0.46f), new Vector2(0.94f, 0.58f), () => { _builderIndex = (_builderIndex + 1) % 3; RefreshBuilder(); }, VillageUiKit.Wood, 20);
            VillageUiKit.Button(_builder.transform, "C0", "İkiz Ejder Broşu", new Vector2(0.04f, 0.22f), new Vector2(0.34f, 0.32f), () => { _builderIndex = 0; RefreshBuilder(); }, VillageUiKit.Slate, 11);
            VillageUiKit.Button(_builder.transform, "C1", "SSR İnşaatçı", new Vector2(0.35f, 0.22f), new Vector2(0.65f, 0.32f), () => { _builderIndex = 1; RefreshBuilder(); }, VillageUiKit.Slate, 11);
            VillageUiKit.Button(_builder.transform, "C2", "İnşaatçı Çekici", new Vector2(0.66f, 0.22f), new Vector2(0.96f, 0.32f), () => { _builderIndex = 2; RefreshBuilder(); }, VillageUiKit.Slate, 11);
            var buy = VillageUiKit.Button(_builder.transform, "Buy", "Satın Al", new Vector2(0.18f, 0.06f), new Vector2(0.82f, 0.18f), BuyBuilder, VillageUiKit.Gold, 16);
            _builderBuyLabel = buy.GetComponentInChildren<Text>();
        }

        private void BuildValuable()
        {
            _valuable = Sheet("ValuableEvent", "Değerli Etkinlik", out _valuableBody);
            _valuableHero = VillageUiKit.Image(_valuable.transform, "UR", new Vector2(0.06f, 0.48f), new Vector2(0.38f, 0.86f), HeroFallback());
            VillageUiKit.Button(_valuable.transform, "P0", "Özel Paket", new Vector2(0.42f, 0.74f), new Vector2(0.94f, 0.84f), () => { _valuableIndex = 0; RefreshValuable(); }, VillageUiKit.Wood, 13);
            VillageUiKit.Button(_valuable.transform, "P1", "Değerli Paket", new Vector2(0.42f, 0.62f), new Vector2(0.94f, 0.72f), () => { _valuableIndex = 1; RefreshValuable(); }, VillageUiKit.Wood, 13);
            VillageUiKit.Button(_valuable.transform, "P2", "Muhteşem Paket", new Vector2(0.42f, 0.50f), new Vector2(0.94f, 0.60f), () => { _valuableIndex = 2; RefreshValuable(); }, VillageUiKit.Wood, 13);
            VillageUiKit.Button(_valuable.transform, "Day1", "1. GÜN", new Vector2(0.08f, 0.36f), new Vector2(0.34f, 0.44f), () => { _valuableDay = 1; RefreshValuable(); }, VillageUiKit.Slate, 12);
            VillageUiKit.Button(_valuable.transform, "Day2", "2. GÜN", new Vector2(0.36f, 0.36f), new Vector2(0.64f, 0.44f), () => { _valuableDay = 2; RefreshValuable(); }, VillageUiKit.Slate, 12);
            VillageUiKit.Button(_valuable.transform, "Day3", "3. GÜN", new Vector2(0.66f, 0.36f), new Vector2(0.92f, 0.44f), () => { _valuableDay = 3; RefreshValuable(); }, VillageUiKit.Slate, 12);
            var buy = VillageUiKit.Button(_valuable.transform, "Buy", "Satın Al", new Vector2(0.10f, 0.16f), new Vector2(0.90f, 0.28f), BuyOrClaimValuable, VillageUiKit.Gold, 16);
            _valuableBuyLabel = buy.GetComponentInChildren<Text>();
            VillageUiKit.Label(_valuable.transform, "Warn", "Dikkatli seç! Yalnızca bir Paket satın alabilirsin.", 13, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.14f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
        }

        private void BuildPath()
        {
            _path = Sheet("NewcomerPath", "Nehir Yolu", out _pathBody);
            VillageUiKit.Button(_path.transform, "T0", "Nehir Yolu", new Vector2(0.04f, 0.82f), new Vector2(0.34f, 0.89f), () => { _pathTop = 0; RefreshPath(); }, VillageUiKit.Wood, 12);
            VillageUiKit.Button(_path.transform, "T1", "Nehir Bileti", new Vector2(0.35f, 0.82f), new Vector2(0.65f, 0.89f), () => { _pathTop = 1; RefreshPath(); }, VillageUiKit.Wood, 12);
            VillageUiKit.Button(_path.transform, "T2", "Nehir Arayışı", new Vector2(0.66f, 0.82f), new Vector2(0.96f, 0.89f), () => { _pathTop = 2; RefreshPath(); }, VillageUiKit.Wood, 12);
            for (int i = 1; i <= 7; i++)
            {
                int day = i;
                float x0 = 0.04f + (i - 1) * 0.13f;
                VillageUiKit.Button(_path.transform, "Day" + i, "Gün " + i, new Vector2(x0, 0.74f), new Vector2(x0 + 0.12f, 0.81f), () => SelectPathDay(day), VillageUiKit.Slate, 11);
            }
            VillageUiKit.Button(_path.transform, "GLogin", "Toplam Giriş", new Vector2(0.04f, 0.66f), new Vector2(0.34f, 0.73f), () => { _pathGroup = "login"; RefreshPath(); }, VillageUiKit.Wood, 11);
            VillageUiKit.Button(_path.transform, "GBuild", "Beylik Yükseltme", new Vector2(0.35f, 0.66f), new Vector2(0.65f, 0.73f), () => { _pathGroup = "build"; RefreshPath(); }, VillageUiKit.Wood, 11);
            VillageUiKit.Button(_path.transform, "GAdv", "Macera", new Vector2(0.66f, 0.66f), new Vector2(0.96f, 0.73f), () => { _pathGroup = "adventure"; RefreshPath(); }, VillageUiKit.Wood, 11);
            VillageUiKit.Scroll(_path.transform, "PathScroll", new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.58f), out var content);
            _pathList = content;
        }

        private GameObject Sheet(string name, string title, out Text body)
        {
            var go = VillageUiKit.Panel(_root, name, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.88f), VillageUiKit.SlateDeep);
            VillageUiKit.Label(go.transform, "Title", title, 22, new Vector2(0.06f, 0.90f), new Vector2(0.70f, 0.98f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(go.transform, "Close", "Kapat", new Vector2(0.74f, 0.90f), new Vector2(0.96f, 0.98f), CloseAll, VillageUiKit.Wood, 14);
            body = VillageUiKit.Label(go.transform, "Body", "", 15, new Vector2(0.08f, 0.70f), new Vector2(0.92f, 0.88f), TextAnchor.UpperLeft);
            go.SetActive(false);
            return go;
        }

        private void RefreshPower()
        {
            var live = LiveOpsCampaignManager.Instance;
            int power = RiverLord.Village.LordVitalsManager.Instance?.GetCombatPower() ?? 0;
            if (_powerHead != null)
            {
                _powerHead.text = $"Süre: {Format(live?.PowerEventRemaining ?? 0)}\nSavaş Gücü  {power:N0} / {LiveOpsCampaignManager.PowerGoal:N0}";
            }
            VillageUiKit.ClearChildren(_powerList);
            var marks = LiveOpsCampaignManager.PowerMarks;
            _powerList.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, marks.Length * 78f);
            for (int i = 0; i < marks.Length; i++)
            {
                int mark = marks[i];
                var def = live.GetPowerMilestone(mark);
                float yMax = 1f - i * 0.14f;
                var row = VillageUiKit.Panel(_powerList, "P" + mark, new Vector2(0.02f, yMax - 0.12f), new Vector2(0.98f, yMax), VillageUiKit.Slate);
                VillageUiKit.Label(row.transform, "T", $"{mark:N0}\n{def.RewardTr}", 13, new Vector2(0.04f, 0.08f), new Vector2(0.62f, 0.92f));
                bool reached = power >= mark;
                bool claimed = live.IsPowerClaimed(mark);
                VillageUiKit.Button(row.transform, "Act", claimed ? "Alındı" : reached ? "Topla" : "Git", new Vector2(0.66f, 0.18f), new Vector2(0.96f, 0.82f), () =>
                {
                    if (reached)
                    {
                        if (!live.TryClaimPower(mark, out string reason) && !string.IsNullOrEmpty(reason)) GameEvents.RaiseToast(reason);
                        RefreshPower();
                    }
                    else
                    {
                        CloseAll();
                        QuestGuidanceManager.Instance?.TapCurrentObjective();
                    }
                }, reached && !claimed ? VillageUiKit.Green : VillageUiKit.Blue, 14);
            }
        }

        private void RefreshFirst()
        {
            var live = LiveOpsCampaignManager.Instance;
            _firstHero.sprite = AssetOverrideRegistry.LoadPortrait("kagan") ?? AssetOverrideRegistry.LoadPortrait("alparslan");
            _firstHero.color = _firstHero.sprite != null ? Color.white : HeroFallback();
            string cry = "Nehir benimle yürür!";
            string reward = _firstDay == 1 ? "UR Kağan + 100 Elmas" : _firstDay == 2 ? "10 Çağrı Bileti + Avatar Çerçevesi" : "100K EXP İksiri";
            if (_firstBody != null) _firstBody.text = $"\"{cry}\"\nGün {_firstDay}: {reward}";
            bool owned = live != null && live.FirstPurchaseOwned;
            if (_firstBuyLabel != null)
            {
                _firstBuyLabel.text = owned
                    ? (live.IsFirstPurchaseDayClaimed(_firstDay) ? "Alındı" : "Topla")
                    : (StoreManager.Instance?.PriceLabel(IAPCatalog.StarterLord) ?? "$0.99 / ₺52,99");
            }
        }

        private void BuyOrClaimFirst()
        {
            var live = LiveOpsCampaignManager.Instance;
            if (live == null) return;
            if (!live.FirstPurchaseOwned)
            {
                live.TryBuyFirstPurchase(RefreshFirst);
                return;
            }
            if (!live.TryClaimFirstPurchaseDay(_firstDay, out string reason) && !string.IsNullOrEmpty(reason))
                GameEvents.RaiseToast(reason);
            RefreshFirst();
        }

        private void RefreshBuilder()
        {
            string sku = LiveOpsCampaignManager.BuilderCarouselSkus[_builderIndex];
            var product = IAPCatalog.Find(sku);
            bool owned = StoreManager.Instance != null && StoreManager.Instance.HasPurchased(sku) && product != null && product.kind != IapProductKind.Consumable;
            if (_builderBody != null)
            {
                string extra = _builderIndex == 1
                    ? "300 Elmas\nSSR İnşaatçı Kahraman\n500 VIP Puanı\n5x Kaynak Tedariki\nMevcut: 1"
                    : product?.descriptionTr ?? "";
                _builderBody.text = $"{product?.titleTr}\nSüre: 01:53:20\n{extra}";
            }
            if (_builderBuyLabel != null)
                _builderBuyLabel.text = owned ? "Sahipsin" : (StoreManager.Instance?.PriceLabel(sku) ?? "");
        }

        private void BuyBuilder()
        {
            string sku = LiveOpsCampaignManager.BuilderCarouselSkus[_builderIndex];
            StoreManager.Instance?.Purchase(sku, (_, __) => RefreshBuilder());
        }

        private void RefreshValuable()
        {
            var live = LiveOpsCampaignManager.Instance;
            string sku = LiveOpsCampaignManager.ValuableSkus[_valuableIndex];
            _valuableHero.sprite = AssetOverrideRegistry.LoadPortrait("kagan") ?? AssetOverrideRegistry.LoadPortrait("elara");
            _valuableHero.color = _valuableHero.sprite != null ? Color.white : HeroFallback();
            if (_valuableBody != null)
            {
                _valuableBody.text =
                    $"\"Vadiyi birlikte tutacağız.\"\n{_valuableDay}. Gün: Elmas, UR Kahraman, Kaynak Sandığı, VIP, Çağrı Bileti, 10K Kereste/Tahıl, EXP İksiri";
            }
            bool owned = live != null && live.ValuableOwned;
            if (_valuableBuyLabel != null)
            {
                _valuableBuyLabel.text = owned
                    ? "Topla"
                    : (StoreManager.Instance?.PriceLabel(sku) ?? "");
            }
        }

        private void BuyOrClaimValuable()
        {
            var live = LiveOpsCampaignManager.Instance;
            if (live == null) return;
            if (!live.ValuableOwned)
            {
                live.TryBuyValuable(LiveOpsCampaignManager.ValuableSkus[_valuableIndex], RefreshValuable);
                return;
            }
            if (!live.TryClaimValuableDay(_valuableDay, out string reason) && !string.IsNullOrEmpty(reason))
                GameEvents.RaiseToast(reason);
            RefreshValuable();
        }

        private void SelectPathDay(int day)
        {
            int unlocked = LiveOpsCampaignManager.Instance?.NewcomerDay ?? 1;
            if (day > unlocked)
            {
                GameEvents.RaiseToast($"Gün {day} kilitli.");
                return;
            }
            _pathDay = day;
            RefreshPath();
        }

        private void RefreshPath()
        {
            var live = LiveOpsCampaignManager.Instance;
            if (live == null) return;
            live.TickNewcomerLogin();
            if (_pathTop == 1)
            {
                VillageUiKit.ClearChildren(_pathList);
                if (_pathBody != null) _pathBody.text = "Nehir Bileti — Nehir Pass ödül yolu.";
                var pass = GameManager.Instance?.Pass;
                VillageUiKit.Button(_pathList, "ClaimFree", "Ücretsiz Ödül Al", new Vector2(0.08f, 0.70f), new Vector2(0.92f, 0.88f), () =>
                {
                    int tier = Mathf.Max(1, pass?.CurrentTier ?? 1);
                    if (pass != null && pass.TryClaimTier(tier, false)) GameEvents.RaiseToast("Nehir Bileti ücretsiz ödül alındı.");
                    else GameEvents.RaiseToast("Ücretsiz ödül henüz hazır değil.");
                }, VillageUiKit.Green);
                VillageUiKit.Button(_pathList, "BuyPass", "Nehir Pass Al", new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.66f), () =>
                {
                    StoreManager.Instance?.Purchase(IAPCatalog.RiverPass, (_, __) => RefreshPath());
                }, VillageUiKit.Gold);
                return;
            }

            if (_pathTop == 2)
            {
                VillageUiKit.ClearChildren(_pathList);
                if (_pathBody != null) _pathBody.text = "Nehir Arayışı — günlük işler.";
                var weekly = GameManager.Instance?.WeeklyEvents;
                if (weekly != null)
                {
                    for (int i = 0; i < weekly.DailyQuests.Count; i++)
                    {
                        var q = weekly.DailyQuests[i];
                        float yMax = 0.95f - i * 0.22f;
                        string id = q.QuestId;
                        VillageUiKit.Button(_pathList, "DQ" + i, q.TitleTr + "  · Topla", new Vector2(0.04f, yMax - 0.18f), new Vector2(0.96f, yMax), () =>
                        {
                            if (!weekly.TryCompleteDailyQuest(id)) GameEvents.RaiseToast("Bu arayış alındı veya henüz bitmedi. İlgili işi köyde yap.");
                            RefreshPath();
                        }, VillageUiKit.Green, 13);
                    }
                }
                return;
            }

            int points = live.NewcomerPoints;
            if (_pathBody != null) _pathBody.text = $"İlerleme {points}/700    Gün {_pathDay}" + (_pathDay > live.NewcomerDay ? " 🔒" : "");
            VillageUiKit.ClearChildren(_pathList);
            int[] marks = { 50, 100, 200, 400, 700 };
            for (int i = 0; i < marks.Length; i++)
            {
                int mark = marks[i];
                float x0 = 0.04f + i * 0.19f;
                VillageUiKit.Button(_pathList, "M" + mark, mark.ToString(), new Vector2(x0, 0.86f), new Vector2(x0 + 0.17f, 0.98f), () =>
                {
                    if (!live.TryClaimNewcomerMilestone(mark, out string reason) && !string.IsNullOrEmpty(reason))
                        GameEvents.RaiseToast(reason);
                    RefreshPath();
                }, points >= mark ? VillageUiKit.Green : VillageUiKit.Slate, 12);
            }

            var tasks = live.Tasks;
            int row = 0;
            for (int i = 0; i < tasks.Count; i++)
            {
                var task = tasks[i];
                if (task.Day != _pathDay || task.Group != _pathGroup) continue;
                float yMax = 0.82f - row * 0.20f;
                bool claimed = live.IsNewcomerTaskClaimed(task.Id);
                bool done = task.Complete != null && task.Complete();
                string id = task.Id;
                VillageUiKit.Button(_pathList, "Task" + row, $"{task.TitleTr}   {(claimed ? "✓" : done ? "Topla" : "Git")}", new Vector2(0.04f, yMax - 0.16f), new Vector2(0.96f, yMax), () =>
                {
                    if (claimed) { GameEvents.RaiseToast("Bu görev alındı."); return; }
                    if (done)
                    {
                        live.TryClaimNewcomerTask(id, out _);
                    }
                    else
                    {
                        CloseAll();
                        QuestGuidanceManager.Instance?.TapCurrentObjective();
                    }
                    RefreshPath();
                }, claimed ? VillageUiKit.Slate : done ? VillageUiKit.Green : VillageUiKit.Blue, 13);
                row++;
            }
        }

        private static Color HeroFallback() => new Color(0.62f, 0.50f, 0.26f, 0.85f);

        private static string Format(double seconds)
        {
            var ts = System.TimeSpan.FromSeconds(System.Math.Max(0, seconds));
            return $"{(int)ts.TotalDays}g {ts.Hours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
        }
    }
}
