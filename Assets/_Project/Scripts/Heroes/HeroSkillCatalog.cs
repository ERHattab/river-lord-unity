using RiverLord.Core;

namespace RiverLord.Heroes
{
    public sealed class HeroSkillDef
    {
        public string NameTr;
        public string TagsTr;
        public string DescTr;
        public int UnlockStars;
    }

    public static class HeroSkillCatalog
    {
        public static HeroSkillDef Get(string heroId, int index)
        {
            string name = heroId ?? "kahraman";
            switch (index)
            {
                case 0:
                    return new HeroSkillDef
                    {
                        NameTr = SkillName(name, 0),
                        TagsTr = "Otomatik Saldırı  ·  Fiziksel HSR",
                        DescTr = "Hedefe %128 fiziksel hasar verir. Yakın hat birliklerini öne sürer.",
                        UnlockStars = 1
                    };
                case 1:
                    return new HeroSkillDef
                    {
                        NameTr = SkillName(name, 1),
                        TagsTr = "Aktif  ·  Komuta",
                        DescTr = "Müttefiklere %18 saldırı hızı verir ve komuta kapasitesini yükseltir.",
                        UnlockStars = 1
                    };
                case 2:
                    return new HeroSkillDef
                    {
                        NameTr = SkillName(name, 2),
                        TagsTr = "Pasif  ·  Yıldız",
                        DescTr = "Savaş başında kalkan kurar; alınan hasarı %12 azaltır.",
                        UnlockStars = 5
                    };
                default:
                    return new HeroSkillDef
                    {
                        NameTr = SkillName(name, 3),
                        TagsTr = "Ulti  ·  Efsanevi",
                        DescTr = "Alan hasarı %210. 10★ uyanışta ikinci bir dalga ekler.",
                        UnlockStars = 10
                    };
            }
        }

        public static string MilestoneTr(int stars)
        {
            return stars switch
            {
                1 => "★ %15 ekstra hasar [Kahraman 1★'da açılır]",
                5 => "★ %40 [5★'da açılır]",
                10 => "★ %80 [10★'da açılır]",
                _ => ""
            };
        }

        public static string RoleLabelTr(HeroRole role)
        {
            return role switch
            {
                HeroRole.Vanguard => "Piyade",
                HeroRole.Guardian => "Kalkan",
                HeroRole.Ranger => "Okçu / Mızrak",
                HeroRole.Healer => "Destek",
                HeroRole.Arcanist => "Büyü",
                HeroRole.Commander => "Komutan",
                _ => "Yoldaş"
            };
        }

        public static string FilterGroup(HeroRole role)
        {
            return role switch
            {
                HeroRole.Vanguard => "infantry",
                HeroRole.Guardian => "infantry",
                HeroRole.Ranger => "ranged",
                _ => "magic"
            };
        }

        private static string SkillName(string heroId, int index)
        {
            if (heroId == "sera" || heroId == "boran")
            {
                return index switch { 0 => "Kıyı Salvosu", 1 => "Rüzgar İşareti", 2 => "Sis Perdesi", _ => "Nehir Yağmuru" };
            }
            if (heroId == "lina" || heroId == "mira" || heroId == "elara" || heroId == "selin")
            {
                return index switch { 0 => "Pınar Darbesi", 1 => "Şifa Halkası", 2 => "Berrak Su", _ => "Vadi Duası" };
            }
            if (heroId == "alparslan" || heroId == "kagan")
            {
                return index switch { 0 => "Kılıç Fırtınası", 1 => "Sancak Emri", 2 => "Demir Hat", _ => "Nehir Hücumu" };
            }
            return index switch { 0 => "Kılıç Fırtınası", 1 => "Siper Duruşu", 2 => "Ocak Andı", _ => "Beylik Darbesi" };
        }
    }
}
