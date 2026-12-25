using UnityEngine;
using UnityEngine.UI;
using RiverLord.Story;

namespace RiverLord.UI
{
    /// <summary>
    /// Always-visible, non-intrusive objective strip. Tap routes camera + action.
    /// </summary>
    public sealed class QuestTrackerHud : MonoBehaviour
    {
        private GameObject _root;
        private Text _label;
        private bool _built;

        public void EnsureBuilt(Transform canvas)
        {
            if (_built || canvas == null) return;
            if (VillageHudDirector.Instance != null) { _built = true; return; }
            _built = true;

            _root = new GameObject("QuestTracker", typeof(RectTransform), typeof(Image), typeof(Button));
            _root.transform.SetParent(canvas, false);
            var rect = _root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.05f, 0.635f);
            rect.anchorMax = new Vector2(0.95f, 0.715f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _root.GetComponent<Image>().color = new Color(0.09f, 0.08f, 0.06f, 0.88f);
            _root.GetComponent<Button>().onClick.AddListener(() => QuestGuidanceManager.Instance?.TapCurrentObjective());

            var textGo = new GameObject("QuestTrackerLabel", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(_root.transform, false);
            var tRect = textGo.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.04f, 0.08f);
            tRect.anchorMax = new Vector2(0.96f, 0.92f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            _label = textGo.GetComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 16;
            _label.alignment = TextAnchor.MiddleLeft;
            _label.color = new Color(0.86f, 0.78f, 0.56f);
            _label.horizontalOverflow = HorizontalWrapMode.Wrap;
            _label.raycastTarget = false;

            if (QuestGuidanceManager.Instance != null)
            {
                QuestGuidanceManager.Instance.OnQuestChanged += HandleQuest;
            }
            Refresh();
        }

        private void OnDestroy()
        {
            if (QuestGuidanceManager.Instance != null)
            {
                QuestGuidanceManager.Instance.OnQuestChanged -= HandleQuest;
            }
        }

        private void HandleQuest(GuidedQuest quest) => Refresh();

        public void Refresh()
        {
            if (_label == null) return;
            _label.text = QuestGuidanceManager.Instance != null
                ? QuestGuidanceManager.Instance.TrackerLabelTr()
                : "Yol hazırlanıyor...";
        }
    }
}
