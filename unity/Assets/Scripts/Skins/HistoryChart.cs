using ClassicCity.Sim;
using UnityEngine;

namespace ClassicCity.Skins
{
    /// <summary>
    /// Draws the engine's six histories (residential, commercial, industrial, money, crime, pollution) into a
    /// texture the way the original graph window does: the three populations share one scale (their maximum
    /// over the period), money, crime and pollution use their fixed 0–255 range (money 128 = no gain or loss).
    /// Newest month on the right.
    /// </summary>
    public static class HistoryChart
    {
        public const int Series = Micropolis.HISTORY_TYPE_COUNT;

        public static void Draw(Micropolis sim, int scale, bool[] visible, Texture2D tex,
            Color32 background, Color32 grid, Color32[] colors, int thickness = 3)
        {
            int w = tex.width, h = tex.height;
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = background;

            const int pad = 12;
            int left = pad, right = w - pad, bottom = pad, top = h - pad;
            for (int k = 0; k <= 4; k++)
            {
                int y = bottom + (top - bottom) * k / 4;
                for (int x = left; x <= right; x++) Set(px, w, h, x, y, grid);
            }
            for (int k = 0; k <= 10; k++)
            {
                int x = left + (right - left) * k / 10;
                for (int y = bottom; y <= top; y++) if (y % 6 < 3) Set(px, w, h, x, y, grid);
            }

            const int n = Micropolis.HISTORY_COUNT;
            int popMax = 1;
            for (int t = 0; t < 3; t++)
                for (int i = 0; i < n; i++)
                    popMax = Mathf.Max(popMax, sim.getHistory(t, scale, i));

            for (int t = 0; t < Series; t++)
            {
                if (visible != null && !visible[t]) continue;
                float max = t < 3 ? popMax : 255f;
                int px0 = 0, py0 = 0;
                for (int i = n - 1; i >= 0; i--)
                {
                    float v = Mathf.Clamp01(Mathf.Max(0, sim.getHistory(t, scale, i)) / max);
                    int x = left + (right - left) * (n - 1 - i) / (n - 1);
                    int y = bottom + Mathf.RoundToInt((top - bottom) * v);
                    if (i < n - 1) Line(px, w, h, px0, py0, x, y, colors[t], thickness);
                    px0 = x;
                    py0 = y;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false);
        }

        static void Set(Color32[] px, int w, int h, int x, int y, Color32 c)
        {
            if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = c;
        }

        static void Line(Color32[] px, int w, int h, int x0, int y0, int x1, int y1, Color32 c, int thick)
        {
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            int r = thick / 2;
            while (true)
            {
                for (int oy = -r; oy <= r; oy++)
                    for (int ox = -r; ox <= r; ox++)
                        Set(px, w, h, x0 + ox, y0 + oy, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }
    }
}
