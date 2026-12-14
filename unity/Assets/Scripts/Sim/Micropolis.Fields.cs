// Translated from micropolis.h and data_types.h (Micropolis, GPL-3).
//
// =====================================================================================================================
// Translation notes for .cpp translators
// =====================================================================================================================
// * Everything below is a member of `public partial class Micropolis` in namespace ClassicCity.Sim. Write each .cpp as
//   its own partial-class file; declare methods `public` (C++ private/public is only noted in comments here).
//   The full list of declared methods with their C# signature and source .cpp is at the end of this file.
// * Types: short stays short, Quad/long -> int, UQuad -> uint (wasm32), MapValue/MapTile -> ushort, Byte -> byte.
// * The tile map: `public ushort[,] map` indexed map[x, y] (C++ map[x][y]); same for `mop`. Reading gives ushort.
//   Tile numbers (enum Tiles: RESBASE, LASTZONE, ...) and tile bits (enum MapTileBits: PWRBIT, ZONEBIT, LOMASK,
//   ALLBITS, ...) are `public const int`, so `(map[x, y] & LOMASK) >= RESBASE` compiles unchanged (result int).
//   Storing back needs a cast: `map[x, y] = (ushort)(tile | BULLBIT);`. Clearing bits: `(ushort)(v & ~PWRBIT)`.
//   ushort parameters accept a const int argument directly when the value fits (e.g. putOnMap(RIVER, x, y)).
// * Enums that are only used as integers in C++ are `const int` here: HistoryType, HistoryScale, MapType,
//   SpriteType, CityVotingProblems (incl. PROBNUM, CVP_PROBLEM_COMPLAINTS), Tiles, MapTileBits, Stri202 and
//   MessageNumber (Text.cs). A const int that fits converts implicitly to short: sendMessage(MESSAGE_X, x, y) is OK.
// * Enums kept as C# enums (they are field/parameter/return types in C++): Scenario, ZoneType, CityClass, GameLevel,
//   ToolResult, ConnectTileCommand, EditingTool (Tool.cs), Direction2 (Position.cs). Use them unqualified with
//      using static ClassicCity.Sim.Scenario;            using static ClassicCity.Sim.ZoneType;
//      using static ClassicCity.Sim.CityClass;           using static ClassicCity.Sim.GameLevel;
//      using static ClassicCity.Sim.ToolResult;          using static ClassicCity.Sim.ConnectTileCommand;
//      using static ClassicCity.Sim.EditingTool;         using static ClassicCity.Sim.Direction2;
//   Indexing an array or doing int arithmetic with them needs a cast: `table[(int)gameLevel]`,
//   `(GameLevel)miscHist[15]`. Enum comparisons (`cityClass >= CC_METROPOLIS`) and Direction2 +/- int compile as is.
// * Position is a struct (Position.cs): `const Position &p` -> `Position p`, `Position *p` -> `ref Position p`.
//   `std::map<Position, MapValue>` -> SortedDictionary<Position, ushort> (same order as C++ operator<).
// * Reduced maps (MapTypes.cs): MapByte1/2/4, MapShort8 with get/set/worldGet/worldSet/clear/fill/getBase and
//   MAP_W/MAP_H/MAP_BLOCKSIZE. C++ `a = b;` between maps -> `a.assign(b);`.
// * History arrays are allocated in allocate.cpp with newPtr(HISTORY_LENGTH) BYTES, i.e. HISTORY_LENGTH / 2 = 240
//   shorts (MISC_HISTORY_LENGTH / 2 = 120 shorts for miscHist). In C#: new short[HISTORY_LENGTH / 2], etc.
//   fileio.cpp reads 32-bit values out of miscHist short pairs (`*(Quad *)(miscHist + 50)`): do that by hand.
// * mapBase/mopBase (the malloc'ed backing store of map/mop) do not exist in C#: map/mop are the storage, created
//   in initMapArrays (allocate.cpp) when null.
// * SimSprite pointers -> SimSprite references (class); NULL -> null.
// * callback: `callback->foo(this, callbackVal, args)` -> `callback.foo(args)` (ISimCallback.cs). callbackVal is
//   dropped. tickCount()/randomlySeedRandom() must read `clockMs()` instead of gettimeofday.
// * min/max/clamp/absoluteValue from the header are static overloads below (short, int, float, double).
//   LENGTH_OF(a) -> a.Length. NOT_REACHED() -> throw new InvalidOperationException(...).
// * randomFire()/randomRubble() (header inlines that call getRandom16) are NOT here: the random.cpp translator
//   adds them (see the method list).
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace ClassicCity.Sim
{
    // enum HistoryType -> const int HISTORY_TYPE_* in Micropolis.
    // enum HistoryScale -> const int HISTORY_SCALE_* in Micropolis.
    // enum MapType -> const int MAP_TYPE_* in Micropolis.
    // enum SpriteType -> const int SPRITE_* in Micropolis.
    // enum CityVotingProblems -> const int CVP_* / PROBNUM in Micropolis.

    /// <summary>Connect tile commands (connect.cpp).</summary>
    public enum ConnectTileCommand
    {
        CONNECT_TILE_FIX,
        CONNECT_TILE_BULLDOZE,
        CONNECT_TILE_ROAD,
        CONNECT_TILE_RAILROAD,
        CONNECT_TILE_WIRE,
    }

    /// <summary>Tool result.</summary>
    public enum ToolResult
    {
        TOOLRESULT_NO_MONEY = -2,
        TOOLRESULT_NEED_BULLDOZE = -1,
        TOOLRESULT_FAILED = 0,
        TOOLRESULT_OK = 1,
    }

    /// <summary>Available scenarios.</summary>
    public enum Scenario
    {
        SC_NONE,

        SC_DULLSVILLE,
        SC_SAN_FRANCISCO,
        SC_HAMBURG,
        SC_BERN,
        SC_TOKYO,
        SC_DETROIT,
        SC_BOSTON,
        SC_RIO,

        SC_COUNT,
    }

    /// <summary>Zone types (traffic destinations).</summary>
    public enum ZoneType
    {
        ZT_COMMERCIAL,
        ZT_INDUSTRIAL,
        ZT_RESIDENTIAL,

        ZT_NUM_DESTINATIONS,
    }

    /// <summary>City categories.</summary>
    public enum CityClass
    {
        CC_VILLAGE,
        CC_TOWN,
        CC_CITY,
        CC_CAPITAL,
        CC_METROPOLIS,
        CC_MEGALOPOLIS,

        CC_NUM_CITIES,
    }

    /// <summary>Game levels.</summary>
    public enum GameLevel
    {
        LEVEL_EASY,
        LEVEL_MEDIUM,
        LEVEL_HARD,

        LEVEL_COUNT,

        LEVEL_FIRST = LEVEL_EASY,
        LEVEL_LAST = LEVEL_HARD,
    }

    /// <summary>A moving object (train, helicopter, monster, ...). Pointers in C++ -> references.</summary>
    public class SimSprite
    {
        public SimSprite next;
        public string name = "";
        public int type;
        public int frame;
        public int x;
        public int y;
        public int width;
        public int height;
        public int xOffset;
        public int yOffset;
        public int xHot;
        public int yHot;
        public int origX;
        public int origY;
        public int destX;
        public int destY;
        public int count;
        public int soundCount;
        public int dir;
        public int newDir;
        public int step;
        public int flag;
        public int control;
        public int turn;
        public int accel;
        public int speed;
    }

    public partial class Micropolis
    {
        // =============================================================================================================
        // Constants (map_type.h, micropolis.h)
        // =============================================================================================================

        public const int WORLD_W = 120;
        public const int WORLD_H = 100;

        public const int IS_INTEL = 1;

        public const int BITS_PER_TILE = 16;
        public const int BYTES_PER_TILE = 2;

        public const int WORLD_W_2 = WORLD_W / 2;
        public const int WORLD_H_2 = WORLD_H / 2;
        public const int WORLD_W_4 = WORLD_W / 4;
        public const int WORLD_H_4 = WORLD_H / 4;
        public const int WORLD_W_8 = WORLD_W / 8;
        public const int WORLD_H_8 = (WORLD_H + 7) / 8;

        public const int EDITOR_TILE_SIZE = 16;

        /// <summary>Simulator passes per city time unit.</summary>
        public const int PASSES_PER_CITYTIME = 16;
        public const int CITYTIMES_PER_MONTH = 4;
        public const int CITYTIMES_PER_YEAR = CITYTIMES_PER_MONTH * 12;

        /// <summary>Size of a history array in BYTES (240 shorts).</summary>
        public const int HISTORY_LENGTH = 480;
        /// <summary>Size of miscHist in BYTES (120 shorts).</summary>
        public const int MISC_HISTORY_LENGTH = 240;
        public const int HISTORY_COUNT = 120;

        public const int POWER_STACK_SIZE = (WORLD_W * WORLD_H) / 4;

        /// <summary>Unknown position.</summary>
        public const int NOWHERE = -1;

        public const int ISLAND_RADIUS = 18;

        public const int MAX_TRAFFIC_DISTANCE = 30;

        public const int MAX_ROAD_EFFECT = 32;
        public const int MAX_POLICE_STATION_EFFECT = 1000;
        public const int MAX_FIRE_STATION_EFFECT = 1000;

        public const int RES_VALVE_RANGE = 2000;
        public const int COM_VALVE_RANGE = 1500;
        public const int IND_VALVE_RANGE = 1500;

        // enum HistoryType
        public const int HISTORY_TYPE_RES = 0;
        public const int HISTORY_TYPE_COM = 1;
        public const int HISTORY_TYPE_IND = 2;
        public const int HISTORY_TYPE_MONEY = 3;
        public const int HISTORY_TYPE_CRIME = 4;
        public const int HISTORY_TYPE_POLLUTION = 5;
        public const int HISTORY_TYPE_COUNT = 6;

        // enum HistoryScale
        public const int HISTORY_SCALE_SHORT = 0;
        public const int HISTORY_SCALE_LONG = 1;
        public const int HISTORY_SCALE_COUNT = 2;

        // enum MapType
        public const int MAP_TYPE_ALL = 0;
        public const int MAP_TYPE_RES = 1;
        public const int MAP_TYPE_COM = 2;
        public const int MAP_TYPE_IND = 3;
        public const int MAP_TYPE_POWER = 4;
        public const int MAP_TYPE_ROAD = 5;
        public const int MAP_TYPE_POPULATION_DENSITY = 6;
        public const int MAP_TYPE_RATE_OF_GROWTH = 7;
        public const int MAP_TYPE_TRAFFIC_DENSITY = 8;
        public const int MAP_TYPE_POLLUTION = 9;
        public const int MAP_TYPE_CRIME = 10;
        public const int MAP_TYPE_LAND_VALUE = 11;
        public const int MAP_TYPE_FIRE_RADIUS = 12;
        public const int MAP_TYPE_POLICE_RADIUS = 13;
        public const int MAP_TYPE_DYNAMIC = 14;
        public const int MAP_TYPE_COUNT = 15;

        // enum SpriteType
        public const int SPRITE_NOTUSED = 0;
        public const int SPRITE_TRAIN = 1;
        public const int SPRITE_HELICOPTER = 2;
        public const int SPRITE_AIRPLANE = 3;
        public const int SPRITE_SHIP = 4;
        public const int SPRITE_MONSTER = 5;
        public const int SPRITE_TORNADO = 6;
        public const int SPRITE_EXPLOSION = 7;
        public const int SPRITE_BUS = 8;
        public const int SPRITE_COUNT = 9;

        // enum CityVotingProblems
        public const int CVP_CRIME = 0;
        public const int CVP_POLLUTION = 1;
        public const int CVP_HOUSING = 2;
        public const int CVP_TAXES = 3;
        public const int CVP_TRAFFIC = 4;
        public const int CVP_UNEMPLOYMENT = 5;
        public const int CVP_FIRE = 6;
        public const int CVP_NUMPROBLEMS = 7;
        public const int CVP_PROBLEM_COMPLAINTS = 4;
        public const int PROBNUM = 10;

        // enum MapTileBits (tool.h): status bits of a map tile value.
        public const int PWRBIT = 0x8000;   // bit 15, tile has power.
        public const int CONDBIT = 0x4000;  // bit 14, tile can conduct electricity.
        public const int BURNBIT = 0x2000;  // bit 13, tile can be lit.
        public const int BULLBIT = 0x1000;  // bit 12, tile is bulldozable.
        public const int ANIMBIT = 0x0800;  // bit 11, tile is animated.
        public const int ZONEBIT = 0x0400;  // bit 10, tile is the center tile of the zone.
        public const int ALLBITS = ZONEBIT | ANIMBIT | BULLBIT | BURNBIT | CONDBIT | PWRBIT;
        public const int LOMASK = 0x03ff;   // Mask for the Tiles part of the tile.
        public const int BLBNBIT = BULLBIT | BURNBIT;
        public const int BLBNCNBIT = BULLBIT | BURNBIT | CONDBIT;
        public const int BNCNBIT = BURNBIT | CONDBIT;

        // enum Tiles: tile numbers (the LOMASK part of a map value).
        public const int DIRT = 0;
        public const int RIVER = 2;
        public const int REDGE = 3;
        public const int CHANNEL = 4;
        public const int FIRSTRIVEDGE = 5;
        public const int LASTRIVEDGE = 20;
        public const int WATER_LOW = RIVER;
        public const int WATER_HIGH = LASTRIVEDGE;
        public const int TREEBASE = 21;
        public const int WOODS_LOW = TREEBASE;
        public const int LASTTREE = 36;
        public const int WOODS = 37;
        public const int UNUSED_TRASH1 = 38;
        public const int UNUSED_TRASH2 = 39;
        public const int WOODS_HIGH = UNUSED_TRASH2;
        public const int WOODS2 = 40;
        public const int WOODS3 = 41;
        public const int WOODS4 = 42;
        public const int WOODS5 = 43;
        public const int RUBBLE = 44;
        public const int LASTRUBBLE = 47;
        public const int FLOOD = 48;
        public const int LASTFLOOD = 51;
        public const int RADTILE = 52;
        public const int UNUSED_TRASH3 = 53;
        public const int UNUSED_TRASH4 = 54;
        public const int UNUSED_TRASH5 = 55;
        public const int FIRE = 56;
        public const int FIREBASE = FIRE;
        public const int LASTFIRE = 63;
        public const int HBRIDGE = 64;
        public const int ROADBASE = HBRIDGE;
        public const int VBRIDGE = 65;
        public const int ROADS = 66;
        public const int ROADS2 = 67;
        public const int ROADS3 = 68;
        public const int ROADS4 = 69;
        public const int ROADS5 = 70;
        public const int ROADS6 = 71;
        public const int ROADS7 = 72;
        public const int ROADS8 = 73;
        public const int ROADS9 = 74;
        public const int ROADS10 = 75;
        public const int INTERSECTION = 76;
        public const int HROADPOWER = 77;
        public const int VROADPOWER = 78;
        public const int BRWH = 79;
        public const int LTRFBASE = 80;
        public const int BRWV = 95;
        public const int BRWXXX1 = 111;
        public const int BRWXXX2 = 127;
        public const int BRWXXX3 = 143;
        public const int HTRFBASE = 144;
        public const int BRWXXX4 = 159;
        public const int BRWXXX5 = 175;
        public const int BRWXXX6 = 191;
        public const int LASTROAD = 206;
        public const int BRWXXX7 = 207;
        public const int HPOWER = 208;
        public const int VPOWER = 209;
        public const int LHPOWER = 210;
        public const int LVPOWER = 211;
        public const int LVPOWER2 = 212;
        public const int LVPOWER3 = 213;
        public const int LVPOWER4 = 214;
        public const int LVPOWER5 = 215;
        public const int LVPOWER6 = 216;
        public const int LVPOWER7 = 217;
        public const int LVPOWER8 = 218;
        public const int LVPOWER9 = 219;
        public const int LVPOWER10 = 220;
        public const int RAILHPOWERV = 221;
        public const int RAILVPOWERH = 222;
        public const int POWERBASE = HPOWER;
        public const int LASTPOWER = RAILVPOWERH;
        public const int UNUSED_TRASH6 = 223;
        public const int HRAIL = 224;
        public const int VRAIL = 225;
        public const int LHRAIL = 226;
        public const int LVRAIL = 227;
        public const int LVRAIL2 = 228;
        public const int LVRAIL3 = 229;
        public const int LVRAIL4 = 230;
        public const int LVRAIL5 = 231;
        public const int LVRAIL6 = 232;
        public const int LVRAIL7 = 233;
        public const int LVRAIL8 = 234;
        public const int LVRAIL9 = 235;
        public const int LVRAIL10 = 236;
        public const int HRAILROAD = 237;
        public const int VRAILROAD = 238;
        public const int RAILBASE = HRAIL;
        public const int LASTRAIL = 238;
        public const int ROADVPOWERH = 239;
        public const int RESBASE = 240;
        public const int FREEZ = 244;
        public const int HOUSE = 249;
        public const int LHTHR = HOUSE;
        public const int HHTHR = 260;
        public const int RZB = 265;
        public const int HOSPITALBASE = 405;
        public const int HOSPITAL = 409;
        public const int CHURCHBASE = 414;
        public const int CHURCH0BASE = 414;
        public const int CHURCH = 418;
        public const int CHURCH0 = 418;
        public const int COMBASE = 423;
        public const int COMCLR = 427;
        public const int CZB = 436;
        public const int COMLAST = 609;
        public const int INDBASE = 612;
        public const int INDCLR = 616;
        public const int LASTIND = 620;
        public const int IND1 = 621;
        public const int IZB = 625;
        public const int IND2 = 641;
        public const int IND3 = 644;
        public const int IND4 = 649;
        public const int IND5 = 650;
        public const int IND6 = 676;
        public const int IND7 = 677;
        public const int IND8 = 686;
        public const int IND9 = 689;
        public const int PORTBASE = 693;
        public const int PORT = 698;
        public const int LASTPORT = 708;
        public const int AIRPORTBASE = 709;
        public const int RADAR = 711;
        public const int AIRPORT = 716;
        public const int COALBASE = 745;
        public const int POWERPLANT = 750;
        public const int LASTPOWERPLANT = 760;
        public const int FIRESTBASE = 761;
        public const int FIRESTATION = 765;
        public const int POLICESTBASE = 770;
        public const int POLICESTATION = 774;
        public const int STADIUMBASE = 779;
        public const int STADIUM = 784;
        public const int FULLSTADIUM = 800;
        public const int NUCLEARBASE = 811;
        public const int NUCLEAR = 816;
        public const int LASTZONE = 826;
        public const int LIGHTNINGBOLT = 827;
        public const int HBRDG0 = 828;
        public const int HBRDG1 = 829;
        public const int HBRDG2 = 830;
        public const int HBRDG3 = 831;
        public const int HBRDG_END = 832;
        public const int RADAR0 = 832;
        public const int RADAR1 = 833;
        public const int RADAR2 = 834;
        public const int RADAR3 = 835;
        public const int RADAR4 = 836;
        public const int RADAR5 = 837;
        public const int RADAR6 = 838;
        public const int RADAR7 = 839;
        public const int FOUNTAIN = 840;
        public const int INDBASE2 = 844;
        public const int TELEBASE = 844;
        public const int TELELAST = 851;
        public const int SMOKEBASE = 852;
        public const int TINYEXP = 860;
        public const int SOMETINYEXP = 864;
        public const int LASTTINYEXP = 867;
        public const int TINYEXPLAST = 883;
        public const int COALSMOKE1 = 916;
        public const int COALSMOKE2 = 920;
        public const int COALSMOKE3 = 924;
        public const int COALSMOKE4 = 928;
        public const int FOOTBALLGAME1 = 932;
        public const int FOOTBALLGAME2 = 940;
        public const int VBRDG0 = 948;
        public const int VBRDG1 = 949;
        public const int VBRDG2 = 950;
        public const int VBRDG3 = 951;
        public const int NUKESWIRL1 = 952;
        public const int NUKESWIRL2 = 953;
        public const int NUKESWIRL3 = 954;
        public const int NUKESWIRL4 = 955;
        public const int CHURCH1BASE = 956;
        public const int CHURCH1 = 960;
        public const int CHURCH2BASE = 965;
        public const int CHURCH2 = 969;
        public const int CHURCH3BASE = 974;
        public const int CHURCH3 = 978;
        public const int CHURCH4BASE = 983;
        public const int CHURCH4 = 987;
        public const int CHURCH5BASE = 992;
        public const int CHURCH5 = 996;
        public const int CHURCH6BASE = 1001;
        public const int CHURCH6 = 1005;
        public const int CHURCH7BASE = 1010;
        public const int CHURCH7 = 1014;
        public const int CHURCH7LAST = 1018;
        public const int USED_TILE_COUNT = 1019;
        public const int TILE_COUNT = 1024;
        public const int TILE_INVALID = -1;

        // =============================================================================================================
        // Helpers (header inlines / templates / macros)
        // =============================================================================================================

        public static short min(short a, short b) { return (a < b) ? a : b; }
        public static int min(int a, int b) { return (a < b) ? a : b; }
        public static float min(float a, float b) { return (a < b) ? a : b; }
        public static double min(double a, double b) { return (a < b) ? a : b; }

        public static short max(short a, short b) { return (a > b) ? a : b; }
        public static int max(int a, int b) { return (a > b) ? a : b; }
        public static float max(float a, float b) { return (a > b) ? a : b; }
        public static double max(double a, double b) { return (a > b) ? a : b; }

        public static short clamp(short val, short lower, short upper)
        {
            if (val < lower) {
                return lower;
            }
            if (val > upper) {
                return upper;
            }
            return val;
        }

        public static int clamp(int val, int lower, int upper)
        {
            if (val < lower) {
                return lower;
            }
            if (val > upper) {
                return upper;
            }
            return val;
        }

        public static float clamp(float val, float lower, float upper)
        {
            if (val < lower) {
                return lower;
            }
            if (val > upper) {
                return upper;
            }
            return val;
        }

        public static double clamp(double val, double lower, double upper)
        {
            if (val < lower) {
                return lower;
            }
            if (val > upper) {
                return upper;
            }
            return val;
        }

        /// <summary>Absolute value; unlike Math.Abs, never throws (short.MinValue wraps like C++).</summary>
        public static short absoluteValue(short val) { return val < 0 ? unchecked((short)-val) : val; }
        public static int absoluteValue(int val) { return val < 0 ? unchecked(-val) : val; }
        public static float absoluteValue(float val) { return val < 0 ? -val : val; }
        public static double absoluteValue(double val) { return val < 0 ? -val : val; }

        /// <summary>Is the world coordinate (wx, wy) on the map?</summary>
        public static bool testBounds(int wx, int wy)
        {
            return (wx >= 0 && wx < WORLD_W && wy >= 0 && wy < WORLD_H);
        }

        // =============================================================================================================
        // Fields of class Micropolis, in header order. (private) marks C++ private members.
        // init() (micropolis.cpp) assigns the initial values; C# defaults here are 0/false/null like a zeroed wasm heap.
        // =============================================================================================================

        /// <summary>Front-end callback (C++ Callback*). Never null.</summary>
        public ISimCallback callback = new NullSimCallback();

        /// <summary>Wall clock in ms since epoch for tickCount()/randomlySeedRandom(); tests freeze it.</summary>
        public Func<long> clockMs = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public short roadTotal;
        public short railTotal;
        public short firePop;
        public short resPop;
        public short comPop;
        public short indPop;
        public short totalPop;
        public short totalPopLast;
        public short resZonePop;
        public short comZonePop;
        public short indZonePop;
        public short totalZonePop;
        public short hospitalPop;
        public short churchPop;
        public short faith;
        public short stadiumPop;
        public short policeStationPop;
        public short fireStationPop;
        public short coalPowerPop;
        public short nuclearPowerPop;
        public short seaportPop;
        public short airportPop;
        public short crimeAverage;
        public short pollutionAverage;
        public short landValueAverage;

        public int cityTime;   // Quad
        public int cityMonth;  // Quad
        public int cityYear;   // Quad
        public short startingYear;

        /// <summary>Tile map, map[x, y] (C++ unsigned short *map[WORLD_W]). Allocated in allocate.cpp.</summary>
        public ushort[,] map;  // allocated in allocate.cpp
        /// <summary>Overlay map (C++ mop). Allocated in allocate.cpp.</summary>
        public ushort[,] mop;  // allocated in allocate.cpp

        public short resHist10Max;
        public short resHist120Max;
        public short comHist10Max;
        public short comHist120Max;
        public short indHist10Max;
        public short indHist120Max;

        public bool censusChanged;

        public int roadSpend;     // Quad
        public int policeSpend;   // Quad
        public int fireSpend;     // Quad
        public int roadFund;      // Quad
        public int policeFund;    // Quad
        public int fireFund;      // Quad
        public int roadEffect;    // Quad
        public int policeEffect;  // Quad
        public int fireEffect;    // Quad
        public int taxFund;       // Quad

        public short cityTax;
        public bool taxFlag;

        // Reduced-resolution maps; the C++ constructor builds all of them with default value 0.
        public MapByte2 populationDensityMap = new MapByte2(0);
        public MapByte2 trafficDensityMap = new MapByte2(0);
        public MapByte2 pollutionDensityMap = new MapByte2(0);
        public MapByte2 landValueMap = new MapByte2(0);
        public MapByte2 crimeRateMap = new MapByte2(0);
        public MapByte4 terrainDensityMap = new MapByte4(0);
        public MapByte2 tempMap1 = new MapByte2(0);
        public MapByte2 tempMap2 = new MapByte2(0);
        public MapByte4 tempMap3 = new MapByte4(0);
        public MapByte1 powerGridMap = new MapByte1(0);
        public MapShort8 rateOfGrowthMap = new MapShort8(0);
        public MapShort8 fireStationMap = new MapShort8(0);
        public MapShort8 fireStationEffectMap = new MapShort8(0);
        public MapShort8 policeStationMap = new MapShort8(0);
        public MapShort8 policeStationEffectMap = new MapShort8(0);
        public MapShort8 comRateMap = new MapShort8(0);

        // History arrays: HISTORY_LENGTH / 2 = 240 shorts each, miscHist MISC_HISTORY_LENGTH / 2 = 120 shorts.
        public short[] resHist;        // allocated in allocate.cpp
        public short[] comHist;        // allocated in allocate.cpp
        public short[] indHist;        // allocated in allocate.cpp
        public short[] moneyHist;      // allocated in allocate.cpp
        public short[] pollutionHist;  // allocated in allocate.cpp
        public short[] crimeHist;      // allocated in allocate.cpp
        public short[] miscHist;       // allocated in allocate.cpp

        public short needHospital;  // (private)
        public short needChurch;    // (private)
        // (private) unsigned short *mapBase, *mopBase: not translated, map/mop hold the data.

        public float roadPercent;
        public float policePercent;
        public float firePercent;
        public int roadValue;    // Quad
        public int policeValue;  // Quad
        public int fireValue;    // Quad
        public int mustDrawBudget;

        public short floodCount;

        public short cityYes;
        public short[] problemVotes = new short[PROBNUM];
        public short[] problemOrder = new short[CVP_PROBLEM_COMPLAINTS];
        public int cityPop;             // Quad
        public int cityPopDelta;        // Quad
        public int cityAssessedValue;   // Quad
        public CityClass cityClass;
        public short cityScore;
        public short cityScoreDelta;
        public short trafficAverage;

        public int terrainTreeLevel;
        public int terrainLakeLevel;
        public int terrainCurveLevel;
        public int terrainCreateIsland;
        public int generatedCitySeed;

        public bool historyInitialized;
        public short graph10Max;
        public short graph120Max;

        public int simLoops;
        public int simPasses;
        public int simPass;
        public bool simPaused;
        public int simPausedSpeed;
        public bool tilesAnimated;
        public bool doAnimation;
        public bool doMessages;
        public bool doNotices;

        public string cityFileName = "";
        public string cityName = "";
        public int heatSteps;
        public int heatFlow;
        public int heatRule;
        public int heatWrap;
        public short[] cellSrc;  // (private) C++ short*, always NULL in this engine
        public short[] cellDst;  // (private) C++ short*, always NULL in this engine

        public int cityPopLast;  // Quad
        public short categoryLast;
        public bool autoGoto;

        public int powerStackPointer;                                        // (private)
        public Position[] powerStackXY = new Position[POWER_STACK_SIZE];     // (private)

        public uint nextRandom;  // UQuad

        public short newMap;
        public short[] newMapFlags = new short[MAP_TYPE_COUNT];
        public short cityCenterX;
        public short cityCenterY;
        public short pollutionMaxX;
        public short pollutionMaxY;
        public short crimeMaxX;
        public short crimeMaxY;
        public int donDither;  // Quad

        public bool valveFlag;
        public short crimeRamp;
        public short pollutionRamp;
        public bool resCap;
        public bool comCap;
        public bool indCap;
        public short cashFlow;
        public float externalMarket;
        public Scenario disasterEvent;
        public short disasterWait;
        public Scenario scoreType;
        public short scoreWait;
        public short poweredZoneCount;
        public short unpoweredZoneCount;
        public bool newPower;
        public short cityTaxAverage;
        public short simCycle;
        public short phaseCycle;
        public short speedCycle;
        public bool doInitialEval;
        public int mapSerial;

        public short resValve;
        public short comValve;
        public short indValve;

        public SimSprite spriteList;
        public SimSprite freeSprites;                                       // (private)
        public SimSprite[] globalSprites = new SimSprite[SPRITE_COUNT];     // (private)
        public int absDist;                                                 // (private)
        public short spriteCycle;                                           // (private)

        public int totalFunds;  // Quad
        public bool autoBulldoze;
        public bool autoBudget;
        public int messageTimeLast;  // Quad
        public GameLevel gameLevel;
        public short initSimLoad;
        public Scenario scenario;
        public short simSpeed;
        public short simSpeedMeta;
        public bool enableSound;
        public bool enableDisasters;
        public short messageNumber;
        public bool evalChanged;
        public short blinkFlag;
        // emscripten::val callbackVal: dropped (see callback).
        public object callbackData;
        public object userData;

        public short curMapStackPointer;                                              // (private)
        public Position[] curMapStackXY = new Position[MAX_TRAFFIC_DISTANCE + 1];     // (private)
        public short trafMaxX;                                                        // (private)
        public short trafMaxY;                                                        // (private)

        public bool mustUpdateFunds;
        public bool mustUpdateOptions;
        public int cityTimeLast;    // Quad
        public int cityYearLast;    // Quad
        public int cityMonthLast;   // Quad
        public int totalFundsLast;  // Quad
        public int resLast;         // Quad
        public int comLast;         // Quad
        public int indLast;         // Quad
    }
}

// =====================================================================================================================
// Methods declared in micropolis.h, as C# signatures, grouped by the .cpp that defines them.
// Each .cpp translator writes exactly these (all `public`) in its own partial-class file.
// =====================================================================================================================
//   ---- micropolis.h inlines that need random.cpp (the random.cpp translator writes them):
//   public ushort randomFire()   { return (ushort)((FIRE + (getRandom16() & 7)) | ANIMBIT); }
//   public ushort randomRubble() { return (ushort)((RUBBLE + (getRandom16() & 3)) | BULLBIT); }
//   ---- micropolis.cpp: the C++ constructor Micropolis() only calls initMapArrays(); in C# write
//   public Micropolis() { initMapArrays(); }   (the field initializers above build the reduced maps).
//   ~Micropolis(), newPtr(), freePtr(): not translated (GC).
//   ---- declared but never defined in C++ (do not write): getMicropolisVersion(), initGame()
//   ---- allocate.cpp
//   public void initMapArrays();
//   public void destroyMapArrays();
//   ---- animate.cpp
//   public void animateTiles();
//   public static int getNextAnimatedTile(int index);
//   ---- budget.cpp
//   public void initFundingLevel();
//   public void doBudget();
//   public void doBudgetFromMenu();
//   public void doBudgetNow(bool fromMenu);
//   public void updateBudget();
//   public void showBudgetWindowAndStartWaiting();
//   public void setCityTax(short tax);
//   ---- connect.cpp
//   public ToolResult connectTile(short x, short y, ConnectTileCommand cmd, ToolEffects effects);
//   public ToolResult layDoze(int x, int y, ToolEffects effects);
//   public ToolResult layRoad(int x, int y, ToolEffects effects);
//   public ToolResult layRail(int x, int y, ToolEffects effects);
//   public ToolResult layWire(int x, int y, ToolEffects effects);
//   public void fixZone(int x, int y, ToolEffects effects);
//   public void fixSingle(int x, int y, ToolEffects effects);
//   ---- disasters.cpp
//   public void makeMeltdown();
//   public void makeFireBombs();
//   public void makeEarthquake();
//   public void makeFire();
//   public void makeFlood();
//   public void setFire();
//   public void fireBomb();
//   public void doDisasters();
//   public void scenarioDisaster();
//   public bool vulnerable(int tem);
//   public void doFlood(Position pos);
//   ---- evaluate.cpp
//   public void cityEvaluation();
//   public void evalInit();
//   public void doScoreCard();
//   public void changeEval();
//   public void scoreDoer();
//   public int countProblems();
//   public int getProblemNumber(int i);
//   public int getProblemVotes(int i);
//   public void getAssessedValue();
//   public void doPopNum();
//   public int getPopulation();
//   public CityClass getCityClass(int cityPop);
//   public void doProblems(short[] problemTable);
//   public void voteProblems(short[] problemTable);
//   public short getTrafficAverage();
//   public short getUnemployment();
//   public short getFireSeverity();
//   public void getScore(short[] problemTable);
//   public void doVotes();
//   ---- fileio.cpp
//   public bool loadFileData(string filename);
//   public bool loadFile(string filename);
//   public bool saveFile(string filename);
//   public void loadScenario(Scenario s);
//   public void didLoadScenario(int s, string name, string fname);
//   public bool loadCity(string filename);
//   public void didLoadCity(string filename);
//   public void didntLoadCity(string msg);
//   public void saveCity();
//   public void doSaveCityAs(string filename);
//   public void didSaveCity(string filename);
//   public void didntSaveCity(string msg);
//   public void saveCityAs(string filename);
//   ---- generate.cpp
//   public void generateSomeRandomCity();
//   public void clearMap();
//   public void clearUnnatural();
//   public void makeIsland();
//   public void treeSplash(short xloc, short yloc);
//   public void makeSingleLake(Position pos);
//   public void plopBRiver(Position pos);
//   public void plopSRiver(Position pos);
//   public void generateSomeCity(int seed);
//   public void generateMap(int seed);
//   public void makeNakedIsland();
//   public void doTrees();
//   public bool isTree(ushort cell);
//   public void smoothTrees();
//   public void smoothTreesAt(int x, int y, bool preserve);
//   public void smoothTreesAt(int x, int y, bool preserve, ToolEffects effects);
//   public void makeLakes();
//   public void doRivers(Position terrainPos);
//   public Direction2 doBRiver(Position riverPos, Direction2 riverDir, Direction2 terrainDir);
//   public Direction2 doSRiver(Position riverPos, Direction2 riverDir, Direction2 terrainDir);
//   public void smoothRiver();
//   public void smoothWater();
//   public void putOnMap(ushort mChar, short xLoc, short yLoc);
//   ---- graph.cpp
//   public void drawMonth(short[] hist, byte[] s, float scale);
//   public void changeCensus();
//   public void graphDoer();
//   public void initGraphs();
//   public void initGraphMax();
//   public void getHistoryRange(int historyType, int historyScale, out short minValResult, out short maxValResult);
//   public short getHistory(int historyType, int historyScale, int historyIndex);
//   public void setHistory(int historyType, int historyScale, int historyIndex, short historyValue);
//   ---- initialize.cpp
//   public void initWillStuff();
//   public void resetMapState();
//   public void resetEditorState();
//   ---- message.cpp
//   public void sendMessages();
//   public void checkGrowth();
//   public void doScenarioScore(Scenario type);
//   public void sendMessage(short Mnum, short x=NOWHERE, short y=NOWHERE, bool picture=false, bool important=false);
//   public void doMakeSound(int mesgNum, int x, int y);
//   public void doAutoGoto(short x, short y, string message);
//   public void doLoseGame();
//   public void doWinGame();
//   ---- micropolis.cpp
//   public void setCallback(ISimCallback callback);
//   public void init();
//   public void destroy();
//   public void simUpdate();
//   public void simTick();
//   public void simulateRobots();
//   public int getMapAddress();
//   public int getMapSize();
//   public int getMopAddress();
//   public int getMopSize();
//   public void simInit();
//   public void simHeat();
//   public void simLoop(bool doSim);
//   public void spend(int dollars);
//   public void setFunds(int dollars);
//   public int tickCount();
//   public void doStartScenario(int scenario);
//   public void doStartGame();
//   public void doEarthquake(int strength);
//   public void invalidateMaps();
//   public void makeSound(string channel, string sound, int x=-1, int y=-1);
//   public int getTile(int x, int y);
//   public void setTile(int x, int y, int tile);
//   public ushort[,] getMapBuffer();
//   public int getPowerGrid(int x, int y);
//   public void setPowerGrid(int x, int y, int power);
//   public byte[] getPowerGridMapBuffer();
//   public int getPopulationDensity(int x, int y);
//   public void setPopulationDensity(int x, int y, int density);
//   public byte[] getPopulationDensityMapBuffer();
//   public int getRateOfGrowth(int x, int y);
//   public void setRateOfGrowth(int x, int y, int rate);
//   public short[] getRateOfGrowthMapBuffer();
//   public int getTrafficDensity(int x, int y);
//   public void setTrafficDensity(int x, int y, int density);
//   public byte[] getTrafficDensityMapBuffer();
//   public int getPollutionDensity(int x, int y);
//   public void setPollutionDensity(int x, int y, int density);
//   public byte[] getPollutionDensityMapBuffer();
//   public int getCrimeRate(int x, int y);
//   public void setCrimeRate(int x, int y, int rate);
//   public byte[] getCrimeRateMapBuffer();
//   public int getLandValue(int x, int y);
//   public void setLandValue(int x, int y, int value);
//   public byte[] getLandValueMapBuffer();
//   public int getFireCoverage(int x, int y);
//   public void setFireCoverage(int x, int y, int coverage);
//   public short[] getFireCoverageMapBuffer();
//   public int getPoliceCoverage(int x, int y);
//   public void setPoliceCoverage(int x, int y, int coverage);
//   public short[] getPoliceCoverageMapBuffer();
//   ---- power.cpp
//   public void doPowerScan();
//   public bool testForConductive(Position pos, Direction2 testDir);
//   public void pushPowerStack(Position pos);
//   public Position pullPowerStack();
//   ---- random.cpp
//   public int simRandom();
//   public short getRandom(short range);
//   public int getRandom16();
//   public int getRandom16Signed();
//   public short getERandom(short limit);
//   public void randomlySeedRandom();
//   public void seedRandom(int seed);
//   ---- scan.cpp
//   public void fireAnalysis();
//   public void populationDensityScan();
//   public int getPopulationDensity(Position pos, ushort tile);
//   public void pollutionTerrainLandValueScan();
//   public int getPollutionValue(int loc);
//   public int getCityCenterDistance(int x, int y);
//   public void crimeScan();
//   public void smoothTerrain();
//   public void doSmooth1();
//   public void doSmooth2();
//   public void computeComRateMap();
//   ---- simulate.cpp
//   public void updateFundEffects();
//   public void simFrame();
//   public void simulate();
//   public void doSimInit();
//   public void doNilPower();
//   public void decTrafficMap();
//   public void decRateOfGrowthMap();
//   public void initSimMemory();
//   public void simLoadInit();
//   public void setCommonInits();
//   public void setValves();
//   public void clearCensus();
//   public void take10Census();
//   public void take120Census();
//   public void collectTax();
//   public void mapScan(int x1, int x2);
//   public void doRail(Position pos);
//   public void doRadTile(Position pos);
//   public void doRoad(Position pos);
//   public bool doBridge(Position pos, ushort tile);
//   public int getBoatDistance(Position pos);
//   public void doFire(Position pos);
//   public void fireZone(Position pos, ushort ch);
//   public void repairZone(Position pos, ushort zCent, short zSize);
//   public void doSpecialZone(Position pos, bool PwrOn);
//   public void drawStadium(Position center, ushort z);
//   public void doAirport(Position pos);
//   public void coalSmoke(Position pos);
//   public void doMeltdown(Position pos);
//   ---- sprite.cpp
//   public SimSprite newSprite(string name, int type, int x, int y);
//   public void initSprite(SimSprite sprite, int x, int y);
//   public void destroyAllSprites();
//   public void destroySprite(SimSprite sprite);
//   public SimSprite getSprite(int type);
//   public SimSprite makeSprite(int type, int x, int y);
//   public short getChar(int x, int y);
//   public short turnTo(int p, int d);
//   public bool tryOther(int Tpoo, int Told, int Tnew);
//   public bool spriteNotInBounds(SimSprite sprite);
//   public short getDir(int orgX, int orgY, int desX, int desY);
//   public int getDistance(int x1, int y1, int x2, int y2);
//   public bool checkSpriteCollision(SimSprite s1, SimSprite s2);
//   public void moveObjects();
//   public void doTrainSprite(SimSprite sprite);
//   public void doCopterSprite(SimSprite sprite);
//   public void doAirplaneSprite(SimSprite sprite);
//   public void doShipSprite(SimSprite sprite);
//   public void doMonsterSprite(SimSprite sprite);
//   public void doTornadoSprite(SimSprite sprite);
//   public void doExplosionSprite(SimSprite sprite);
//   public void doBusSprite(SimSprite sprite);
//   public int canDriveOn(int x, int y);
//   public void explodeSprite(SimSprite sprite);
//   public bool checkWet(int x);
//   public void destroyMapTile(int ox, int oy);
//   public void startFireInZone(int Xloc, int Yloc, int ch);
//   public void startFire(int x, int y);
//   public void generateTrain(int x, int y);
//   public void generateBus(int x, int y);
//   public void generateShip();
//   public void makeShipHere(int x, int y);
//   public void makeMonster();
//   public void makeMonsterAt(int x, int y);
//   public void generateCopter(Position pos);
//   public void generatePlane(Position pos);
//   public void makeTornado();
//   public void makeExplosion(int x, int y);
//   public void makeExplosionAt(int x, int y);
//   ---- tool.cpp
//   public ToolResult doTool(EditingTool tool, short tileX, short tileY);
//   public void toolDown(EditingTool tool, short tileX, short tileY);
//   public void toolDrag(EditingTool tool, short fromX, short fromY, short toX, short toY);
//   public void didTool(string name, short x, short y);
//   public ToolResult queryTool(short x, short y);
//   public ToolResult bulldozerTool(short x, short y);
//   public ToolResult bulldozerTool(short x, short y, ToolEffects effects);
//   public ToolResult roadTool(short x, short y, ToolEffects effects);
//   public ToolResult railroadTool(short x, short y, ToolEffects effects);
//   public ToolResult wireTool(short x, short y, ToolEffects effects);
//   public ToolResult parkTool(short x, short y, ToolEffects effects);
//   public ToolResult buildBuildingTool(short x, short y, BuildingProperties bprops, ToolEffects effects);
//   public ToolResult networkTool(short x, short y, ToolEffects effects);
//   public ToolResult waterTool(short x, short y, ToolEffects effects);
//   public ToolResult landTool(short x, short y, ToolEffects effects);
//   public ToolResult forestTool(short x, short y, ToolEffects effects);
//   public ToolResult putDownPark(short mapH, short mapV, ToolEffects effects);
//   public ToolResult putDownNetwork(short mapH, short mapV, ToolEffects effects);
//   public ToolResult putDownWater(short mapH, short mapV, ToolEffects effects);
//   public ToolResult putDownLand(short mapH, short mapV, ToolEffects effects);
//   public ToolResult putDownForest(short mapH, short mapV, ToolEffects effects);
//   public void doZoneStatus(short mapH, short mapV);
//   public void doShowZoneStatus(int tileCategoryIndex, int populationDensityIndex, int landValueIndex, int crimeRateIndex, int pollutionIndex, int growthRateIndex, int x, int y);
//   public void putBuilding(int leftX, int topY, int sizeX, int sizeY, ushort baseTile, bool aniFlag, ToolEffects effects);
//   public ToolResult prepareBuildingSite(int leftX, int topY, int sizeX, int sizeY, ToolEffects effects);
//   public ToolResult buildBuilding(int mapH, int mapV, BuildingProperties bprops, ToolEffects effects);
//   public int getDensity(short catNo, short mapH, short mapV);
//   public bool tally(short tileValue);
//   public short checkSize(short tileValue);
//   public void checkBorder(short xMap, short yMap, int sizeX, int sizeY, ToolEffects effects);
//   public void putRubble(int x, int y, int size, ToolEffects effects);
//   ---- traffic.cpp
//   public short makeTrafficAt(int x, int y, ZoneType dest);
//   public short makeTraffic(int x, int y, ZoneType dest);
//   public short makeTraffic(Position startPos, ZoneType dest);
//   public void addToTrafficDensityMap();
//   public void pushPos(Position pos);
//   public Position pullPos();
//   public bool findPerimeterRoad(ref Position pos);
//   public bool findPerimeterTelecom(Position pos);
//   public bool tryDrive(Position startPos, ZoneType destZone);
//   public Direction2 tryGo(Position pos, Direction2 dirLast);
//   public ushort getTileFromMap(Position pos, Direction2 dir, ushort defaultTile);
//   public bool driveDone(Position pos, ZoneType destZone);
//   public bool roadTest(ushort tile);
//   ---- update.cpp
//   public void doUpdateHeads();
//   public void updateMaps();
//   public void updateGraphs();
//   public void updateEvaluation();
//   public void updateHeads();
//   public void updateFunds();
//   public void reallyUpdateFunds();
//   public void doTimeStuff();
//   public void updateDate();
//   public void showValves();
//   public void drawValve();
//   public void setDemand(float r, float c, float i);
//   public void updateOptions();
//   public void updateUserInterface();
//   ---- utilities.cpp
//   public void pause();
//   public void resume();
//   public void setSpeed(short speed);
//   public void setPasses(int passes);
//   public void setGameLevelFunds(GameLevel level);
//   public void setGameLevel(GameLevel level);
//   public void updateGameLevel();
//   public void setCityName(string name);
//   public void setCleanCityName(string name);
//   public void setYear(int year);
//   public int currentYear();
//   public void doNewGame();
//   public void setEnableDisasters(bool value);
//   public void setAutoBudget(bool value);
//   public void setAutoBulldoze(bool value);
//   public void setAutoGoto(bool value);
//   public void setEnableSound(bool value);
//   public void setDoAnimation(bool value);
//   public void setDoMessages(bool value);
//   public void setDoNotices(bool value);
//   public void getDemands(out float resDemandResult, out float comDemandResult, out float indDemandResult);
//   public string makeDollarDecimalStr(string numStr);
//   ---- zone.cpp
//   public void doZone(Position pos);
//   public void doHospitalChurch(Position pos);
//   public void setSmoke(Position pos, bool zonePower);
//   public void makeHospital(Position pos);
//   public short getLandPollutionValue(Position pos);
//   public void incRateOfGrowth(Position pos, int amount);
//   public bool zonePlop(Position pos, int base);
//   public short doFreePop(Position pos);
//   public bool setZonePower(Position  pos);
//   public void buildHouse(Position pos, int value);
//   public short evalLot(int x, int y);
//   public void doResidential(Position pos, bool zonePower);
//   public void doResIn(Position pos, int pop, int value);
//   public void doResOut(Position pos, int pop, int value);
//   public short getResZonePop(ushort mapTile);
//   public void resPlop(Position pos, int Den, int Value);
//   public short evalRes(Position pos, int traf);
//   public void doCommercial(Position pos, bool zonePower);
//   public void doComIn(Position pos, int pop, int value);
//   public void doComOut(Position pos, int pop, int value);
//   public short getComZonePop(ushort tile);
//   public void comPlop(Position pos, int Den, int Value);
//   public short evalCom(Position pos, int traf);
//   public void doIndustrial(Position pos, bool zonePower);
//   public void doIndIn(Position pos, int pop, int value);
//   public void doIndOut(Position pos, int pop, int value);
//   public short getIndZonePop(ushort tile);
//   public void indPlop(Position pos, int den, int value);
//   public short evalInd(int traf);
