using UnityEngine;
using UnityEngine.UI;

namespace RiverLord.Core.AddressablesFlow
{
    /// <summary>
    /// Turkish download overlay: MB progress, pause/resume/retry, Wi-Fi recommendation.
    /// </summary>
    public sealed class AddressablesDownloadOverlay : MonoBehaviour
    {
        private GameObject _root;
        private Text _status;
        private Text _mb;
        private Text _wifi;
        private Slider _slider;
        private AddressablesDownloadManager _manager;

        public void Bind(AddressablesDownloadManager manager, Transform canvas)
        {
            _manager = manager;
            Ensure(canvas);
        }

        public void Refresh()
        {
            if (_manager == null || _root == null) return;
            if (_status != null) _status.text = _manager.StatusTr;
            if (_mb != null)
            {
                _mb.text = $"{_manager.DownloadedMegabytes:0.0} MB / {_manager.TotalMegabytes:0.0} MB  (%{Mathf.RoundToInt(_manager.NormalizedProgress * 100f)})";
            }
            if (_slider != null) _slider.value = _manager.NormalizedProgress;
            if (_wifi != null)
            {
                _wifi.text = _manager.WifiRecommended
                    ? "Wi-Fi önerilir — mobil veri paketleri büyük olabilir."
                    : (_manager.UsedLocalFallback ? "Yerel varlıklar kullanılıyor." : "Bağlantı uygun.");
            }
        }

        private void Update()
        {
            Refresh();
        }

        private void Ensure(Transform canvas)
        {
            if (_root != null || canvas == null) return;
            _root = new GameObject("AddressablesOverlay", typeof(RectTransform), typeof(Image));
            _root.transform.SetParent(canvas, false);
            var rect = _root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.08f, 0.18f);
            rect.anchorMax = new Vector2(0.92f, 0.46f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _root.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.10f, 0.92f);

            _status = MakeText(_root.transform, "Status", 18, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.92f));
            _mb = MakeText(_root.transform, "Mb", 16, new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.70f));
            _wifi = MakeText(_root.transform, "Wifi", 14, new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.52f));

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(_root.transform, false);
            var sRect = sliderGo.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.08f, 0.24f);
            sRect.anchorMax = new Vector2(0.92f, 0.34f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;
            _slider = sliderGo.GetComponent<Slider>();
            _slider.minValue = 0f;
            _slider.maxValue = 1f;

            MakeButton(_root.transform, "Pause", "Duraklat", new Vector2(0.06f, 0.06f), new Vector2(0.34f, 0.20f), () => _manager?.Pause());
            MakeButton(_root.transform, "Resume", "Sürdür", new Vector2(0.36f, 0.06f), new Vector2(0.64f, 0.20f), () => _manager?.Resume());
            MakeButton(_root.transform, "Retry", "Yeniden Dene", new Vector2(0.66f, 0.06f), new Vector2(0.94f, 0.20f), () => _manager?.Retry());
        }

        private static Text MakeText(Transform parent, string name, int size, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var txt = go.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = size;
            txt.color = new Color(0.86f, 0.80f, 0.64f);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            return txt;
        }

        private static void MakeButton(Transform parent, string name, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.38f, 0.26f, 0.10f, 0.95f);
            go.GetComponent<Button>().onClick.AddListener(action);
            var txt = MakeText(go.transform, "Label", 15, Vector2.zero, Vector2.one);
            txt.text = label;
            txt.raycastTarget = false;
        }
    }
}
