// Translated from tool.cpp (Micropolis, GPL-3): the Micropolis tool methods.
// ToolEffects / BuildingProperties members of tool.cpp are in ToolEffects.cs.

using System;
using static ClassicCity.Sim.ConnectTileCommand;
using static ClassicCity.Sim.EditingTool;
using static ClassicCity.Sim.ToolResult;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Cost of each tool (C++ gCostOf).</summary>
        private static readonly short[] gCostOf = {
             100,    100,    100,    500, /* res, com, ind, fire */
             500,      0,      5,      1, /* police, query, wire, bulldozer */
              20,     10,   5000,     10, /* rail, road, stadium, park */
            3000,   3000,   5000,  10000, /* seaport, coal, nuclear, airport */
             100,      0,      0,      0, /* network, water, land, forest */
               0,
        };

        /// <summary>Size of each tool (C++ gToolSize).</summary>
        private static readonly short[] gToolSize = {
            3, 3, 3, 3,
            3, 1, 1, 1,
            1, 1, 4, 1,
            4, 4, 4, 6,
            1, 1, 1, 1,
            0,
        };

        // ---------------------------------------------------------------------------------------------------------
        // Utilities

        /// <summary>Put a park down at the given tile.</summary>
        public ToolResult putDownPark(short mapH, short mapV, ToolEffects effects)
        {
            short value = getRandom(4);
            ushort tile = BURNBIT | BULLBIT;

            if (value == 4) {
                tile |= FOUNTAIN | ANIMBIT;
            } else {
                tile = (ushort)(tile | (value + WOODS2));
            }

            if (effects.getMapValue(mapH, mapV) != DIRT) {
                return TOOLRESULT_NEED_BULLDOZE;
            }

            effects.addCost(gCostOf[(int)TOOL_PARK]);
            effects.setMapValue(mapH, mapV, tile);

            return TOOLRESULT_OK;
        }

        /// <summary>Put down a communication network.</summary>
        public ToolResult putDownNetwork(short mapH, short mapV, ToolEffects effects)
        {
            ushort tile = effects.getMapTile(mapH, mapV);

            if (tile != DIRT && tally((short)tile)) {
                effects.addCost(gCostOf[(int)TOOL_BULLDOZER]);
                effects.setMapValue(mapH, mapV, DIRT);
                tile = DIRT;
            }

            if (tile != DIRT) return TOOLRESULT_NEED_BULLDOZE;

            effects.setMapValue(mapH, mapV, TELEBASE | CONDBIT | BURNBIT | BULLBIT | ANIMBIT);

            effects.addCost(gCostOf[(int)TOOL_NETWORK]);

            return TOOLRESULT_OK;
        }

        /// <summary>Put down a water tile.</summary>
        public ToolResult putDownWater(short mapH, short mapV, ToolEffects effects)
        {
            ushort tile = effects.getMapTile(mapH, mapV);

            if (tile == RIVER) return TOOLRESULT_FAILED;

            effects.setMapValue(mapH, mapV, RIVER);

            effects.addCost(gCostOf[(int)TOOL_WATER]);

            return TOOLRESULT_OK;
        }

        /// <summary>Put down a land tile.</summary>
        public ToolResult putDownLand(short mapH, short mapV, ToolEffects effects)
        {
            int tile = effects.getMapTile(mapH, mapV);

            if (tile == DIRT) return TOOLRESULT_FAILED;

            effects.setMapValue(mapH, mapV, DIRT);

            effects.addCost(gCostOf[(int)TOOL_LAND]);

            return TOOLRESULT_OK;
        }

        private static readonly short[] putDownForest_dx = { -1,  0,  1, -1, 1, -1,  0,  1, };
        private static readonly short[] putDownForest_dy = { -1, -1, -1,  0, 0,  1,  1,  1, };

        /// <summary>Put down a forest tile.</summary>
        public ToolResult putDownForest(short mapH, short mapV, ToolEffects effects)
        {
            effects.setMapValue(mapH, mapV, WOODS | BLBNBIT);

            int i;
            for (i = 0; i < 8; i++) {
                int xx = mapH + putDownForest_dx[i];
                int yy = mapV + putDownForest_dy[i];
                if (testBounds(xx, yy)) {
                    smoothTreesAt(xx, yy, true, effects);
                }
            }

            effects.addCost(gCostOf[(int)TOOL_FOREST]);

            return TOOLRESULT_OK;
        }

        /// <summary>
        /// Compute where the 'center' (at (1,1)) of the zone is, depending on where the user clicked.
        /// Returns the zone size (0 if not a recognized big-zone tile).
        /// </summary>
        private static short checkBigZone(ushort id, out short deltaHPtr, out short deltaVPtr)
        {
            switch (id) {

            case POWERPLANT:      /* check coal plant */
            case PORT:            /* check sea port */
            case NUCLEAR:         /* check nuc plant */
            case STADIUM:         /* check stadium */
                deltaHPtr = 0;
                deltaVPtr = 0;
                return 4;

            case POWERPLANT + 1:  /* check coal plant */
            case COALSMOKE3:      /* check coal plant, smoke */
            case COALSMOKE3 + 1:  /* check coal plant, smoke */
            case COALSMOKE3 + 2:  /* check coal plant, smoke */
            case PORT + 1:        /* check sea port */
            case NUCLEAR + 1:     /* check nuc plant */
            case STADIUM + 1:     /* check stadium */
                deltaHPtr = -1;
                deltaVPtr = 0;
                return 4;

            case POWERPLANT + 4:  /* check coal plant */
            case PORT + 4:        /* check sea port */
            case NUCLEAR + 4:     /* check nuc plant */
            case STADIUM + 4:     /* check stadium */
                deltaHPtr = 0;
                deltaVPtr = -1;
                return 4;

            case POWERPLANT + 5:  /* check coal plant */
            case PORT + 5:        /* check sea port */
            case NUCLEAR + 5:     /* check nuc plant */
            case STADIUM + 5:     /* check stadium */
                deltaHPtr = -1;
                deltaVPtr = -1;
                return 4;

            case AIRPORT:         /* check airport */
                deltaHPtr = 0;
                deltaVPtr = 0;
                return 6;

            case AIRPORT + 1:
                deltaHPtr = -1;
                deltaVPtr = 0;
                return 6;

            case AIRPORT + 2:
                deltaHPtr = -2;
                deltaVPtr = 0;
                return 6;

            case AIRPORT + 3:
                deltaHPtr = -3;
                deltaVPtr = 0;
                return 6;

            case AIRPORT + 6:
                deltaHPtr = 0;
                deltaVPtr = -1;
                return 6;

            case AIRPORT + 7:
                deltaHPtr = -1;
                deltaVPtr = -1;
                return 6;

            case AIRPORT + 8:
                deltaHPtr = -2;
                deltaVPtr = -1;
                return 6;

            case AIRPORT + 9:
                deltaHPtr = -3;
                deltaVPtr = -1;
                return 6;

            case AIRPORT + 12:
                deltaHPtr = 0;
                deltaVPtr = -2;
                return 6;

            case AIRPORT + 13:
                deltaHPtr = -1;
                deltaVPtr = -2;
                return 6;

            case AIRPORT + 14:
                deltaHPtr = -2;
                deltaVPtr = -2;
                return 6;

            case AIRPORT + 15:
                deltaHPtr = -3;
                deltaVPtr = -2;
                return 6;

            case AIRPORT + 18:
                deltaHPtr = 0;
                deltaVPtr = -3;
                return 6;

            case AIRPORT + 19:
                deltaHPtr = -1;
                deltaVPtr = -3;
                return 6;

            case AIRPORT + 20:
                deltaHPtr = -2;
                deltaVPtr = -3;
                return 6;

            case AIRPORT + 21:
                deltaHPtr = -3;
                deltaVPtr = -3;
                return 6;

            default:
                deltaHPtr = 0;
                deltaVPtr = 0;
                return 0;

            }
        }

        /// <summary>Can the tile be auto-bulldozed?</summary>
        public bool tally(short tileValue)
        {
            return (tileValue >= FIRSTRIVEDGE  && tileValue <= LASTRUBBLE) ||
                   (tileValue >= POWERBASE + 2 && tileValue <= POWERBASE + 12) ||
                   (tileValue >= TINYEXP       && tileValue <= LASTTINYEXP + 2);
        }

        /// <summary>Return the size of the zone that the tile belongs to (0 if unknown).</summary>
        public short checkSize(short tileValue)
        {
            // check for the normal com, resl, ind 3x3 zones & the fireDept & PoliceDept
            if ((tileValue >= RESBASE - 1        && tileValue <= PORTBASE - 1) ||
                (tileValue >= LASTPOWERPLANT + 1 && tileValue <= POLICESTATION + 4) ||
                (tileValue >= CHURCH1BASE && tileValue <= CHURCH7LAST)) {
                return 3;
            }

            if ((tileValue >= PORTBASE    && tileValue <= LASTPORT) ||
                (tileValue >= COALBASE    && tileValue <= LASTPOWERPLANT) ||
                (tileValue >= STADIUMBASE && tileValue <= LASTZONE)) {
                return 4;
            }

            return 0;
        }

        /// <summary>Check and connect a new zone around the border.</summary>
        public void checkBorder(short xMap, short yMap, int sizeX, int sizeY, ToolEffects effects)
        {
            short cnt;

            /* this will do the upper bordering row */
            for (cnt = 0; cnt < sizeX; cnt++) {
                connectTile((short)(xMap + cnt), (short)(yMap - 1), CONNECT_TILE_FIX, effects);
            }

            /* this will do the left bordering row */
            for (cnt = 0; cnt < sizeY; cnt++) {
                connectTile((short)(xMap - 1), (short)(yMap + cnt), CONNECT_TILE_FIX, effects);
            }

            /* this will do the bottom bordering row */
            for (cnt = 0; cnt < sizeX; cnt++) {
                connectTile((short)(xMap + cnt), (short)(yMap + sizeY), CONNECT_TILE_FIX, effects);
            }

            /* this will do the right bordering row */
            for (cnt = 0; cnt < sizeY; cnt++) {
                connectTile((short)(xMap + sizeX), (short)(yMap + cnt), CONNECT_TILE_FIX, effects);
            }
        }

        /// <summary>Put down a building with top-left at (leftX, topY); tiles are laid row by row from baseTile.</summary>
        public void putBuilding(int leftX, int topY, int sizeX, int sizeY, ushort baseTile, bool aniFlag,
                                ToolEffects effects)
        {
            for (int dy = 0; dy < sizeY; dy++) {
                int posY = topY + dy;

                for (int dx = 0; dx < sizeX; dx++) {
                    int posX = leftX + dx;

                    ushort tileValue = (ushort)(baseTile | BNCNBIT);
                    if (dx == 1) {
                        if (dy == 1) {
                            tileValue |= ZONEBIT;
                        } else if (dy == 2 && aniFlag) {
                            tileValue |= ANIMBIT;
                        }
                    }

                    effects.setMapValue(posX, posY, tileValue);

                    baseTile++;
                }
            }
        }

        /// <summary>Prepare the site of a building (bounds check and auto-bulldoze).</summary>
        public ToolResult prepareBuildingSite(int leftX, int topY, int sizeX, int sizeY, ToolEffects effects)
        {
            // Check that the entire site is on the map
            if (leftX < 0 || leftX + sizeX > WORLD_W) {
                return TOOLRESULT_FAILED;
            }
            if (topY < 0 || topY + sizeY > WORLD_H) {
                return TOOLRESULT_FAILED;
            }

            // Check whether the tiles are clear
            for (int dy = 0; dy < sizeY; dy++) {
                int posY = topY + dy;

                for (int dx = 0; dx < sizeX; dx++) {
                    int posX = leftX + dx;

                    ushort tileValue = effects.getMapTile(posX, posY);

                    if (tileValue == DIRT) { // DIRT tile is buidable
                        continue;
                    }

                    if (!autoBulldoze) {
                        // No DIRT and no bull-dozer => not buildable
                        return TOOLRESULT_NEED_BULLDOZE;
                    }
                    if (!tally((short)tileValue)) {
                        // tilevalue cannot be auto-bulldozed
                        return TOOLRESULT_NEED_BULLDOZE;
                    }

                    effects.setMapValue(posX, posY, DIRT);
                    effects.addCost(gCostOf[(int)TOOL_BULLDOZER]);
                }
            }

            return TOOLRESULT_OK;
        }

        /// <summary>Build a building centered at (mapH, mapV).</summary>
        public ToolResult buildBuilding(int mapH, int mapV, BuildingProperties buildingProps, ToolEffects effects)
        {
            mapH--; mapV--; // Move position to top-left

            ToolResult prepareResult = prepareBuildingSite(mapH, mapV,
                                                        buildingProps.sizeX,
                                                        buildingProps.sizeY,
                                                        effects);
            if (prepareResult != TOOLRESULT_OK) {
                return prepareResult;
            }

            /* Preparation was ok, put down the building. */
            effects.addCost(gCostOf[(int)buildingProps.tool]);

            putBuilding(mapH, mapV, buildingProps.sizeX, buildingProps.sizeY,
                        buildingProps.baseTile, buildingProps.buildingIsAnimated,
                        effects);

            checkBorder((short)mapH, (short)mapV,
                        buildingProps.sizeX, buildingProps.sizeY,
                        effects);

            return TOOLRESULT_OK;
        }

        // ---------------------------------------------------------------------------------------------------------
        // Query

        /// <summary>Search table for zone status string match.</summary>
        private static readonly short[] idArray = {
            DIRT, RIVER, TREEBASE, RUBBLE,
            FLOOD, RADTILE, FIRE, ROADBASE,
            POWERBASE, RAILBASE, RESBASE, COMBASE,
            INDBASE, PORTBASE, AIRPORTBASE, COALBASE,
            FIRESTBASE, POLICESTBASE, STADIUMBASE, NUCLEARBASE,
            HBRDG0, RADAR0, FOUNTAIN, INDBASE2,
            FOOTBALLGAME1, VBRDG0, 952, 956,
            9999, // a huge short
        };

        /// <summary>Get the stri.202 string index for a status category (0..4) at a tile.</summary>
        public int getDensity(short catNo, short mapH, short mapV)
        {
            int z;

            switch (catNo) {

            case 0:
            default:
                z = populationDensityMap.worldGet(mapH, mapV);
                z = z >> 6;
                z = z & 3;
                return z + STR202_POPULATIONDENSITY_LOW;

            case 1:
                z = landValueMap.worldGet(mapH, mapV);
                if (z < 30) return STR202_LANDVALUE_SLUM;
                if (z < 80) return STR202_LANDVALUE_LOWER_CLASS;
                if (z < 150) return STR202_LANDVALUE_MIDDLE_CLASS;
                return STR202_LANDVALUE_HIGH_CLASS;

            case 2:
                z = crimeRateMap.worldGet(mapH, mapV);
                z = z >> 6;
                z = z & 3;
                return z + STR202_CRIME_NONE;

            case 3:
                z = pollutionDensityMap.worldGet(mapH, mapV);
                if (z < 64 && z > 0) return 13;
                z = z >> 6;
                z = z & 3;
                return z + STR202_POLLUTION_NONE;

            case 4:
                z = rateOfGrowthMap.worldGet(mapH, mapV);
                if (z < 0) return STR202_GROWRATE_DECLINING;
                if (z == 0) return STR202_GROWRATE_STABLE;
                if (z > 100) return STR202_GROWRATE_FASTGROWTH;
                return STR202_GROWRATE_SLOWGROWTH;

            }
        }

        /// <summary>Report about the status of a tile.</summary>
        public void doZoneStatus(short mapH, short mapV)
        {
            int tileCategory;
            int[] status = new int[5];

            short tileNum = (short)(map[mapH, mapV] & LOMASK);

            if (tileNum >= COALSMOKE1 && tileNum < FOOTBALLGAME1) {
                tileNum = COALBASE;
            }

            // Find the category where the tile belongs to
            // Note: If 'tileNum < idArray[i]', it belongs to category i-1
            short i;
            for (i = 1; i < 29; i++) {
                if (tileNum < idArray[i]) {
                    break;
                }
            }

            i--;

            // ORIGINAL BUG: 0 is a valid category ('dirt') but is mapped to 28 here, and stri.219 has only 27 lines.
            if (i < 1 || i > 28) {
                i = 28;  // This breaks the program (when you click 'dirt')
            }

            // Obtain the string index of the tile category.
            tileCategory = i + 1;

            for (i = 0; i < 5; i++) {
                int id = clamp(getDensity(i, mapH, mapV) + 1, 1, 20);
                status[i] = id;
            }

            doShowZoneStatus(
                tileCategory,
                status[0], status[1], status[2],
                status[3], status[4],
                mapH, mapV);
        }

        /// <summary>Tell front-end to report on status of a tile.</summary>
        public void doShowZoneStatus(int tileCategoryIndex, int populationDensityIndex, int landValueIndex,
                                     int crimeRateIndex, int pollutionIndex, int growthRateIndex, int x, int y)
        {
            callback.showZoneStatus(tileCategoryIndex, populationDensityIndex, landValueIndex, crimeRateIndex,
                                    pollutionIndex, growthRateIndex, x, y);
        }

        /// <summary>Make a size by size tiles square of rubble with top-left (x, y).</summary>
        public void putRubble(int x, int y, int size, ToolEffects effects)
        {
            for (int xx = x; xx < x + size; xx++) {
                for (int yy = y; yy < y + size; yy++)  {

                    if (testBounds(xx, yy)) {
                        int tile = effects.getMapTile(xx, yy);

                        if (tile != RADTILE && tile != DIRT) {
                            tile = (doAnimation ? (TINYEXP + getRandom(2)) : SOMETINYEXP);
                            effects.setMapValue(xx, yy, (ushort)(tile | ANIMBIT | BULLBIT));
                        }
                    }
                }
            }
        }

        /// <summary>Report to the front-end that a tool was used.</summary>
        public void didTool(string name, short x, short y)
        {
            // (The C++ builds an unused JSON string here.)
            callback.didTool(name, x, y);
        }

        // ---------------------------------------------------------------------------------------------------------
        // Tools

        /// <summary>Do query tool.</summary>
        public ToolResult queryTool(short x, short y)
        {
            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            doZoneStatus(x, y);
            didTool("Qry", x, y);

            return TOOLRESULT_OK;
        }

        /// <summary>Apply bulldozer tool immediately (no funds check).</summary>
        public ToolResult bulldozerTool(short x, short y)
        {
            ToolEffects effects = new ToolEffects(this);

            ToolResult result = bulldozerTool(x, y, effects);

            if (result == TOOLRESULT_OK) {
                effects.modifyWorld();
            }

            return result;
        }

        /// <summary>Apply bulldozer tool.</summary>
        public ToolResult bulldozerTool(short x, short y, ToolEffects effects)
        {
            ToolResult result = TOOLRESULT_OK;

            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            ushort mapVal = effects.getMapValue(x, y);
            ushort tile = (ushort)(mapVal & LOMASK);

            short zoneSize = 0; // size of the zone, 0 means invalid.
            short deltaH; // Amount of horizontal shift to the center tile of the zone.
            short deltaV; // Amount of vertical shift to the center tile of the zone.
            FrontendMessage frontendMsg;

            if ((mapVal & ZONEBIT) != 0) { /* zone center bit is set */
                zoneSize = checkSize((short)tile);
                deltaH = 0;
                deltaV = 0;
            } else {
                zoneSize = checkBigZone(tile, out deltaH, out deltaV);
            }

            if (zoneSize > 0) {
                effects.addCost(gCostOf[(int)TOOL_BULLDOZER]);

                int dozeX = x;
                int dozeY = y;
                int centerX = x + deltaH;
                int centerY = y + deltaV;

                switch (zoneSize) {

                case 3:
                    frontendMsg = new FrontendMessageMakeSound("city", "Explosion-High", dozeX, dozeY);
                    effects.addFrontendMessage(frontendMsg);

                    putRubble(centerX - 1, centerY - 1, 3, effects);
                    break;

                case 4:
                    frontendMsg = new FrontendMessageMakeSound("city", "Explosion-Low", dozeX, dozeY);
                    effects.addFrontendMessage(frontendMsg);

                    putRubble(centerX - 1, centerY - 1, 4, effects);
                    break;

                case 6:
                    frontendMsg = new FrontendMessageMakeSound("city", "Explosion-High", dozeX, dozeY);
                    effects.addFrontendMessage(frontendMsg);

                    frontendMsg = new FrontendMessageMakeSound("city", "Explosion-Low", dozeX, dozeY);
                    effects.addFrontendMessage(frontendMsg);

                    putRubble(centerX - 1, centerY - 1, 6, effects);
                    break;

                default:
                    throw new InvalidOperationException("bulldozerTool: unexpected zone size");

                }


                if (result == TOOLRESULT_OK) {
                    /* send 'didtool' message */
                    frontendMsg = new FrontendMessageDidTool("Dozr", x, y);
                    effects.addFrontendMessage(frontendMsg);
                }

                return result;

            }


            if (tile == RIVER || tile == REDGE || tile == CHANNEL) {

                result = connectTile(x, y, CONNECT_TILE_BULLDOZE, effects);

                if (tile != effects.getMapTile(x, y)) {
                    effects.addCost(5);
                }
            } else {
                result = connectTile(x, y, CONNECT_TILE_BULLDOZE, effects);
            }

            if (result == TOOLRESULT_OK) {
                /* send 'didtool' message */
                frontendMsg = new FrontendMessageDidTool("Dozr", x, y);
                // ORIGINAL BUG: didTool is called immediately (even if the effects are later not applied for lack
                // of funds) and again when the queued message is sent, so the front-end gets it twice.
                didTool("Dozr", x, y);
                effects.addFrontendMessage(frontendMsg);
            }

            return result;
        }

        /// <summary>Build a road at a tile.</summary>
        public ToolResult roadTool(short x, short y, ToolEffects effects)
        {
            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            ToolResult result = connectTile(x, y, CONNECT_TILE_ROAD, effects);

            if (result == TOOLRESULT_OK) {
                /* send 'didtool' message */
                FrontendMessage didToolMsg = new FrontendMessageDidTool("Road", x, y);
                effects.addFrontendMessage(didToolMsg);
            }

            return result;
        }

        /// <summary>Build a rail track at a tile.</summary>
        public ToolResult railroadTool(short x, short y, ToolEffects effects)
        {
            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            ToolResult result = connectTile(x, y, CONNECT_TILE_RAILROAD, effects);

            if (result == TOOLRESULT_OK) {
                /* send 'didtool' message */
                FrontendMessage didToolMsg = new FrontendMessageDidTool("Rail", x, y);
                effects.addFrontendMessage(didToolMsg);
            }

            return result;
        }

        /// <summary>Build a wire at a tile.</summary>
        public ToolResult wireTool(short x, short y, ToolEffects effects)
        {
            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            ToolResult result = connectTile(x, y, CONNECT_TILE_WIRE, effects);

            if (result == TOOLRESULT_OK) {
                /* send 'didtool' message */
                FrontendMessage didToolMsg = new FrontendMessageDidTool("Wire", x, y);
                effects.addFrontendMessage(didToolMsg);
            }

            return result;
        }

        /// <summary>Build a park.</summary>
        public ToolResult parkTool(short x, short y, ToolEffects effects)
        {
            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            ToolResult result = putDownPark(x, y, effects);

            if (result == TOOLRESULT_OK) {
                /* send 'didtool' message */
                FrontendMessage didToolMsg = new FrontendMessageDidTool("Park", x, y);
                effects.addFrontendMessage(didToolMsg);
            }

            return result;
        }

        /// <summary>Build a building centered at (x, y).</summary>
        public ToolResult buildBuildingTool(short x, short y, BuildingProperties buildingProps, ToolEffects effects)
        {
            ToolResult result = buildBuilding(x, y, buildingProps, effects);

            if (result == TOOLRESULT_OK) {
                /* send 'didtool' message */
                FrontendMessage didToolMsg = new FrontendMessageDidTool(buildingProps.toolName, x, y);
                effects.addFrontendMessage(didToolMsg);
            }

            return result;
        }

        private static readonly BuildingProperties residentialZoneBuilding =
            new BuildingProperties(3, 3, RESBASE, TOOL_RESIDENTIAL, "Res", false);

        private static readonly BuildingProperties commercialZoneBuilding =
            new BuildingProperties(3, 3, COMBASE, TOOL_COMMERCIAL, "Com", false);

        private static readonly BuildingProperties industrialZoneBuilding =
            new BuildingProperties(3, 3, INDBASE, TOOL_INDUSTRIAL, "Ind", false);

        private static readonly BuildingProperties policeStationBuilding =
            new BuildingProperties(3, 3, POLICESTBASE, TOOL_POLICESTATION, "Pol", false);

        private static readonly BuildingProperties fireStationBuilding =
            new BuildingProperties(3, 3, FIRESTBASE, TOOL_FIRESTATION, "Fire", false);

        private static readonly BuildingProperties stadiumBuilding =
            new BuildingProperties(4, 4, STADIUMBASE, TOOL_STADIUM, "Stad", false);

        private static readonly BuildingProperties coalPowerBuilding =
            new BuildingProperties(4, 4, COALBASE, TOOL_COALPOWER, "Coal", false);

        private static readonly BuildingProperties nuclearPowerBuilding =
            new BuildingProperties(4, 4, NUCLEARBASE, TOOL_NUCLEARPOWER, "Nuc", true);

        private static readonly BuildingProperties seaportBuilding =
            new BuildingProperties(4, 4, PORTBASE, TOOL_SEAPORT, "Seap", false);

        private static readonly BuildingProperties airportBuilding =
            new BuildingProperties(6, 6, AIRPORTBASE, TOOL_AIRPORT, "Airp", false);

        /// <summary>Put down a network.</summary>
        public ToolResult networkTool(short x, short y, ToolEffects effects)
        {
            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            ToolResult result = putDownNetwork(x, y, effects);

            if (result == TOOLRESULT_OK) {
                /* send 'didtool' message */
                FrontendMessage didToolMsg = new FrontendMessageDidTool("Net", x, y);
                effects.addFrontendMessage(didToolMsg);
            }

            return result;
        }

        public ToolResult waterTool(short x, short y, ToolEffects effects)
        {
            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            ToolResult result = bulldozerTool(x, y, effects);

            if (result == TOOLRESULT_OK) {
                result = putDownWater(x, y, effects);
            }

            if (result == TOOLRESULT_OK) {
                /* send 'didtool' message */
                FrontendMessage didToolMsg = new FrontendMessageDidTool("Water", x, y);
                effects.addFrontendMessage(didToolMsg);
            }

            return result;
        }

        public ToolResult landTool(short x, short y, ToolEffects effects)
        {
            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            // ORIGINAL BUG (todo in C++): the bulldozer result is ignored.
            ToolResult result = bulldozerTool(x, y, effects);

            result = putDownLand(x, y, effects);

            if (result == TOOLRESULT_OK) {
                /* send 'didtool' message */
                FrontendMessage didToolMsg = new FrontendMessageDidTool("Land", x, y);
                effects.addFrontendMessage(didToolMsg);
            }

            return result;
        }

        public ToolResult forestTool(short x, short y, ToolEffects effects)
        {
            ToolResult result = TOOLRESULT_OK;

            if (!testBounds(x, y)) {
                return TOOLRESULT_FAILED;
            }

            ushort tile = effects.getMapValue(x, y);

            if (isTree(tile)) {
                return TOOLRESULT_OK;
            }

            if ((tile & LOMASK) != DIRT) {
                result = bulldozerTool(x, y, effects);
            }

            tile = effects.getMapValue(x, y);

            // Note: compares the full map value (with status bits), as in C++.
            if (tile == DIRT) {
                result = putDownForest(x, y, effects);

                if (result == TOOLRESULT_OK) {
                    /* send 'didtool' message */
                    FrontendMessage didToolMsg = new FrontendMessageDidTool("Forest", x, y);
                    effects.addFrontendMessage(didToolMsg);
                }

            } else {
                result = TOOLRESULT_FAILED;
            }

            return result;
        }

        /// <summary>Apply a tool at (tileX, tileY). Public entry point for the UI and tests.</summary>
        public ToolResult doTool(EditingTool tool, short tileX, short tileY)
        {
            ToolEffects effects = new ToolEffects(this);
            ToolResult result;

            switch (tool) {

            case TOOL_RESIDENTIAL:
                result = buildBuildingTool(tileX, tileY, residentialZoneBuilding, effects);
                break;

            case TOOL_COMMERCIAL:
                result = buildBuildingTool(tileX, tileY, commercialZoneBuilding, effects);
                break;

            case TOOL_INDUSTRIAL:
                result = buildBuildingTool(tileX, tileY, industrialZoneBuilding, effects);
                break;

            case TOOL_FIRESTATION:
                result = buildBuildingTool(tileX, tileY, fireStationBuilding, effects);
                break;

            case TOOL_POLICESTATION:
                result = buildBuildingTool(tileX, tileY, policeStationBuilding, effects);
                break;

            case TOOL_QUERY:
                return queryTool(tileX, tileY);

            case TOOL_WIRE:
                result = wireTool(tileX, tileY, effects);
                break;

            case TOOL_BULLDOZER:
                result = bulldozerTool(tileX, tileY, effects);
                break;

            case TOOL_RAILROAD:
                result = railroadTool(tileX, tileY, effects);
                break;

            case TOOL_ROAD:
                result = roadTool(tileX, tileY, effects);
                break;

            case TOOL_STADIUM:
                result = buildBuildingTool(tileX, tileY, stadiumBuilding, effects);
                break;

            case TOOL_PARK:
                result = parkTool(tileX, tileY, effects);
                break;

            case TOOL_SEAPORT:
                result = buildBuildingTool(tileX, tileY, seaportBuilding, effects);
                break;

            case TOOL_COALPOWER:
                result = buildBuildingTool(tileX, tileY, coalPowerBuilding, effects);
                break;

            case TOOL_NUCLEARPOWER:
                result = buildBuildingTool(tileX, tileY, nuclearPowerBuilding, effects);
                break;

            case TOOL_AIRPORT:
                result = buildBuildingTool(tileX, tileY, airportBuilding, effects);
                break;

            case TOOL_NETWORK:
                result = networkTool(tileX, tileY, effects);
                break;

            case TOOL_WATER:
                result = waterTool(tileX, tileY, effects);
                break;

            case TOOL_LAND:
                result = landTool(tileX, tileY, effects);
                break;

            case TOOL_FOREST:
                result = forestTool(tileX, tileY, effects);
                break;

            default:
                return TOOLRESULT_FAILED;

            }

            // Perform the effects of applying the tool if enough funds.
            if (result == TOOLRESULT_OK) {
                if (!effects.modifyIfEnoughFunding()) {
                    return TOOLRESULT_NO_MONEY;
                }
            }

            return result;
        }

        public void toolDown(EditingTool tool, short tileX, short tileY)
        {
            ToolResult result = doTool(tool, tileX, tileY);

            if (result == TOOLRESULT_NEED_BULLDOZE) {
                sendMessage(MESSAGE_BULLDOZE_AREA_FIRST, NOWHERE, NOWHERE, false, true);
                makeSound("interface", "UhUh", tileX << 4, tileY << 4);

            } else if (result == TOOLRESULT_NO_MONEY) {
                sendMessage(MESSAGE_NOT_ENOUGH_FUNDS, NOWHERE, NOWHERE, false, true);
                makeSound("interface", "Sorry", tileX << 4, tileY << 4);
            }

            simPass = 0;
            invalidateMaps();
        }

        /// <summary>Drag a tool from (fromX, fromY) to (toX, toY).</summary>
        public void toolDrag(EditingTool tool, short fromX, short fromY, short toX, short toY)
        {
            // Do not drag big tools.
            int toolSize = gToolSize[(int)tool];
            if (toolSize > 1) {
                doTool(tool, toX, toY);

                simPass = 0; // update editors overlapping this one
                invalidateMaps();
                return;
            }

            short dirX = (short)((toX > fromX) ? 1 : -1); // Horizontal step direction.
            short dirY = (short)((toY > fromY) ? 1 : -1); // Vertical step direction.


            if (fromX == toX && fromY == toY) {
                return;
            }

            doTool(tool, fromX, fromY); // Ensure the start position is done.

            // Vertical line up or down
            if (fromX == toX && fromY != toY) {

                while (fromY != toY) {
                    fromY = (short)(fromY + dirY);
                    doTool(tool, fromX, fromY);
                }

                simPass = 0; // update editors overlapping this one
                invalidateMaps();
                return;
            }

            // Horizontal line left/right
            if (fromX != toX && fromY == toY) {

                while (fromX != toX) {
                    fromX = (short)(fromX + dirX);
                    doTool(tool, fromX, fromY);
                }

                simPass = 0; // update editors overlapping this one
                invalidateMaps();
                return;
            }

            // General case: both X and Y change.

            short dx = (short)absoluteValue(fromX - toX); // number of horizontal steps.
            short dy = (short)absoluteValue(fromY - toY); // number of vertical steps.

            short subX = 0; // Each X step is dy sub-steps.
            short subY = 0; // Each Y step is dx sub-steps.
            short numSubsteps = min(dx, dy); // Number of sub-steps we can do.

            while (fromX != toX || fromY != toY) {
                subX = (short)(subX + numSubsteps);
                if (subX >= dy) {
                    subX = (short)(subX - dy);
                    fromX = (short)(fromX + dirX);
                    doTool(tool, fromX, fromY);
                }

                subY = (short)(subY + numSubsteps);
                if (subY >= dx) {
                    subY = (short)(subY - dx);
                    fromY = (short)(fromY + dirY);
                    doTool(tool, fromX, fromY);
                }
            }

            simPass = 0;
            invalidateMaps();
        }
    }
}
