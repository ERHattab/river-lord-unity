using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RiverLord.Art;
using RiverLord.Core.AddressablesFlow;

namespace RiverLord.UI
{
    public interface IAssetPackDownloader
    {
        string CurrentPackLabel { get; }
        float DownloadedMegabytes { get; }
        float TotalMegabytes { get; }
        float NormalizedProgress { get; }
        bool IsComplete { get; }
        IEnumerator DownloadCatalogAndPacksCoroutine();
    }

    /// <summary>
    /// Ready-to-run pack downloader simulating Unity Addressables remote catalog check & pack streaming.
    /// Once remote Addressables groups are published, swap this with an Addressables implementation
    /// (UnityEngine.AddressableAssets.Addressables.CheckForCatalogUpdates / DownloadDependenciesAsync).
    /// </summary>
    public sealed class SimulatedAddressablesPackDownloader : IAssetPackDownloader
    {
        private readonly (string label, float mb)[] _packs =
        {
            ("Katalog doğrulanıyor...", 4.2f),
            ("Nehir Vadisi 3D Dokuları indiriliyor...", 42.5f),
            ("Kahraman Modelleri & Animasyonlar indiriliyor...", 36.8f),
            ("Orkestra & Çevre Sesleri yükleniyor...", 18.5f),
        };

        public string CurrentPackLabel { get; private set; } = "Bağlanıyor...";
        public float DownloadedMegabytes { get; private set; }
        public float TotalMegabytes { get; private set; }
        public float NormalizedProgress => TotalMegabytes > 0f ? Mathf.Clamp01(DownloadedMegabytes / TotalMegabytes) : 1f;
        public bool IsComplete { get; private set; }

        public IEnumerator DownloadCatalogAndPacksCoroutine()
        {
            TotalMegabytes = 0f;
            for (int i = 0; i < _packs.Length; i++) TotalMegabytes += _packs[i].mb;
            DownloadedMegabytes = 0f;
            IsComplete = false;

            for (int i = 0; i < _packs.Length; i++)
            {
                CurrentPackLabel = _packs[i].label;
                float packMb = _packs[i].mb;
                float duration = 0.55f + (packMb / 100f);
                float elapsed = 0f;
                float startMb = DownloadedMegabytes;

                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    DownloadedMegabytes = startMb + packMb * t;
                    yield return null;
                }
                DownloadedMegabytes = startMb + packMb;
            }

            CurrentPackLabel = "Nehir Vadisi hazır!";
            IsComplete = true;
        }
    }

    /// <summary>
    /// Last Asylum-style cinematic boot splash & asset-pack loader with MB progress bar,
    /// rotating Turkish lore tips, and seamless transition into the Village scene.
    /// </summary>
    public sealed class BootLoaderController : MonoBehaviour
    {
        [Header("UI Bindings")]
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Text statusText;
        [SerializeField] private Text mbProgressText;
        [SerializeField] private Text loreTipText;
        [SerializeField] private string villageSceneName = "Village";

        [Header("Cinematic Key Art (9:16)")]
        [SerializeField] private Image keyArtBackground;
        [SerializeField] private Sprite keyArtSprite;
        public const string KeyArtResourcePath = "RiverLordArt/keyart_splash_9x16";

        private readonly string[] _loreTipsTr =
        {
            "İpucu: 3 dakikanın altına inen inşaat ve araştırmalar tek dokunuşla ÜCRETSİZ biter.",
            "İpucu: Büyük Nehir Ocağı seviye atladıkça yeni işçi yuvaları açılır ve üretim katlanır.",
            "İpucu: Her 10. sefer aşamasında Dev Baraj Boss'u seni bekler — kahraman teçhizatını +20'ye kadar döv.",
            "İpucu: Köy binalarını yükselttikçe sıcak gün ışığı pusu çekilir ve yeni vadi bölgeleri açılır."
        };

        private AddressablesDownloadManager _addressables;
        private AddressablesDownloadOverlay _overlay;

        public void ConfigureUI(Slider slider, Text status, Text mbText, Text loreText)
        {
            progressSlider = slider;
            statusText = status;
            mbProgressText = mbText;
            loreTipText = loreText;
        }

        public void ConfigureKeyArt(Image background, Sprite sprite)
        {
            keyArtBackground = background;
            keyArtSprite = sprite;
            ApplyKeyArt();
        }

        private void Awake()
        {
            ApplyKeyArt();
        }

        private void Start()
        {
            ApplyKeyArt();
            _addressables = GetComponent<AddressablesDownloadManager>() ?? gameObject.AddComponent<AddressablesDownloadManager>();
            _overlay = GetComponent<AddressablesDownloadOverlay>() ?? gameObject.AddComponent<AddressablesDownloadOverlay>();
            var canvas = FindFirstObjectByType<Canvas>();
            _overlay.Bind(_addressables, canvas != null ? canvas.transform : transform);
            StartCoroutine(BootSequenceCoroutine());
        }

        /// <summary>
        /// Shows the 9:16 cinematic key art full-screen behind the Addressables-style progress bar.
        /// Uses the serialized sprite from Setup Project, then falls back to Resources.
        /// </summary>
        private void ApplyKeyArt()
        {
            if (keyArtSprite == null)
            {
                keyArtSprite = AssetOverrideRegistry.LoadSplash()
                    ?? Resources.Load<Sprite>(KeyArtResourcePath);
            }
            if (keyArtBackground == null)
            {
                var found = GameObject.Find("KeyArtBackground");
                if (found != null) keyArtBackground = found.GetComponent<Image>();
            }
            if (keyArtBackground == null || keyArtSprite == null) return;

            keyArtBackground.sprite = keyArtSprite;
            keyArtBackground.color = Color.white;
            keyArtBackground.preserveAspect = false;
            keyArtBackground.type = Image.Type.Simple;
            keyArtBackground.raycastTarget = false;

            var rect = keyArtBackground.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            keyArtBackground.transform.SetAsFirstSibling();
        }

        private IEnumerator BootSequenceCoroutine()
        {
            if (loreTipText != null)
            {
                loreTipText.text = _loreTipsTr[UnityEngine.Random.Range(0, _loreTipsTr.Length)];
            }

            Coroutine dl = StartCoroutine(_addressables.DownloadBootPacksCoroutine());
            float tipTimer = 0f;
            int tipIndex = 0;

            while (!_addressables.IsComplete)
            {
                tipTimer += Time.unscaledDeltaTime;
                if (tipTimer >= 2.2f && loreTipText != null)
                {
                    tipTimer = 0f;
                    tipIndex = (tipIndex + 1) % _loreTipsTr.Length;
                    loreTipText.text = _loreTipsTr[tipIndex];
                }

                if (progressSlider != null) progressSlider.value = _addressables.NormalizedProgress;
                if (statusText != null) statusText.text = _addressables.StatusTr;
                if (mbProgressText != null)
                {
                    mbProgressText.text = $"{_addressables.DownloadedMegabytes:0.0} MB / {_addressables.TotalMegabytes:0.0} MB  (%{Mathf.RoundToInt(_addressables.NormalizedProgress * 100f)})";
                }
                _overlay?.Refresh();
                yield return null;
            }

            yield return dl;

            if (progressSlider != null) progressSlider.value = 1f;
            if (statusText != null) statusText.text = "Köye giriliyor...";
            yield return new WaitForSecondsRealtime(0.35f);

            if (Application.CanStreamedLevelBeLoaded(villageSceneName))
            {
                SceneManager.LoadScene(villageSceneName);
            }
            else
            {
                Debug.LogWarning($"[BootLoaderController] Scene '{villageSceneName}' is not in Build Settings yet.");
            }
        }
    }
}
