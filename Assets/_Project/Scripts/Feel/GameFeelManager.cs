using UnityEngine;
using RiverLord.Audio;
using RiverLord.Core;

namespace RiverLord.Feel
{
    /// <summary>
    /// Lightweight tactile layer: studio SFX from Assets/_Project/Art/Audio with null-safe
    /// fallbacks, plus subtle Android Handheld.Vibrate on meaningful taps and combat beats.
    /// </summary>
    public sealed class GameFeelManager : MonoBehaviour
    {
        public static GameFeelManager Instance { get; private set; }

        private float _lastHapticTime;
        private const float HapticCooldown = 0.045f;

        private void Awake() => Instance = this;

        public void Tap()
        {
            Play("click");
            Haptic(HapticStrength.Light);
        }

        public void Collect()
        {
            Play("coin");
            Haptic(HapticStrength.Medium);
        }

        public void PlaceBuilding()
        {
            Play("build");
            Haptic(HapticStrength.Medium);
        }

        public void UpgradeComplete()
        {
            Play("levelup");
            Haptic(HapticStrength.Medium);
        }

        public void HeroLevelUp()
        {
            Play("levelup");
            Haptic(HapticStrength.Medium);
        }

        public void SummonReveal()
        {
            Play("levelup");
            Haptic(HapticStrength.Heavy);
        }

        public void BossHit()
        {
            Play("hit");
            Haptic(HapticStrength.Heavy);
        }

        public void Play(string key)
        {
            var audio = GameManager.Instance?.Audio ?? FindFirstObjectByType<AudioManager>();
            audio?.PlaySfx(key);
        }

        public void Haptic(HapticStrength strength)
        {
            var save = SaveManager.Instance?.Data;
            if (save != null && !save.HapticsEnabled) return;
            if (Time.unscaledTime - _lastHapticTime < HapticCooldown) return;
            _lastHapticTime = Time.unscaledTime;

#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#else
            if (strength == HapticStrength.Heavy)
            {
                // Editor / desktop: keep the call path live without throwing.
            }
#endif
        }
    }

    public enum HapticStrength
    {
        Light = 0,
        Medium = 1,
        Heavy = 2
    }
}
