using UnityEngine;
using UnityEngine.UI;

namespace RiverLord.UI
{
    /// <summary>
    /// Shared medieval-slate widgets: muted stone, parchment labels, no neon glow.
    /// </summary>
    public static class VillageUiKit
    {
        public static readonly Color Slate = new Color(0.16f, 0.17f, 0.18f, 0.94f);
        public static readonly Color SlateDeep = new Color(0.11f, 0.12f, 0.13f, 0.96f);
        public static readonly Color Wood = new Color(0.38f, 0.28f, 0.16f, 0.96f);
        public static readonly Color Parchment = new Color(0.78f, 0.70f, 0.52f, 1f);
        public static readonly Color Ink = new Color(0.86f, 0.82f, 0.72f, 1f);
        public static readonly Color Muted = new Color(0.62f, 0.60f, 0.54f, 1f);
        public static readonly Color Green = new Color(0.32f, 0.48f, 0.30f, 0.96f);
        public static readonly Color GreenBar = new Color(0.38f, 0.58f, 0.34f, 1f);
        public static readonly Color Gold = new Color(0.62f, 0.50f, 0.26f, 0.96f);
        public static readonly Color Danger = new Color(0.52f, 0.22f, 0.18f, 0.96f);
        public static readonly Color Blue = new Color(0.26f, 0.36f, 0.46f, 0.96f);
        public static readonly Color Dot = new Color(0.72f, 0.22f, 0.18f, 1f);

        public static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static GameObject Panel(Transform parent, string name, Vector2 min, Vector2 max, Color? color = null)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), min, max);
            go.GetComponent<Image>().color = color ?? Slate;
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
            txt.fontSize = size;
            txt.color = color ?? Ink;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            txt.text = text;
            return txt;
        }

        public static Button Button(Transform parent, string name, string label, Vector2 min, Vector2 max,
            UnityEngine.Events.UnityAction action, Color? color = null, int fontSize = 16)
        {
            var go = Panel(parent, name, min, max, color ?? Wood);
            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => RiverLord.Feel.GameFeelManager.Instance?.Tap());
            if (action != null) btn.onClick.AddListener(action);
            var txt = Label(go.transform, "Label", label, fontSize, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, Parchment);
            txt.raycastTarget = false;
            return btn;
        }

        public static Image Image(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var go = Panel(parent, name, min, max, color);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        public static GameObject DotBadge(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = Panel(parent, name, min, max, Dot);
            go.GetComponent<Image>().raycastTarget = false;
            return go;
        }

        public static ScrollRect Scroll(Transform parent, string name, Vector2 min, Vector2 max, out RectTransform content)
        {
            var root = Panel(parent, name, min, max, new Color(0.10f, 0.11f, 0.12f, 0.55f));
            var scroll = root.GetComponent<ScrollRect>() ?? root.AddComponent<ScrollRect>();
            var mask = root.GetComponent<Mask>() ?? root.AddComponent<Mask>();
            mask.showMaskGraphic = false;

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
            var go = Panel(parent, name, min, max, new Color(0.12f, 0.13f, 0.14f, 0.96f));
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
                Object.Destroy(root.GetChild(i).gameObject);
            }
        }

        public static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }
    }
}
