using System;
using UnityEngine;
using UnityEngine.UI;

namespace LosCocos.Juguetes
{
    /// <summary>Constructores de elementos uGUI con el estilo del juego (todo por código).</summary>
    public static class UIFactory
    {
        /// <summary>Se dispara en cada botón tocado (el juego engancha acá su "tic", p. ej. <c>UIFactory.ButtonClicked = Audio.PlayClick</c>).</summary>
        public static Action ButtonClicked;

        public const int UILayer = 5;

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = UILayer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Ancla a un punto (anchorMin = anchorMax) con pivote, posición y tamaño.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Atajo: anclado arriba a la izquierda del padre, posición en (x, -y).</summary>
        public static RectTransform TopLeft(RectTransform rt, float x, float y, float w, float h) =>
            Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

        public static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Imagen; con el sprite redondeado, <paramref name="radius"/> fija el radio de las esquinas en unidades.</summary>
        public static Image AddImage(Transform parent, string name, Sprite sprite, Color color, bool raycast, float radius = UIStyle.SpriteRadius)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                img.type = Image.Type.Sliced;
                img.fillCenter = true;
                img.pixelsPerUnitMultiplier = sprite == UIStyle.Rounded ? UIStyle.SpriteRadius / Mathf.Max(1f, radius) : 1f;
            }
            return img;
        }

        /// <summary>
        /// Panel con sombra suave y borde fino un poco más oscuro (si lleva sombra). Devuelve la
        /// raíz (sin gráfico) donde agregar el contenido; <paramref name="background"/> es el
        /// fondo (raycast para que el mundo no reciba el toque).
        /// </summary>
        public static RectTransform AddPanel(Transform parent, string name, Color color, out Image background,
            float radius = UIStyle.SpriteRadius, bool shadow = true, bool raycast = true)
        {
            var root = Rect(name, parent);
            if (shadow)
            {
                AddShadow(root, 6f);
                // Borde: un rectángulo apenas más grande y más oscuro detrás del fondo.
                const float bw = UIStyle.BorderWidth;
                var border = AddImage(root, "Border", UIStyle.Rounded, UIStyle.Border(color), false, radius + bw);
                Stretch(border.rectTransform, -bw, -bw, -bw, -bw);
            }
            background = AddImage(root, "Bg", UIStyle.Rounded, color, raycast, radius);
            Stretch(background.rectTransform);
            return root;
        }

        /// <param name="extraBottom">Unidades que la sombra baja de más (el canto de los botones con volumen).</param>
        public static Image AddShadow(RectTransform target, float drop, float extraBottom = 0f)
        {
            var s = AddImage(target, "Shadow", UIStyle.Shadow, UIStyle.ShadowColor, false);
            float e = UIStyle.ShadowSpread;
            Stretch(s.rectTransform, -e, -e - drop - extraBottom, -e, -e + drop);
            return s;
        }

        public static Text AddLabel(Transform parent, string name, string text, int size, Color color,
            bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UIStyle.Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = bold && UIStyle.Font.name == "LegacyRuntime" ? FontStyle.Bold : FontStyle.Normal; // Fredoka ya es SemiBold
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 0.95f;
            return t;
        }

        /// <summary>
        /// Achica el texto (entre <paramref name="min"/> y <paramref name="max"/>) si no entra en
        /// su rectángulo. El best-fit de uGUI solo mide con desborde vertical truncado, así que
        /// se ajusta eso también. <paramref name="min"/> nunca baja de <see cref="UIStyle.MinBestFitSize"/>.
        /// </summary>
        public static Text BestFit(Text t, int min, int max)
        {
            min = Mathf.Max(min, UIStyle.MinBestFitSize);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = Mathf.Max(min, max);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        /// <summary>
        /// Botón con el estilo del juego. Con sombra y fondo opaco lleva volumen: un canto más
        /// oscuro ("Lip", <see cref="UIStyle.LipDepth"/>) que asoma por debajo del rectángulo,
        /// una franja de brillo arriba ("Gloss") y, al presionarlo, la cara baja sobre el canto
        /// (<see cref="PressScale.Depth"/>). El rectángulo del botón (zona táctil) no cambia.
        /// </summary>
        public static UIButton AddButton(Transform parent, string name, string label, Color bg, Color fg, int fontSize,
            Action onClick, float radius = UIStyle.SpriteRadius, bool shadow = true, bool depth = true)
        {
            var root = Rect(name, parent);
            bool raised = depth && shadow && bg.a >= 0.5f;
            float lip = raised ? UIStyle.LipDepth : 0f;
            if (shadow) AddShadow(root, 4f, lip);
            Image lipImg = null, gloss = null;
            if (raised)
            {
                // Zona táctil fija: la cara baja al presionar y el toque no debe "salirse" por arriba.
                var hit = AddImage(root, "HitArea", null, new Color(0, 0, 0, 0), true);
                Stretch(hit.rectTransform);
                // Misma forma que la cara, corrida hacia abajo: solo se ve la franja inferior.
                lipImg = AddImage(root, PressScale.LipName, UIStyle.Rounded, UIStyle.Lip(bg), false, radius);
                Stretch(lipImg.rectTransform, 0, -lip, 0, lip);
            }
            var img = AddImage(root, "Bg", UIStyle.Rounded, bg, true, radius);
            Stretch(img.rectTransform);
            if (raised)
            {
                gloss = AddImage(root, "Gloss", UIStyle.Rounded, UIStyle.Gloss, false, Mathf.Max(6f, radius - 5f));
                var g = gloss.rectTransform;
                g.anchorMin = new Vector2(0f, 0.56f);
                g.anchorMax = Vector2.one;
                g.pivot = new Vector2(0.5f, 0.5f);
                g.offsetMin = new Vector2(6f, 0f);
                g.offsetMax = new Vector2(-6f, -4f);
            }
            var text = AddLabel(root, "Label", label, fontSize, fg, true, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 8, 4, 8, 4);

            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.97f, 0.97f, 0.97f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.disabledColor = Color.white; // el estado deshabilitado se pinta a mano (UIButton)
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            button.onClick.AddListener(() => ButtonClicked?.Invoke()); // tic en todos los botones (deshabilitado no suena)
            if (onClick != null) button.onClick.AddListener(() => onClick());
            var press = root.gameObject.AddComponent<PressScale>();
            press.Depth = lip;
            return new UIButton(button, img, text, bg, fg, lipImg, gloss);
        }

        /// <summary>
        /// Agranda la zona táctil de un control sin cambiar su dibujo: agrega detrás una imagen
        /// transparente centrada de al menos <paramref name="minWidth"/>×<paramref name="minHeight"/>
        /// (los clics sobre ella llegan al Button del padre).
        /// </summary>
        public static Image ExpandHitArea(RectTransform control, float minWidth, float minHeight)
        {
            var hit = AddImage(control, "HitArea", null, new Color(0, 0, 0, 0), true);
            hit.rectTransform.SetAsFirstSibling();
            var size = control.rect.size;
            Place(hit.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(Mathf.Max(0, minWidth - size.x), Mathf.Max(0, minHeight - size.y)));
            // Se estira con el control y suma el faltante.
            hit.rectTransform.anchorMin = Vector2.zero;
            hit.rectTransform.anchorMax = Vector2.one;
            return hit;
        }

        /// <summary>Botón cerrar redondo con una X dibujada (sin depender de glifos).</summary>
        public static UIButton AddCloseButton(Transform parent, Action onClick)
        {
            var b = AddButton(parent, "Close", "", UIStyle.WithAlpha(UIStyle.Ink, 0.08f), UIStyle.Ink, UIStyle.MinFontSize, onClick, 44f, false);
            for (int i = 0; i < 2; i++)
            {
                var bar = AddImage(b.Rect, i == 0 ? "BarA" : "BarB", UIStyle.Rounded, UIStyle.Ink, false, 3f);
                Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34, 6));
                bar.rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45f : -45f);
            }
            return b;
        }

        /// <summary>Barra de progreso horizontal (fondo + relleno); devuelve el relleno.</summary>
        public static Image AddBar(Transform parent, string name, Color back, Color fill, out RectTransform root)
        {
            var bg = AddImage(parent, name, UIStyle.Rounded, back, false, 8f);
            root = bg.rectTransform;
            var f = AddImage(root, "Fill", UIStyle.Rounded, fill, false, 8f);
            f.rectTransform.anchorMin = Vector2.zero;
            f.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            f.rectTransform.pivot = new Vector2(0f, 0.5f);
            f.rectTransform.offsetMin = Vector2.zero;
            f.rectTransform.offsetMax = Vector2.zero;
            return f;
        }

        /// <summary>Ajusta el relleno de una barra creada con <see cref="AddBar"/> (0..1).</summary>
        public static void SetBar(Image fill, float value01)
        {
            float v = Mathf.Clamp01(value01);
            var rt = fill.rectTransform;
            if (Mathf.Abs(rt.anchorMax.x - v) > 0.0005f) rt.anchorMax = new Vector2(v, 1f);
            bool show = v > 0.001f;
            if (fill.enabled != show) fill.enabled = show;
        }

        public static void SetText(Text t, string value)
        {
            if (t.text != value) t.text = value;
        }

        public static void SetActive(Component c, bool active)
        {
            if (c.gameObject.activeSelf != active) c.gameObject.SetActive(active);
        }
    }

    /// <summary>Botón con estado habilitado/deshabilitado pintado de forma legible.</summary>
    public sealed class UIButton
    {
        public readonly Button Button;
        public readonly Image Background;
        public readonly Text Label;
        /// <summary>Canto inferior y brillo (null en botones planos).</summary>
        readonly Image _lip, _gloss;
        Color _bg, _fg;
        bool _enabled = true;

        public UIButton(Button button, Image background, Text label, Color bg, Color fg, Image lip = null, Image gloss = null)
        {
            Button = button;
            Background = background;
            Label = label;
            _bg = bg;
            _fg = fg;
            _lip = lip;
            _gloss = gloss;
        }

        public RectTransform Rect => (RectTransform)Button.transform;
        public Color DisabledBackground { get; set; } = UIStyle.Disabled;

        public void SetColors(Color bg, Color fg)
        {
            _bg = bg;
            _fg = fg;
            Apply();
        }

        public void SetInteractable(bool enabled)
        {
            if (_enabled == enabled && Button.interactable == enabled) return;
            _enabled = enabled;
            Button.interactable = enabled;
            Apply();
        }

        public void SetText(string value) => UIFactory.SetText(Label, value);

        void Apply()
        {
            var face = _enabled ? _bg : DisabledBackground;
            Background.color = face;
            Label.color = _enabled ? _fg : UIStyle.InkDisabled;
            if (_lip != null) _lip.color = UIStyle.Lip(face);
            // Deshabilitado se ve más plano: sin brillo.
            if (_gloss != null && _gloss.enabled != _enabled) _gloss.enabled = _enabled;
        }
    }

    /// <summary>
    /// Mostrar/ocultar un panel con fundido y deslizamiento cortos (tiempo no escalado).
    /// Oculto: inactivo y sin bloquear toques.
    /// </summary>
    public sealed class PanelAnim
    {
        const float Duration = 0.16f;
        readonly RectTransform _rt;
        readonly CanvasGroup _group;
        readonly Vector2 _shown;
        readonly Vector2 _hiddenOffset;
        float _t;
        bool _visible;

        public PanelAnim(RectTransform rt, Vector2 hiddenOffset)
        {
            _rt = rt;
            _group = rt.gameObject.AddComponent<CanvasGroup>();
            _shown = rt.anchoredPosition;
            _hiddenOffset = hiddenOffset;
            _visible = false;
            _t = 0f;
            Apply();
            rt.gameObject.SetActive(false);
        }

        public bool Visible => _visible;

        public void Set(bool visible)
        {
            if (visible == _visible) return;
            _visible = visible;
            _group.blocksRaycasts = visible;
            _group.interactable = visible;
            if (visible) _rt.gameObject.SetActive(true);
            if (!Application.isPlaying) Snap();
        }

        public void Snap()
        {
            _t = _visible ? 1f : 0f;
            Apply();
            if (!_visible) _rt.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            float target = _visible ? 1f : 0f;
            if (_t == target) return;
            _t = Mathf.MoveTowards(_t, target, dt / Duration);
            Apply();
            if (!_visible && _t <= 0f) _rt.gameObject.SetActive(false);
        }

        void Apply()
        {
            float e = 1f - (1f - _t) * (1f - _t);
            _group.alpha = _t;
            _rt.anchoredPosition = _shown + _hiddenOffset * (1f - e);
        }
    }
}
