using ClassicCity.Sim;
using static ClassicCity.Sim.Micropolis;

namespace ClassicCity.Skins.Toy
{
    /// <summary>What the ground of a tile is made of in the house skin.</summary>
    public enum Ground : byte { Grass, Water, Soil, Road, Ripio, Plaza, Stone, Lawn, Sand }

    /// <summary>Animated extra on a tile, handled outside the combined meshes.</summary>
    public enum TileFx : byte { None, Fire, Smoke, BigSmoke, NoPower }

    /// <summary>How the house skin draws one map tile: its ground and up to three stamped models.</summary>
    public struct TileDesc
    {
        public Ground ground;
        public int m0, m1, m2;
        /// <summary>Quarter turns of <see cref="m0"/> (0 faces north, 1 east, 2 south, 3 west).</summary>
        public byte rot0;
        /// <summary>Where <see cref="m0"/> stands relative to the tile centre (world x and z, in tiles).</summary>
        public float ox, oz;
        /// <summary>Land tile: which neighbours are water (1 N, 2 E, 4 S, 8 W), for the shore skirt.</summary>
        public byte waterEdges;
        /// <summary>Neighbours (of 8) of the other kind, land or water: non-zero on the coast.</summary>
        public byte coast;
        public TileFx fx;

        public int Signature()
        {
            unchecked
            {
                int h = (int)ground;
                h = h * 31 + m0; h = h * 31 + m1; h = h * 31 + m2;
                h = h * 31 + rot0; h = h * 31 + waterEdges; h = h * 31 + coast; h = h * 31 + (int)fx;
                return h;
            }
        }
    }

    /// <summary>Reads the original tile numbers and decides the toy look of each tile.</summary>
    public static class ToyTiles
    {
        static int Seed(int x, int y, int n) => (int)(LosCocos.Juguetes.ToyHash.Hash(x, y, 17) % (uint)n);

        /// <summary>1 on land, 0 on water; outside the map, the nearest tile on the edge.</summary>
        public static float LandAt(ushort[,] map, int x, int y)
        {
            x = x < 0 ? 0 : x >= WORLD_W ? WORLD_W - 1 : x;
            y = y < 0 ? 0 : y >= WORLD_H ? WORLD_H - 1 : y;
            return IsWater(map[x, y] & LOMASK) ? 0f : 1f;
        }

        /// <summary>Bare land (grass, trees) or open water: ground the rounded coast may reshape.</summary>
        public static bool Natural(in TileDesc d) =>
            d.m1 == 0 && d.m2 == 0 && d.fx == TileFx.None &&
            (d.ground == Ground.Water ? d.m0 == 0 : d.ground == Ground.Grass && (d.m0 == 0 || (d.m0 >> 16) == ToyModels.Trees));

        static int Tile(ushort[,] map, int x, int y) =>
            x < 0 || y < 0 || x >= WORLD_W || y >= WORLD_H ? -1 : map[x, y] & LOMASK;

        public static bool IsWater(int t) =>
            (t >= WATER_LOW && t <= WATER_HIGH) || (t >= FLOOD && t <= LASTFLOOD) || IsBridge(t) ||
            t == HPOWER || t == VPOWER || t == HRAIL || t == VRAIL;

        public static bool IsBridge(int t) =>
            (t >= ROADBASE && t <= LASTROAD && RoadShape(t) is 0 or 1 or 15) || (t >= HBRDG0 && t <= HBRDG3) || (t >= VBRDG0 && t <= VBRDG3);

        static int RoadShape(int t) => (t - ROADBASE) % 16;

        public static bool IsRoad(int t) =>
            (t >= ROADBASE && t <= LASTROAD) || t == HRAILROAD || t == VRAILROAD || t == ROADVPOWERH ||
            (t >= HBRDG0 && t <= HBRDG3) || (t >= VBRDG0 && t <= VBRDG3);

        public static bool IsRail(int t) => (t >= RAILBASE && t <= LASTRAIL) || t == RAILHPOWERV || t == RAILVPOWERH;

        public static bool IsPower(int t) =>
            (t >= POWERBASE && t <= LASTPOWER) || t == HROADPOWER || t == VROADPOWER || t == ROADVPOWERH;

        static bool IsZone(int t) => t >= RESBASE && t <= LASTZONE || t >= CHURCH1BASE;

        static int Mask(ushort[,] map, int x, int y, System.Func<int, bool> link)
        {
            int m = 0;
            if (Link(Tile(map, x, y - 1), link)) m |= 1;
            if (Link(Tile(map, x + 1, y), link)) m |= 2;
            if (Link(Tile(map, x, y + 1), link)) m |= 4;
            if (Link(Tile(map, x - 1, y), link)) m |= 8;
            return m;
        }

        static bool Link(int t, System.Func<int, bool> link) => t >= 0 && link(t);

        static readonly System.Func<int, bool> roadLink = IsRoad, railLink = IsRail;
        static readonly System.Func<int, bool> powerLink = t => IsPower(t) || IsZone(t) || t == RAILHPOWERV || t == RAILVPOWERH;

        public static void Describe(ushort[,] map, int x, int y, ref TileDesc d)
        {
            d = default;
            ushort raw = map[x, y];
            int t = raw & LOMASK;

            if (IsWater(t)) d.ground = Ground.Water;
            else
            {
                d.ground = Ground.Grass;
                int w = 0;
                if (IsWaterAt(map, x, y - 1)) w |= 1;
                if (IsWaterAt(map, x + 1, y)) w |= 2;
                if (IsWaterAt(map, x, y + 1)) w |= 4;
                if (IsWaterAt(map, x - 1, y)) w |= 8;
                d.waterEdges = (byte)w;
            }
            {
                // Which of the 8 neighbours are of the other kind (water next to land, land next to water):
                // the rounded coast drawn on this tile depends on all of them.
                bool water = d.ground == Ground.Water;
                int k = 0, bit = 1;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        if (IsWaterAt(map, x + dx, y + dy) != water && Tile(map, x + dx, y + dy) >= 0) k |= bit;
                        bit <<= 1;
                    }
                d.coast = (byte)k;
            }

            if (t == DIRT || (t >= WATER_LOW && t <= WATER_HIGH) || (t >= FLOOD && t <= LASTFLOOD)) return;

            if (t >= TREEBASE && t <= WOODS5)
            {
                d.m0 = ToyModels.Id(ToyModels.Trees, ((t >= WOODS ? 1 : 0) << 3) | Seed(x, y, 8));
                return;
            }
            if (t >= RUBBLE && t <= LASTRUBBLE) { d.ground = Ground.Soil; d.m0 = ToyModels.Id(ToyModels.Rubble, Seed(x, y, 4)); return; }
            if (t == RADTILE) { d.ground = Ground.Soil; d.m0 = ToyModels.Id(ToyModels.Radiation, Seed(x, y, 4)); return; }
            if (t >= FIREBASE && t <= LASTFIRE) { d.ground = Ground.Soil; d.m0 = ToyModels.Id(ToyModels.Ash, Seed(x, y, 4)); d.fx = TileFx.Fire; return; }
            if (t < ROADBASE) return;

            bool road = IsRoad(t), rail = IsRail(t), power = IsPower(t);
            if (road || rail || power)
            {
                if (road)
                {
                    int mask = Mask(map, x, y, roadLink);
                    if (IsBridge(t))
                    {
                        d.m0 = ToyModels.Id(ToyModels.Bridge, mask);
                        return;
                    }
                    if (mask == 0) mask = (t >= ROADBASE && t <= LASTROAD && RoadShape(t) is 3 or 14) ? 5 : 10;
                    d.ground = Ground.Road;
                    d.m0 = ToyModels.Id(ToyModels.Road, mask | (power ? 16 : 0));
                    // Traffic is drawn live by ToyTraffic (cars that drive), not stamped into the map.
                }
                if (rail)
                {
                    if (!road) d.ground = d.ground == Ground.Water ? Ground.Water : Ground.Ripio;
                    d.m1 = ToyModels.Id(ToyModels.Rail, Mask(map, x, y, railLink) | (d.ground == Ground.Water ? 16 : 0));
                }
                if (power && !road)
                    d.m2 = ToyModels.Id(ToyModels.Power, Mask(map, x, y, powerLink) | (d.ground == Ground.Water ? 16 : 0));
                return;
            }

            d.ground = ZoneGround(t);
            if (t == FOUNTAIN) { d.m0 = ToyModels.Id(ToyModels.Fountain, 0); return; }
            if (t >= HOUSE && t <= HHTHR)
            {
                d.m0 = ToyModels.Id(ToyModels.House, ((t - HOUSE) << 3) | Seed(x, y, 4));
                d.rot0 = FaceRoad(map, x, y, 0);
                return;
            }
            if ((raw & ZONEBIT) == 0) return;
            DescribeZoneCenter(map, x, y, t, raw, ref d);
        }

        static bool IsWaterAt(ushort[,] map, int x, int y)
        {
            int t = Tile(map, x, y);
            return t >= 0 && IsWater(t);
        }

        static Ground ZoneGround(int t)
        {
            if (t >= CHURCH1BASE) return Ground.Lawn;
            if (t <= CHURCH + 4) return Ground.Lawn;           // residential, hospital, church
            if (t <= COMLAST) return Ground.Plaza;
            if (t < PORTBASE) return Ground.Ripio;
            if (t <= LASTPORT) return Ground.Stone;
            if (t < COALBASE) return Ground.Grass;              // airport
            if (t <= LASTPOWERPLANT) return Ground.Stone;
            if (t < STADIUMBASE) return Ground.Plaza;           // fire and police stations
            if (t < NUCLEARBASE) return Ground.Lawn;
            if (t <= LASTZONE) return Ground.Stone;
            if (t >= RADAR0 && t <= RADAR7) return Ground.Grass;
            if (t >= TINYEXP && t <= TINYEXPLAST) return Ground.Soil;
            if (t >= COALSMOKE1 && t < FOOTBALLGAME1) return Ground.Stone;
            if (t >= FOOTBALLGAME1 && t < VBRDG0) return Ground.Lawn;
            if (t >= NUKESWIRL1 && t <= NUKESWIRL4) return Ground.Stone;
            return Ground.Ripio;                                // industrial animations
        }

        static void DescribeZoneCenter(ushort[,] map, int x, int y, int t, ushort raw, ref TileDesc d)
        {
            bool powered = (raw & PWRBIT) != 0;
            bool needsPower = true;
            int seed3 = Seed(x, y, 3);
            if (t == FREEZ)
            {
                bool houses = false;
                for (int dy = -1; dy <= 1 && !houses; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int n = Tile(map, x + dx, y + dy);
                        if (n >= HOUSE && n <= HHTHR) { houses = true; break; }
                    }
                if (!houses) d.m0 = ToyModels.Id(ToyModels.EmptyZone, 0);
            }
            else if (t >= RZB && t < HOSPITALBASE)
            {
                int idx = (t - RZB) / 9;
                d.m0 = ToyModels.Id(ToyModels.Res, (idx & 3) | (((idx >> 2) & 3) << 2) | (seed3 << 4));
            }
            else if (t >= HOSPITALBASE && t < CHURCHBASE) d.m0 = ToyModels.Id(ToyModels.Hospital, 0);
            else if ((t >= CHURCHBASE && t < COMBASE) || t >= CHURCH1BASE) d.m0 = ToyModels.Id(ToyModels.Church, 0);
            else if (t == COMCLR) d.m0 = ToyModels.Id(ToyModels.EmptyZone, 1);
            else if (t >= CZB && t <= COMLAST)
            {
                int idx = (t - CZB) / 9;
                d.m0 = ToyModels.Id(ToyModels.Com, (idx % 5) + 5 * ((idx / 5) % 4) + 20 * seed3);
            }
            else if (t == INDCLR) d.m0 = ToyModels.Id(ToyModels.EmptyZone, 2);
            else if (t >= IZB && t < PORTBASE)
            {
                int idx = (t - IZB) / 9;
                int den = idx & 3;
                d.m0 = ToyModels.Id(ToyModels.Ind, den | (((idx >> 2) & 1) << 2) | (seed3 << 3));
                if (den >= 2 && powered) d.fx = TileFx.Smoke;
            }
            else if (t >= PORTBASE && t <= LASTPORT) { Big(ref d, ToyModels.Port, 0.5f); }
            else if (t >= AIRPORTBASE && t < COALBASE) { Big(ref d, ToyModels.Airport, 1.5f); }
            else if (t >= COALBASE && t <= LASTPOWERPLANT) { Big(ref d, ToyModels.Coal, 0.5f); needsPower = false; d.fx = TileFx.BigSmoke; }
            else if (t >= FIRESTBASE && t < POLICESTBASE) d.m0 = ToyModels.Id(ToyModels.FireStation, 0);
            else if (t >= POLICESTBASE && t < STADIUMBASE) d.m0 = ToyModels.Id(ToyModels.Police, 0);
            else if (t >= STADIUMBASE && t < NUCLEARBASE) { Big(ref d, ToyModels.Stadium, 0.5f, t >= FULLSTADIUM ? 1 : 0); }
            else if (t >= NUCLEARBASE && t <= LASTZONE) { Big(ref d, ToyModels.Nuclear, 0.5f); needsPower = false; }
            else return;

            if (d.ox == 0f && d.m0 != 0) d.rot0 = FaceRoad(map, x, y, 1);
            if (needsPower && !powered && d.fx == TileFx.None) d.fx = TileFx.NoPower;
        }

        /// <summary>Big zones are drawn facing the camera (south); the centre tile is not the middle of the zone.</summary>
        static void Big(ref TileDesc d, int kind, float half, int variant = 0)
        {
            d.m0 = ToyModels.Id(kind, variant);
            d.ox = half;
            d.oz = -half;
            d.rot0 = 2;
        }

        /// <summary>
        /// Quarter turns so the model's front faces a road next to it (<paramref name="reach"/> 0: the tile's own
        /// neighbours; 1: just outside a 3x3 zone). Prefers the sides the camera sees (south, west).
        /// </summary>
        static byte FaceRoad(ushort[,] map, int x, int y, int reach)
        {
            int r = reach + 1;
            if (RoadAlong(map, x, y + r, true, reach)) return 2;
            if (RoadAlong(map, x - r, y, false, reach)) return 3;
            if (RoadAlong(map, x + r, y, false, reach)) return 1;
            if (RoadAlong(map, x, y - r, true, reach)) return 0;
            return 2;
        }

        static bool RoadAlong(ushort[,] map, int x, int y, bool horizontal, int reach)
        {
            for (int k = -reach; k <= reach; k++)
            {
                int t = horizontal ? Tile(map, x + k, y) : Tile(map, x, y + k);
                if (t >= 0 && IsRoad(t)) return true;
            }
            return false;
        }
    }
}
