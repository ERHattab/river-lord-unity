using UnityEngine;
using UnityEngine.UI;
using RiverLord.Core;
using RiverLord.Story;

namespace RiverLord.UI
{
    /// <summary>
    /// Non-blocking pointing hand + pulsing ring. Guides the quest strip and next action
    /// after a short idle, without locking input.
    /// </summary>
    public sealed class VillageGuidanceDirector : MonoBehaviour
    {
        public static VillageGuidanceDirector Instance { get; private set; }

        private RectTransform _hand;
        private RectTransform _ring;
        private Image _ringImage;
        private float _idle;
        private bool _built;
        private Transform _root;

        private void Awake() => Instance = this;

        public void EnsureBuilt(Transform root)
        {
            if (_built || root == null) return;
            _built = true;
            _root = root;

            var ringGo = VillageUiKit.Panel(root, "GuidePulseRing", new Vector2(0.02f, 0.125f), new Vector2(0.18f, 0.188f), new Color(0.72f, 0.60f, 0.28f, 0.0f));
            _ring = ringGo.GetComponent<RectTransform>();
            _ringImage = ringGo.GetComponent<Image>();
            _ringImage.raycastTarget = false;

            var handGo = new GameObject("GuideHand", typeof(RectTransform), typeof(Image));
            handGo.transform.SetParent(root, false);
            _hand = handGo.GetComponent<RectTransform>();
            _hand.sizeDelta = new Vector2(72f, 72f);
            var img = handGo.GetComponent<Image>();
            img.color = new Color(0.78f, 0.70f, 0.52f, 0.92f);
            img.raycastTarget = false;
            VillageUiKit.Label(handGo.transform, "Glove", "☝", 34, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);
        }

        private void Update()
        {
            if (!_built) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameFlowState.Cutscene)
            {
                SetVisible(false);
                return;
            }

            if (PointerDown()) _idle = 0f;
            else _idle += Time.unscaledDeltaTime;

            bool show = _idle >= 2.2f || (QuestGuidanceManager.Instance != null && QuestGuidanceManager.Instance.Current != null && _idle >= 1.2f);
            SetVisible(show);
            if (!show) return;

            RectTransform target = VillageHudDirector.Instance?.QuestStripRect;
            if (QuestGuidanceManager.Instance != null && QuestGuidanceManager.Instance.IsReadyToClaim)
            {
                target = VillageHudDirector.Instance?.QuestStripRect;
            }

            Follow(target);
            float pulse = 0.55f + Mathf.Sin(Time.unscaledTime * 4.2f) * 0.25f;
            if (_ringImage != null) _ringImage.color = new Color(0.72f, 0.60f, 0.28f, pulse);
            if (_hand != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 5.5f) * 10f;
                _hand.anchoredPosition += new Vector2(0f, bob * Time.unscaledDeltaTime * 8f);
            }
        }

        private void Follow(RectTransform target)
        {
            if (target == null || _hand == null || _ring == null) return;
            _ring.position = target.position;
            _ring.sizeDelta = target.rect.size + new Vector2(18f, 18f);
            _hand.position = target.position + new Vector3(36f, -28f, 0f);
        }

        private void SetVisible(bool visible)
        {
            if (_hand != null) _hand.gameObject.SetActive(visible);
            if (_ring != null) _ring.gameObject.SetActive(visible);
        }

        private static bool PointerDown()
        {
            if (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
                return true;
            if (UnityEngine.InputSystem.Touchscreen.current != null && UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                return true;
            return false;
        }
    }
}
