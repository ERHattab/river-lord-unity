using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RiverLord.Art;
using RiverLord.Core;
using RiverLord.Economy;
using RiverLord.Heroes;

namespace RiverLord.UI
{
    public sealed class HeroRosterScreen : MonoBehaviour
    {
        private Transform _root;
        private bool _built;
        private GameObject _roster;
        private GameObject _detail;
        private GameObject _recruit;
        private Transform _grid;
        private string _filter = "all";
        private string _heroId = "rowan";
        private int _tab;
        private int _skillIndex;
        private Text _detailTitle;
        private Text _detailPower;
        private Text _tabBody;
        private Text _recruitBody;
        private Image _detailPortrait;
        private readonly Image[] _gear = new Image[4];
        private readonly Text[] _gearLv = new Text[4];
        private readonly Button[] _skills = new Button[4];
        private readonly Text[] _skillLv = new Text[4];

        public void EnsureBuilt(Transform root)
        {
            if (_built || root == null) return;
            _built = true;
            _root = root;
            BuildRoster();
            BuildDetail();
            BuildRecruit();
            CloseAll();
        }

        public void CloseAll()
        {
            VillageUiKit.SetActive(_roster, false);
            VillageUiKit.SetActive(_detail, false);
            VillageUiKit.SetActive(_recruit, false);
        }

        public void RefreshOpen()
        {
            if (_detail != null && _detail.activeSelf) RefreshDetail();
        }

        public void ShowRoster()
        {
            CloseAll();
            VillageUiKit.SetActive(_roster, true);
            RebuildGrid();
        }

        public void ShowDetail(string heroId)
        {
            _heroId = string.IsNullOrEmpty(heroId) || heroId == "lord" ? "rowan" : heroId;
            CloseAll();
            VillageUiKit.SetActive(_detail, true);
            _tab = 0;
            RefreshDetail();
        }

        public void ShowRecruitment()
        {
            CloseAll();
            VillageUiKit.SetActive(_recruit, true);
            RefreshRecruit();
        }

        private void BuildRoster()
        {
            _roster = VillageUiKit.Panel(_root, "HeroRoster", new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.90f), VillageUiKit.SlateDeep);
            VillageUiKit.Label(_roster.transform, "Title", "Kahraman", 22, new Vector2(0.06f, 0.92f), new Vector2(0.60f, 0.99f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(_roster.transform, "Close", "Kapat", new Vector2(0.74f, 0.92f), new Vector2(0.96f, 0.99f), CloseAll, VillageUiKit.Wood, 14);
            VillageUiKit.Button(_roster.transform, "FAll", "Tümü", new Vector2(0.04f, 0.84f), new Vector2(0.26f, 0.91f), () => SetFilter("all"), VillageUiKit.Wood, 12);
            VillageUiKit.Button(_roster.transform, "FInf", "Piyade/Kalkan", new Vector2(0.27f, 0.84f), new Vector2(0.50f, 0.91f), () => SetFilter("infantry"), VillageUiKit.Wood, 11);
            VillageUiKit.Button(_roster.transform, "FRng", "Okçu/Mızrak", new Vector2(0.51f, 0.84f), new Vector2(0.74f, 0.91f), () => SetFilter("ranged"), VillageUiKit.Wood, 11);
            VillageUiKit.Button(_roster.transform, "FMag", "Büyü/Destek", new Vector2(0.75f, 0.84f), new Vector2(0.96f, 0.91f), () => SetFilter("magic"), VillageUiKit.Wood, 11);
            VillageUiKit.Scroll(_roster.transform, "HeroGrid", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.83f), out var content);
            _grid = content;
            VillageUiKit.Button(_roster.transform, "Recruit", "Kahraman Edin", new Vector2(0.18f, 0.02f), new Vector2(0.82f, 0.10f), ShowRecruitment, VillageUiKit.Blue, 16);
        }

        private void BuildDetail()
        {
            _detail = VillageUiKit.Panel(_root, "HeroDetail", new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f), VillageUiKit.SlateDeep);
            VillageUiKit.Button(_detail.transform, "Close", "Kapat", new Vector2(0.78f, 0.93f), new Vector2(0.97f, 0.99f), CloseAll, VillageUiKit.Wood, 13);
            VillageUiKit.Button(_detail.transform, "Prev", "<", new Vector2(0.04f, 0.52f), new Vector2(0.12f, 0.62f), () => Cycle(-1), VillageUiKit.Wood, 20);
            VillageUiKit.Button(_detail.transform, "Next", ">", new Vector2(0.88f, 0.52f), new Vector2(0.96f, 0.62f), () => Cycle(1), VillageUiKit.Wood, 20);
            _detailTitle = VillageUiKit.Label(_detail.transform, "Name", "", 18, new Vector2(0.18f, 0.90f), new Vector2(0.76f, 0.98f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            _detailPortrait = VillageUiKit.Image(_detail.transform, "Full", new Vector2(0.30f, 0.46f), new Vector2(0.70f, 0.88f), Color.white);
            _detailPower = VillageUiKit.Label(_detail.transform, "Pwr", "", 16, new Vector2(0.30f, 0.40f), new Vector2(0.70f, 0.46f), TextAnchor.MiddleCenter, VillageUiKit.Gold);

            PlaceGear(0, "Silah", new Vector2(0.04f, 0.70f), new Vector2(0.26f, 0.86f), GearSlot.Weapon);
            PlaceGear(1, "Zırh", new Vector2(0.74f, 0.70f), new Vector2(0.96f, 0.86f), GearSlot.Armor);
            PlaceGear(2, "Eldiven", new Vector2(0.04f, 0.50f), new Vector2(0.26f, 0.66f), GearSlot.Gloves);
            PlaceGear(3, "Çizme", new Vector2(0.74f, 0.50f), new Vector2(0.96f, 0.66f), GearSlot.Boots);

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                bool left = i < 2;
                float y = i % 2 == 0 ? 0.70f : 0.50f;
                float x0 = left ? 0.04f : 0.74f;
                _skills[i] = VillageUiKit.Button(_detail.transform, "Sk" + i, "", new Vector2(x0, y), new Vector2(x0 + 0.22f, y + 0.16f), () => SelectSkill(idx), VillageUiKit.Blue, 12);
                _skillLv[i] = VillageUiKit.Label(_skills[i].transform, "Lv", "Lv.1", 11, new Vector2(0.1f, 0.05f), new Vector2(0.9f, 0.35f), TextAnchor.MiddleCenter);
            }

            _tabBody = VillageUiKit.Label(_detail.transform, "TabBody", "", 14, new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.40f), TextAnchor.UpperLeft);
            VillageUiKit.Button(_detail.transform, "TabStats", "Özellikler", new Vector2(0.04f, 0.08f), new Vector2(0.34f, 0.15f), () => { _tab = 0; RefreshDetail(); }, VillageUiKit.Wood, 13);
            VillageUiKit.Button(_detail.transform, "TabStars", "Yıldızlar", new Vector2(0.35f, 0.08f), new Vector2(0.65f, 0.15f), () => { _tab = 1; RefreshDetail(); }, VillageUiKit.Wood, 13);
            VillageUiKit.Button(_detail.transform, "TabSkill", "Beceri", new Vector2(0.66f, 0.08f), new Vector2(0.96f, 0.15f), () => { _tab = 2; RefreshDetail(); }, VillageUiKit.Wood, 13);
            VillageUiKit.Button(_detail.transform, "UpgradeHero", "Yükselt", new Vector2(0.28f, 0.01f), new Vector2(0.72f, 0.07f), UpgradeHero, VillageUiKit.Gold, 15);
        }

        private void PlaceGear(int i, string name, Vector2 min, Vector2 max, GearSlot slot)
        {
            var btn = VillageUiKit.Button(_detail.transform, "Gear" + name, name, min, max, () => UpgradeGear(slot), VillageUiKit.Wood, 12);
            _gear[i] = btn.GetComponent<Image>();
            _gearLv[i] = VillageUiKit.Label(btn.transform, "Lv", "Lv.0", 11, new Vector2(0.1f, 0.05f), new Vector2(0.9f, 0.35f), TextAnchor.MiddleCenter);
        }

        private void BuildRecruit()
        {
            _recruit = VillageUiKit.Panel(_root, "RecruitPanel", new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.78f), VillageUiKit.SlateDeep);
            VillageUiKit.Label(_recruit.transform, "Title", "Kahraman Edin", 22, new Vector2(0.06f, 0.88f), new Vector2(0.70f, 0.98f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(_recruit.transform, "Close", "Kapat", new Vector2(0.74f, 0.88f), new Vector2(0.96f, 0.98f), CloseAll, VillageUiKit.Wood, 14);
            _recruitBody = VillageUiKit.Label(_recruit.transform, "Body", "", 16, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.84f), TextAnchor.UpperLeft);
            VillageUiKit.Button(_recruit.transform, "Ticket", "Bilet ile Çağır", new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.32f), () => Summon(true), VillageUiKit.Green);
            VillageUiKit.Button(_recruit.transform, "Gems", "300 Elmas ile Çağır", new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.16f), () => Summon(false), VillageUiKit.Gold);
        }

        private void SetFilter(string filter)
        {
            _filter = filter;
            RebuildGrid();
        }

        private void RebuildGrid()
        {
            VillageUiKit.ClearChildren(_grid);
            var heroes = GameManager.Instance?.Heroes;
            if (heroes == null) return;
            heroes.EnsureRuntimeHeroes();
            var list = new List<HeroDataSO>();
            for (int i = 0; i < heroes.Catalog.Count; i++)
            {
                var def = heroes.Catalog[i];
                if (def == null) continue;
                if (_filter != "all" && HeroSkillCatalog.FilterGroup(def.role) != _filter) continue;
                list.Add(def);
            }

            int cols = 4;
            int rows = Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)cols));
            _grid.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, rows * 150f);
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                var entry = heroes.GetEntry(def.heroId);
                int col = i % cols;
                int row = i / cols;
                float x0 = col * 0.25f + 0.01f;
                float x1 = x0 + 0.23f;
                float y1 = 1f - row * (1f / rows);
                float y0 = y1 - (1f / rows) + 0.02f;
                string id = def.heroId;
                var card = VillageUiKit.Button(_grid, "H" + id, "", new Vector2(x0, y0), new Vector2(x1, y1), () => ShowDetail(id), HeroRarityFrames.FallbackPlate(def.rarity));
                var portrait = VillageUiKit.Image(card.transform, "P", new Vector2(0.12f, 0.32f), new Vector2(0.88f, 0.92f), Color.white);
                portrait.sprite = def.portrait ?? def.cardArt ?? AssetOverrideRegistry.LoadPortrait(id);
                portrait.color = portrait.sprite != null ? Color.white : VillageUiKit.Parchment;
                string line = entry != null && entry.Unlocked
                    ? $"Lv.{entry.Level}  {entry.Stars}★"
                    : $"{entry?.Shards ?? 0}/{def.unlockShardCost}";
                VillageUiKit.Label(card.transform, "N", def.displayNameTr + "\n" + line, 11, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.32f), TextAnchor.MiddleCenter);
                if (entry != null && (heroes.CanLevelUp(id) || heroes.CanStarUp(id)))
                    VillageUiKit.DotBadge(card.transform, "Dot", new Vector2(0.78f, 0.82f), new Vector2(0.96f, 0.98f));
                if (entry != null && entry.Wounded)
                    VillageUiKit.Label(card.transform, "Heal", "İyileştirme", 10, new Vector2(0.04f, 0.82f), new Vector2(0.70f, 0.98f), TextAnchor.MiddleCenter, new Color(0.62f, 0.42f, 0.72f));
            }
        }

        private void RefreshDetail()
        {
            var heroes = GameManager.Instance?.Heroes;
            var def = heroes?.GetDefinition(_heroId);
            var entry = heroes?.GetEntry(_heroId);
            if (def == null) return;
            if (_detailTitle != null)
            {
                _detailTitle.text = $"{HeroRarityFrames.LabelTr(def.rarity)}  {def.displayNameTr}\n{HeroSkillCatalog.RoleLabelTr(def.role)}";
            }
            if (_detailPortrait != null)
            {
                _detailPortrait.sprite = def.cardArt ?? def.portrait ?? AssetOverrideRegistry.LoadPortrait(_heroId);
                _detailPortrait.color = _detailPortrait.sprite != null ? Color.white : HeroRarityFrames.FallbackPlate(def.rarity);
                _detailPortrait.preserveAspect = true;
            }
            int power = heroes.GetHeroPower(_heroId);
            if (_detailPower != null) _detailPower.text = power.ToString("N0");

            bool stats = _tab == 0;
            bool skills = _tab == 2;
            for (int i = 0; i < 4; i++)
            {
                if (_gear[i] != null) _gear[i].gameObject.SetActive(stats);
                if (_skills[i] != null) _skills[i].gameObject.SetActive(skills);
            }

            GearSlot[] slots = { GearSlot.Weapon, GearSlot.Armor, GearSlot.Gloves, GearSlot.Boots };
            for (int i = 0; i < 4; i++)
            {
                if (_gearLv[i] != null) _gearLv[i].text = "Lv." + heroes.GetGearLevel(_heroId, slots[i]);
            }

            for (int i = 0; i < 4; i++)
            {
                var skill = HeroSkillCatalog.Get(_heroId, i);
                int lv = heroes.GetSkillLevel(_heroId, i);
                bool locked = entry == null || entry.Stars < skill.UnlockStars;
                if (_skillLv[i] != null) _skillLv[i].text = locked ? "Kilit" : "Lv." + Mathf.Max(1, lv);
            }

            long xp = HeroRosterManager.GetLevelUpXpCost((entry?.Level ?? 1) + 1);
            long have = SaveManager.Instance?.Data?.HeroXp ?? 0;
            var upgrade = _detail.transform.Find("UpgradeHero");
            var upLabel = upgrade != null ? upgrade.GetComponentInChildren<Text>() : null;

            if (_tab == 0)
            {
                int hp = 180 + (entry?.Level ?? 1) * 22 + (entry?.Stars ?? 1) * 30;
                int defStat = 40 + (entry?.Level ?? 1) * 6;
                int cmd = 80 + (entry?.Level ?? 1) * 4 + (entry?.Stars ?? 1) * 8;
                if (_tabBody != null)
                {
                    _tabBody.text = $"Lv.{entry?.Level ?? 1}\nSP {hp}    SAV {defStat}    Komuta Kap. {cmd}\nEXP {ResourceManager.FormatCompact(have)}/{ResourceManager.FormatCompact(xp)}";
                }
                if (upLabel != null) upLabel.text = $"Yükselt  {ResourceManager.FormatCompact(have)}/{ResourceManager.FormatCompact(xp)}";
            }
            else if (_tab == 1)
            {
                int stars = entry?.Stars ?? 1;
                int need = entry != null && entry.Unlocked ? def.GetStarUpShardCost(Mathf.Min(10, stars + 1)) : def.unlockShardCost;
                int haveShards = entry?.Shards ?? 0;
                if (_tabBody != null)
                {
                    _tabBody.text = $"{stars}★ → {Mathf.Min(10, stars + 1)}★\nParça {haveShards}/{need}\nSonraki yıldız: güç ve beceri eşiği artar.\n1★ beceri, 5★ kalkan, 10★ efsanevi uyanış.";
                }
                if (upLabel != null) upLabel.text = "Yıldız Yükselt";
            }
            else
            {
                var skill = HeroSkillCatalog.Get(_heroId, _skillIndex);
                int lv = Mathf.Max(1, heroes.GetSkillLevel(_heroId, _skillIndex));
                if (_tabBody != null)
                {
                    _tabBody.text =
                        $"{skill.NameTr}: Lv.{lv}/10\n{skill.TagsTr}\n{skill.DescTr}\n" +
                        $"{HeroSkillCatalog.MilestoneTr(1)}\n{HeroSkillCatalog.MilestoneTr(5)}\n{HeroSkillCatalog.MilestoneTr(10)}";
                }
                if (upLabel != null) upLabel.text = "Git";
            }
        }

        private void UpgradeHero()
        {
            var heroes = GameManager.Instance?.Heroes;
            if (heroes == null) return;
            if (_tab == 1)
            {
                if (heroes.TryStarUpHero(_heroId, out string reason)) RefreshDetail();
                else GameEvents.RaiseToast(reason);
                return;
            }
            if (_tab == 2)
            {
                var entry = heroes.GetEntry(_heroId);
                var skill = HeroSkillCatalog.Get(_heroId, _skillIndex);
                if (entry != null && entry.Stars < skill.UnlockStars)
                {
                    _tab = 1;
                    RefreshDetail();
                    GameEvents.RaiseToast("Yıldız sekmesine yönlendirildin.");
                    return;
                }
                if (heroes.TryUpgradeSkill(_heroId, _skillIndex, out string sReason)) RefreshDetail();
                else GameEvents.RaiseToast(sReason);
                return;
            }
            if (heroes.TryLevelUpHero(_heroId, out string fail))
            {
                VillageHudDirector.Instance?.ShowFloatingReward("+Seviye", "Kahraman güçlendi");
                RefreshDetail();
            }
            else GameEvents.RaiseToast(fail);
        }

        private void UpgradeGear(GearSlot slot)
        {
            if (GameManager.Instance.Heroes.TryForgeGear(_heroId, slot, out string reason)) RefreshDetail();
            else GameEvents.RaiseToast(reason);
        }

        private void SelectSkill(int index)
        {
            _skillIndex = index;
            _tab = 2;
            RefreshDetail();
        }

        private void Cycle(int dir)
        {
            var heroes = GameManager.Instance?.Heroes;
            if (heroes == null || heroes.Catalog.Count == 0) return;
            int idx = 0;
            for (int i = 0; i < heroes.Catalog.Count; i++)
            {
                if (heroes.Catalog[i] != null && heroes.Catalog[i].heroId == _heroId) idx = i;
            }
            idx = (idx + dir + heroes.Catalog.Count) % heroes.Catalog.Count;
            _heroId = heroes.Catalog[idx].heroId;
            RefreshDetail();
        }

        private void Summon(bool ticket)
        {
            if (GameManager.Instance.Heroes.TrySummon(ticket, out string id, out string reason))
            {
                RefreshRecruit();
                if (!string.IsNullOrEmpty(id)) ShowDetail(id);
            }
            else GameEvents.RaiseToast(reason);
        }

        private void RefreshRecruit()
        {
            var save = SaveManager.Instance?.Data;
            if (_recruitBody != null)
            {
                _recruitBody.text = $"Çağrı Bileti: {save?.SummonTickets ?? 0}\nElmas: {GameManager.Instance?.Resources?.Get(ResourceType.Diamonds) ?? 0}\n\nBilet veya 300 elmas ile kahraman ve parça kazan.";
            }
        }
    }
}
