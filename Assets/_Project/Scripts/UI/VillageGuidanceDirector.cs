using UnityEngine;
using UnityEngine.UI;
using RiverLord.Core;
using RiverLord.Story;

namespace RiverLord.UI
{
    /// <summary>
    /// Subtle, non-flashing quest readiness pip anchored cleanly beside the quest strip.
    /// Never stretches across the HUD, never flashes the screen, and never blocks input.
    /// </summary>
    public sealed class VillageGuidanceDirector : MonoBehaviour
    {
        public static VillageGuidanceDirector Instance { get; private set; }

        private RectTransform _pip;
        private bool _built;
        private bool _combatHidden;

        public void SetCombatHidden(bool hidden)
        {
            _combatHidden = hidden;
            if (_pip != null && hidden) _pip.gameObject.SetActive(false);
        }

        private void Awake() => Instance = this;

        public void EnsureBuilt(Transform root)
        {
            if (_built || root == null) return;
            _built = true;

            // Remove any stale legacy flashing ring/hand objects from older scenes.
            var legacyRing = root.Find("GuidePulseRing");
            if (legacyRing != null) legacyRing.gameObject.SetActive(false);
            var legacyHand = root.Find("GuideHand");
            if (legacyHand != null) legacyHand.gameObject.SetActive(false);

            var pipGo = VillageUiKit.StyledPanel(root, "GuideQuestPip", new Vector2(0f, 0f), new Vector2(0f, 0f), "badge_circle", VillageUiKit.Gold);
            _pip = pipGo.GetComponent<RectTransform>();
            _pip.anchorMin = new Vector2(0.5f, 0.5f);
            _pip.anchorMax = new Vector2(0.5f, 0.5f);
            _pip.pivot = new Vector2(0.5f, 0.5f);
            _pip.sizeDelta = new Vector2(30f, 30f);
            var img = pipGo.GetComponent<Image>();
            img.color = new Color(0.95f, 0.78f, 0.30f, 0.96f);
            img.raycastTarget = false;
            VillageUiKit.Label(pipGo.transform, "Bang", "!", 15, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);
            pipGo.SetActive(false);
        }

        private void Update()
        {
            if (!_built || _pip == null) return;

            bool cutscene = GameManager.Instance != null && GameManager.Instance.CurrentState == GameFlowState.Cutscene;
            bool modalOpen = RetentionScreens.Instance != null && RetentionScreens.Instance.HasOpenModal;
            bool ready = QuestGuidanceManager.Instance != null && QuestGuidanceManager.Instance.IsReadyToClaim;
            RectTransform target = VillageHudDirector.Instance?.QuestStripRect;

            bool show = !_combatHidden && !cutscene && !modalOpen && ready && target != null && target.gameObject.activeInHierarchy;
            if (_pip.gameObject.activeSelf != show) _pip.gameObject.SetActive(show);
            if (!show) return;

            // Pin cleanly to the top-right corner of the quest strip using world corners (never mutating sizeDelta).
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            _pip.position = corners[2] + new Vector3(-6f, -6f, 0f);
        }
    }
}
