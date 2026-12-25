using UnityEngine;
using UnityEngine.UI;
using RiverLord.Art;
using RiverLord.Core;
using RiverLord.Feel;
using RiverLord.Retention;
using RiverLord.Village;

namespace RiverLord.UI
{
    /// <summary>
    /// Offline catch-up, daily login calendar, and Ayarlar modal.
    /// </summary>
    public sealed class RetentionScreens : MonoBehaviour
    {
        public static RetentionScreens Instance { get; private set; }

        private Transform _root;
        private bool _built;
        private GameObject _catchUp;
        private GameObject _daily;
        private GameObject _settings;
        private Text _catchBody;
        private Text _dailyBody;
        private Text _settingsBody;
        private Text _lordExpLabel;
        private Image _lordExpFill;
        private InputField _renameField;
        private Transform _dailyGrid;
        private bool _promptedCatchUp;
        private bool _promptedDaily;

        private void Awake() => Instance = this;

        public void EnsureBuilt(Transform root)
        {
            if (root == null) return;
            Instance = this;
            if (_built) return;
            _built = true;
            _root = root;
            BuildCatchUp();
            BuildDaily();
            BuildSettings();
            CloseAll();
        }

        public void CloseAll()
        {
            VillageUiKit.SetActive(_catchUp, false);
            VillageUiKit.SetActive(_daily, false);
            VillageUiKit.SetActive(_settings, false);
        }

        public void TryAutoPrompt()
        {
            if (!_built) return;
            if (OfflineCatchUpManager.Instance != null && OfflineCatchUpManager.Instance.HasPendingPrompt && !_promptedCatchUp)
            {
                _promptedCatchUp = true;
                ShowCatchUp();
                return;
            }

            if (DailyLoginManager.Instance != null && DailyLoginManager.Instance.HasUnclaimed && !_promptedDaily
                && (OfflineCatchUpManager.Instance == null || !OfflineCatchUpManager.Instance.HasPendingPrompt))
            {
                _promptedDaily = true;
                ShowDaily();
            }
        }

        public void ShowCatchUp()
        {
            CloseAll();
            VillageHudDirector.Instance?.CloseSheetsPublic();
            VillageUiKit.SetActive(_catchUp, true);
            RefreshCatchUp();
        }

        public void ShowDaily()
        {
            CloseAll();
            VillageHudDirector.Instance?.CloseSheetsPublic();
            VillageUiKit.SetActive(_daily, true);
            RefreshDaily();
        }

        public void ShowSettings()
        {
            CloseAll();
            VillageHudDirector.Instance?.CloseSheetsPublic();
            VillageUiKit.SetActive(_settings, true);
            RefreshSettings();
        }

        public void RefreshOpen()
        {
            if (_catchUp != null && _catchUp.activeSelf) RefreshCatchUp();
            if (_daily != null && _daily.activeSelf) RefreshDaily();
            if (_settings != null && _settings.activeSelf) RefreshSettings();
        }

        private void BuildCatchUp()
        {
            _catchUp = VillageUiKit.Panel(_root, "OfflineCatchUpModal", new Vector2(0.07f, 0.16f), new Vector2(0.93f, 0.84f), VillageUiKit.SlateDeep);
            VillageUiKit.Label(_catchUp.transform, "Title", "Yokluğunda Kazanılanlar", 22, new Vector2(0.06f, 0.88f), new Vector2(0.78f, 0.98f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(_catchUp.transform, "Close", "Kapat", new Vector2(0.78f, 0.89f), new Vector2(0.96f, 0.97f), CloseAll, VillageUiKit.Wood, 14);
            _catchBody = VillageUiKit.Label(_catchUp.transform, "Body", "", 16, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.86f), TextAnchor.UpperLeft);
            VillageUiKit.Button(_catchUp.transform, "Collect", "Topla", new Vector2(0.12f, 0.05f), new Vector2(0.88f, 0.18f), CollectCatchUp, VillageUiKit.Green, 24);
            _catchUp.SetActive(false);
        }

        private void BuildDaily()
        {
            _daily = VillageUiKit.Panel(_root, "DailyLoginModal", new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.88f), VillageUiKit.SlateDeep);
            VillageUiKit.Label(_daily.transform, "Title", "Günlük Giriş Ödülleri", 22, new Vector2(0.06f, 0.90f), new Vector2(0.74f, 0.98f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(_daily.transform, "Close", "Kapat", new Vector2(0.76f, 0.90f), new Vector2(0.96f, 0.98f), CloseAll, VillageUiKit.Wood, 14);
            _dailyBody = VillageUiKit.Label(_daily.transform, "Body", "", 14, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.90f), TextAnchor.MiddleLeft, VillageUiKit.Muted);
            var grid = VillageUiKit.Panel(_daily.transform, "DayGrid", new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.78f), new Color(0.10f, 0.11f, 0.12f, 0.4f));
            _dailyGrid = grid.transform;
            VillageUiKit.Button(_daily.transform, "Claim", "Ödülü Al", new Vector2(0.12f, 0.05f), new Vector2(0.88f, 0.18f), ClaimDaily, VillageUiKit.Green, 22);
            _daily.SetActive(false);
        }

        private void BuildSettings()
        {
            _settings = VillageUiKit.Panel(_root, "SettingsModal", new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.90f), VillageUiKit.SlateDeep);
            VillageUiKit.Label(_settings.transform, "Title", "Ayarlar", 22, new Vector2(0.06f, 0.92f), new Vector2(0.70f, 0.99f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(_settings.transform, "Close", "Kapat", new Vector2(0.76f, 0.92f), new Vector2(0.96f, 0.99f), CloseAll, VillageUiKit.Wood, 14);

            var portrait = VillageUiKit.Image(_settings.transform, "LordFace", new Vector2(0.06f, 0.76f), new Vector2(0.24f, 0.90f), Color.white);
            portrait.sprite = AssetOverrideRegistry.LoadPortrait("rowan") ?? AssetOverrideRegistry.LoadPortrait("lord");
            portrait.preserveAspect = true;
            portrait.color = portrait.sprite != null ? Color.white : VillageUiKit.Parchment;

            _settingsBody = VillageUiKit.Label(_settings.transform, "LordMeta", "", 14, new Vector2(0.26f, 0.80f), new Vector2(0.94f, 0.91f), TextAnchor.UpperLeft);
            var expBack = VillageUiKit.Panel(_settings.transform, "ExpBack", new Vector2(0.26f, 0.755f), new Vector2(0.94f, 0.795f), new Color(0.14f, 0.16f, 0.14f, 0.95f));
            _lordExpFill = VillageUiKit.Image(expBack.transform, "Fill", new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.82f), VillageUiKit.GreenBar);
            _lordExpFill.type = Image.Type.Filled;
            _lordExpFill.fillMethod = Image.FillMethod.Horizontal;
            _lordExpLabel = VillageUiKit.Label(expBack.transform, "ExpTxt", "", 12, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            _renameField = VillageUiKit.Input(_settings.transform, "RenameField", "Lord adı", new Vector2(0.06f, 0.68f), new Vector2(0.62f, 0.745f));
            VillageUiKit.Button(_settings.transform, "RenameBtn", "Adı Kaydet", new Vector2(0.64f, 0.68f), new Vector2(0.94f, 0.745f), SaveRename, VillageUiKit.Blue, 14);

            VillageUiKit.Button(_settings.transform, "MusicTog", "Müzik", new Vector2(0.06f, 0.58f), new Vector2(0.36f, 0.66f), ToggleMusic, VillageUiKit.Wood, 14);
            VillageUiKit.Button(_settings.transform, "SfxTog", "Efekt", new Vector2(0.37f, 0.58f), new Vector2(0.66f, 0.66f), ToggleSfx, VillageUiKit.Wood, 14);
            VillageUiKit.Button(_settings.transform, "HapTog", "Titreşim", new Vector2(0.67f, 0.58f), new Vector2(0.94f, 0.66f), ToggleHaptics, VillageUiKit.Wood, 14);

            VillageUiKit.Label(_settings.transform, "GfxLbl", "Grafik", 14, new Vector2(0.06f, 0.51f), new Vector2(0.30f, 0.57f), TextAnchor.MiddleLeft, VillageUiKit.Muted);
            VillageUiKit.Button(_settings.transform, "GfxLow", "Düşük", new Vector2(0.30f, 0.50f), new Vector2(0.50f, 0.575f), () => SetQuality(0), VillageUiKit.Slate, 13);
            VillageUiKit.Button(_settings.transform, "GfxMed", "Orta", new Vector2(0.52f, 0.50f), new Vector2(0.72f, 0.575f), () => SetQuality(1), VillageUiKit.Slate, 13);
            VillageUiKit.Button(_settings.transform, "GfxHigh", "Yüksek", new Vector2(0.74f, 0.50f), new Vector2(0.94f, 0.575f), () => SetQuality(2), VillageUiKit.Slate, 13);

            VillageUiKit.Button(_settings.transform, "Replay", "Sinematikleri Yeniden İzle", new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.485f), ReplayCinematics, VillageUiKit.Blue, 15);
            VillageUiKit.Button(_settings.transform, "Daily", "Günlük Giriş Ödülleri", new Vector2(0.06f, 0.305f), new Vector2(0.94f, 0.385f), ShowDaily, VillageUiKit.Gold, 15);
            VillageUiKit.Button(_settings.transform, "CatchDbg", "Yokluğu Dene (10 dk)", new Vector2(0.06f, 0.21f), new Vector2(0.94f, 0.29f), DebugCatchUp, VillageUiKit.Wood, 15);
            VillageUiKit.Button(_settings.transform, "LordMore", "Lord Künyesi", new Vector2(0.06f, 0.115f), new Vector2(0.94f, 0.195f), OpenLordProfile, VillageUiKit.Slate, 15);
            VillageUiKit.Label(_settings.transform, "Hint", "Lord çerçevesine dokunarak bu paneli her zaman açabilirsin.", 12, new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.10f), TextAnchor.MiddleCenter, VillageUiKit.Muted);
            _settings.SetActive(false);
        }

        private void RefreshCatchUp()
        {
            var report = OfflineCatchUpManager.Instance?.Pending;
            if (_catchBody == null) return;
            if (report == null)
            {
                _catchBody.text = "Yokluk kaydı yok.";
                return;
            }

            var ts = System.TimeSpan.FromSeconds(report.ElapsedSeconds);
            string away = ts.TotalHours >= 1.0
                ? $"{(int)ts.TotalHours} sa {ts.Minutes} dk"
                : $"{Mathf.Max(1, (int)ts.TotalMinutes)} dk";
            string notes = "";
            if (report.CompletedNotes != null)
            {
                for (int i = 0; i < report.CompletedNotes.Count; i++)
                {
                    notes += "\n• " + report.CompletedNotes[i];
                }
            }
            if (string.IsNullOrEmpty(notes)) notes = "\n• Tamamlanan inşa veya sefer yok";

            _catchBody.text =
                $"Uzakta geçen süre: {away}\n\n" +
                $"Tahıl    {report.Food}\n" +
                $"Kereste  {report.Wood}\n" +
                $"Taş      {report.Stone}\n" +
                $"Altın    {report.Gold}\n\n" +
                "Yokken biten işler:" + notes;
        }

        private void RefreshDaily()
        {
            var daily = DailyLoginManager.Instance;
            if (daily == null || _dailyGrid == null) return;
            daily.RefreshStreakForToday();
            if (_dailyBody != null)
            {
                _dailyBody.text = daily.ClaimedToday
                    ? $"Bugünün ödülü alındı. Seri: {daily.StreakDay}/7   Toplam: {daily.TotalLoginDays} gün"
                    : $"Bugünün mührü hazır. Seri: {daily.StreakDay}/7   Toplam: {daily.TotalLoginDays} gün";
            }

            VillageUiKit.ClearChildren(_dailyGrid);
            for (int i = 0; i < 7; i++)
            {
                int day = i + 1;
                var reward = daily.GetRewardForDay(day);
                float x0 = 0.02f + (i % 7) * 0.14f;
                bool today = day == daily.StreakDay;
                bool claimed = daily.ClaimedToday && day == daily.StreakDay;
                bool past = day < daily.StreakDay || (daily.ClaimedToday && day <= daily.StreakDay);
                Color color = today ? VillageUiKit.Gold : past ? VillageUiKit.Green : VillageUiKit.Slate;
                var cell = VillageUiKit.Panel(_dailyGrid, "Day" + day, new Vector2(x0, 0.42f), new Vector2(x0 + 0.13f, 0.96f), color);
                VillageUiKit.Label(cell.transform, "D", day + ". Gün", 12, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.96f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
                VillageUiKit.Label(cell.transform, "R", reward.DetailTr, 10, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.62f), TextAnchor.MiddleCenter, VillageUiKit.Ink);
                if (claimed) VillageUiKit.Label(cell.transform, "Ok", "✓", 16, new Vector2(0.60f, 0.70f), new Vector2(0.96f, 0.98f), TextAnchor.MiddleCenter, Color.white);
            }

            int[] miles = { 7, 14, 21, 30 };
            for (int i = 0; i < miles.Length; i++)
            {
                var reward = daily.GetMilestoneReward(miles[i]);
                float x0 = 0.04f + i * 0.24f;
                bool claimed = daily.MilestoneClaimed(miles[i]);
                var cell = VillageUiKit.Panel(_dailyGrid, "Mile" + miles[i], new Vector2(x0, 0.04f), new Vector2(x0 + 0.22f, 0.38f), claimed ? VillageUiKit.Green : VillageUiKit.Wood);
                VillageUiKit.Label(cell.transform, "T", reward.TitleTr, 12, new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.94f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
                VillageUiKit.Label(cell.transform, "R", claimed ? "Alındı" : reward.DetailTr, 11, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.52f), TextAnchor.MiddleCenter);
            }
        }

        private void RefreshSettings()
        {
            var vitals = LordVitalsManager.Instance;
            var settings = GameSettingsManager.Instance;
            if (_settingsBody != null && vitals != null)
            {
                string name = settings != null ? settings.LordDisplayName : "Nehir Beyi";
                _settingsBody.text = $"{name}\nLord Sv.{vitals.LordLevel}   Güç {vitals.FormatPower()}";
            }
            if (vitals != null)
            {
                if (_lordExpFill != null) _lordExpFill.fillAmount = vitals.LordExp / (float)Mathf.Max(1, vitals.LordExpToNext);
                if (_lordExpLabel != null) _lordExpLabel.text = $"EXP {vitals.LordExp}/{vitals.LordExpToNext}";
            }
            if (_renameField != null && settings != null && string.IsNullOrEmpty(_renameField.text))
            {
                _renameField.text = settings.LordDisplayName;
            }

            SetToggleLabel("MusicTog", settings == null || settings.MusicEnabled ? "Müzik: Açık" : "Müzik: Kapalı");
            SetToggleLabel("SfxTog", settings == null || settings.SfxEnabled ? "Efekt: Açık" : "Efekt: Kapalı");
            SetToggleLabel("HapTog", settings == null || settings.HapticsEnabled ? "Titreşim: Açık" : "Titreşim: Kapalı");
        }

        private void SetToggleLabel(string buttonName, string text)
        {
            var t = _settings != null ? _settings.transform.Find(buttonName + "/Label") : null;
            var label = t != null ? t.GetComponent<Text>() : null;
            if (label != null) label.text = text;
        }

        private void CollectCatchUp()
        {
            string reason = "Toplanacak kazanç yok.";
            if (OfflineCatchUpManager.Instance != null && OfflineCatchUpManager.Instance.TryCollect(out reason))
            {
                CloseAll();
                VillageHudDirector.Instance?.Refresh();
                if (DailyLoginManager.Instance != null && DailyLoginManager.Instance.HasUnclaimed)
                {
                    _promptedDaily = true;
                    ShowDaily();
                }
            }
            else GameEvents.RaiseToast(reason ?? "Toplanacak kazanç yok.");
        }

        private void ClaimDaily()
        {
            string reason = "Ödül alınamadı.";
            if (DailyLoginManager.Instance != null && DailyLoginManager.Instance.TryClaimToday(out reason))
            {
                RefreshDaily();
                VillageHudDirector.Instance?.Refresh();
            }
            else GameEvents.RaiseToast(reason ?? "Ödül alınamadı.");
        }

        private void SaveRename()
        {
            string reason = "Ad kaydedilemedi.";
            string value = _renameField != null ? _renameField.text : "";
            if (GameSettingsManager.Instance != null && GameSettingsManager.Instance.TryRenameLord(value, out reason))
            {
                RefreshSettings();
            }
            else GameEvents.RaiseToast(reason ?? "Ad kaydedilemedi.");
        }

        private void ToggleMusic()
        {
            var s = GameSettingsManager.Instance;
            if (s == null) return;
            s.SetMusicEnabled(!s.MusicEnabled);
            RefreshSettings();
        }

        private void ToggleSfx()
        {
            var s = GameSettingsManager.Instance;
            if (s == null) return;
            s.SetSfxEnabled(!s.SfxEnabled);
            RefreshSettings();
        }

        private void ToggleHaptics()
        {
            var s = GameSettingsManager.Instance;
            if (s == null) return;
            s.SetHapticsEnabled(!s.HapticsEnabled);
            RefreshSettings();
        }

        private void SetQuality(int q)
        {
            GameSettingsManager.Instance?.SetGraphicsQuality(q);
            RefreshSettings();
        }

        private void ReplayCinematics()
        {
            CloseAll();
            GameSettingsManager.Instance?.ReplayCinematics();
        }

        private void DebugCatchUp()
        {
            OfflineCatchUpManager.Instance?.SimulateTenMinutesAway();
            _promptedCatchUp = false;
            ShowCatchUp();
        }

        private void OpenLordProfile()
        {
            CloseAll();
            VillageHudDirector.Instance?.OpenLordProfileFromSettings();
        }
    }
}
