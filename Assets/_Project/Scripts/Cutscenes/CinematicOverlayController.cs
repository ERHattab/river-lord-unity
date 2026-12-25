using UnityEngine;
using UnityEngine.UI;
using RiverLord.Art;

namespace RiverLord.Cutscenes
{
    /// <summary>
    /// Shared Turkish portrait dialogue card with Atla. Used by opening and saga cinematics.
    /// </summary>
    public sealed class CinematicOverlayController : MonoBehaviour
    {
        public static CinematicOverlayController Instance { get; private set; }

        private GameObject _overlay;
        private Text _speaker;
        private Text _dialogue;
        private Text _title;
        private Image _portrait;
        private bool _skipRequested;

        public bool SkipRequested => _skipRequested;

        private void Awake()
        {
            Instance = this;
        }

        public void Show()
        {
            EnsureOverlay();
            _skipRequested = false;
            if (_overlay != null) _overlay.SetActive(true);
        }

        public void Hide()
        {
            if (_overlay != null) _overlay.SetActive(false);
        }

        public void RequestSkip() => _skipRequested = true;

        public void ShowCard(string title, string speaker, string line, string portraitId)
        {
            EnsureOverlay();
            if (_title != null) _title.text = title ?? string.Empty;
            if (_speaker != null) _speaker.text = speaker ?? string.Empty;
            if (_dialogue != null) _dialogue.text = line ?? string.Empty;
            if (_portrait != null)
            {
                _portrait.sprite = AssetOverrideRegistry.LoadPortrait(portraitId);
                _portrait.color = _portrait.sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.12f);
            }
        }

        private void EnsureOverlay()
        {
            if (_overlay != null) return;
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            _overlay = new GameObject("CinematicOverlay", typeof(RectTransform));
            _overlay.transform.SetParent(canvas.transform, false);
            var root = _overlay.GetComponent<RectTransform>();
            Stretch(root);

            CreateBar(_overlay.transform, "LetterTop", new Vector2(0f, 0.90f), new Vector2(1f, 1f));
            CreateBar(_overlay.transform, "LetterBot", new Vector2(0f, 0f), new Vector2(1f, 0.11f));

            var card = new GameObject("DialogueCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_overlay.transform, false);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.06f, 0.13f);
            cardRect.anchorMax = new Vector2(0.94f, 0.36f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;
            card.GetComponent<Image>().color = new Color(0.08f, 0.07f, 0.06f, 0.90f);

            var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portraitGo.transform.SetParent(card.transform, false);
            var pRect = portraitGo.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.03f, 0.12f);
            pRect.anchorMax = new Vector2(0.24f, 0.88f);
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;
            _portrait = portraitGo.GetComponent<Image>();
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;

            _title = CreateText(card.transform, "Title", 15, new Color(0.70f, 0.62f, 0.42f), new Vector2(0.27f, 0.78f), new Vector2(0.96f, 0.96f));
            _speaker = CreateText(card.transform, "Speaker", 20, new Color(0.78f, 0.66f, 0.38f), new Vector2(0.27f, 0.56f), new Vector2(0.96f, 0.80f));
            _dialogue = CreateText(card.transform, "Line", 18, Color.white, new Vector2(0.27f, 0.08f), new Vector2(0.96f, 0.56f));

            var skipGo = new GameObject("SkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(_overlay.transform, false);
            var sRect = skipGo.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.76f, 0.91f);
            sRect.anchorMax = new Vector2(0.97f, 0.985f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;
            skipGo.GetComponent<Image>().color = new Color(0.16f, 0.12f, 0.08f, 0.94f);
            skipGo.GetComponent<Button>().onClick.AddListener(RequestSkip);
            var skipLabel = CreateText(skipGo.transform, "SkipLabel", 18, new Color(0.80f, 0.72f, 0.50f), Vector2.zero, Vector2.one);
            skipLabel.alignment = TextAnchor.MiddleCenter;
            skipLabel.text = "Atla";

            _overlay.SetActive(false);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void CreateBar(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = new Color(0.02f, 0.02f, 0.02f, 0.92f);
            image.raycastTarget = false;
        }

        private static Text CreateText(Transform parent, string name, int size, Color color, Vector2 min, Vector2 max)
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
            txt.color = color;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }
    }
}
