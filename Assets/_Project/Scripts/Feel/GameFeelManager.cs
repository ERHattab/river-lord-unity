using UnityEngine;
using RiverLord.Audio;
using RiverLord.Core;

namespace RiverLord.Feel
{
    /// <summary>
    /// Lightweight tactile layer: studio SFX from Assets/_Project/Art/Audio with null-safe
    /// fallbacks, plus short Android VibrationEffect ticks instead of full-device Handheld.Vibrate.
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
            PulseAndroid(strength);
#elif UNITY_IOS && !UNITY_EDITOR
            if (strength != HapticStrength.Light)
            {
                Handheld.Vibrate();
            }
#else
            if (strength == HapticStrength.Heavy)
            {
                // Editor / desktop: keep the call path live without throwing.
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void PulseAndroid(HapticStrength strength)
        {
            long durationMs = strength == HapticStrength.Heavy ? 30L : strength == HapticStrength.Medium ? 18L : 12L;
            int amplitude = strength == HapticStrength.Heavy ? 140 : strength == HapticStrength.Medium ? 90 : 60;
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdk = version.GetStatic<int>("SDK_INT");
                        if (sdk >= 26)
                        {
                            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", durationMs, amplitude))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                        else
                        {
                            vibrator.Call("vibrate", durationMs);
                        }
                    }
                }
            }
            catch (System.Exception)
            {
                // Devices without a vibrator, or OEM wrappers, must never crash the tap path.
            }
        }
#endif
    }

    public enum HapticStrength
    {
        Light = 0,
        Medium = 1,
        Heavy = 2
    }
}
