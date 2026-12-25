using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RiverLord.UI
{
    /// <summary>
    /// Weathered-medieval virtual thumb joystick + Attack / Dodge / Skill combat HUD.
    /// Built purely in uGUI with muted stone/wood/parchment colors (no neon) and WASD/Arrow fallback.
    /// </summary>
    public sealed class CombatJoystickHUD : MonoBehaviour
    {
        public event Action OnAttackPressed;
        public event Action OnDodgePressed;
        public event Action OnSkillPressed;

        public Vector2 MoveInput => ReadCombinedMoveInput();
        public bool AutoCombatEnabled { get; private set; }

        private JoystickPad _pad;
        private Image _dodgeCdOverlay;
        private Image _skillCdOverlay;
        private Image _heroHpFill;
        private Text _heroHpLabel;
        private Text _autoLabel;
        private Image _autoBg;
        private Text _hintLabel;

        public static CombatJoystickHUD EnsureOn(Transform canvasTransform)
        {
            if (canvasTransform == null) return null;
            var existing = canvasTransform.Find("CombatJoystickHUD");
            if (existing != null)
            {
                return existing.GetComponent<CombatJoystickHUD>() ?? existing.gameObject.AddComponent<CombatJoystickHUD>();
            }

            var root = new GameObject("CombatJoystickHUD", typeof(RectTransform));
            root.transform.SetParent(canvasTransform, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var hud = root.AddComponent<CombatJoystickHUD>();
            hud.BuildUi();
            return hud;
        }

        public void SetVisible(bool visible)
        {
            if (!visible && _pad != null) _pad.ResetStick();
            gameObject.SetActive(visible);
        }

        public void SetAutoCombat(bool enabled)
        {
            AutoCombatEnabled = enabled;
            RefreshAutoButton();
        }

        public void SetCombatState(float dodgeCooldownNormalized, float skillCooldownNormalized, float heroHpNormalized, string bossTitle)
        {
            if (_dodgeCdOverlay != null) _dodgeCdOverlay.fillAmount = Mathf.Clamp01(dodgeCooldownNormalized);
            if (_skillCdOverlay != null) _skillCdOverlay.fillAmount = Mathf.Clamp01(skillCooldownNormalized);
            if (_heroHpFill != null) _heroHpFill.fillAmount = Mathf.Clamp01(heroHpNormalized);
            if (_heroHpLabel != null) _heroHpLabel.text = $"Alparslan  %{Mathf.RoundToInt(Mathf.Clamp01(heroHpNormalized) * 100f)}";
            if (_hintLabel != null)
            {
                _hintLabel.text = AutoCombatEnabled
                    ? $"{bossTitle} — Oto Savaş aktif"
                    : "Sol çubukla hareket et · Kırmızı halkadan Kaçın!";
            }
        }

        private Vector2 ReadCombinedMoveInput()
        {
            Vector2 stick = _pad != null ? _pad.Value : Vector2.zero;
            if (stick.sqrMagnitude > 0.01f) return Vector2.ClampMagnitude(stick, 1f);

            var kb = Keyboard.current;
            if (kb != null)
            {
                float x = 0f;
                float y = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
                Vector2 v = new Vector2(x, y);
                if (v.sqrMagnitude > 1f) v.Normalize();
                return v;
            }

            return Vector2.zero;
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.jKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) OnAttackPressed?.Invoke();
            if (kb.kKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame) OnDodgePressed?.Invoke();
            if (kb.lKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) OnSkillPressed?.Invoke();
        }

        private void BuildUi()
        {
            // Bottom-left weathered stone joystick ring + bronze knob
            var joyZone = new GameObject("JoystickZone", typeof(RectTransform), typeof(Image));
            joyZone.transform.SetParent(transform, false);
            var jzRect = joyZone.GetComponent<RectTransform>();
            jzRect.anchorMin = new Vector2(0.03f, 0.04f);
            jzRect.anchorMax = new Vector2(0.03f, 0.04f);
            jzRect.pivot = new Vector2(0f, 0f);
            jzRect.anchoredPosition = new Vector2(22f, 22f);
            jzRect.sizeDelta = new Vector2(176f, 176f);
            var jzImg = joyZone.GetComponent<Image>();
            jzImg.color = new Color(0.14f, 0.14f, 0.15f, 0.62f);

            var ring = new GameObject("RingBorder", typeof(RectTransform), typeof(Image));
            ring.transform.SetParent(joyZone.transform, false);
            var ringRect = ring.GetComponent<RectTransform>();
            ringRect.anchorMin = new Vector2(0.08f, 0.08f);
            ringRect.anchorMax = new Vector2(0.92f, 0.92f);
            ringRect.offsetMin = Vector2.zero;
            ringRect.offsetMax = Vector2.zero;
            var ringImg = ring.GetComponent<Image>();
            ringImg.color = new Color(0.42f, 0.34f, 0.22f, 0.45f);
            ringImg.raycastTarget = false;

            var knob = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knob.transform.SetParent(joyZone.transform, false);
            var knobRect = knob.GetComponent<RectTransform>();
            knobRect.anchorMin = new Vector2(0.5f, 0.5f);
            knobRect.anchorMax = new Vector2(0.5f, 0.5f);
            knobRect.pivot = new Vector2(0.5f, 0.5f);
            knobRect.sizeDelta = new Vector2(72f, 72f);
            knobRect.anchoredPosition = Vector2.zero;
            var knobImg = knob.GetComponent<Image>();
            knobImg.color = new Color(0.60f, 0.48f, 0.28f, 0.92f);
            knobImg.raycastTarget = false;

            VillageUiKit.Label(knob.transform, "KnobGlyph", "+", 22, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);

            _pad = joyZone.AddComponent<JoystickPad>();
            _pad.Configure(jzRect, knobRect, 54f);

            // Bottom-center hero HP bar + tactical hint
            var statusBar = VillageUiKit.Panel(transform, "HeroStatusBar", new Vector2(0.28f, 0.04f), new Vector2(0.68f, 0.12f), new Color(0.11f, 0.12f, 0.13f, 0.88f));
            statusBar.GetComponent<Image>().raycastTarget = false;

            var hpBg = VillageUiKit.Panel(statusBar.transform, "HpBg", new Vector2(0.04f, 0.46f), new Vector2(0.96f, 0.86f), new Color(0.18f, 0.16f, 0.14f, 0.95f));
            hpBg.GetComponent<Image>().raycastTarget = false;

            var hpFillGo = new GameObject("HpFill", typeof(RectTransform), typeof(Image));
            hpFillGo.transform.SetParent(hpBg.transform, false);
            var hfRect = hpFillGo.GetComponent<RectTransform>();
            hfRect.anchorMin = Vector2.zero;
            hfRect.anchorMax = Vector2.one;
            hfRect.offsetMin = Vector2.zero;
            hfRect.offsetMax = Vector2.zero;
            _heroHpFill = hpFillGo.GetComponent<Image>();
            _heroHpFill.color = VillageUiKit.GreenBar;
            _heroHpFill.type = Image.Type.Filled;
            _heroHpFill.fillMethod = Image.FillMethod.Horizontal;
            _heroHpFill.fillAmount = 1f;
            _heroHpFill.raycastTarget = false;

            _heroHpLabel = VillageUiKit.Label(hpBg.transform, "HpLabel", "Alparslan  %100", 13, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.Ink);
            _hintLabel = VillageUiKit.Label(statusBar.transform, "Hint", "Sol çubukla hareket et · Kırmızı halkadan Kaçın!", 12, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.44f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);

            // Top-right Auto-Combat toggle button (defaults to manual joystick control)
            var autoBtn = VillageUiKit.Button(transform, "AutoCombatToggle", "OTO: KAPALI",
                new Vector2(0.76f, 0.89f), new Vector2(0.96f, 0.95f),
                () =>
                {
                    AutoCombatEnabled = !AutoCombatEnabled;
                    RefreshAutoButton();
                },
                VillageUiKit.Slate, 14);
            _autoBg = autoBtn.GetComponent<Image>();
            _autoLabel = autoBtn.GetComponentInChildren<Text>();
            RefreshAutoButton();

            // Bottom-right medieval combat action buttons: Attack (primary), Dodge, Ultimate Skill
            BuildActionButton("AttackBtn", "SALDIR", new Vector2(-24f, 26f), new Vector2(124f, 124f),
                new Color(0.54f, 0.24f, 0.16f, 0.94f), 18, () => OnAttackPressed?.Invoke(), out _);

            BuildActionButton("DodgeBtn", "KAÇIN", new Vector2(-162f, 26f), new Vector2(96f, 96f),
                new Color(0.28f, 0.36f, 0.42f, 0.94f), 15, () => OnDodgePressed?.Invoke(), out _dodgeCdOverlay);

            BuildActionButton("SkillBtn", "BECERİ", new Vector2(-148f, 138f), new Vector2(104f, 104f),
                new Color(0.58f, 0.46f, 0.22f, 0.94f), 15, () => OnSkillPressed?.Invoke(), out _skillCdOverlay);
        }

        private void BuildActionButton(string name, string label, Vector2 anchoredPos, Vector2 size,
            Color color, int fontSize, Action onClick, out Image cdOverlay)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.color = color;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                RiverLord.Feel.GameFeelManager.Instance?.Tap();
                onClick?.Invoke();
            });

            var cdGo = new GameObject("Cooldown", typeof(RectTransform), typeof(Image));
            cdGo.transform.SetParent(go.transform, false);
            var cdRect = cdGo.GetComponent<RectTransform>();
            cdRect.anchorMin = Vector2.zero;
            cdRect.anchorMax = Vector2.one;
            cdRect.offsetMin = Vector2.zero;
            cdRect.offsetMax = Vector2.zero;
            cdOverlay = cdGo.GetComponent<Image>();
            cdOverlay.color = new Color(0.06f, 0.06f, 0.07f, 0.65f);
            cdOverlay.type = Image.Type.Filled;
            cdOverlay.fillMethod = Image.FillMethod.Vertical;
            cdOverlay.fillOrigin = (int)Image.OriginVertical.Bottom;
            cdOverlay.fillAmount = 0f;
            cdOverlay.raycastTarget = false;

            VillageUiKit.Label(go.transform, "Label", label, fontSize, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.Parchment);
        }

        private void RefreshAutoButton()
        {
            if (_autoLabel != null)
            {
                _autoLabel.text = AutoCombatEnabled ? "OTO: AÇIK" : "OTO: KAPALI";
            }
            if (_autoBg != null)
            {
                _autoBg.color = AutoCombatEnabled ? VillageUiKit.Gold : VillageUiKit.Slate;
            }
        }

        private sealed class JoystickPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            private RectTransform _zone;
            private RectTransform _knob;
            private float _radius;

            public Vector2 Value { get; private set; }

            public void Configure(RectTransform zone, RectTransform knob, float radius)
            {
                _zone = zone;
                _knob = knob;
                _radius = Mathf.Max(20f, radius);
            }

            public void ResetStick()
            {
                Value = Vector2.zero;
                if (_knob != null) _knob.anchoredPosition = Vector2.zero;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                UpdateStick(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                UpdateStick(eventData);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                ResetStick();
            }

            private void UpdateStick(PointerEventData eventData)
            {
                if (_zone == null || _knob == null) return;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_zone, eventData.position, eventData.pressEventCamera, out Vector2 local))
                {
                    return;
                }
                Vector2 center = _zone.rect.center;
                Vector2 delta = local - center;
                Vector2 clamped = Vector2.ClampMagnitude(delta, _radius);
                _knob.anchoredPosition = clamped;
                Value = clamped / _radius;
            }
        }
    }
}
