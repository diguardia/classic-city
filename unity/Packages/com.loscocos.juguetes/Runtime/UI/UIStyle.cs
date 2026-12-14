using System;
using UnityEngine;

namespace LosCocos.Juguetes
{
    /// <summary>
    /// Paleta, fuente y sprites de la UI. Los sprites (rectángulo redondeado 9-slice, sombra
    /// suave, círculo, estrella) se generan en runtime con bordes antialiasados.
    /// </summary>
    public static class UIStyle
    {
        public static readonly Color Cream = Hex(0xFFF6E6);
        public static readonly Color CreamDark = Hex(0xF2E4CC);
        public static readonly Color Card = Hex(0xFFFDF8);
        public static readonly Color Ink = Hex(0x4A3A2E);
        public static readonly Color InkSoft = Hex(0x7D6858);
        public static readonly Color Accent = Hex(0xE0704A);
        public static readonly Color Ok = Hex(0x7BA05B);
        public static readonly Color OkDark = Hex(0x55803A);
        /// <summary>Verde oscuro para cifras positivas sobre crema (contraste ≥ 4.5:1).</summary>
        public static readonly Color IncomeInk = Hex(0x3C6827);
        public static readonly Color Gold = Hex(0xE8B84A);
        public static readonly Color GoldDark = Hex(0x9A6B12);
        public static readonly Color Danger = Hex(0xC4553A);
        public static readonly Color Disabled = Hex(0xDCD2C4);
        public static readonly Color InkDisabled = Hex(0x9D8E80);
        public static readonly Color OnColor = Hex(0xFFFBF2);
        public static readonly Color Divider = Hex(0x4A3A2E, 0.12f);
        public static readonly Color ShadowColor = new Color(0.29f, 0.20f, 0.13f, 0.26f);
        public static readonly Color Dim = new Color(0.17f, 0.12f, 0.08f, 0.55f);

        /// <summary>
        /// Piso de tamaño de texto (unidades de la referencia 1920×1080, match 0.5): con esto
        /// el texto más chico sigue legible en un teléfono. Ningún texto fijo usa menos.
        /// </summary>
        public const int MinFontSize = 22;
        /// <summary>Piso para textos con best-fit (se achican solo si no entran).</summary>
        public const int MinBestFitSize = 20;

        /// <summary>Opacidad de los paneles: el mundo se intuye detrás.</summary>
        public const float PanelAlpha = 0.95f;

        /// <summary>Radio (px) de las esquinas del sprite redondeado; con multiplicador 1 equivale a 24 unidades de referencia.</summary>
        public const float SpriteRadius = 24f;
        /// <summary>Cuánto se extiende la sombra fuera del panel (unidades).</summary>
        public const float ShadowSpread = 16f;

        /// <summary>Alto del canto inferior ("labio") de los botones con volumen (unidades).</summary>
        public const float LipDepth = 8f;
        /// <summary>Grosor del borde fino de paneles y tarjetas (unidades).</summary>
        public const float BorderWidth = 2f;
        /// <summary>Brillo de la franja superior de los botones con volumen.</summary>
        public static readonly Color Gloss = new Color(1f, 1f, 1f, 0.08f);

        /// <summary>Versión oscura y cálida de un color (canto de botones, bordes); conserva el alfa.</summary>
        public static Color Shade(Color c, float amount)
        {
            var dark = Color.Lerp(new Color(c.r * (1f - amount), c.g * (1f - amount), c.b * (1f - amount)), Ink, amount * 0.35f);
            dark.a = c.a;
            return dark;
        }

        /// <summary>Color del canto inferior de un botón con fondo <paramref name="face"/>.</summary>
        public static Color Lip(Color face) => Shade(face, 0.26f);

        /// <summary>Color del borde fino de un panel con fondo <paramref name="fill"/>.</summary>
        public static Color Border(Color fill) => Shade(fill, 0.12f);

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        static Font _font;
        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.Load<Font>("Fonts/Fredoka-SemiBold"); if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // Fredoka (OFL), ver Runtime/Resources/Fonts del kit
                return _font;
            }
        }

        static Sprite _rounded, _shadow, _circle, _star;

        /// <summary>Rectángulo redondeado blanco, 9-slice.</summary>
        public static Sprite Rounded => _rounded != null ? _rounded : (_rounded = CreateRounded());
        /// <summary>Sombra difusa 9-slice (el borde del panel queda a <see cref="ShadowSpread"/> unidades del borde del sprite).</summary>
        public static Sprite Shadow => _shadow != null ? _shadow : (_shadow = CreateShadow());
        public static Sprite Circle => _circle != null ? _circle : (_circle = CreateCircle());
        public static Sprite Star => _star != null ? _star : (_star = CreateStar());

        static Sprite CreateRounded()
        {
            const int size = 64;
            const float half = size * 0.5f;
            const float r = SpriteRadius;
            return Make("UI_Rounded", size, 4, (x, y) => SdRoundBox(x, y, half, half, r) <= 0f ? 1f : 0f,
                new Vector4(r + 1, r + 1, r + 1, r + 1));
        }

        static Sprite CreateShadow()
        {
            const int size = 64;
            const float boxHalf = size * 0.5f - ShadowSpread;
            return Make("UI_Shadow", size, 1, (x, y) =>
            {
                float d = SdRoundBox(x, y, boxHalf, boxHalf, 12f);
                float a = Mathf.Clamp01(1f - (d + 6f) / (ShadowSpread + 6f));
                return a * a * (3f - 2f * a);
            }, new Vector4(31, 31, 31, 31));
        }

        static Sprite CreateCircle()
        {
            const int size = 64;
            return Make("UI_Circle", size, 4, (x, y) => x * x + y * y <= 31.5f * 31.5f ? 1f : 0f, Vector4.zero);
        }

        static Sprite CreateStar()
        {
            const int size = 64;
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float rad = (i % 2 == 0) ? 31f : 13f;
                pts[i] = new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad - 1.5f);
            }
            return Make("UI_Star", size, 4, (x, y) => InsidePolygon(pts, x, y) ? 1f : 0f, Vector4.zero);
        }

        static Sprite Make(string name, int size, int samples, Func<float, float, float> coverage, Vector4 border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            float inv = 1f / (samples * samples);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float a = 0f;
                    for (int sy = 0; sy < samples; sy++)
                    for (int sx = 0; sx < samples; sx++)
                    {
                        float px = x + (sx + 0.5f) / samples - half;
                        float py = y + (sy + 0.5f) / samples - half;
                        a += coverage(px, py);
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a * inv) * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        static float SdRoundBox(float px, float py, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(px) - hx + r;
            float qy = Mathf.Abs(py) - hy + r;
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static bool InsidePolygon(Vector2[] pts, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                if ((pts[i].y > y) != (pts[j].y > y) &&
                    x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                    inside = !inside;
            }
            return inside;
        }
    }
}
