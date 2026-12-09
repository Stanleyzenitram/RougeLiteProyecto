using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RogueLiteDemo
{
    /// <summary>
    /// Runtime uGUI construction helpers: fonts, generated rounded sprites and
    /// simple layout utilities. No prefabs or imported assets required.
    /// </summary>
    public static class UIFactory
    {
        private static Font font;
        private static Sprite rounded;
        private static Sprite circle;
        private static Sprite diamond;
        private static Sprite bolt;
        private static Sprite vignette;

        public static Font Font
        {
            get
            {
                if (font != null)
                    return font;

                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null)
                    font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (font == null)
                    font = Font.CreateDynamicFontFromOSFont(
                        new[] { "Segoe UI", "Arial", "Tahoma" }, 24);

                return font;
            }
        }

        public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRoundedSprite();
        public static Sprite Circle => circle != null ? circle : circle = MakeCircleSprite();
        public static Sprite Diamond => diamond != null ? diamond : diamond = MakeDiamondSprite();
        public static Sprite Bolt => bolt != null ? bolt : bolt = MakeBoltSprite();
        public static Sprite Vignette => vignette != null ? vignette : vignette = MakeVignetteSprite();

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }

        public static void ResetCache()
        {
            font = null;
            rounded = null;
            circle = null;
            diamond = null;
            bolt = null;
            vignette = null;
        }

        // ------------------------------------------------------------- objects

        public static RectTransform Rect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(100f, 100f);
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color,
            bool sliced = false, bool raycastTarget = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(100f, 100f);

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycastTarget;
            if (sliced)
            {
                image.type = UnityEngine.UI.Image.Type.Sliced;
                image.fillCenter = true;
            }
            return image;
        }

        public static Text Text(
            Transform parent,
            string name,
            string content,
            int size,
            Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Normal)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(200f, 30f);

            Text text = go.GetComponent<Text>();
            text.font = Font;
            text.text = content;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.supportRichText = true;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            return text;
        }

        public static RectTransform Panel(
            Transform parent,
            string name,
            Vector2 size,
            Color fill,
            Color border,
            float borderWidth = 2f)
        {
            RectTransform root = Rect(parent, name);
            root.sizeDelta = size;

            Image borderImage = Image(root, "Border", Rounded, border, true);
            Stretch(borderImage.rectTransform, 0f, 0f, 0f, 0f);

            Image fillImage = Image(root, "Fill", Rounded, fill, true);
            Stretch(fillImage.rectTransform, borderWidth, borderWidth, borderWidth, borderWidth);

            return root;
        }

        public static Text ActionButton(Transform parent, string label, float x, float y,
            float width, System.Action onClick)
        {
            Image face = Image(parent, label, Rounded, Hex("#344253"), true);
            face.rectTransform.anchoredPosition = new Vector2(x, y);
            face.rectTransform.sizeDelta = new Vector2(width, 46f);
            Text caption = Text(face.transform, "Label", label, 16, Color.white);
            Stretch(caption.rectTransform, 0, 0, 0, 0);
            MakeButton(face, onClick);
            return caption;
        }

        public static void EnsurePointerInput(Transform parent)
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                events = new GameObject("EventSystem").AddComponent<EventSystem>();
                events.transform.SetParent(parent, false);
            }
            if (events.GetComponent<BaseInputModule>() == null)
                events.gameObject.AddComponent<InputSystemUIInputModule>();
            events.sendNavigationEvents = false; // Keyboard shortcuts are handled by GameManager.
        }

        public static Button MakeButton(Image target, System.Action onClick)
        {
            if (target == null)
                return null;

            target.raycastTarget = true;
            Button button = target.gameObject.GetComponent<Button>();
            if (button == null)
                button = target.gameObject.AddComponent<Button>();

            button.targetGraphic = target;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            button.onClick.RemoveAllListeners();
            if (onClick != null)
                button.onClick.AddListener(() => onClick());
            return button;
        }

        public static Image Bar(
            Transform parent,
            string name,
            Vector2 size,
            Color background,
            Color fillColor,
            out RectTransform fillRect)
        {
            Image backgroundImage = Image(parent, name, Rounded, background, true, false);
            backgroundImage.rectTransform.sizeDelta = size;

            Image fill = Image(backgroundImage.transform, "Fill", Rounded, fillColor, true);
            fillRect = fill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);

            Image shine = Image(fill.transform, "Shine", Rounded, new Color(1f, 1f, 1f, 0.16f), true);
            Stretch(shine.rectTransform, 3f, 3f, 2f, -0f);
            shine.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            shine.rectTransform.anchorMax = new Vector2(1f, 0.8f);
            shine.rectTransform.offsetMin = new Vector2(2f, 0f);
            shine.rectTransform.offsetMax = new Vector2(-2f, 0f);

            return backgroundImage;
        }

        public static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        // ------------------------------------------------------------- sprites

        private static Sprite MakeRoundedSprite()
        {
            const int size = 64;
            const float radius = 15f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "RoundedRect"
            };

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float dx = Mathf.Max(Mathf.Abs(px - size * 0.5f) - (size * 0.5f - radius), 0f);
                    float dy = Mathf.Max(Mathf.Abs(py - size * 0.5f) - (size * 0.5f - radius), 0f);
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((radius - distance) * 0.9f + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            DemoAssets.Track(texture);

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(17f, 17f, 17f, 17f));
            sprite.name = "RoundedRect";
            DemoAssets.Track(sprite);
            return sprite;
        }

        private static Sprite MakeCircleSprite()
        {
            const int size = 96;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Circle"
            };

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / (size * 0.5f);
                    float alpha = Mathf.Clamp01((1f - distance) * size * 0.55f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            DemoAssets.Track(texture);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Circle";
            DemoAssets.Track(sprite);
            return sprite;
        }

        private static Sprite MakeDiamondSprite()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Diamond"
            };

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f) / size - 0.5f) * 2f;
                    float ny = Mathf.Abs((y + 0.5f) / size - 0.5f) * 2f;
                    float distance = nx + ny;
                    float alpha = Mathf.Clamp01((1f - distance) * size * 0.6f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            DemoAssets.Track(texture);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Diamond";
            DemoAssets.Track(sprite);
            return sprite;
        }

        private static Sprite MakeBoltSprite()
        {
            const int size = 96;
            Vector2[] polygon =
            {
                new Vector2(0.60f, 0.04f),
                new Vector2(0.22f, 0.56f),
                new Vector2(0.47f, 0.56f),
                new Vector2(0.37f, 0.96f),
                new Vector2(0.80f, 0.40f),
                new Vector2(0.55f, 0.40f),
                new Vector2(0.72f, 0.04f)
            };

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Bolt"
            };

            Color[] pixels = new Color[size * size];
            const int sub = 3;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < sub; sy++)
                    {
                        for (int sx = 0; sx < sub; sx++)
                        {
                            float u = (x + (sx + 0.5f) / sub) / size;
                            float v = (y + (sy + 0.5f) / sub) / size;
                            if (PointInPolygon(new Vector2(u, v), polygon))
                                hits++;
                        }
                    }

                    float alpha = hits / (float)(sub * sub);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            DemoAssets.Track(texture);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Bolt";
            DemoAssets.Track(sprite);
            return sprite;
        }

        private static Sprite MakeVignetteSprite()
        {
            const int size = 192;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Vignette"
            };

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / (size * 0.5f);
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1.05f, distance));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            DemoAssets.Track(texture);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Vignette";
            DemoAssets.Track(sprite);
            return sprite;
        }

        private static bool PointInPolygon(Vector2 point, IReadOnlyList<Vector2> polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[j];
                bool intersect = ((a.y > point.y) != (b.y > point.y)) &&
                                 (point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y + 0.000001f) + a.x);
                if (intersect)
                    inside = !inside;
            }
            return inside;
        }
    }
}
