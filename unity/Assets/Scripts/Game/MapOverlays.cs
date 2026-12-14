using ClassicCity.Sim;
using UnityEngine;

namespace ClassicCity.Game
{
    public enum OverlayKind { None, Population, Traffic, Pollution, Crime, LandValue, Growth, Fire, Police, Power }

    /// <summary>
    /// The original's information maps (population density, traffic, pollution, crime, land value, growth,
    /// fire and police coverage, power grid) turned into a 120×100 color image, one pixel per tile, row 0 at
    /// the top of the map. Skins lay it over their own view; transparent pixels let the city show through.
    /// </summary>
    public static class MapOverlays
    {
        public static readonly OverlayKind[] All =
        {
            OverlayKind.Population, OverlayKind.Traffic, OverlayKind.Pollution, OverlayKind.Crime,
            OverlayKind.LandValue, OverlayKind.Growth, OverlayKind.Fire, OverlayKind.Police, OverlayKind.Power,
        };

        public static string Name(OverlayKind k) => Loc.TC("map", SpanishName(k));

        static string SpanishName(OverlayKind k)
        {
            switch (k)
            {
                case OverlayKind.Population: return "Densidad";
                case OverlayKind.Traffic: return "Tránsito";
                case OverlayKind.Pollution: return "Contaminación";
                case OverlayKind.Crime: return "Delito";
                case OverlayKind.LandValue: return "Valor del suelo";
                case OverlayKind.Growth: return "Crecimiento";
                case OverlayKind.Fire: return "Bomberos";
                case OverlayKind.Police: return "Policía";
                case OverlayKind.Power: return "Luz";
                default: return "";
            }
        }

        /// <summary>One line telling how to read the colors.</summary>
        public static string Legend(OverlayKind k) => Loc.T(SpanishLegend(k));

        static string SpanishLegend(OverlayKind k)
        {
            switch (k)
            {
                case OverlayKind.Growth: return "Verde: crece  ·  Rojo: se achica";
                case OverlayKind.Power: return "Amarillo: con luz  ·  Rojo: sin luz";
                case OverlayKind.Fire:
                case OverlayKind.Police: return "Más intenso: mejor cubierto";
                case OverlayKind.LandValue:
                case OverlayKind.Population: return "Más intenso: más alto";
                default: return "Más intenso: peor";
            }
        }

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        // Bad things go from pale yellow to deep red, good things from pale to deep blue / green.
        static readonly Color32[] Bad = { new Color32(255, 236, 140, 150), new Color32(245, 150, 60, 190), new Color32(205, 45, 40, 220) };
        static readonly Color32[] Good = { new Color32(190, 225, 250, 150), new Color32(90, 160, 230, 190), new Color32(30, 70, 170, 220) };
        static readonly Color32[] Green = { new Color32(200, 240, 180, 150), new Color32(110, 200, 90, 190), new Color32(30, 130, 50, 220) };

        static Color32 Ramp(Color32[] ramp, float v)
        {
            if (v <= 0.02f) return Clear;
            v = Mathf.Clamp01(v);
            if (v < 0.5f) return Color32.Lerp(ramp[0], ramp[1], v * 2f);
            return Color32.Lerp(ramp[1], ramp[2], (v - 0.5f) * 2f);
        }

        /// <summary>Fills <paramref name="px"/> (WORLD_W × WORLD_H, row 0 = bottom of the texture).</summary>
        public static void Fill(Micropolis sim, OverlayKind kind, Color32[] px)
        {
            const int W = Micropolis.WORLD_W, H = Micropolis.WORLD_H;
            for (int y = 0; y < H; y++)
            {
                int row = (H - 1 - y) * W;
                for (int x = 0; x < W; x++)
                    px[row + x] = Pixel(sim, kind, x, y);
            }
        }

        static Color32 Pixel(Micropolis sim, OverlayKind kind, int x, int y)
        {
            switch (kind)
            {
                case OverlayKind.Population: return Ramp(Good, sim.populationDensityMap.worldGet(x, y) / 200f);
                case OverlayKind.Traffic: return Ramp(Bad, sim.trafficDensityMap.worldGet(x, y) / 200f);
                case OverlayKind.Pollution: return Ramp(Bad, sim.pollutionDensityMap.worldGet(x, y) / 200f);
                case OverlayKind.Crime: return Ramp(Bad, sim.crimeRateMap.worldGet(x, y) / 200f);
                case OverlayKind.LandValue: return Ramp(Green, sim.landValueMap.worldGet(x, y) / 200f);
                case OverlayKind.Fire: return Ramp(Good, sim.fireStationEffectMap.worldGet(x, y) / 600f);
                case OverlayKind.Police: return Ramp(Good, sim.policeStationEffectMap.worldGet(x, y) / 600f);
                case OverlayKind.Growth:
                {
                    int g = sim.rateOfGrowthMap.worldGet(x, y);
                    if (g > 0) return Ramp(Green, g / 150f);
                    if (g < 0) return Ramp(Bad, -g / 150f);
                    return Clear;
                }
                case OverlayKind.Power:
                {
                    int t = sim.map[x, y];
                    if ((t & Micropolis.CONDBIT) == 0) return Clear;
                    return sim.powerGridMap.worldGet(x, y) != 0
                        ? new Color32(250, 215, 40, 210)
                        : new Color32(215, 50, 45, 210);
                }
                default: return Clear;
            }
        }
    }
}
