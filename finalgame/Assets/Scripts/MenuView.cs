using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BrewRush
{
    internal sealed class MenuView : IDisposable
    {
        private static readonly Color Cream = new Color32(251, 241, 221, 255);
        private static readonly Color Brown = new Color32(64, 44, 35, 255);
        private static readonly Color LightSage = new Color32(227, 233, 216, 255);
        private static readonly Color Sage = new Color32(86, 116, 90, 255);
        private static readonly Color Track = new Color32(212, 214, 193, 255);
        private readonly TMP_FontAsset font;
        private readonly EventSystem events;
        private readonly RectTransform canvas;
        private readonly Texture2D texture;
        private readonly Sprite rounded;
        private RectTransform card;
        private GameObject backdrop;

        internal MenuView(TMP_FontAsset font, EventSystem events)
        {
            this.font = font;
            this.events = events;
            texture = MakeRoundedTexture();
            rounded = Sprite.Create(texture, new Rect(0, 0, 48, 48), new Vector2(.5f, .5f), 100,
                0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
            var root = new GameObject("Brew Rush Menus", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = (RectTransform)root.transform;
            var layer = root.GetComponent<Canvas>();
            layer.renderMode = RenderMode.ScreenSpaceOverlay;
            layer.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        internal void Open(string title, string subtitle, bool standalone, bool titleScreen)
        {
            Hide();
            var shade = Rect("Backdrop", canvas);
            backdrop = shade.gameObject;
            Stretch(shade, Vector2.zero, Vector2.one);
            Image(shade, new Color32(43, 33, 25, titleScreen ? (byte)20 : standalone ? (byte)126 : (byte)183), false)
                .raycastTarget = true;
            card = Rect("Menu Card", shade);
            card.sizeDelta = new Vector2(titleScreen ? 482 : 654, 0);
            if (titleScreen)
            {
                card.anchorMin = card.anchorMax = card.pivot = new Vector2(0, .5f);
                card.anchoredPosition = new Vector2(66, 0);
            }
            Image(card, Cream);
            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(48, 31, 22, 75);
            shadow.effectDistance = new Vector2(0, -7);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(38, 38, 27, 32);
            layout.spacing = titleScreen ? 11 : 7;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var fitter = card.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var accent = Row("Sage Accent", 6);
            Image(accent, Sage);
            Label(Row("Title", titleScreen ? 80 : 58), title, titleScreen ? 65 : 41, Brown)
                .fontStyle = FontStyles.Bold;
            if (!string.IsNullOrEmpty(subtitle))
                Label(Row("Subtitle", 52), subtitle, titleScreen ? 24 : 21, Brown);
        }

        internal void Hide()
        {
            events.SetSelectedGameObject(null);
            if (backdrop == null)
                return;
            backdrop.SetActive(false);
            UnityEngine.Object.Destroy(backdrop);
            backdrop = null;
        }

        internal void Copy(string text, float height)
        {
            var label = Label(Row("Menu Information", height), text, 22, Brown);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.margin = new Vector4(15, 0, 9, 0);
            label.lineSpacing = 4f;
        }

        internal void Recipe(string title, string steps, Sprite icon)
        {
            var row = Row(title, 34);
            Image(row, LightSage);
            if (icon != null)
            {
                var iconRect = Region("Product Icon", row, .016f, .083f);
                iconRect.offsetMin = new Vector2(0, 2);
                iconRect.offsetMax = new Vector2(0, -2);
                var picture = Image(iconRect, Color.white, false);
                picture.sprite = icon;
                picture.preserveAspect = true;
            }
            Label(Region("Product", row, .10f, .34f), title, 20, Brown).alignment = TextAlignmentOptions.MidlineLeft;
            Label(Region("Steps", row, .35f, .98f), steps, 19, Brown).alignment = TextAlignmentOptions.MidlineLeft;
        }

        internal void Stat(string title, string amount, bool featured = false)
        {
            var row = Row(title, featured ? 40 : 31);
            Image(row, featured ? LightSage : new Color32(244, 232, 211, 255));
            Label(Region("Metric", row, .035f, .75f), title, 20, Brown).alignment = TextAlignmentOptions.MidlineLeft;
            var value = Label(Region("Value", row, .75f, .965f), amount, featured ? 24 : 21, Brown);
            value.alignment = TextAlignmentOptions.MidlineRight;
            value.fontStyle = FontStyles.Bold;
        }

        internal void Rating(int stars, Sprite star)
        {
            if (star != null)
            {
                var row = Row("Rating Stars", 32);
                for (int i = 0; i < 5; i++)
                {
                    var icon = Rect($"Star {i + 1}", row);
                    icon.anchoredPosition = new Vector2((i - 2) * 37, 0);
                    icon.sizeDelta = new Vector2(30, 30);
                    var image = Image(icon, i < stars ? new Color32(161, 106, 39, 255) : Track, false);
                    image.sprite = star;
                }
            }
            Label(Row("Rating Description", 24), $"Overall rating  {stars} / 5 stars", 18, Brown);
        }

        internal void Button(string title, Action onClick, bool primary = false)
        {
            var row = Row(title, 49);
            var image = Image(row, Color.white);
            image.raycastTarget = true;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            SetButtonColors(button, primary ? Sage : LightSage, primary);
            var text = Rect("Label", row);
            Stretch(text, Vector2.zero, Vector2.one);
            Label(text, title, 24, primary ? Color.white : Brown);
            var hover = row.gameObject.AddComponent<EventTrigger>();
            var pointerEnter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            pointerEnter.callback.AddListener(_ => BrewFeedback.Play(FeedbackSound.Hover, .40f, true));
            hover.triggers.Add(pointerEnter);
            button.onClick.AddListener(() =>
            {
                BrewFeedback.Play(FeedbackSound.Click, .63f, true);
                onClick();
            });
            Focus(button);
        }

        internal void Slider(string title, float min, float max, float current, Action<float> changed)
        {
            var row = Row(title, 51);
            var label = Label(Region("Label", row, 0, .46f), title, 21, Brown);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            var control = Region("Slider", row, .48f, .85f);
            var track = Rect("Track", control);
            Stretch(track, new Vector2(0, .38f), new Vector2(1, .62f));
            Image(track, Track);
            var fill = Rect("Fill", track);
            Stretch(fill, Vector2.zero, Vector2.one);
            Image(fill, Sage);
            var handleArea = Rect("Handle Area", control);
            Stretch(handleArea, Vector2.zero, Vector2.one);
            handleArea.offsetMin = new Vector2(11, 0);
            handleArea.offsetMax = new Vector2(-11, 0);
            var handle = Rect("Handle", handleArea);
            handle.sizeDelta = new Vector2(23, 30);
            handle.anchorMin = new Vector2(.5f, .5f);
            handle.anchorMax = new Vector2(.5f, .5f);
            var knob = Image(handle, Color.white);
            var hit = Image(control, new Color(1, 1, 1, 0), false);
            hit.raycastTarget = true;
            var slider = control.gameObject.AddComponent<Slider>();
            slider.targetGraphic = knob;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(current);
            SetButtonColors(slider, Sage, true);
            var value = Label(Region("Current Value", row, .86f, 1), current.ToString("P0"), 20, Brown);
            slider.onValueChanged.AddListener(amount =>
            {
                changed(amount);
                value.text = amount.ToString("P0");
            });
            Focus(slider);
        }

        internal void Toggle(string title, bool current, Action<bool> changed)
        {
            var row = Row(title, 48);
            var hit = Image(row, Color.white);
            hit.raycastTarget = true;
            var label = Label(Region("Label", row, .03f, .75f), title, 21, Brown);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            var value = Label(Region("Value", row, .78f, .97f), current ? "On" : "Off", 21, Brown);
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = hit;
            toggle.SetIsOnWithoutNotify(current);
            SetButtonColors(toggle, LightSage, false);
            toggle.onValueChanged.AddListener(on =>
            {
                changed(on);
                value.text = on ? "On" : "Off";
            });
            Focus(toggle);
        }

        private void Focus(Selectable control)
        {
            if (events.currentSelectedGameObject == null)
                events.SetSelectedGameObject(control.gameObject);
        }

        private RectTransform Row(string name, float height)
        {
            var row = Rect(name, card);
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            return row;
        }

        private TMP_Text Label(RectTransform rect, string text, float size, Color color)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
                label.font = font;
            label.text = text;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        private Image Image(RectTransform rect, Color color, bool round = true)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (round)
            {
                image.sprite = rounded;
                image.type = UnityEngine.UI.Image.Type.Sliced;
            }
            return image;
        }

        private static void SetButtonColors(Selectable item, Color color, bool strong)
        {
            var colors = item.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, strong ? Color.white : Sage, .21f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Color.Lerp(color, Brown, .21f);
            colors.fadeDuration = .14f;
            item.colors = colors;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Region(string name, Transform parent, float left, float right)
        {
            var rect = Rect(name, parent);
            Stretch(rect, new Vector2(left, 0), new Vector2(right, 1));
            return rect;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Texture2D MakeRoundedTexture()
        {
            const int size = 48;
            var result = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + .5f - 24f) - 8f, 0f);
                float dy = Mathf.Max(Mathf.Abs(y + .5f - 24f) - 8f, 0f);
                byte alpha = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(16f - Mathf.Sqrt(dx * dx + dy * dy)));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            result.wrapMode = TextureWrapMode.Clamp;
            result.SetPixels32(pixels);
            result.Apply(false, true);
            return result;
        }

        public void Dispose()
        {
            if (canvas != null)
                UnityEngine.Object.Destroy(canvas.gameObject);
            UnityEngine.Object.Destroy(rounded);
            UnityEngine.Object.Destroy(texture);
        }
    }
}
