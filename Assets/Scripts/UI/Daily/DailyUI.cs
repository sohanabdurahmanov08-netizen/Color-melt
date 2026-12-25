using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ColorMelt.UI
{
    /// <summary>
    /// Small helpers that build uGUI elements in code for the daily windows:
    /// an overlay canvas, kit panels and buttons, text and a soft white
    /// circle for paint swatches.
    /// </summary>
    /// <summary>Swallows clicks so they do not reach a parent that closes the window.</summary>
    internal class DailyClickBlocker : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData) { }
    }

    internal static class DailyUI
    {
        private const int CircleSize = 128;
        private static Sprite _circle;
        private static Sprite _square;

        public static DailyStyle Style => DailyStyle.Instance;

        /// <summary>Anti-aliased white disc, tinted per swatch.</summary>
        public static Sprite Circle
        {
            get
            {
                if (_circle != null) return _circle;
                var texture = new Texture2D(CircleSize, CircleSize, TextureFormat.RGBA32, false)
                {
                    name = "Daily Circle",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                var pixels = new Color32[CircleSize * CircleSize];
                var radius = CircleSize * 0.5f;
                for (var y = 0; y < CircleSize; y++)
                for (var x = 0; x < CircleSize; x++)
                {
                    var dx = x + 0.5f - radius;
                    var dy = y + 0.5f - radius;
                    var alpha = Mathf.Clamp01(radius - 1f - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    pixels[y * CircleSize + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                _circle = Sprite.Create(texture, new Rect(0, 0, CircleSize, CircleSize), new Vector2(0.5f, 0.5f), 100f);
                return _circle;
            }
        }

        /// <summary>Plain white sprite for bars and backgrounds.</summary>
        public static Sprite Square
        {
            get
            {
                if (_square != null) return _square;
                var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "Daily Square" };
                var pixels = new Color32[16];
                for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                _square = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
                return _square;
            }
        }

        /// <summary>Screen-space canvas scaled like the game's own canvases.</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1284f, 2778f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static RectTransform Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool sliced = false)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sliced && sprite != null)
            {
                image.type = UnityEngine.UI.Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
            }
            else
            {
                image.preserveAspect = true;
            }
            return image;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, bool onButton,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var label = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            var style = Style;
            if (style.font != null) label.font = style.font;
            var material = onButton ? style.buttonText : style.flatText;
            if (material != null) label.fontSharedMaterial = material;
            label.text = text;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.5f;
            label.fontSizeMax = size;
            label.alignment = alignment;
            label.color = onButton ? Color.white : style.ink;
            label.raycastTarget = false;
            label.richText = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        /// <summary>Kit button with a centred label; returns the button, the label is its first TMP child.</summary>
        public static Button Button(Transform parent, string name, Sprite sprite, string text, float fontSize, UnityAction onClick)
        {
            var image = Image(parent, name, sprite, Color.white, sliced: true);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.disabledColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            image.gameObject.AddComponent<UIButtonFeedback>();

            // The kit's bottom edge is drawn into the sprite; keep text on the face.
            var label = Text(image.transform, "Label", text, fontSize, onButton: true);
            Stretch(label.rectTransform, 24f, 22f, 24f, 10f);
            return button;
        }

        public static TextMeshProUGUI LabelOf(Button button) => button.GetComponentInChildren<TextMeshProUGUI>(true);

        public static LayoutElement Layout(Component target, float preferredHeight, float preferredWidth = -1f)
        {
            var element = target.GetComponent<LayoutElement>();
            if (element == null) element = target.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = preferredHeight;
            element.minHeight = preferredHeight;
            if (preferredWidth >= 0f)
            {
                element.preferredWidth = preferredWidth;
                element.minWidth = preferredWidth;
            }
            return element;
        }

        public static HorizontalLayoutGroup Row(RectTransform rect, float spacing, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var row = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = spacing;
            row.childAlignment = alignment;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            return row;
        }

        /// <summary>"120 [coin]" as rich text with the coin drawn by a sprite next to it.</summary>
        public static RectTransform CoinAmount(Transform parent, int coins, float size, bool onButton)
        {
            var root = Rect("Coins", parent);
            var row = Row(root, size * 0.15f);
            row.childForceExpandHeight = false;
            var icon = Image(root, "Coin", Style.coin, Color.white);
            Layout(icon, size, size);
            var text = Text(root, "Amount", "+" + coins, size, onButton, TextAlignmentOptions.MidlineLeft);
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            Layout(text, size * 1.2f, text.GetPreferredValues().x + 4f);
            return root;
        }

        /// <summary>Fades a canvas group and pops its content, like UIWindow.</summary>
        public static System.Collections.IEnumerator Pop(CanvasGroup group, RectTransform content, bool open, Action done = null)
        {
            const float openTime = 0.3f;
            const float closeTime = 0.16f;
            var duration = open ? openTime : closeTime;
            group.blocksRaycasts = open;
            group.interactable = open;
            for (var time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                var t = time / duration;
                group.alpha = open ? t : 1f - t;
                if (content != null)
                    content.localScale = Vector3.one * (open ? EaseOutBack(t) : Mathf.Lerp(1f, 0.9f, t));
                yield return null;
            }
            group.alpha = open ? 1f : 0f;
            if (content != null) content.localScale = Vector3.one;
            done?.Invoke();
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            var eased = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            return Mathf.LerpUnclamped(0.8f, 1f, eased);
        }
    }
}
