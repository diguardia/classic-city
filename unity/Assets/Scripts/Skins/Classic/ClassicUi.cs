using System;
using UnityEngine;
using UnityEngine.UI;

namespace ClassicCity.Skins.Classic
{
    /// <summary>
    /// Tiny uGUI factory with the look of the 1989 game: grey bevelled panels, black text, no rounded corners.
    /// Reference resolution 1920×1080, touch targets of at least 96 units.
    /// </summary>
    public static class ClassicUi
    {
        public static readonly Color Face = new Color32(0xC0, 0xC0, 0xC0, 0xFF);
        public static readonly Color Light = new Color32(0xF4, 0xF4, 0xF4, 0xFF);
        public static readonly Color Shadow = new Color32(0x6E, 0x6E, 0x6E, 0xFF);
        public static readonly Color Ink = new Color32(0x10, 0x10, 0x10, 0xFF);
        public static readonly Color Selected = new Color32(0xFF, 0xF2, 0x8C, 0xFF);
        public static readonly Color Res = new Color32(0x2E, 0xB8, 0x2E, 0xFF);
        public static readonly Color Com = new Color32(0x3A, 0x5C, 0xE8, 0xFF);
        public static readonly Color Ind = new Color32(0xE8, 0xC8, 0x1E, 0xFF);

        static Font font;
        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        /// <summary>Raised bevel: light top-left edge, dark bottom-right edge, grey face.</summary>
        public static RectTransform Panel(string name, Transform parent, Color? face = null, bool sunken = false)
        {
            var rt = Rect(name, parent);
            var shadow = rt.gameObject.AddComponent<Image>();
            shadow.color = sunken ? Light : Shadow;
            var hi = Rect("Bevel", rt).Place(Vector2.zero, Vector2.one, new Vector2(0, 3), new Vector2(-3, 0));
            hi.gameObject.AddComponent<Image>().color = sunken ? Shadow : Light;
            hi.GetComponent<Image>().raycastTarget = false;
            var faceRt = Rect("Face", rt).Place(Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
            var img = faceRt.gameObject.AddComponent<Image>();
            img.color = face ?? Face;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>The face (inner area) of a panel made by <see cref="Panel"/>, where content goes.</summary>
        public static RectTransform FaceOf(RectTransform panel) => (RectTransform)panel.Find("Face");

        public static Text Label(Transform parent, string text, int size = 30, TextAnchor anchor = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal)
        {
            var rt = Rect("Label", parent).Place(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = Ink;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public static Button Button(Transform parent, string text, Action onClick, int fontSize = 30)
        {
            var rt = Panel("Button", parent);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            var colors = btn.colors;
            colors.pressedColor = new Color(0.55f, 0.55f, 0.55f);
            btn.colors = colors;
            if (text != null) Label(FaceOf(rt), text, fontSize, TextAnchor.MiddleCenter); // null: icon button, no label
            btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static Button IconButton(Transform parent, Sprite icon, Action onClick)
        {
            var b = Button(parent, null, onClick);
            var face = FaceOf((RectTransform)b.transform);
            var iconRt = Rect("Icon", face).Place(Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            var img = iconRt.gameObject.AddComponent<Image>();
            img.sprite = icon;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return b;
        }

        public static void SetFace(Button b, Color c)
        {
            var face = FaceOf((RectTransform)b.transform);
            if (face != null) face.GetComponent<Image>().color = c;
        }

        public static Sprite LoadSprite(string resourcePath)
        {
            var tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Vertical stack inside a rect, children laid out top to bottom with fixed heights.</summary>
        public static VerticalLayoutGroup VStack(RectTransform rt, float spacing = 8, int padding = 12)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childControlHeight = true;
            v.childControlWidth = true;
            v.childForceExpandHeight = false;
            v.childForceExpandWidth = true;
            return v;
        }

        public static T Height<T>(this T c, float h) where T : Component
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h;
            le.minHeight = h;
            return c;
        }

        public static T Width<T>(this T c, float w) where T : Component
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.minWidth = w;
            return c;
        }

        public static HorizontalLayoutGroup HRow(Transform parent, float height, float spacing = 8)
        {
            var rt = Rect("Row", parent);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childControlHeight = true;
            h.childControlWidth = true;
            h.childForceExpandHeight = true;
            h.childForceExpandWidth = true;
            rt.Height(height);
            return h;
        }
    }
}
