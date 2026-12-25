using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace RiverLord.Core.AddressablesFlow
{
    public enum AssetPackState
    {
        Idle = 0,
        Downloading = 1,
        Paused = 2,
        Failed = 3,
        Ready = 4,
        LocalFallback = 5
    }

    [Serializable]
    public sealed class AssetPackInfo
    {
        public string packId;
        public string labelTr;
        public float estimatedMegabytes;
        public bool requiredForBoot;
        public AssetPackState state = AssetPackState.Idle;
        public float downloadedMegabytes;
        public string errorTr;
    }

    /// <summary>
    /// Production Addressables pack flow with a safe local fallback when the catalog
    /// has not been built yet (Editor Play Mode and local dev builds).
    /// Uses reflection so the project still compiles if Addressables types are mid-import.
    /// </summary>
    public sealed class AddressablesDownloadManager : MonoBehaviour
    {
        public static AddressablesDownloadManager Instance { get; private set; }

        public const string PackCoreVillage = "pack_core_village";
        public const string PackHeroesExtended = "pack_heroes_extended";
        public const string PackBossesLate = "pack_bosses_late";
        public const string PackCinematicsHd = "pack_cinematics_hd";

        public IReadOnlyList<AssetPackInfo> Packs => _packs;
        public bool UsedLocalFallback { get; private set; }
        public bool IsPaused { get; private set; }
        public bool WifiRecommended { get; private set; }
        public string StatusTr { get; private set; } = "Katalog doğrulanıyor...";

        public float DownloadedMegabytes
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < _packs.Count; i++) sum += _packs[i].downloadedMegabytes;
                return sum;
            }
        }

        public float TotalMegabytes
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < _packs.Count; i++) sum += _packs[i].estimatedMegabytes;
                return sum;
            }
        }

        public float NormalizedProgress => TotalMegabytes > 0.01f ? Mathf.Clamp01(DownloadedMegabytes / TotalMegabytes) : 1f;
        public bool IsComplete { get; private set; }

        private readonly List<AssetPackInfo> _packs = new List<AssetPackInfo>();
        private Coroutine _active;
        private bool _retryRequested;

        private void Awake()
        {
            Instance = this;
            BuildPackTable();
        }

        public void Pause()
        {
            IsPaused = true;
            StatusTr = "İndirme duraklatıldı.";
        }

        public void Resume()
        {
            IsPaused = false;
            StatusTr = "İndirme sürüyor...";
        }

        public void Retry()
        {
            _retryRequested = true;
            IsPaused = false;
            IsComplete = false;
            UsedLocalFallback = false;
            StatusTr = "Yeniden deneniyor...";
            if (_active != null) StopCoroutine(_active);
            _active = StartCoroutine(DownloadBootPacksCoroutine());
        }

        public IEnumerator DownloadBootPacksCoroutine()
        {
            IsComplete = false;
            UsedLocalFallback = false;
            WifiRecommended = Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork;
            BuildPackTable();

            bool catalogReady = false;
            yield return TryInitializeAddressables(ok => catalogReady = ok);

            if (!catalogReady)
            {
                yield return RunLocalFallbackCoroutine("Addressables kataloğu henüz yok — yerel varlıklarla devam.");
                yield break;
            }

            for (int i = 0; i < _packs.Count; i++)
            {
                if (!_packs[i].requiredForBoot) continue;
                yield return DownloadPackCoroutine(_packs[i]);
                if (_packs[i].state == AssetPackState.Failed)
                {
                    yield return RunLocalFallbackCoroutine("Uzak paket alınamadı — yerel varlıklarla devam.");
                    yield break;
                }
            }

            StatusTr = "Nehir Vadisi hazır!";
            IsComplete = true;
            StartCoroutine(DownloadOptionalPacksInBackground());
        }

        public IEnumerator DownloadPackCoroutine(AssetPackInfo pack)
        {
            if (pack == null) yield break;
            pack.state = AssetPackState.Downloading;
            pack.errorTr = null;
            StatusTr = pack.labelTr;

            object handle = null;
            bool started = TryStartDownload(pack.packId, out handle);
            if (!started)
            {
                pack.state = AssetPackState.LocalFallback;
                pack.downloadedMegabytes = pack.estimatedMegabytes;
                yield break;
            }

            while (!IsHandleDone(handle))
            {
                while (IsPaused) yield return null;
                pack.downloadedMegabytes = pack.estimatedMegabytes * GetHandlePercent(handle);
                StatusTr = pack.labelTr;
                yield return null;
            }

            if (HandleSucceeded(handle))
            {
                pack.downloadedMegabytes = pack.estimatedMegabytes;
                pack.state = AssetPackState.Ready;
            }
            else
            {
                pack.state = AssetPackState.Failed;
                pack.errorTr = "Paket indirilemedi. Yeniden dene.";
            }

            ReleaseHandle(handle);
        }

        private IEnumerator DownloadOptionalPacksInBackground()
        {
            for (int i = 0; i < _packs.Count; i++)
            {
                if (_packs[i].requiredForBoot) continue;
                yield return DownloadPackCoroutine(_packs[i]);
            }
        }

        private IEnumerator RunLocalFallbackCoroutine(string reason)
        {
            UsedLocalFallback = true;
            StatusTr = reason;
            for (int i = 0; i < _packs.Count; i++)
            {
                _packs[i].state = AssetPackState.LocalFallback;
                float duration = _packs[i].requiredForBoot ? 0.28f : 0.08f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    while (IsPaused) yield return null;
                    elapsed += Time.unscaledDeltaTime;
                    _packs[i].downloadedMegabytes = _packs[i].estimatedMegabytes * Mathf.Clamp01(elapsed / duration);
                    yield return null;
                }
                _packs[i].downloadedMegabytes = _packs[i].estimatedMegabytes;
            }
            StatusTr = "Yerel varlıklar hazır — köye giriliyor.";
            IsComplete = true;
        }

        private IEnumerator TryInitializeAddressables(Action<bool> done)
        {
            var addressables = FindType("UnityEngine.AddressableAssets.Addressables");
            if (addressables == null)
            {
                done(false);
                yield break;
            }

            object handle = null;
            try
            {
                var init = addressables.GetMethod("InitializeAsync", Type.EmptyTypes);
                handle = init != null ? init.Invoke(null, null) : null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[River Lord] Addressables başlatılamadı: " + ex.Message);
                done(false);
                yield break;
            }

            if (handle == null)
            {
                done(false);
                yield break;
            }

            float timeout = 4f;
            while (!IsHandleDone(handle) && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            done(IsHandleDone(handle) && HandleSucceeded(handle));
        }

        private bool TryStartDownload(string key, out object handle)
        {
            handle = null;
            var addressables = FindType("UnityEngine.AddressableAssets.Addressables");
            if (addressables == null) return false;
            try
            {
                foreach (var method in addressables.GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    if (method.Name != "DownloadDependenciesAsync") continue;
                    var args = method.GetParameters();
                    if (args.Length < 1) continue;
                    if (args[0].ParameterType != typeof(object) && args[0].ParameterType != typeof(string)) continue;
                    object[] invoke = new object[args.Length];
                    invoke[0] = key;
                    for (int i = 1; i < args.Length; i++)
                    {
                        if (args[i].ParameterType == typeof(bool)) invoke[i] = false;
                        else invoke[i] = args[i].HasDefaultValue ? args[i].DefaultValue : null;
                    }
                    handle = method.Invoke(null, invoke);
                    return handle != null;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[River Lord] Addressables indirme başlatılamadı: " + ex.Message);
            }
            return false;
        }

        private static bool IsHandleDone(object handle)
        {
            if (handle == null) return true;
            var prop = handle.GetType().GetProperty("IsDone");
            return prop != null && prop.GetValue(handle) is bool done && done;
        }

        private static bool HandleSucceeded(object handle)
        {
            if (handle == null) return false;
            var prop = handle.GetType().GetProperty("Status");
            if (prop == null) return false;
            return prop.GetValue(handle)?.ToString() == "Succeeded";
        }

        private static float GetHandlePercent(object handle)
        {
            if (handle == null) return 0f;
            var method = handle.GetType().GetMethod("GetDownloadStatus", Type.EmptyTypes);
            if (method == null)
            {
                var percent = handle.GetType().GetProperty("PercentComplete");
                if (percent != null && percent.GetValue(handle) is float p) return Mathf.Clamp01(p);
                return 0f;
            }
            var status = method.Invoke(handle, null);
            if (status == null) return 0f;
            var pct = status.GetType().GetProperty("Percent");
            if (pct != null && pct.GetValue(status) is float value) return Mathf.Clamp01(value);
            return 0f;
        }

        private static void ReleaseHandle(object handle)
        {
            if (handle == null) return;
            var addressables = FindType("UnityEngine.AddressableAssets.Addressables");
            if (addressables == null) return;
            foreach (var method in addressables.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (method.Name != "Release") continue;
                var args = method.GetParameters();
                if (args.Length != 1) continue;
                try { method.Invoke(null, new[] { handle }); } catch { /* ignore */ }
                return;
            }
        }

        private static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }

        private void BuildPackTable()
        {
            _packs.Clear();
            _packs.Add(new AssetPackInfo { packId = PackCoreVillage, labelTr = "Çekirdek köy paketi indiriliyor...", estimatedMegabytes = 48.0f, requiredForBoot = true });
            _packs.Add(new AssetPackInfo { packId = PackHeroesExtended, labelTr = "Kahraman paketleri arka planda...", estimatedMegabytes = 36.5f, requiredForBoot = false });
            _packs.Add(new AssetPackInfo { packId = PackBossesLate, labelTr = "Geç çağ boss paketleri...", estimatedMegabytes = 42.0f, requiredForBoot = false });
            _packs.Add(new AssetPackInfo { packId = PackCinematicsHd, labelTr = "HD sinematik paketleri...", estimatedMegabytes = 28.4f, requiredForBoot = false });
        }
    }
}
