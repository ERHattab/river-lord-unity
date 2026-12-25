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
        public event Action OnReturnPressed;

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
            if (_heroHpLabel != null) _heroHpLabel.text = $"Lord  %{Mathf.RoundToInt(Mathf.Clamp01(heroHpNormalized) * 100f)}";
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
            var canvas = GetComponentInParent<Canvas>();
            VillageUiKit.EnsureCanvasScaling(canvas);

            // Bottom-left weathered stone joystick ring + bronze knob
            var joyZone = new GameObject("JoystickZone", typeof(RectTransform), typeof(Image));
            joyZone.transform.SetParent(transform, false);
            var jzRect = joyZone.GetComponent<RectTransform>();
            jzRect.anchorMin = new Vector2(0.04f, 0.035f);
            jzRect.anchorMax = new Vector2(0.04f, 0.035f);
            jzRect.pivot = new Vector2(0f, 0f);
            jzRect.anchoredPosition = new Vector2(18f, 18f);
            jzRect.sizeDelta = new Vector2(168f, 168f);
            var jzImg = joyZone.GetComponent<Image>();
            jzImg.sprite = VillageUiKit.GetUiSprite("joystick_ring");
            jzImg.color = Color.white;

            var knob = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knob.transform.SetParent(joyZone.transform, false);
            var knobRect = knob.GetComponent<RectTransform>();
            knobRect.anchorMin = new Vector2(0.5f, 0.5f);
            knobRect.anchorMax = new Vector2(0.5f, 0.5f);
            knobRect.pivot = new Vector2(0.5f, 0.5f);
            knobRect.sizeDelta = new Vector2(76f, 76f);
            knobRect.anchoredPosition = Vector2.zero;
            var knobImg = knob.GetComponent<Image>();
            knobImg.sprite = VillageUiKit.GetUiSprite("joystick_knob");
            knobImg.color = Color.white;
            knobImg.raycastTarget = false;

            VillageUiKit.Label(knob.transform, "KnobGlyph", "+", 22, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.SlateDeep);

            _pad = joyZone.AddComponent<JoystickPad>();
            _pad.Configure(jzRect, knobRect, 54f);

            // Bottom-center hero HP bar + tactical hint, clear of joystick and screen edge
            var statusBar = VillageUiKit.StyledPanel(transform, "HeroStatusBar", new Vector2(0.30f, 0.028f), new Vector2(0.70f, 0.108f), "panel_dark");
            statusBar.GetComponent<Image>().raycastTarget = false;

            var hpBg = VillageUiKit.StyledPanel(statusBar.transform, "HpBg", new Vector2(0.05f, 0.48f), new Vector2(0.95f, 0.88f), "progress_bg");
            hpBg.GetComponent<Image>().raycastTarget = false;

            _heroHpFill = VillageUiKit.ProgressFill(hpBg.transform, "HpFill", "progress_green", new Vector2(0.02f, 0.14f), new Vector2(0.98f, 0.86f), VillageUiKit.GreenBar);
            _heroHpFill.fillAmount = 1f;
            _heroHpFill.raycastTarget = false;

            _heroHpLabel = VillageUiKit.Label(hpBg.transform, "HpLabel", "Lord  %100", 13, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, VillageUiKit.Ink);
            _hintLabel = VillageUiKit.Label(statusBar.transform, "Hint", "Sol çubukla hareket et · Kırmızı halkadan Kaçın!", 12, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.46f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);

            // Auto-combat sits beside the action cluster so it never covers the shop/resource bar.
            var autoGo = VillageUiKit.StyledPanel(transform, "AutoCombatToggle", new Vector2(1f, 0f), new Vector2(1f, 0f), "btn_slate");
            var autoRect = autoGo.GetComponent<RectTransform>();
            autoRect.anchorMin = new Vector2(1f, 0f);
            autoRect.anchorMax = new Vector2(1f, 0f);
            autoRect.pivot = new Vector2(1f, 0f);
            autoRect.anchoredPosition = new Vector2(-22f, 248f);
            autoRect.sizeDelta = new Vector2(132f, 44f);
            var autoBtn = autoGo.GetComponent<Button>() ?? autoGo.AddComponent<Button>();
            autoBtn.targetGraphic = autoGo.GetComponent<Image>();
            autoBtn.onClick.RemoveAllListeners();
            autoBtn.onClick.AddListener(() =>
            {
                RiverLord.Feel.GameFeelManager.Instance?.Tap();
                AutoCombatEnabled = !AutoCombatEnabled;
                RefreshAutoButton();
            });
            _autoBg = autoGo.GetComponent<Image>();
            _autoLabel = VillageUiKit.Label(autoGo.transform, "Label", "OTO: KAPALI", 13, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), TextAnchor.MiddleCenter, VillageUiKit.Parchment);
            RefreshAutoButton();

            BuildActionButton("AttackBtn", "SALDIR", "btn_crimson", new Vector2(-22f, 28f), new Vector2(118f, 118f),
                18, () => OnAttackPressed?.Invoke(), out _);

            BuildActionButton("DodgeBtn", "KAÇIN", "btn_slate", new Vector2(-154f, 28f), new Vector2(92f, 92f),
                15, () => OnDodgePressed?.Invoke(), out _dodgeCdOverlay);

            BuildActionButton("SkillBtn", "BECERİ", "btn_gold", new Vector2(-142f, 136f), new Vector2(100f, 100f),
                15, () => OnSkillPressed?.Invoke(), out _skillCdOverlay);

            var back = VillageUiKit.StyledPanel(transform, "ReturnVillageBtn", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), "btn_sky");
            var backRect = back.GetComponent<RectTransform>();
            backRect.anchorMin = new Vector2(0.5f, 1f);
            backRect.anchorMax = new Vector2(0.5f, 1f);
            backRect.pivot = new Vector2(0.5f, 1f);
            backRect.anchoredPosition = new Vector2(0f, -18f);
            backRect.sizeDelta = new Vector2(168f, 48f);
            var backBtn = back.GetComponent<Button>() ?? back.AddComponent<Button>();
            backBtn.targetGraphic = back.GetComponent<Image>();
            backBtn.onClick.RemoveAllListeners();
            backBtn.onClick.AddListener(() =>
            {
                RiverLord.Feel.GameFeelManager.Instance?.Tap();
                OnReturnPressed?.Invoke();
            });
            VillageUiKit.Label(back.transform, "Label", "Köye Dön", 16, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), TextAnchor.MiddleCenter, Color.white);
        }

        private void BuildActionButton(string name, string label, string style, Vector2 anchoredPos, Vector2 size,
            int fontSize, Action onClick, out Image cdOverlay)
        {
            var go = VillageUiKit.StyledPanel(transform, name, new Vector2(1f, 0f), new Vector2(1f, 0f), style);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.preserveAspect = false;

            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.RemoveAllListeners();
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
            cdOverlay.color = new Color(0.06f, 0.06f, 0.07f, 0.62f);
            cdOverlay.type = UnityEngine.UI.Image.Type.Filled;
            cdOverlay.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            cdOverlay.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            cdOverlay.fillAmount = 0f;
            cdOverlay.raycastTarget = false;

            Color textColor = style == "btn_gold" ? VillageUiKit.SlateDeep : VillageUiKit.Parchment;
            VillageUiKit.Label(go.transform, "Label", label, fontSize, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), TextAnchor.MiddleCenter, textColor);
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
