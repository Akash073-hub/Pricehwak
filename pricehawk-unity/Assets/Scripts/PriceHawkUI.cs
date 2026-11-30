using System;
using UnityEngine;
using UnityEngine.UI;

namespace PriceHawk
{
    public static class PriceHawkUI
    {
        static Font defaultFont;
        static Sprite roundedCardSprite;
        static Sprite roundedButtonSprite;
        static Sprite pillSprite;
        static Sprite circleSprite;

        public static Font GetFont(int size = 16)
        {
            if (defaultFont != null) return defaultFont;
            try
            {
                defaultFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Inter", "SF Pro Text", "Segoe UI", "Roboto", "Liberation Sans", "DejaVu Sans", "Helvetica", "Arial" },
                    size);
            }
            catch { }
            if (defaultFont == null)
            {
                try { defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            }
            if (defaultFont == null)
            {
                try { defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            }
            return defaultFont;
        }

        public static Sprite CardSprite => roundedCardSprite ?? (roundedCardSprite = CreateRoundedSprite(64, 10));
        public static Sprite ButtonSprite => roundedButtonSprite ?? (roundedButtonSprite = CreateRoundedSprite(48, 8));
        public static Sprite PillSprite => pillSprite ?? (pillSprite = CreateRoundedSprite(40, 8));
        public static Sprite CircleSprite => circleSprite ?? (circleSprite = CreateCircleSprite(32));

        static Sprite CreateRoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float r = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(r - x - 0.5f, x + 0.5f - (size - r)));
                    float dy = Mathf.Max(0, Mathf.Max(r - y - 0.5f, y + 0.5f - (size - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        static Sprite CreateCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float center = size * 0.5f;
            float r = center - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.75f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static Image Panel(Transform parent, string name, Color color, Sprite sprite = null, bool sliced = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            }
            return img;
        }

        public static RectTransform Card(Transform parent, string name, int padding = 20, int spacing = 12, Color? bgColor = null, Color? borderColor = null)
        {
            var outer = Panel(parent, name, borderColor ?? PriceHawkTheme.Border, CardSprite);
            var outerLayout = outer.gameObject.AddComponent<VerticalLayoutGroup>();
            outerLayout.padding = new RectOffset(1, 1, 1, 1);
            outerLayout.childControlWidth = true;
            outerLayout.childControlHeight = true;
            outerLayout.childForceExpandWidth = true;
            outerLayout.childForceExpandHeight = false;

            var inner = Panel(outer.transform, "Inner", bgColor ?? PriceHawkTheme.Surface, CardSprite);
            var innerLayout = inner.gameObject.AddComponent<VerticalLayoutGroup>();
            innerLayout.padding = new RectOffset(padding, padding, padding, padding);
            innerLayout.spacing = spacing;
            innerLayout.childControlWidth = true;
            innerLayout.childControlHeight = true;
            innerLayout.childForceExpandWidth = true;
            innerLayout.childForceExpandHeight = false;

            return inner.rectTransform;
        }

        public static RectTransform Well(Transform parent, string name, int padding = 16, int spacing = 10, Color? bgColor = null)
        {
            var img = Panel(parent, name, bgColor ?? PriceHawkTheme.Surface2, CardSprite);
            var layout = img.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return img.rectTransform;
        }

        public static RectTransform HStack(Transform parent, string name, int spacing = 10, TextAnchor align = TextAnchor.MiddleLeft, bool expandWidth = false)
        {
            var rt = Rect(parent, name);
            var hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = spacing;
            hl.childAlignment = align;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = expandWidth;
            hl.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform VStack(Transform parent, string name, int spacing = 8)
        {
            var rt = Rect(parent, name);
            var vl = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            return rt;
        }

        public static LayoutElement SetLayout(Component c, float minH = -1, float prefH = -1, float minW = -1, float prefW = -1, float flexW = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            if (minH >= 0) le.minHeight = minH;
            if (prefH >= 0) le.preferredHeight = prefH;
            if (minW >= 0) le.minWidth = minW;
            if (prefW >= 0) le.preferredWidth = prefW;
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        public static Text Label(Transform parent, string text, int size, Color color, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.text = text;
            t.font = GetFont(size);
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        public static RectTransform Badge(Transform parent, string text, Color textColor, Color bgColor, int fontSize = 12)
        {
            var img = Panel(parent, "Badge", bgColor, ButtonSprite);
            var hl = img.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(10, 10, 4, 4);
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = false;

            var lbl = Label(img.transform, text, fontSize, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(img, minH: fontSize + 12, prefH: fontSize + 12);
            return img.rectTransform;
        }

        public static Button ActionButton(Transform parent, string title, Action onClick, Color bgColor, Color textColor, int height = 40, int fontSize = 14, bool pill = false, Color? borderColor = null)
        {
            Sprite spr = pill ? PillSprite : ButtonSprite;
            Image targetImg;
            GameObject rootGo;

            if (borderColor.HasValue)
            {
                var outer = Panel(parent, "Button_" + title, borderColor.Value, spr);
                var vl = outer.gameObject.AddComponent<VerticalLayoutGroup>();
                vl.padding = new RectOffset(1, 1, 1, 1);
                vl.childControlWidth = true;
                vl.childControlHeight = true;
                vl.childForceExpandWidth = true;
                vl.childForceExpandHeight = true;

                targetImg = Panel(outer.transform, "Inner", bgColor, spr);
                rootGo = outer.gameObject;
            }
            else
            {
                targetImg = Panel(parent, "Button_" + title, bgColor, spr);
                rootGo = targetImg.gameObject;
            }

            var btn = rootGo.AddComponent<Button>();
            btn.targetGraphic = targetImg;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.94f, 0.92f, 1f);
            colors.selectedColor = new Color(0.95f, 0.94f, 0.92f, 1f);
            colors.pressedColor = new Color(0.86f, 0.84f, 0.81f, 1f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var lbl = Label(targetImg.transform, title, fontSize, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            var lrt = lbl.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(12, 2);
            lrt.offsetMax = new Vector2(-12, -2);

            SetLayout(rootGo.transform, minH: height, prefH: height);
            return btn;
        }

        public static InputField Input(Transform parent, string placeholder, string initialValue = "", InputField.ContentType contentType = InputField.ContentType.Standard, int height = 44)
        {
            var border = Panel(parent, "InputBorder", PriceHawkTheme.Border, ButtonSprite);
            var vl = border.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(1, 1, 1, 1);
            vl.childControlWidth = true;
            vl.childControlHeight = true;

            var bg = Panel(border.transform, "InputField", PriceHawkTheme.Surface, ButtonSprite);
            var field = bg.gameObject.AddComponent<InputField>();
            field.contentType = contentType;
            field.text = initialValue;

            var textComp = Label(bg.transform, initialValue, 16, PriceHawkTheme.White, FontStyle.Normal, TextAnchor.MiddleLeft);
            textComp.horizontalOverflow = HorizontalWrapMode.Overflow;
            textComp.supportRichText = false;
            var trt = textComp.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14, 4);
            trt.offsetMax = new Vector2(-14, -4);

            var ph = Label(bg.transform, placeholder, 15, PriceHawkTheme.Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            var prt = ph.rectTransform;
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(14, 4);
            prt.offsetMax = new Vector2(-14, -4);

            field.textComponent = textComp;
            field.placeholder = ph;
            SetLayout(border, minH: height, prefH: height);
            return field;
        }

        public static void ProgressBar(Transform parent, float ratio, Color fillColor, int height = 10)
        {
            var track = Panel(parent, "ProgressTrack", PriceHawkTheme.Surface3, PillSprite);
            SetLayout(track, minH: height, prefH: height);

            var fill = Panel(track.transform, "ProgressFill", fillColor, PillSprite);
            var frt = fill.rectTransform;
            frt.anchorMin = new Vector2(0, 0);
            frt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
        }

        public static void Spacer(Transform parent, float height)
        {
            var rt = Rect(parent, "Spacer");
            SetLayout(rt, minH: height, prefH: height);
        }

        public static void Divider(Transform parent)
        {
            var img = Panel(parent, "Divider", PriceHawkTheme.Border);
            SetLayout(img, minH: 1, prefH: 1);
        }

        public static void HairlineV(Transform parent)
        {
            var img = Panel(parent, "HairlineV", PriceHawkTheme.Border);
            SetLayout(img, minW: 1, prefW: 1);
        }
    }
}
