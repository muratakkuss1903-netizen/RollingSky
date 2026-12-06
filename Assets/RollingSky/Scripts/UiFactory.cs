using System;
using UnityEngine;
using UnityEngine.UI;

namespace RollingSky
{
    /// <summary>uGUI kontrollerini kodla üreten ortak fabrika (Godot sürümündeki UiFactory karşılığı).</summary>
    public static class UiFactory
    {
        public static readonly Color ColCyan = new Color(0f, 0.9f, 1f);
        public static readonly Color ColMagenta = new Color(1f, 0f, 0.55f);
        public static readonly Color ColYellow = new Color(1f, 0.85f, 0.25f);
        public static readonly Color ColText = new Color(0.95f, 0.97f, 1f);
        public static readonly Color ColMuted = new Color(0.62f, 0.68f, 0.85f);
        public static readonly Color ColPanel = new Color(0.08f, 0.10f, 0.22f, 0.95f);
        public static readonly Color ColDim = new Color(0.02f, 0.03f, 0.08f, 0.78f);
        public static readonly Color ColDarkText = new Color(0.04f, 0.05f, 0.10f);

        static Font _font;
        public static Font UiFont
        {
            get
            {
                if (_font != null) return _font;
                // Önce proje içindeki gömülü font (mobil build'de de çalışır)
                _font = Resources.Load<Font>("Fonts/Arial");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (_font == null)
                    _font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Segoe UI", "Helvetica", "sans-serif" }, 20);
                if (_font == null)
                    _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return _font;
            }
        }

        public static GameObject CreateGO(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        public static RectTransform Rect(GameObject go) { return go.transform as RectTransform; }

        public static void SetFull(RectTransform rt, float lo = 0f, float hi = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(lo, lo);
            rt.offsetMax = new Vector2(-hi, -hi);
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        public static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        /// <summary>Üstten itibaren, ortalanmış sabit genişlikte yerleştirir ve yeni y değerini döndürür.</summary>
        public static float PlaceCenter(RectTransform rt, float top, float height, float width)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(-width * 0.5f, -top - height);
            rt.offsetMax = new Vector2(width * 0.5f, -top);
            return top + height;
        }

        /// <summary>Üstten itibaren tam genişlikte yerleştirir.</summary>
        public static float PlaceStretch(RectTransform rt, float top, float height, float pad = 24f)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(pad, -top - height);
            rt.offsetMax = new Vector2(-pad, -top);
            return top + height;
        }

        public static Image CreateImage(Transform parent, string name, Color color)
        {
            var go = CreateGO(name, parent);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text CreateText(Transform parent, string name, string text, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var go = CreateGO(name, parent);
            var t = go.AddComponent<Text>();
            t.font = UiFont;
            t.fontSize = size;
            t.color = color;
            t.text = text;
            t.alignment = alignment;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        public static Button CreateButton(Transform parent, string name, string text, Color bgColor, Action onClick, int fontSize = 22)
        {
            var go = CreateGO(name, parent);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.65f, 0.7f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var label = CreateText(go.transform, "Text", text, fontSize, ColDarkText);
            SetFull(Rect(label.gameObject));
            return btn;
        }

        /// <summary>İlerleme çubuğu oluşturur; dönen Image'ın fillAmount'u sürülür.</summary>
        public static Image CreateProgressBar(Transform parent, string name, Color fillColor)
        {
            var bg = CreateImage(parent, name + "BG", new Color(0.03f, 0.05f, 0.12f, 0.85f));
            var fillGo = CreateGO(name + "Fill", bg.transform);
            var fill = fillGo.AddComponent<Image>();
            fill.color = fillColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;
            SetFull(Rect(fillGo), 2f, 2f);
            return fill;
        }

        public static void SetToggleVisual(Toggle toggle, bool on)
        {
            if (toggle == null || toggle.targetGraphic == null) return;
            var img = toggle.targetGraphic as Image;
            if (img != null) img.color = on ? new Color(0f, 0.75f, 0.85f, 1f) : new Color(0.16f, 0.18f, 0.28f, 1f);
        }

        public static GameObject CreateToggleRow(Transform parent, string labelText, bool initial, Action<bool> onChanged, out Toggle toggle)
        {
            var row = CreateGO("ToggleRow_" + labelText, parent);
            var label = CreateText(row.transform, "Label", labelText, 20, ColText, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            label.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
            label.rectTransform.offsetMin = new Vector2(0f, -20f);
            label.rectTransform.offsetMax = new Vector2(260f, 20f);

            var toggleGo = CreateGO("Toggle", row.transform);
            var rt = Rect(toggleGo);
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.offsetMin = new Vector2(-68f, -16f);
            rt.offsetMax = new Vector2(-4f, 16f);

            var bg = toggleGo.AddComponent<Image>();
            toggle = toggleGo.AddComponent<Toggle>();
            toggle.targetGraphic = bg;
            toggle.transition = Selectable.Transition.None;

            var handleGo = CreateGO("Handle", toggleGo.transform);
            var handleImg = handleGo.AddComponent<Image>();
            handleImg.color = Color.white;
            var hRt = Rect(handleGo);
            hRt.anchorMin = new Vector2(0f, 0.5f);
            hRt.anchorMax = new Vector2(0f, 0.5f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(24f, 24f);
            hRt.anchoredPosition = new Vector2(16f, 0f);

            toggle.graphic = handleImg;
            toggle.SetIsOnWithoutNotify(initial);
            SetToggleVisual(toggle, initial);
            if (onChanged != null)
            {
                var capturedToggle = toggle;
                capturedToggle.onValueChanged.AddListener(v =>
                {
                    SetToggleVisual(capturedToggle, v);
                    onChanged(v);
                });
            }
            return row;
        }

        public static GameObject CreateSliderRow(Transform parent, string labelText, float initial, Action<float> onChanged, out Slider slider)
        {
            var row = CreateGO("SliderRow_" + labelText, parent);
            var label = CreateText(row.transform, "Label", labelText, 19, ColText, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            label.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
            label.rectTransform.offsetMin = new Vector2(0f, -20f);
            label.rectTransform.offsetMax = new Vector2(180f, 20f);

            var sliderGo = CreateGO("Slider", row.transform);
            var sRt = Rect(sliderGo);
            sRt.anchorMin = new Vector2(1f, 0.5f);
            sRt.anchorMax = new Vector2(1f, 0.5f);
            sRt.pivot = new Vector2(1f, 0.5f);
            sRt.offsetMin = new Vector2(-240f, -12f);
            sRt.offsetMax = new Vector2(-4f, 12f);

            var bg = sliderGo.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.12f, 0.22f, 1f);
            slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;

            var fillAreaGo = CreateGO("FillArea", sliderGo.transform);
            var faRt = Rect(fillAreaGo);
            SetRect(faRt, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Vector2(10f, 0f), new Vector2(-10f, 0f));

            var fillGo = CreateGO("Fill", fillAreaGo.transform);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = ColCyan;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = 0;
            SetFull(Rect(fillGo));

            var handleAreaGo = CreateGO("HandleArea", sliderGo.transform);
            var haRt = Rect(handleAreaGo);
            SetRect(haRt, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Vector2(10f, 0f), new Vector2(-10f, 0f));

            var handleGo = CreateGO("Handle", handleAreaGo.transform);
            var handleImg = handleGo.AddComponent<Image>();
            handleImg.color = Color.white;
            var hRt = Rect(handleGo);
            hRt.anchorMin = new Vector2(0f, 0.5f);
            hRt.anchorMax = new Vector2(0f, 0.5f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(20f, 20f);

            slider.fillRect = Rect(fillGo);
            slider.handleRect = hRt;
            slider.targetGraphic = handleImg;
            slider.SetValueWithoutNotify(initial);
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
            return row;
        }

        public static InputField CreateInputField(Transform parent, string placeholder, string initial)
        {
            var go = CreateGO("NameField", parent);
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.12f, 1f);
            var field = go.AddComponent<InputField>();
            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = 16;

            var ph = CreateText(go.transform, "Placeholder", placeholder, 20, new Color(0.5f, 0.55f, 0.7f));
            SetRect(Rect(ph.gameObject), Vector2.zero, Vector2.one, new Vector2(12f, 4f), new Vector2(-12f, -4f));
            ph.fontStyle = FontStyle.Italic;

            var txt = CreateText(go.transform, "Text", "", 20, ColText);
            SetRect(Rect(txt.gameObject), Vector2.zero, Vector2.one, new Vector2(12f, 4f), new Vector2(-12f, -4f));
            txt.alignment = TextAnchor.MiddleCenter;

            field.textComponent = txt;
            field.placeholder = ph;
            if (!string.IsNullOrEmpty(initial)) field.text = initial;
            return field;
        }
    }
}
