using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClassicCity.Skins.Toy
{
    /// <summary>
    /// White HUD glyphs (tinted by the Image color) drawn in code from distance functions, antialiased:
    /// menu, pause, speed chevrons, chart, map, star, magnifier, person and coin. Made once and cached.
    /// The design grid is 96×96 with the origin in the middle and y up.
    /// </summary>
    public static class ToyUiIcons
    {
        const int Size = 96;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Menu => Get("menu", (x, y) =>
            Min(Capsule(x, y, -26, 22, 26, 22, 6), Capsule(x, y, -26, 0, 26, 0, 6), Capsule(x, y, -26, -22, 26, -22, 6)));

        public static Sprite Pause => Get("pause", (x, y) => Min(Box(x + 13, y, 7, 26, 5), Box(x - 13, y, 7, 26, 5)));

        /// <summary>One to four "play" triangles side by side: the game speed.</summary>
        public static Sprite Speed(int n) => Get("speed" + n, (x, y) =>
        {
            float w = 26f, step = n <= 1 ? 0 : Mathf.Min(19f, 56f / (n - 1));
            float start = -step * (n - 1) * 0.5f;
            float d = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float cx = start + i * step;
                d = Mathf.Min(d, Triangle(x, y, cx - w * 0.5f + 2, 20, cx - w * 0.5f + 2, -20, cx + w * 0.5f + 2, 0) - 2.5f);
            }
            return d;
        });

        public static Sprite Chart => Get("chart", (x, y) =>
            Min(Box(x + 24, y + 12, 8, 16, 4), Box(x, y + 2, 8, 26, 4), Box(x - 24, y - 6, 8, 34, 4)));

        public static Sprite Map => Get("map", (x, y) =>
        {
            // Three folded panels, the middle one raised.
            float a = Poly(x, y, new[] { new Vector2(-38, 26), new Vector2(-14, 34), new Vector2(-14, -26), new Vector2(-38, -34) });
            float b = Poly(x, y, new[] { new Vector2(-10, 34), new Vector2(10, 26), new Vector2(10, -34), new Vector2(-10, -26) });
            float c = Poly(x, y, new[] { new Vector2(14, 26), new Vector2(38, 34), new Vector2(38, -26), new Vector2(14, -34) });
            return Min(a, b, c) - 2f;
        });

        public static Sprite Star => Get("star", (x, y) =>
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 40f : 17f;
                pts[i] = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r - 3f);
            }
            return Poly(x, y, pts) - 3f;
        });

        public static Sprite Magnifier => Get("look", (x, y) =>
            Min(Mathf.Abs(Length(x + 8, y - 8) - 20f) - 6f, Capsule(x, y, 8, -8, 32, -32, 8)));

        public static Sprite Person => Get("person", (x, y) =>
            Min(Length(x, y - 20) - 15f, Box(x, y + 24, 28, 16, 16)));

        public static Sprite Coin => Get("coin", (x, y) => Length(x, y) - 40f);

        // ------------------------------------------------------------ painter

        static Sprite Get(string key, Func<float, float, float> sdf)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                name = "UiIcon_" + key,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[Size * Size];
            const int ss = 4;
            for (int j = 0; j < Size; j++)
            for (int i = 0; i < Size; i++)
            {
                float a = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float x = i + (sx + 0.5f) / ss - Size * 0.5f;
                    float y = j + (sy + 0.5f) / ss - Size * 0.5f;
                    if (sdf(x, y) <= 0) a += 1;
                }
                px[j * Size + i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a / (ss * ss) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            s.name = tex.name;
            s.hideFlags = HideFlags.DontSave;
            cache[key] = s;
            return s;
        }

        static float Min(float a, float b) => Mathf.Min(a, b);
        static float Min(float a, float b, float c) => Mathf.Min(a, Mathf.Min(b, c));
        static float Length(float x, float y) => Mathf.Sqrt(x * x + y * y);

        /// <summary>Rounded box centred on the origin: half sizes hx, hy and corner radius r.</summary>
        static float Box(float x, float y, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x) - hx + r, qy = Mathf.Abs(y) - hy + r;
            return Length(Mathf.Max(qx, 0), Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static float Capsule(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            return Length(pax - bax * h, pay - bay * h) - r;
        }

        static float Triangle(float x, float y, float ax, float ay, float bx, float by, float cx, float cy) =>
            Poly(x, y, new[] { new Vector2(ax, ay), new Vector2(bx, by), new Vector2(cx, cy) });

        /// <summary>Signed distance to a simple polygon (negative inside).</summary>
        static float Poly(float x, float y, Vector2[] v)
        {
            var p = new Vector2(x, y);
            float d = Vector2.SqrMagnitude(p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                var e = v[j] - v[i];
                var w = p - v[i];
                var b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }
    }
}
