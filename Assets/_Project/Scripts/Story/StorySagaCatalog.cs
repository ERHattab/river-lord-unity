using UnityEngine;

namespace RiverLord.Story
{
    /// <summary>
    /// Continuous multi-era saga. The journey never ends on a chapter card.
    /// </summary>
    public static class StorySagaCatalog
    {
        public static readonly SagaSequence OpeningRaid = Seq(
            "cs_opening_raid", StoryEra.OpeningRaid, "Kıyı Yangını",
            Beat("op1", StoryEra.OpeningRaid, "Kıyı Yangını", "Mira — Köylü", "mira",
                "Beyim yokken geldiler... Evlerimizi yakıyor, çocukları kıyıya sürüyorlar!",
                new Vector3(-6f, 14f, -16f), new Vector3(-4f, 0f, -8f), 3.5f, spawnRaiders: true),
            Beat("op2", StoryEra.OpeningRaid, "Kıyı Yangını", "Balta Akıncısı", "boss",
                "Nehir Beyi masal oldu. Bu kıyı artık bizim ganimetimiz!",
                new Vector3(8f, 13f, -4f), new Vector3(6f, 0f, -6f), 3.3f),
            Beat("op3", StoryEra.OpeningRaid, "Kıyı Yangını", "Nehir Beyi", "lord",
                "Atımı sürüyorum. Kılıcım bu vadinin andıdır — geri çekilin!",
                new Vector3(-2f, 11f, -14f), new Vector3(0f, 0f, -3f), 3.4f, "lord", new Vector3(1.5f, 0f, -3f), lordCharge: true),
            Beat("op4", StoryEra.OpeningRaid, "Kıyı Yangını", "Nehir Beyi", "lord",
                "Korkmayın. Bu ateş sönecek. Beylik, yoktan bu kıyıda kurulacak.",
                new Vector3(0f, 12f, -14f), new Vector3(0f, 0f, -2f), 3.8f),
            Beat("op5", StoryEra.OpeningRaid, "Kıyı Yangını", "Rowan — Kayıkçı", "rowan",
                "Akıncılar dağıldı. İlk taş Beylik Konağı'na konmalı — nehir bizi bekliyor.",
                new Vector3(-2f, 13f, -12f), new Vector3(-1f, 0f, -2f), 3.4f)
        );

        public static readonly SagaSequence PierRestored = Seq(
            "cs_era2_pier", StoryEra.ValleyConsolidation, "İskele Yeniden Doğar",
            Beat("p1", StoryEra.ValleyConsolidation, "İskele Yeniden Doğar", "Rowan — Kayıkçı", "rowan",
                "İskele çürük, ağlar yırtık... Ama su hâlâ bizim. Bir kez daha bağlayalım Beyim.",
                new Vector3(8f, 12f, -2f), new Vector3(6.8f, 0f, 4.2f), 3.6f, "rowan", new Vector3(6.2f, 0f, 3.4f)),
            Beat("p2", StoryEra.ValleyConsolidation, "İskele Yeniden Doğar", "Lina — Pınar Ustası", "lina",
                "Balık geri dönerse köy geri döner. Ben ocağı yakarım, sen kıyıyı tut.",
                new Vector3(4f, 12f, -4f), new Vector3(2.4f, 0f, -2.6f), 3.5f)
        );

        public static readonly SagaSequence BridgeAndForge = Seq(
            "cs_era2_bridge_forge", StoryEra.ValleyConsolidation, "Köprü ve Demir",
            Beat("bf1", StoryEra.ValleyConsolidation, "Köprü ve Demir", "Bram — Set Ustası", "bram",
                "Köprü yıkık, ocak soğuk. Taş koymazsak kurtlar bu yakaya geçer.",
                new Vector3(6f, 12f, -8f), new Vector3(4.6f, 0f, -3.2f), 3.6f, "bram", new Vector3(3.6f, 0f, -4.2f)),
            Beat("bf2", StoryEra.ValleyConsolidation, "Köprü ve Demir", "Nehir Beyi", "lord",
                "Demirci ocağını yak. Kılıç yoksa merhamet de olmaz.",
                new Vector3(2f, 12f, -10f), new Vector3(4.6f, 0f, -3.2f), 3.4f)
        );

        public static readonly SagaSequence WatchtowerWolves = Seq(
            "cs_era2_watchtower", StoryEra.ValleyConsolidation, "Kurtlar ve Kule",
            Beat("w1", StoryEra.ValleyConsolidation, "Kurtlar ve Kule", "Sera — Kıyı Okçusu", "sera",
                "Dire kurt sürüleri güney tepeden iniyor. Kule dikilmezse gece bizi yer.",
                new Vector3(0f, 13f, -16f), new Vector3(0.2f, 0f, -8.4f), 3.6f, "sera", new Vector3(-3.8f, 0f, -4.4f)),
            Beat("w2", StoryEra.ValleyConsolidation, "Kurtlar ve Kule", "Sera — Kıyı Okçusu", "sera",
                "Yayımı senin sancağına bağladım. Bu vadi artık yalnız değil.",
                new Vector3(-2f, 12f, -12f), new Vector3(-3.8f, 0f, -4.4f), 3.4f)
        );

        public static readonly SagaSequence RiverBandits = Seq(
            "cs_era2_bandits", StoryEra.ValleyConsolidation, "Nehir Haydutları",
            Beat("rb1", StoryEra.ValleyConsolidation, "Nehir Haydutları", "Alparslan — Nehir Komutanı", "alparslan",
                "Haydut kayıkları sisin içinden geliyor. Atımı ver, hattı ben tutarım.",
                new Vector3(10f, 12f, 2f), new Vector3(6f, 0f, 6f), 3.6f, "alparslan", new Vector3(5.4f, 0f, -6.2f)),
            Beat("rb2", StoryEra.ValleyConsolidation, "Nehir Haydutları", "Elara — Pınar Kâhini", "elara",
                "Su konuşuyor: yukarıda bir baraj, altında bir taht. Yolumuz henüz bitmedi.",
                new Vector3(-6f, 12f, -10f), new Vector3(-5.2f, 0f, -6f), 3.6f)
        );

        public static readonly SagaSequence DamSiege = Seq(
            "cs_era3_dam", StoryEra.RivalWarlords, "Baraj Kuşatması",
            Beat("d1", StoryEra.RivalWarlords, "Baraj Kuşatması", "Kaynak Bekçisi", "keeper",
                "Bu nehir Kara Baraj'a aittir. Bir damla bile vadine inmeyecek!",
                new Vector3(0f, 14f, 8f), new Vector3(0f, 0f, 15f), 3.8f),
            Beat("d2", StoryEra.RivalWarlords, "Baraj Kuşatması", "Nehir Beyi", "lord",
                "Barajı başınıza yıkacağız. Demir savaş beyleri de ardınızdan gelecek.",
                new Vector3(0f, 13f, 4f), new Vector3(0f, 0f, 12f), 3.6f, "lord", new Vector3(0f, 0f, 8f)),
            Beat("d3", StoryEra.RivalWarlords, "Baraj Kuşatması", "Alparslan — Nehir Komutanı", "alparslan",
                "Kapı çatladı. Yeni topraklar sisin ardında — harita açılıyor Beyim.",
                new Vector3(4f, 13f, 6f), new Vector3(0f, 0f, 14f), 3.5f)
        );

        public static readonly SagaSequence IronWarlords = Seq(
            "cs_era3_iron", StoryEra.RivalWarlords, "Demir Savaş Beyleri",
            Beat("i1", StoryEra.RivalWarlords, "Demir Savaş Beyleri", "Bram — Set Ustası", "bram",
                "Doğu geçidinde demir sancaklar. Onları kırmadan yukarı vadi bizim olmaz.",
                new Vector3(12f, 13f, 4f), new Vector3(11f, 0f, 5f), 3.6f),
            Beat("i2", StoryEra.RivalWarlords, "Demir Savaş Beyleri", "Nehir Beyi", "lord",
                "Savaş beyi tahtı nehirden çaldı. Biz onu kaynağa geri vereceğiz.",
                new Vector3(6f, 13f, 2f), new Vector3(8f, 0f, 6f), 3.5f)
        );

        public static readonly SagaSequence WyvernSovereign = Seq(
            "cs_era4_wyvern", StoryEra.ImperialAscent, "Wyvern Hükümdarı",
            Beat("wy1", StoryEra.ImperialAscent, "Wyvern Hükümdarı", "Elara — Pınar Kâhini", "elara",
                "Gök yarıldı. Wyvern Hükümdarı barajın üstünde kanat çırpıyor.",
                new Vector3(0f, 16f, 6f), new Vector3(0f, 2f, 16f), 3.8f),
            Beat("wy2", StoryEra.ImperialAscent, "Wyvern Hükümdarı", "Nehir Beyi", "lord",
                "Ejderha da olsa, taç da olsa — bu nehir boyun eğmeyecek.",
                new Vector3(-2f, 14f, 4f), new Vector3(0f, 1f, 15f), 3.6f, "lord", new Vector3(0f, 0f, 10f)),
            Beat("wy3", StoryEra.ImperialAscent, "Wyvern Hükümdarı", "Alparslan — Nehir Komutanı", "alparslan",
                "Hükümdar düşerse vasal topraklar diz çöker. Dünya fermanı senin kaleminde.",
                new Vector3(3f, 14f, 5f), new Vector3(0f, 0f, 12f), 3.6f)
        );

        public static readonly SagaSequence ImperialDecree = Seq(
            "cs_era4_decree", StoryEra.ImperialAscent, "İmparatorluk Fermanı",
            Beat("dec1", StoryEra.ImperialAscent, "İmparatorluk Fermanı", "Nehir Beyi", "lord",
                "Vadi bir beylikti. Şimdi nehir imparatorluğu. Fermanım kıyılardan dağlara dek okunacak.",
                new Vector3(0f, 14f, -8f), new Vector3(0f, 0f, 0f), 3.8f),
            Beat("dec2", StoryEra.ImperialAscent, "İmparatorluk Fermanı", "Elara — Pınar Kâhini", "elara",
                "Yol bitmez. Her mevsim yeni bir ferman, her ufuk yeni bir sancak ister.",
                new Vector3(-4f, 13f, -10f), new Vector3(-5.2f, 0f, -6f), 3.6f)
        );

        public static SagaSequence Find(string sequenceId)
        {
            if (sequenceId == OpeningRaid.sequenceId) return OpeningRaid;
            if (sequenceId == PierRestored.sequenceId) return PierRestored;
            if (sequenceId == BridgeAndForge.sequenceId) return BridgeAndForge;
            if (sequenceId == WatchtowerWolves.sequenceId) return WatchtowerWolves;
            if (sequenceId == RiverBandits.sequenceId) return RiverBandits;
            if (sequenceId == DamSiege.sequenceId) return DamSiege;
            if (sequenceId == IronWarlords.sequenceId) return IronWarlords;
            if (sequenceId == WyvernSovereign.sequenceId) return WyvernSovereign;
            if (sequenceId == ImperialDecree.sequenceId) return ImperialDecree;
            return null;
        }

        public static string EraTitleTr(StoryEra era)
        {
            switch (era)
            {
                case StoryEra.OpeningRaid: return "Çağ I — Kıyı Yangını";
                case StoryEra.ValleyConsolidation: return "Çağ II — Vadi Birliği";
                case StoryEra.RivalWarlords: return "Çağ III — Baraj Savaşı";
                case StoryEra.ImperialAscent: return "Çağ IV — İmparatorluk";
                default: return "Sonsuz Hüküm";
            }
        }

        private static SagaSequence Seq(string id, StoryEra era, string title, params SagaBeat[] beats)
        {
            return new SagaSequence { sequenceId = id, era = era, titleTr = title, playOnce = true, beats = beats };
        }

        private static SagaBeat Beat(string id, StoryEra era, string title, string speaker, string portrait,
            string line, Vector3 cam, Vector3 look, float duration, string actor = null, Vector3 move = default,
            bool spawnRaiders = false, bool lordCharge = false)
        {
            return new SagaBeat
            {
                beatId = id,
                era = era,
                titleTr = title,
                speakerTr = speaker,
                portraitId = portrait,
                dialogueTr = line,
                cameraPosition = cam,
                lookAt = look,
                durationSeconds = duration,
                actorId = actor,
                actorMove = move,
                spawnRaiders = spawnRaiders,
                lordCharge = lordCharge
            };
        }
    }
}
