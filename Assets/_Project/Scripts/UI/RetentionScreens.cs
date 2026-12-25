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
    /// Daily login is opened on demand from the HUD button (with red dot badge) rather than
    /// blocking the 3D village on launch.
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

        public bool HasOpenModal =>
            (_catchUp != null && _catchUp.activeSelf)
            || (_daily != null && _daily.activeSelf)
            || (_settings != null && _settings.activeSelf);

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
            // Only prompt offline catch-up when the player genuinely returned from being away.
            // Never auto-open DailyLoginModal on startup so the 3D village is immediately unobstructed.
            if (OfflineCatchUpManager.Instance != null && OfflineCatchUpManager.Instance.HasPendingPrompt && !_promptedCatchUp)
            {
                _promptedCatchUp = true;
                ShowCatchUp();
            }
        }

        public void ShowCatchUp()
        {
            CloseAll();
            VillageHudDirector.Instance?.CloseSheetsPublic();
            VillageUiKit.SetActive(_catchUp, true);
            _catchUp.transform.SetAsLastSibling();
            RefreshCatchUp();
        }

        public void ShowDaily()
        {
            CloseAll();
            VillageHudDirector.Instance?.CloseSheetsPublic();
            VillageUiKit.SetActive(_daily, true);
            _daily.transform.SetAsLastSibling();
            RefreshDaily();
        }

        public void ShowSettings()
        {
            CloseAll();
            VillageHudDirector.Instance?.CloseSheetsPublic();
            VillageUiKit.SetActive(_settings, true);
            _settings.transform.SetAsLastSibling();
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
            _catchUp = VillageUiKit.ModalBackdrop(_root, "OfflineCatchUpModal", CloseAll);
            var card = VillageUiKit.StyledPanel(_catchUp.transform, "Card", new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.82f), "panel_stone");
            VillageUiKit.HeaderRibbon(card.transform, "Header", new Vector2(0.04f, 0.86f), new Vector2(0.78f, 0.98f));
            VillageUiKit.Label(card.transform, "Title", "Yokluğunda Kazanılanlar", 22, new Vector2(0.06f, 0.87f), new Vector2(0.76f, 0.96f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.CloseButton(card.transform, "Close", new Vector2(0.82f, 0.86f), new Vector2(0.96f, 0.98f), CloseAll);
            _catchBody = VillageUiKit.Label(card.transform, "Body", "", 17, new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.84f), TextAnchor.UpperLeft, VillageUiKit.Ink);
            VillageUiKit.Button(card.transform, "Collect", "Topla", new Vector2(0.14f, 0.06f), new Vector2(0.86f, 0.17f), CollectCatchUp, VillageUiKit.Green, 20);
            _catchUp.SetActive(false);
        }

        private void BuildDaily()
        {
            _daily = VillageUiKit.ModalBackdrop(_root, "DailyLoginModal", CloseAll);
            var card = VillageUiKit.StyledPanel(_daily.transform, "Card", new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.86f), "panel_stone");
            VillageUiKit.HeaderRibbon(card.transform, "Header", new Vector2(0.04f, 0.88f), new Vector2(0.78f, 0.985f));
            VillageUiKit.Label(card.transform, "Title", "Günlük Giriş Ödülleri", 22, new Vector2(0.06f, 0.89f), new Vector2(0.76f, 0.97f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.CloseButton(card.transform, "Close", new Vector2(0.82f, 0.88f), new Vector2(0.96f, 0.985f), CloseAll);
            _dailyBody = VillageUiKit.Label(card.transform, "Body", "", 15, new Vector2(0.05f, 0.81f), new Vector2(0.95f, 0.88f), TextAnchor.MiddleLeft, VillageUiKit.Muted);
            var grid = VillageUiKit.StyledPanel(card.transform, "DayGrid", new Vector2(0.04f, 0.20f), new Vector2(0.96f, 0.80f), "panel_inset");
            _dailyGrid = grid.transform;
            VillageUiKit.Button(card.transform, "Claim", "Ödülü Al", new Vector2(0.14f, 0.05f), new Vector2(0.86f, 0.16f), ClaimDaily, VillageUiKit.Green, 20);
            _daily.SetActive(false);
        }

        private void BuildSettings()
        {
            _settings = VillageUiKit.ModalBackdrop(_root, "SettingsModal", CloseAll);
            var card = VillageUiKit.StyledPanel(_settings.transform, "Card", new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.89f), "panel_stone");
            VillageUiKit.HeaderRibbon(card.transform, "Header", new Vector2(0.04f, 0.89f), new Vector2(0.78f, 0.985f));
            VillageUiKit.Icon(card.transform, "SettingsIcon", "settings", new Vector2(0.05f, 0.90f), new Vector2(0.12f, 0.975f));
            VillageUiKit.Label(card.transform, "Title", "Ayarlar", 22, new Vector2(0.13f, 0.90f), new Vector2(0.70f, 0.97f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.CloseButton(card.transform, "Close", new Vector2(0.82f, 0.89f), new Vector2(0.96f, 0.985f), CloseAll);

            var portrait = VillageUiKit.Image(card.transform, "LordFace", new Vector2(0.07f, 0.75f), new Vector2(0.22f, 0.88f), Color.white);
            portrait.sprite = AssetOverrideRegistry.LoadPortrait("rowan") ?? AssetOverrideRegistry.LoadPortrait("lord");
            portrait.preserveAspect = true;
            portrait.color = portrait.sprite != null ? Color.white : VillageUiKit.Parchment;
            var frame = VillageUiKit.Image(card.transform, "LordFrame", new Vector2(0.05f, 0.74f), new Vector2(0.24f, 0.89f), Color.white);
            var frameSp = VillageUiKit.GetUiSprite("avatar_frame");
            if (frameSp != null) { frame.sprite = frameSp; frame.preserveAspect = true; }

            _settingsBody = VillageUiKit.Label(card.transform, "LordMeta", "", 15, new Vector2(0.26f, 0.80f), new Vector2(0.95f, 0.89f), TextAnchor.UpperLeft, VillageUiKit.Ink);
            var expBack = VillageUiKit.StyledPanel(card.transform, "ExpBack", new Vector2(0.26f, 0.745f), new Vector2(0.95f, 0.79f), "progress_bg");
            _lordExpFill = VillageUiKit.ProgressFill(expBack.transform, "Fill", "progress_gold", new Vector2(0.02f, 0.16f), new Vector2(0.98f, 0.84f), VillageUiKit.GreenBar);
            _lordExpLabel = VillageUiKit.Label(expBack.transform, "ExpTxt", "", 13, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.Ink);

            _renameField = VillageUiKit.Input(card.transform, "RenameField", "Lord adı", new Vector2(0.05f, 0.66f), new Vector2(0.62f, 0.725f));
            VillageUiKit.Button(card.transform, "RenameBtn", "Adı Kaydet", new Vector2(0.64f, 0.66f), new Vector2(0.95f, 0.725f), SaveRename, VillageUiKit.Blue, 15);

            VillageUiKit.Button(card.transform, "MusicTog", "Müzik", new Vector2(0.05f, 0.56f), new Vector2(0.34f, 0.635f), ToggleMusic, VillageUiKit.Wood, 14);
            VillageUiKit.Button(card.transform, "SfxTog", "Efekt", new Vector2(0.355f, 0.56f), new Vector2(0.645f, 0.635f), ToggleSfx, VillageUiKit.Wood, 14);
            VillageUiKit.Button(card.transform, "HapTog", "Titreşim", new Vector2(0.66f, 0.56f), new Vector2(0.95f, 0.635f), ToggleHaptics, VillageUiKit.Wood, 14);

            VillageUiKit.Label(card.transform, "QLbl", "Grafik Kalitesi", 15, new Vector2(0.05f, 0.495f), new Vector2(0.95f, 0.545f), TextAnchor.MiddleLeft, VillageUiKit.Parchment);
            VillageUiKit.Button(card.transform, "QLow", "Düşük", new Vector2(0.05f, 0.42f), new Vector2(0.34f, 0.49f), () => SetQuality(0), VillageUiKit.Slate, 14);
            VillageUiKit.Button(card.transform, "QMed", "Orta", new Vector2(0.355f, 0.42f), new Vector2(0.645f, 0.49f), () => SetQuality(1), VillageUiKit.Slate, 14);
            VillageUiKit.Button(card.transform, "QHigh", "Yüksek", new Vector2(0.66f, 0.42f), new Vector2(0.95f, 0.49f), () => SetQuality(2), VillageUiKit.Slate, 14);

            VillageUiKit.Button(card.transform, "Daily", "Günlük Giriş Ödülleri", new Vector2(0.05f, 0.32f), new Vector2(0.95f, 0.395f), ShowDaily, VillageUiKit.Gold, 16);
            VillageUiKit.Button(card.transform, "Replay", "Sinematikleri Tekrar İzle", new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.305f), ReplayCinematics, VillageUiKit.Blue, 15);
            VillageUiKit.Button(card.transform, "LordBtn", "Lord Profili", new Vector2(0.05f, 0.14f), new Vector2(0.49f, 0.215f), OpenLordProfile, VillageUiKit.Wood, 15);
            VillageUiKit.Button(card.transform, "SimAway", "+10 dk Yokluk Testi", new Vector2(0.51f, 0.14f), new Vector2(0.95f, 0.215f), DebugCatchUp, VillageUiKit.Slate, 14);
            VillageUiKit.Label(card.transform, "Ver", "Nehir Beyi • Sürüm " + Application.version, 13, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.11f), TextAnchor.MiddleCenter, VillageUiKit.Muted);
            _settings.SetActive(false);
        }

        private void RefreshCatchUp()
        {
            var mgr = OfflineCatchUpManager.Instance;
            if (_catchBody == null || mgr == null) return;
            var s = mgr.Pending;
            if (s == null)
            {
                _catchBody.text = "Şu an toplanacak yokluk kazancı yok.";
                return;
            }

            int awayMinutes = Mathf.Max(1, Mathf.RoundToInt((float)(s.ElapsedSeconds / 60.0)));
            int completed = s.CompletedNotes != null ? s.CompletedNotes.Count : 0;
            _catchBody.text =
                $"Yokluk Süresi: {awayMinutes} dakika\n\n" +
                $"• Tahıl: +{s.Food}\n" +
                $"• Kereste: +{s.Wood}\n" +
                $"• Taş: +{s.Stone}\n" +
                $"• Altın: +{s.Gold}\n" +
                $"• Tamamlanan İşler: {completed}";
        }

        private void RefreshDaily()
        {
            var daily = DailyLoginManager.Instance;
            if (daily == null || _dailyGrid == null) return;
            daily.RefreshStreakForToday();
            if (_dailyBody != null)
            {
                _dailyBody.text = daily.ClaimedToday
                    ? $"Bugünün ödülü alındı. Seri: {daily.StreakDay}/7  •  Toplam: {daily.TotalLoginDays} gün"
                    : $"Bugünün mührü hazır. Seri: {daily.StreakDay}/7  •  Toplam: {daily.TotalLoginDays} gün";
            }

            VillageUiKit.ClearChildren(_dailyGrid);

            // Clean 2-row layout for Days 1..4 (top) and Days 5..7 (middle), plus Milestones (bottom)
            for (int i = 0; i < 7; i++)
            {
                int day = i + 1;
                var reward = daily.GetRewardForDay(day);
                bool topRow = i < 4;
                int col = topRow ? i : (i - 4);
                int cols = topRow ? 4 : 3;
                float pad = 0.025f;
                float w = (1f - pad * (cols + 1)) / cols;
                float x0 = pad + col * (w + pad);
                float y0 = topRow ? 0.66f : 0.34f;
                float y1 = topRow ? 0.96f : 0.63f;

                bool today = day == daily.StreakDay;
                bool claimed = daily.ClaimedToday && day == daily.StreakDay;
                bool past = day < daily.StreakDay || (daily.ClaimedToday && day <= daily.StreakDay);
                string style = today ? "btn_gold" : past ? "btn_emerald" : "panel_stone";

                var cell = VillageUiKit.StyledPanel(_dailyGrid, "Day" + day, new Vector2(x0, y0), new Vector2(x0 + w, y1), style);
                Color titleCol = today ? VillageUiKit.SlateDeep : VillageUiKit.Parchment;
                Color detailCol = today ? VillageUiKit.SlateDeep : VillageUiKit.Ink;
                VillageUiKit.Label(cell.transform, "D", day + ". Gün", 15, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.92f), TextAnchor.MiddleCenter, titleCol);
                VillageUiKit.Label(cell.transform, "R", reward.DetailTr, 13, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.54f), TextAnchor.MiddleCenter, detailCol);
                if (claimed)
                {
                    VillageUiKit.Label(cell.transform, "Ok", "✓", 18, new Vector2(0.68f, 0.66f), new Vector2(0.96f, 0.96f), TextAnchor.MiddleCenter, Color.white);
                }
            }

            int[] miles = { 7, 14, 21, 30 };
            for (int i = 0; i < miles.Length; i++)
            {
                var reward = daily.GetMilestoneReward(miles[i]);
                float pad = 0.025f;
                float w = (1f - pad * 5f) / 4f;
                float x0 = pad + i * (w + pad);
                bool claimed = daily.MilestoneClaimed(miles[i]);
                var cell = VillageUiKit.StyledPanel(_dailyGrid, "Mile" + miles[i], new Vector2(x0, 0.04f), new Vector2(x0 + w, 0.30f), claimed ? "btn_emerald" : "btn_bronze");
                VillageUiKit.Label(cell.transform, "T", reward.TitleTr, 13, new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.92f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
                VillageUiKit.Label(cell.transform, "R", claimed ? "Alındı" : reward.DetailTr, 12, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.50f), TextAnchor.MiddleCenter, VillageUiKit.Ink);
            }
        }

        private void RefreshSettings()
        {
            var vitals = LordVitalsManager.Instance;
            var settings = GameSettingsManager.Instance;
            if (_settingsBody != null && vitals != null)
            {
                string name = settings != null ? settings.LordDisplayName : "Nehir Beyi";
                _settingsBody.text = $"{name}\nLord Sv.{vitals.LordLevel}  •  Güç {vitals.FormatPower()}";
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
            var t = _settings != null ? _settings.transform.Find("Card/" + buttonName + "/Label") : null;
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
