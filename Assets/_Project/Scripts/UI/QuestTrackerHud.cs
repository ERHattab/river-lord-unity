using UnityEngine;
using UnityEngine.UI;
using RiverLord.Story;

namespace RiverLord.UI
{
    /// <summary>
    /// Fallback objective strip when VillageHudDirector is absent; hidden automatically
    /// whenever the main VillageHudDirector quest strip is present.
    /// </summary>
    public sealed class QuestTrackerHud : MonoBehaviour
    {
        private GameObject _root;
        private Text _label;
        private bool _built;

        public void EnsureBuilt(Transform canvas)
        {
            if (_built || canvas == null) return;
            if (VillageHudDirector.Instance != null || canvas.GetComponent<VillageHudDirector>() != null)
            {
                _built = true;
                return;
            }
            _built = true;

            _root = VillageUiKit.StyledPanel(canvas, "QuestTracker", new Vector2(0.04f, 0.11f), new Vector2(0.72f, 0.17f), "panel_parchment");
            var btn = _root.GetComponent<Button>() ?? _root.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => QuestGuidanceManager.Instance?.TapCurrentObjective());
            _label = VillageUiKit.Label(_root.transform, "QuestTrackerLabel", "", 15, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleLeft, VillageUiKit.Ink);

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

        public void SetCombatHidden(bool hidden)
        {
            if (_root != null) _root.SetActive(!hidden);
        }

        public void Refresh()
        {
            if (_label == null) return;
            _label.text = QuestGuidanceManager.Instance != null
                ? QuestGuidanceManager.Instance.TrackerLabelTr()
                : "Yol hazırlanıyor...";
        }
    }
}
