using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RiverLord.UI
{
    /// <summary>
    /// Studio medieval UI kit. Automatically loads 9-slice sprites from Resources/UI/
    /// when provided by art, and generates crisp high-DPI procedural 9-slice medieval
    /// stone, parchment, bronze, emerald, crimson, and pill sprites as built-in fallbacks
    /// so there are zero flat untextured rectangles anywhere in the HUD or modals.
    /// </summary>
    public static class VillageUiKit
    {
        public static readonly Color Slate = new Color(0.16f, 0.18f, 0.21f, 0.96f);
        public static readonly Color SlateDeep = new Color(0.10f, 0.12f, 0.15f, 0.97f);
        public static readonly Color Wood = new Color(0.42f, 0.29f, 0.16f, 0.98f);
        public static readonly Color Parchment = new Color(0.93f, 0.87f, 0.72f, 1f);
        public static readonly Color Ink = new Color(0.94f, 0.91f, 0.83f, 1f);
        public static readonly Color Muted = new Color(0.72f, 0.70f, 0.64f, 1f);
        public static readonly Color Green = new Color(0.365f, 0.761f, 0.243f, 0.98f);
        public static readonly Color GreenBar = new Color(0.32f, 0.78f, 0.38f, 1f);
        public static readonly Color Gold = new Color(0.957f, 0.663f, 0.145f, 0.98f);
        public static readonly Color Danger = new Color(0.66f, 0.20f, 0.18f, 0.98f);
        public static readonly Color Blue = new Color(0.231f, 0.576f, 0.910f, 0.98f);
        public static readonly Color Dot = new Color(0.84f, 0.20f, 0.18f, 1f);
        public static readonly Color BronzeBorder = new Color(0.68f, 0.53f, 0.28f, 0.95f);
        public static readonly Color Backdrop = new Color(0.08f, 0.12f, 0.18f, 0.55f);

        public static readonly Color HudGlass = new Color(0.114f, 0.149f, 0.212f, 0.82f);
        public static readonly Color HeaderSlate = new Color(0.220f, 0.290f, 0.388f, 1f);
        public static readonly Color BodyIce = new Color(0.863f, 0.898f, 0.941f, 1f);
        public static readonly Color CardIce = new Color(0.933f, 0.953f, 0.976f, 1f);
        public static readonly Color CardBorder = new Color(0.722f, 0.780f, 0.851f, 1f);
        public static readonly Color ModalInk = new Color(0.16f, 0.22f, 0.30f, 1f);
        public static readonly Color ModalMuted = new Color(0.38f, 0.46f, 0.56f, 1f);
        public static readonly Color SkyBlue = new Color(0.231f, 0.576f, 0.910f, 1f);
        public static readonly Color SkyLip = new Color(0.133f, 0.408f, 0.702f, 1f);
        public static readonly Color Amber = new Color(0.957f, 0.663f, 0.145f, 1f);
        public static readonly Color Emerald = new Color(0.365f, 0.761f, 0.243f, 1f);
        public static readonly Color QuestBlue = new Color(0.28f, 0.52f, 0.82f, 0.92f);

        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> IconCache = new Dictionary<string, Sprite>();

        public static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static void EnsureCanvasScaling(Canvas canvas)
        {
            if (canvas == null) return;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        public static Sprite GetUiSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (SpriteCache.TryGetValue(key, out var cached) && cached != null) return cached;

            bool forceProcedural = key == "modal_body" || key == "modal_header" || key == "modal_card"
                || key == "hud_pill" || key == "hud_circle" || key == "quest_pill" || key == "btn_sky";
            if (!forceProcedural)
            {
                string studioName = MapKitSpriteName(key);
                Sprite studio = LoadSpriteResource("RiverLordUI/Kit/" + studioName);
                if (studio != null)
                {
                    SpriteCache[key] = studio;
                    return studio;
                }

                var external = LoadSpriteResource("UI/" + key) ?? LoadSpriteResource("UI/" + studioName);
                if (external != null)
                {
                    SpriteCache[key] = external;
                    return external;
                }
            }

            Sprite generated = BuildProceduralSprite(key);
            if (generated != null) SpriteCache[key] = generated;
            return generated;
        }

        public static Sprite LoadIcon(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (IconCache.TryGetValue(key, out var cached) && cached != null) return cached;

            string iconName = key.StartsWith("icon_") ? key : "icon_" + key;
            Sprite sp = LoadSpriteResource("RiverLordUI/Icons/" + iconName)
                ?? LoadSpriteResource("RiverLordUI/Icons/" + key)
                ?? LoadSpriteResource("UI/" + iconName)
                ?? LoadSpriteResource("UI/" + key)
                ?? LoadSpriteResource("RiverLordArt/" + iconName)
                ?? LoadSpriteResource("RiverLordArt/" + key);

            if (sp != null) IconCache[key] = sp;
            return sp;
        }

        public static Image Icon(Transform parent, string name, string iconKey, Vector2 min, Vector2 max)
        {
            var img = Image(parent, name, min, max, Color.white);
            var sprite = LoadIcon(iconKey);
            if (sprite != null)
            {
                img.sprite = sprite;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(1f, 1f, 1f, 0f);
            }
            return img;
        }

        public static Button CloseButton(Transform parent, string name, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var go = StyledPanel(parent, name, min, max, "btn_close");
            var img = go.GetComponent<Image>();
            if (img != null)
            {
                img.type = UnityEngine.UI.Image.Type.Simple;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => RiverLord.Feel.GameFeelManager.Instance?.Tap());
            if (action != null) btn.onClick.AddListener(action);
            var existingLabel = go.transform.Find("Label");
            if (existingLabel != null) existingLabel.gameObject.SetActive(false);
            return btn;
        }

        public static GameObject HeaderRibbon(Transform parent, string name, Vector2 min, Vector2 max)
        {
            return StyledPanel(parent, name, min, max, "header_ribbon");
        }

        public static Image ProgressFill(Transform parent, string name, string fillKey, Vector2 min, Vector2 max, Color fallback)
        {
            var img = Image(parent, name, min, max, fallback);
            var sprite = GetUiSprite(fillKey);
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = UnityEngine.UI.Image.Type.Filled;
                img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                img.color = Color.white;
            }
            else
            {
                img.type = UnityEngine.UI.Image.Type.Filled;
                img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            }
            return img;
        }

        private static Sprite LoadSpriteResource(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite != null) return sprite;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static string MapKitSpriteName(string key)
        {
            switch (key)
            {
                case "panel_stone":
                case "panel_dark":
                case "modal_body": return "ui_panel_dark";
                case "panel_parchment": return "ui_panel_parchment";
                case "card_slate":
                case "modal_card": return "ui_card_slate";
                case "panel_inset": return "ui_card_slate";
                case "top_bar": return "ui_topbar_bg";
                case "pill_bar":
                case "hud_pill": return "ui_resource_pill";
                case "header_ribbon":
                case "modal_header": return "ui_header_ribbon";
                case "bottom_bar": return "ui_bottom_dock";
                case "progress_bg": return "ui_progress_bg";
                case "progress_gold": return "ui_progress_fill_gold";
                case "progress_green": return "ui_progress_fill_green";
                case "progress_red": return "ui_progress_fill_red";
                case "btn_bronze": return "ui_btn_bronze";
                case "btn_emerald": return "ui_btn_emerald";
                case "btn_crimson": return "ui_btn_crimson";
                case "btn_steel": return "ui_btn_slate";
                case "btn_slate": return "ui_btn_slate";
                case "btn_gold": return "ui_btn_bronze";
                case "btn_close": return "ui_btn_close";
                case "avatar_frame": return "ui_avatar_frame";
                case "badge_red":
                case "badge_circle": return "ui_badge_red";
                default: return key;
            }
        }

        public static GameObject Panel(Transform parent, string name, Vector2 min, Vector2 max, Color? color = null)
        {
            return StyledPanel(parent, name, min, max, ResolvePanelStyle(color), color);
        }

        public static GameObject StyledPanel(Transform parent, string name, Vector2 min, Vector2 max, string spriteKey, Color? tint = null)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), min, max);

            var img = go.GetComponent<Image>();
            var sprite = GetUiSprite(spriteKey);
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                img.pixelsPerUnitMultiplier = 1f;
                // Keep subtle tinting when caller passed a custom alpha or accent color.
                img.color = ComputeSpriteTint(spriteKey, tint);
            }
            else
            {
                img.color = tint ?? Slate;
            }
            return go;
        }

        public static GameObject ModalBackdrop(Transform parent, string name, UnityEngine.Events.UnityAction onBackdropTap = null)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var img = go.GetComponent<Image>();
            img.sprite = null;
            img.color = Backdrop;
            img.raycastTarget = true;
            if (onBackdropTap != null)
            {
                var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(onBackdropTap);
            }
            return go;
        }

        public static Text Label(Transform parent, string name, string text, int size, Vector2 min, Vector2 max,
            TextAnchor align = TextAnchor.MiddleLeft, Color? color = null)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Text));
            if (existing == null) go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), min, max);
            var txt = go.GetComponent<Text>();
            txt.font = Font;
            int scaled = Mathf.Clamp(Mathf.RoundToInt(size * 1.55f), 20, 48);
            txt.fontSize = scaled;
            txt.fontStyle = size >= 18 ? FontStyle.Bold : FontStyle.Normal;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Clamp(Mathf.RoundToInt(scaled * 0.58f), 14, 24);
            txt.resizeTextMaxSize = scaled;
            txt.color = color ?? Ink;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;
            txt.text = text;

            var shadow = go.GetComponent<Shadow>() ?? go.AddComponent<Shadow>();
            Color c = txt.color;
            float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            shadow.effectColor = lum < 0.35f ? new Color(1f, 0.96f, 0.86f, 0.25f) : new Color(0f, 0f, 0f, 0.78f);
            shadow.effectDistance = new Vector2(1.4f, -1.6f);
            return txt;
        }

        public static Button Button(Transform parent, string name, string label, Vector2 min, Vector2 max,
            UnityEngine.Events.UnityAction action, Color? color = null, int fontSize = 16)
        {
            string style = ResolveButtonStyle(color);
            var go = StyledPanel(parent, name, min, max, style, color);
            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.06f, 1.02f, 1f);
            cb.pressedColor = new Color(0.84f, 0.82f, 0.78f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.75f);
            btn.colors = cb;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => RiverLord.Feel.GameFeelManager.Instance?.Tap());
            if (action != null) btn.onClick.AddListener(action);

            if (!string.IsNullOrEmpty(label))
            {
                Color textColor = style == "btn_gold" ? new Color(0.22f, 0.16f, 0.06f, 1f) : Color.white;
                var txt = Label(go.transform, "Label", label, fontSize, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), TextAnchor.MiddleCenter, textColor);
                txt.fontStyle = FontStyle.Bold;
                txt.raycastTarget = false;
            }
            return btn;
        }

        public static Image Image(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), min, max);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static GameObject DotBadge(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = StyledPanel(parent, name, min, max, "badge_red", Dot);
            go.GetComponent<Image>().raycastTarget = false;
            return go;
        }

        public static ScrollRect Scroll(Transform parent, string name, Vector2 min, Vector2 max, out RectTransform content)
        {
            var root = StyledPanel(parent, name, min, max, "panel_inset", new Color(0.08f, 0.10f, 0.13f, 0.85f));
            var scroll = root.GetComponent<ScrollRect>() ?? root.AddComponent<ScrollRect>();
            var mask = root.GetComponent<Mask>() ?? root.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            var viewport = root.GetComponent<RectTransform>();
            var contentGo = root.transform.Find("Content");
            GameObject cgo = contentGo != null ? contentGo.gameObject : new GameObject("Content", typeof(RectTransform));
            if (contentGo == null) cgo.transform.SetParent(root.transform, false);
            content = cgo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 800f);

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return scroll;
        }

        public static InputField Input(Transform parent, string name, string placeholder, Vector2 min, Vector2 max)
        {
            var go = StyledPanel(parent, name, min, max, "panel_inset", SlateDeep);
            var field = go.GetComponent<InputField>() ?? go.AddComponent<InputField>();
            var text = Label(go.transform, "Text", "", 15, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleLeft, Ink);
            text.raycastTarget = true;
            text.supportRichText = false;
            var hint = Label(go.transform, "Placeholder", placeholder, 14, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleLeft, Muted);
            field.textComponent = text;
            field.placeholder = hint;
            field.characterLimit = 16;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        public static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static void ClearChildren(Transform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i);
                child.gameObject.SetActive(false);
                // Detach immediately so same-frame parent.Find() never collides with a pending-destroy child.
                child.SetParent(null, false);
                Object.Destroy(child.gameObject);
            }
        }

        public static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        public static Text ModalLabel(Transform parent, string name, string text, int size, Vector2 min, Vector2 max,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            return Label(parent, name, text, size, min, max, align, ModalInk);
        }

        public static GameObject LightSheet(Transform parent, string name, Vector2 min, Vector2 max)
        {
            return StyledPanel(parent, name, min, max, "modal_body");
        }

        public static GameObject ModalHeaderBar(Transform parent, string name, string title, UnityEngine.Events.UnityAction onClose, bool backArrow = false)
        {
            var header = StyledPanel(parent, name, new Vector2(0f, 0.90f), new Vector2(1f, 1f), "modal_header");
            if (backArrow)
            {
                Button(header.transform, "Back", "←", new Vector2(0.02f, 0.12f), new Vector2(0.12f, 0.88f), onClose, SkyBlue, 20);
            }
            Label(header.transform, "Title", title, 22, new Vector2(backArrow ? 0.14f : 0.06f, 0.10f), new Vector2(0.78f, 0.90f), TextAnchor.MiddleLeft, Color.white);
            CloseButton(header.transform, "Close", new Vector2(0.86f, 0.14f), new Vector2(0.98f, 0.86f), onClose);
            return header;
        }

        public static RectTransform PinSquare(GameObject go, Vector2 anchor, Vector2 pivot, Vector2 anchored, float size)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchored;
            rect.sizeDelta = new Vector2(size, size);
            var fitter = go.GetComponent<AspectRatioFitter>() ?? go.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.None;
            fitter.aspectRatio = 1f;
            return rect;
        }

        public static Button CircleAction(Transform parent, string name, string glyph, string caption, Vector2 anchor, Vector2 pivot,
            Vector2 anchored, float size, UnityEngine.Events.UnityAction action, bool emphasize = false)
        {
            var go = StyledPanel(parent, name, Vector2.zero, Vector2.one, "hud_circle");
            PinSquare(go, anchor, pivot, anchored, emphasize ? size * 1.18f : size);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = GetUiSprite("hud_circle");
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => RiverLord.Feel.GameFeelManager.Instance?.Tap());
            if (action != null) btn.onClick.AddListener(action);
            Label(go.transform, "Glyph", glyph, emphasize ? 22 : 18, new Vector2(0.12f, 0.34f), new Vector2(0.88f, 0.88f), TextAnchor.MiddleCenter, Color.white);
            Label(go.transform, "Cap", caption, 12, new Vector2(-0.18f, -0.38f), new Vector2(1.18f, 0.08f), TextAnchor.MiddleCenter, Color.white);
            return btn;
        }

        public static Button HudBadge(Transform parent, string name, string caption, Vector2 anchor, Vector2 pivot,
            Vector2 anchored, float size, UnityEngine.Events.UnityAction action, string iconKey = null)
        {
            var go = StyledPanel(parent, name, Vector2.zero, Vector2.one, "hud_circle");
            PinSquare(go, anchor, pivot, anchored, size);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = GetUiSprite("hud_circle");
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = true;
            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => RiverLord.Feel.GameFeelManager.Instance?.Tap());
            if (action != null) btn.onClick.AddListener(action);
            if (!string.IsNullOrEmpty(iconKey))
            {
                Icon(go.transform, "Icon", iconKey, new Vector2(0.18f, 0.22f), new Vector2(0.82f, 0.86f));
            }
            if (!string.IsNullOrEmpty(caption))
            {
                Label(parent, name + "Cap", caption, 12, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Color.white);
                var cap = parent.Find(name + "Cap") as RectTransform;
                if (cap != null)
                {
                    cap.anchorMin = anchor;
                    cap.anchorMax = anchor;
                    cap.pivot = new Vector2(pivot.x, 1f);
                    cap.anchoredPosition = anchored + new Vector2(0f, pivot.y > 0.5f ? -size - 2f : -size - 2f);
                    cap.sizeDelta = new Vector2(size + 28f, 22f);
                }
            }
            return btn;
        }

        private static string ResolvePanelStyle(Color? color)
        {
            if (!color.HasValue) return "panel_stone";
            Color c = color.Value;
            if (c.a < 0.05f) return "panel_inset";
            if (c.r > 0.55f && c.g > 0.42f && c.b < 0.35f) return "btn_gold";
            if (c.r > 0.45f && c.g < 0.28f && c.b < 0.25f) return "btn_crimson";
            if (c.g > 0.40f && c.r < 0.40f) return "btn_emerald";
            if (c.b > 0.38f && c.r < 0.34f) return "btn_steel";
            if (c.r > 0.34f && c.g > 0.24f && c.b < 0.26f) return "panel_parchment";
            if (c.a < 0.65f) return "panel_inset";
            return "panel_stone";
        }

        private static string ResolveButtonStyle(Color? color)
        {
            if (!color.HasValue) return "btn_bronze";
            Color c = color.Value;
            if (c.r > 0.55f && c.g > 0.42f && c.b < 0.35f) return "btn_gold";
            if (c.g > 0.40f && c.r < 0.42f) return "btn_emerald";
            if (c.r > 0.45f && c.g < 0.28f && c.b < 0.25f) return "btn_crimson";
            if (c.b > 0.38f && c.r < 0.34f) return "btn_sky";
            if (c.r < 0.24f && c.g < 0.24f && c.b < 0.26f) return "btn_slate";
            return "btn_bronze";
        }

        private static Color ComputeSpriteTint(string spriteKey, Color? requested)
        {
            if (!requested.HasValue) return Color.white;
            float a = Mathf.Clamp01(requested.Value.a);
            if (spriteKey == "badge_circle" || spriteKey == "badge_red") return new Color(1f, 1f, 1f, a);
            return new Color(1f, 1f, 1f, a < 0.05f ? a : Mathf.Max(0.92f, a));
        }

        private static Sprite BuildProceduralSprite(string key)
        {
            switch (key)
            {
                case "panel_stone":
                    return MakeBeveledFrame(128, 128, 14, 28,
                        new Color(0.14f, 0.16f, 0.20f, 0.96f),
                        new Color(0.08f, 0.10f, 0.13f, 0.98f),
                        new Color(0.72f, 0.56f, 0.30f, 1f),
                        new Color(0.36f, 0.27f, 0.14f, 1f),
                        true);
                case "modal_body":
                    return MakeBeveledFrame(128, 128, 18, 28,
                        BodyIce,
                        new Color(0.80f, 0.85f, 0.91f, 1f),
                        CardBorder,
                        new Color(0.62f, 0.70f, 0.80f, 1f),
                        false);
                case "panel_parchment":
                    return MakeBeveledFrame(128, 128, 12, 26,
                        new Color(0.34f, 0.27f, 0.18f, 0.96f),
                        new Color(0.24f, 0.18f, 0.12f, 0.98f),
                        new Color(0.80f, 0.64f, 0.34f, 1f),
                        new Color(0.42f, 0.30f, 0.14f, 1f),
                        true);
                case "card_slate":
                    return MakeBeveledFrame(96, 96, 12, 22,
                        new Color(0.16f, 0.18f, 0.22f, 0.94f),
                        new Color(0.10f, 0.12f, 0.16f, 0.96f),
                        new Color(0.58f, 0.50f, 0.34f, 0.92f),
                        new Color(0.28f, 0.24f, 0.16f, 1f),
                        false);
                case "modal_card":
                    return MakeBeveledFrame(96, 96, 14, 22,
                        CardIce,
                        new Color(0.90f, 0.93f, 0.96f, 1f),
                        CardBorder,
                        new Color(0.70f, 0.76f, 0.84f, 1f),
                        false);
                case "header_ribbon":
                    return MakeBarFrame(128, 48,
                        new Color(0.42f, 0.30f, 0.16f, 0.96f),
                        new Color(0.28f, 0.18f, 0.10f, 0.98f),
                        new Color(0.82f, 0.66f, 0.32f, 0.95f),
                        true);
                case "modal_header":
                    return MakeBarFrame(128, 48,
                        HeaderSlate,
                        new Color(0.18f, 0.24f, 0.33f, 1f),
                        new Color(0.42f, 0.54f, 0.68f, 0.95f),
                        true);
                case "progress_bg":
                    return MakeRoundedPill(64, 32,
                        new Color(0.10f, 0.12f, 0.14f, 0.92f),
                        new Color(0.58f, 0.48f, 0.28f, 0.85f));
                case "progress_gold":
                    return MakeRoundedPill(64, 32,
                        new Color(0.86f, 0.69f, 0.30f, 1f),
                        new Color(0.98f, 0.88f, 0.56f, 1f));
                case "progress_green":
                    return MakeRoundedPill(64, 32,
                        new Color(0.28f, 0.62f, 0.34f, 1f),
                        new Color(0.64f, 0.86f, 0.58f, 1f));
                case "progress_red":
                    return MakeRoundedPill(64, 32,
                        new Color(0.70f, 0.24f, 0.20f, 1f),
                        new Color(0.92f, 0.58f, 0.46f, 1f));
                case "btn_close":
                case "avatar_frame":
                case "badge_red":
                    return MakeCircleBadge(64,
                        new Color(0.86f, 0.20f, 0.18f, 1f),
                        new Color(0.56f, 0.10f, 0.10f, 1f),
                        new Color(0.98f, 0.88f, 0.68f, 1f));
                case "panel_inset":
                    return MakeBeveledFrame(96, 96, 10, 20,
                        new Color(0.08f, 0.09f, 0.12f, 0.84f),
                        new Color(0.06f, 0.07f, 0.09f, 0.88f),
                        new Color(0.36f, 0.32f, 0.24f, 0.72f),
                        new Color(0.03f, 0.04f, 0.05f, 0.90f),
                        false);
                case "top_bar":
                    return MakeBarFrame(128, 64,
                        new Color(0.13f, 0.15f, 0.19f, 0.95f),
                        new Color(0.08f, 0.09f, 0.12f, 0.97f),
                        new Color(0.74f, 0.58f, 0.30f, 0.95f),
                        false);
                case "bottom_bar":
                    return MakeBarFrame(128, 64,
                        new Color(0.14f, 0.16f, 0.20f, 0.96f),
                        new Color(0.08f, 0.09f, 0.12f, 0.98f),
                        new Color(0.76f, 0.60f, 0.32f, 0.95f),
                        true);
                case "btn_bronze":
                    return MakeButtonFrame(128, 64, 12, 22,
                        new Color(0.50f, 0.35f, 0.19f, 1f),
                        new Color(0.30f, 0.20f, 0.11f, 1f),
                        new Color(0.84f, 0.68f, 0.36f, 1f));
                case "btn_emerald":
                    return MakeButtonFrame(128, 64, 12, 22,
                        Emerald,
                        new Color(0.22f, 0.52f, 0.16f, 1f),
                        new Color(0.72f, 0.92f, 0.58f, 1f));
                case "btn_crimson":
                    return MakeButtonFrame(128, 64, 12, 22,
                        new Color(0.70f, 0.24f, 0.20f, 1f),
                        new Color(0.44f, 0.13f, 0.12f, 1f),
                        new Color(0.92f, 0.58f, 0.46f, 1f));
                case "btn_steel":
                case "btn_sky":
                    return MakeButtonFrame(128, 64, 12, 22,
                        SkyBlue,
                        SkyLip,
                        new Color(0.64f, 0.84f, 0.98f, 1f));
                case "btn_gold":
                    return MakeButtonFrame(128, 64, 12, 22,
                        Amber,
                        new Color(0.78f, 0.50f, 0.10f, 1f),
                        new Color(0.99f, 0.88f, 0.52f, 1f));
                case "btn_slate":
                    return MakeButtonFrame(128, 64, 10, 20,
                        new Color(0.22f, 0.25f, 0.30f, 0.96f),
                        new Color(0.13f, 0.15f, 0.19f, 0.98f),
                        new Color(0.64f, 0.52f, 0.30f, 0.92f));
                case "pill_bar":
                case "hud_pill":
                    return MakeRoundedPill(64, 32,
                        HudGlass,
                        new Color(0.28f, 0.36f, 0.48f, 0.90f));
                case "hud_circle":
                    return MakeCircleBadge(96,
                        new Color(0.28f, 0.58f, 0.90f, 1f),
                        SkyLip,
                        new Color(0.78f, 0.90f, 1f, 1f));
                case "quest_pill":
                    return MakeRoundedPill(96, 40,
                        QuestBlue,
                        new Color(0.62f, 0.82f, 1f, 0.95f));
                case "badge_circle":
                    return MakeCircleBadge(48,
                        new Color(0.86f, 0.20f, 0.18f, 1f),
                        new Color(0.56f, 0.10f, 0.10f, 1f),
                        new Color(0.98f, 0.88f, 0.68f, 1f));
                case "joystick_ring":
                    return MakeJoystickRing(160,
                        new Color(0.11f, 0.13f, 0.16f, 0.72f),
                        new Color(0.76f, 0.60f, 0.32f, 0.92f));
                case "joystick_knob":
                    return MakeCircleBadge(96,
                        new Color(0.84f, 0.66f, 0.34f, 0.98f),
                        new Color(0.46f, 0.33f, 0.15f, 0.98f),
                        new Color(0.98f, 0.88f, 0.60f, 1f));
                default:
                    return MakeBeveledFrame(96, 96, 10, 22,
                        new Color(0.14f, 0.16f, 0.20f, 0.96f),
                        new Color(0.08f, 0.10f, 0.13f, 0.98f),
                        BronzeBorder,
                        new Color(0.30f, 0.22f, 0.12f, 1f),
                        false);
            }
        }

        private static Sprite MakeBeveledFrame(int w, int h, int radius, int slice, Color topCol, Color botCol, Color borderOuter, Color borderInner, bool cornerRivets)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            float r = radius;

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                Color grad = Color.Lerp(botCol, topCol, ny);
                for (int x = 0; x < w; x++)
                {
                    float dist = RoundedBoxSignedDist(x + 0.5f, y + 0.5f, w, h, r);
                    if (dist > 1.2f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    // Soft outer anti-aliased edge + dark drop edge
                    float alpha = Mathf.Clamp01(1f - Mathf.Max(0f, dist));
                    Color c = grad;

                    // Subtle stone grain + inner vignette
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float vig = 1f - (nx * nx * 0.12f);
                    float grain = (((x * 13 + y * 29) & 15) / 15f - 0.5f) * 0.025f;
                    c.r = Mathf.Clamp01(c.r * vig + grain);
                    c.g = Mathf.Clamp01(c.g * vig + grain);
                    c.b = Mathf.Clamp01(c.b * vig + grain);

                    // Top subtle sheen
                    if (ny > 0.86f && dist < -4f)
                    {
                        float sheen = (ny - 0.86f) / 0.14f * 0.10f;
                        c = Color.Lerp(c, Color.white, sheen);
                    }

                    // Double medieval bronze border
                    if (dist >= -2.5f)
                    {
                        c = borderOuter;
                    }
                    else if (dist >= -4.8f)
                    {
                        c = borderInner;
                    }
                    else if (dist >= -6.2f)
                    {
                        c = Color.Lerp(borderOuter, c, 0.45f);
                    }

                    // Decorative corner rivets
                    if (cornerRivets)
                    {
                        float rx = Mathf.Min(x + 0.5f, w - (x + 0.5f));
                        float ry = Mathf.Min(y + 0.5f, h - (y + 0.5f));
                        float rivetD = Vector2.Distance(new Vector2(rx, ry), new Vector2(11f, 11f));
                        if (rivetD < 3.2f)
                        {
                            c = Color.Lerp(borderOuter * 1.18f, borderInner, rivetD / 3.2f);
                        }
                    }

                    c.a *= alpha;
                    px[y * w + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        private static Sprite MakeButtonFrame(int w, int h, int radius, int slice, Color topCol, Color botCol, Color rimCol)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            float r = radius;

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                Color grad = Color.Lerp(botCol, topCol, Mathf.Pow(ny, 0.85f));
                for (int x = 0; x < w; x++)
                {
                    float dist = RoundedBoxSignedDist(x + 0.5f, y + 0.5f, w, h, r);
                    if (dist > 1.2f)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(1f - Mathf.Max(0f, dist));
                    Color c = grad;

                    // Specular glossy top bevel
                    if (ny > 0.58f && dist < -3.5f)
                    {
                        float spec = ((ny - 0.58f) / 0.42f) * 0.22f;
                        c = Color.Lerp(c, Color.white, spec);
                    }
                    // Bottom shadow bevel
                    if (ny < 0.22f && dist < -3.5f)
                    {
                        float sh = (1f - ny / 0.22f) * 0.28f;
                        c = Color.Lerp(c, Color.black, sh);
                    }

                    if (dist >= -2.4f)
                    {
                        c = Color.Lerp(rimCol * 0.78f, rimCol, ny);
                    }
                    else if (dist >= -4.2f)
                    {
                        c = Color.Lerp(Color.black, c, 0.35f);
                    }

                    c.a *= alpha;
                    px[y * w + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        private static Sprite MakeBarFrame(int w, int h, Color topCol, Color botCol, Color trimCol, bool trimOnTop)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                Color grad = Color.Lerp(botCol, topCol, ny);
                bool isTrim = trimOnTop ? (y >= h - 4 && y <= h - 2) : (y >= 1 && y <= 3);
                bool isTrimEdge = trimOnTop ? (y == h - 1 || y == h - 5) : (y == 0 || y == 4);
                for (int x = 0; x < w; x++)
                {
                    Color c = grad;
                    if (isTrim) c = trimCol;
                    else if (isTrimEdge) c = new Color(0.05f, 0.05f, 0.06f, 0.98f);
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
        }

        private static Sprite MakeRoundedPill(int w, int h, Color fill, Color rim)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            float r = h * 0.45f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dist = RoundedBoxSignedDist(x + 0.5f, y + 0.5f, w, h, r);
                    if (dist > 1f) { px[y * w + x] = Color.clear; continue; }
                    float a = Mathf.Clamp01(1f - Mathf.Max(0f, dist));
                    Color c = dist >= -2f ? rim : fill;
                    c.a *= a;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(14, 10, 14, 10));
        }

        private static Sprite MakeCircleBadge(int size, Color topCol, Color botCol, Color rimCol)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            float half = size * 0.5f;
            float radius = half - 2f;
            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) - radius;
                    if (d > 1.2f) { px[y * size + x] = Color.clear; continue; }
                    float a = Mathf.Clamp01(1f - Mathf.Max(0f, d));
                    Color c = d >= -2.4f ? rimCol : Color.Lerp(botCol, topCol, ny);
                    c.a *= a;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakeJoystickRing(int size, Color fillCol, Color rimCol)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            float half = size * 0.5f;
            float outerR = half - 2f;
            float innerRim = outerR - 5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > outerR + 1.2f) { px[y * size + x] = Color.clear; continue; }
                    float a = Mathf.Clamp01(1f - Mathf.Max(0f, r - outerR));
                    Color c;
                    if (r >= innerRim)
                    {
                        c = rimCol;
                    }
                    else if (r >= innerRim - 3f)
                    {
                        c = new Color(0.05f, 0.05f, 0.06f, 0.85f);
                    }
                    else
                    {
                        float radial = r / innerRim;
                        c = Color.Lerp(fillCol * 0.82f, fillCol * 1.15f, radial * radial);
                        bool cross = (Mathf.Abs(dx) < 1.2f || Mathf.Abs(dy) < 1.2f) && r > 18f && r < innerRim - 14f;
                        if (cross) c = Color.Lerp(c, rimCol, 0.25f);
                    }
                    c.a *= a;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float RoundedBoxSignedDist(float px, float py, float w, float h, float r)
        {
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float qx = Mathf.Abs(px - cx) - (cx - r - 1.5f);
            float qy = Mathf.Abs(py - cy) - (cy - r - 1.5f);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
    }
}
