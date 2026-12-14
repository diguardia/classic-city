// Translated from text.h (Micropolis, GPL-3).
// The C++ enums Stri202 and MessageNumber are only used as integers (string-table indices and message numbers passed
// as `short`), so they are `const int` members of Micropolis. A const int that fits converts
// implicitly to short, e.g. `sendMessage(MESSAGE_FIRE_REPORTED, x, y)`.

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        // enum Stri202: Indices into string table 202 (zone status descriptions).
        public const int STR202_POPULATIONDENSITY_LOW = 0;
        public const int STR202_POPULATIONDENSITY_MEDIUM = 1;
        public const int STR202_POPULATIONDENSITY_HIGH = 2;
        public const int STR202_POPULATIONDENSITY_VERYHIGH = 3;
        public const int STR202_LANDVALUE_SLUM = 4;
        public const int STR202_LANDVALUE_LOWER_CLASS = 5;
        public const int STR202_LANDVALUE_MIDDLE_CLASS = 6;
        public const int STR202_LANDVALUE_HIGH_CLASS = 7;
        public const int STR202_CRIME_NONE = 8;
        public const int STR202_CRIME_LIGHT = 9;
        public const int STR202_CRIME_MODERATE = 10;
        public const int STR202_CRIME_DANGEROUS = 11;
        public const int STR202_POLLUTION_NONE = 12;
        public const int STR202_POLLUTION_MODERATE = 13;
        public const int STR202_POLLUTION_HEAVY = 14;
        public const int STR202_POLLUTION_VERY_HEAVY = 15;
        public const int STR202_GROWRATE_DECLINING = 16;
        public const int STR202_GROWRATE_STABLE = 17;
        public const int STR202_GROWRATE_SLOWGROWTH = 18;
        public const int STR202_GROWRATE_FASTGROWTH = 19;

        // enum MessageNumber: Message numbers (string table 301).
        public const int MESSAGE_NEED_MORE_RESIDENTIAL = 1;
        public const int MESSAGE_NEED_MORE_COMMERCIAL = 2;
        public const int MESSAGE_NEED_MORE_INDUSTRIAL = 3;
        public const int MESSAGE_NEED_MORE_ROADS = 4;
        public const int MESSAGE_NEED_MORE_RAILS = 5;
        public const int MESSAGE_NEED_ELECTRICITY = 6;
        public const int MESSAGE_NEED_STADIUM = 7;
        public const int MESSAGE_NEED_SEAPORT = 8;
        public const int MESSAGE_NEED_AIRPORT = 9;
        public const int MESSAGE_HIGH_POLLUTION = 10;
        public const int MESSAGE_HIGH_CRIME = 11;
        public const int MESSAGE_TRAFFIC_JAMS = 12;
        public const int MESSAGE_NEED_FIRE_STATION = 13;
        public const int MESSAGE_NEED_POLICE_STATION = 14;
        public const int MESSAGE_BLACKOUTS_REPORTED = 15;
        public const int MESSAGE_TAX_TOO_HIGH = 16;
        public const int MESSAGE_ROAD_NEEDS_FUNDING = 17;
        public const int MESSAGE_FIRE_STATION_NEEDS_FUNDING = 18;
        public const int MESSAGE_POLICE_NEEDS_FUNDING = 19;
        public const int MESSAGE_FIRE_REPORTED = 20;
        public const int MESSAGE_MONSTER_SIGHTED = 21;
        public const int MESSAGE_TORNADO_SIGHTED = 22;
        public const int MESSAGE_EARTHQUAKE = 23;
        public const int MESSAGE_PLANE_CRASHED = 24;
        public const int MESSAGE_SHIP_CRASHED = 25;
        public const int MESSAGE_TRAIN_CRASHED = 26;
        public const int MESSAGE_HELICOPTER_CRASHED = 27;
        public const int MESSAGE_HIGH_UNEMPLOYMENT = 28;
        public const int MESSAGE_NO_MONEY = 29;
        public const int MESSAGE_FIREBOMBING = 30;
        public const int MESSAGE_NEED_MORE_PARKS = 31;
        public const int MESSAGE_EXPLOSION_REPORTED = 32;
        public const int MESSAGE_NOT_ENOUGH_FUNDS = 33;
        public const int MESSAGE_BULLDOZE_AREA_FIRST = 34;
        public const int MESSAGE_REACHED_TOWN = 35;
        public const int MESSAGE_REACHED_CITY = 36;
        public const int MESSAGE_REACHED_CAPITAL = 37;
        public const int MESSAGE_REACHED_METROPOLIS = 38;
        public const int MESSAGE_REACHED_MEGALOPOLIS = 39;
        public const int MESSAGE_NOT_ENOUGH_POWER = 40;
        public const int MESSAGE_HEAVY_TRAFFIC = 41;
        public const int MESSAGE_FLOODING_REPORTED = 42;
        public const int MESSAGE_NUCLEAR_MELTDOWN = 43;
        public const int MESSAGE_RIOTS_REPORTED = 44;
        public const int MESSAGE_STARTED_NEW_CITY = 45;
        public const int MESSAGE_LOADED_SAVED_CITY = 46;
        public const int MESSAGE_SCENARIO_WON = 47;
        public const int MESSAGE_SCENARIO_LOST = 48;
        public const int MESSAGE_ABOUT_MICROPOLIS = 49;
        public const int MESSAGE_SCENARIO_DULLSVILLE = 50;
        public const int MESSAGE_SCENARIO_SAN_FRANCISCO = 51;
        public const int MESSAGE_SCENARIO_HAMBURG = 52;
        public const int MESSAGE_SCENARIO_BERN = 53;
        public const int MESSAGE_SCENARIO_TOKYO = 54;
        public const int MESSAGE_SCENARIO_DETROIT = 55;
        public const int MESSAGE_SCENARIO_BOSTON = 56;
        public const int MESSAGE_SCENARIO_RIO_DE_JANEIRO = 57;
        public const int MESSAGE_LAST = 57;
    }
}
