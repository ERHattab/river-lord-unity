using UnityEngine;
using RiverLord.Core;
using RiverLord.Cutscenes;

namespace RiverLord.Feel
{
    /// <summary>
    /// Persisted music / SFX / haptics toggles and Low-Med-High graphics for M1 and Galaxy A25.
    /// </summary>
    public sealed class GameSettingsManager : MonoBehaviour
    {
        public static GameSettingsManager Instance { get; private set; }

        private RiverLordSaveData _save;

        private void Awake() => Instance = this;

        public void InitializeFromSave(RiverLordSaveData save)
        {
            _save = save;
            ApplyAll();
        }

        public bool MusicEnabled => _save == null || _save.MusicEnabled;
        public bool SfxEnabled => _save == null || _save.SfxEnabled;
        public bool HapticsEnabled => _save == null || _save.HapticsEnabled;
        public int GraphicsQuality => _save != null ? Mathf.Clamp(_save.GraphicsQuality, 0, 2) : 1;

        public string LordDisplayName
        {
            get
            {
                if (_save == null || string.IsNullOrWhiteSpace(_save.LordDisplayName)) return "Nehir Beyi";
                return _save.LordDisplayName;
            }
        }

        public void SetMusicEnabled(bool enabled)
        {
            if (_save == null) return;
            _save.MusicEnabled = enabled;
            ApplyAudio();
            GameEvents.RaiseToast(enabled ? "Müzik açıldı." : "Müzik kapatıldı.");
        }

        public void SetSfxEnabled(bool enabled)
        {
            if (_save == null) return;
            _save.SfxEnabled = enabled;
            ApplyAudio();
            GameEvents.RaiseToast(enabled ? "Efektler açıldı." : "Efektler kapatıldı.");
        }

        public void SetHapticsEnabled(bool enabled)
        {
            if (_save == null) return;
            _save.HapticsEnabled = enabled;
            GameEvents.RaiseToast(enabled ? "Titreşim açıldı." : "Titreşim kapatıldı.");
        }

        public void SetGraphicsQuality(int quality)
        {
            if (_save == null) return;
            _save.GraphicsQuality = Mathf.Clamp(quality, 0, 2);
            ApplyGraphics();
            string label = _save.GraphicsQuality == 0 ? "Düşük" : _save.GraphicsQuality == 1 ? "Orta" : "Yüksek";
            GameEvents.RaiseToast("Grafik: " + label);
        }

        public bool TryRenameLord(string raw, out string reason)
        {
            reason = null;
            if (_save == null)
            {
                reason = "Kayıt hazır değil.";
                return false;
            }

            string name = (raw ?? string.Empty).Trim();
            if (name.Length < 2)
            {
                reason = "Lord adı en az 2 harf olmalı.";
                return false;
            }
            if (name.Length > 16)
            {
                reason = "Lord adı en fazla 16 harf olabilir.";
                return false;
            }

            _save.LordDisplayName = name;
            GameEvents.RaiseToast("Lord adı güncellendi: " + name);
            return true;
        }

        public void ReplayCinematics()
        {
            var opening = OpeningCinematicDirector.Instance ?? FindFirstObjectByType<OpeningCinematicDirector>();
            if (opening == null)
            {
                GameEvents.RaiseToast("Sinematik şu an hazır değil.");
                return;
            }
            opening.ReplayOpening();
        }

        public void ApplyAll()
        {
            ApplyAudio();
            ApplyGraphics();
        }

        private void ApplyAudio()
        {
            var audio = GameManager.Instance?.Audio;
            if (audio == null) return;
            audio.SetMuted(!MusicEnabled, !SfxEnabled);
        }

        private void ApplyGraphics()
        {
            int q = GraphicsQuality;
            int unityLevel = q == 0 ? 1 : q == 1 ? 2 : 3; // Low / Medium / High
            if (QualitySettings.names != null && QualitySettings.names.Length > 0)
            {
                unityLevel = Mathf.Clamp(unityLevel, 0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(unityLevel, true);
            }

            Application.targetFrameRate = q == 0 ? 30 : 60;
            QualitySettings.vSyncCount = 0;
            if (q == 0)
            {
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.shadowDistance = 18f;
                QualitySettings.globalTextureMipmapLimit = 1;
            }
            else if (q == 1)
            {
                QualitySettings.shadows = ShadowQuality.HardOnly;
                QualitySettings.shadowDistance = 28f;
                QualitySettings.globalTextureMipmapLimit = 0;
            }
            else
            {
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 42f;
                QualitySettings.globalTextureMipmapLimit = 0;
            }
        }
    }
}
