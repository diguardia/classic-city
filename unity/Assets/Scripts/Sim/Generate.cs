// Translated from generate.cpp (Micropolis, GPL-3).
// Terrain generation. The order of getRandom()/getERandom() calls is identical to the C++ code.

using static ClassicCity.Sim.Direction2;
using static ClassicCity.Sim.Scenario;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Create a new map for a city, with a random seed.</summary>
        public void generateSomeRandomCity()
        {
            generateSomeCity(getRandom16());
        }

        /// <summary>Generate a map for a city from the given seed.</summary>
        public void generateSomeCity(int seed)
        {
            cityFileName = "";

            generateMap(seed);
            scenario = SC_NONE;
            cityTime = 0;
            initSimLoad = 2;
            doInitialEval = false;

            initWillStuff();
            resetMapState();
            resetEditorState();
            invalidateMaps();
            updateFunds();
            doSimInit();

            simUpdate();

            callback.didGenerateMap(seed);
        }

        /// <summary>Generate a map.</summary>
        public void generateMap(int seed)
        {
            generatedCitySeed = seed;

            seedRandom(seed);

            // Construct land.
            if (terrainCreateIsland < 0) {
                if (getRandom(100) < 10) { /* chance that island is generated */
                    makeIsland();
                    return;
                }
            }

            if (terrainCreateIsland == 1) {
                makeNakedIsland();
            } else {
                clearMap();
            }

            // Lay a river.
            if (terrainCurveLevel != 0) {
                int terrainXStart = 40 + getRandom(WORLD_W - 80);
                int terrainYStart = 33 + getRandom(WORLD_H - 67);

                Position terrainPos = new Position(terrainXStart, terrainYStart);

                doRivers(terrainPos);
            }

            // Lay a few lakes.
            if (terrainLakeLevel != 0) {
                makeLakes();
            }

            smoothRiver();

            // And add trees.
            if (terrainTreeLevel != 0) {
                doTrees();
            }
        }

        /// <summary>Clear the whole world to DIRT tiles.</summary>
        public void clearMap()
        {
            short x, y;

            for (x = 0; x < WORLD_W; x++) {
                for (y = 0; y < WORLD_H; y++) {
                    map[x, y] = DIRT;
                }
            }
        }

        /// <summary>Clear everything from all land.</summary>
        public void clearUnnatural()
        {
            short x, y;

            for (x = 0; x < WORLD_W; x++) {
                for (y = 0; y < WORLD_H; y++) {
                    if (map[x, y] > WOODS) {
                        map[x, y] = DIRT;
                    }
                }
            }
        }

        /// <summary>Construct a plain island as world, surrounded by 5 tiles of river.</summary>
        public void makeNakedIsland()
        {
            const int terrainIslandRadius = ISLAND_RADIUS;
            int x, y;

            for (x = 0; x < WORLD_W; x++) {
                for (y = 0; y < WORLD_H; y++) {
                    if ((x < 5) || (x >= WORLD_W - 5) ||
                        (y < 5) || (y >= WORLD_H - 5)) {
                        map[x, y] = RIVER;
                    } else {
                        map[x, y] = DIRT;
                    }
                }
            }

            for (x = 0; x < WORLD_W - 5; x += 2) {

                int mapY = getERandom(terrainIslandRadius);
                plopBRiver(new Position(x, mapY));

                mapY = (WORLD_H - 10) - getERandom(terrainIslandRadius);
                plopBRiver(new Position(x, mapY));

                plopSRiver(new Position(x, 0));
                plopSRiver(new Position(x, WORLD_H - 6));
            }

            for (y = 0; y < WORLD_H - 5; y += 2) {

                int mapX = getERandom(terrainIslandRadius);
                plopBRiver(new Position(mapX, y));

                mapX = (WORLD_W - 10) - getERandom(terrainIslandRadius);
                plopBRiver(new Position(mapX, y));

                plopSRiver(new Position(0, y));
                plopSRiver(new Position(WORLD_W - 6, y));
            }
        }

        /// <summary>Construct a new world as an island.</summary>
        public void makeIsland()
        {
            makeNakedIsland();
            smoothRiver();
            doTrees();
        }

        /// <summary>Make a number of lakes, depending on terrainLakeLevel.</summary>
        public void makeLakes()
        {
            short numLakes;

            if (terrainLakeLevel < 0) {
                numLakes = getRandom(10);
            } else {
                numLakes = unchecked((short)(terrainLakeLevel / 2));
            }

            while (numLakes > 0) {
                int x = getRandom(WORLD_W - 21) + 10;
                int y = getRandom(WORLD_H - 20) + 10;

                makeSingleLake(new Position(x, y));

                numLakes--;
            }
        }

        /// <summary>Make a random lake at pos.</summary>
        public void makeSingleLake(Position pos)
        {
            int numPlops = getRandom(12) + 2;

            while (numPlops > 0) {
                // C++ argument evaluation order of Position(pos, getRandom(12) - 6, getRandom(12) - 6):
                // clang evaluates left to right (also for wasm), so dx is drawn first.
                int dx = getRandom(12) - 6;
                int dy = getRandom(12) - 6;
                Position plopPos = new Position(pos, dx, dy);

                if (getRandom(4) != 0) {
                    plopSRiver(plopPos);
                } else {
                    plopBRiver(plopPos);
                }

                numPlops--;
            }
        }

        /// <summary>Splash a bunch of trees down near (xloc, yloc). Trees are not smoothed.</summary>
        public void treeSplash(short xloc, short yloc)
        {
            short numTrees;

            if (terrainTreeLevel < 0) {
                numTrees = unchecked((short)(getRandom(150) + 50));
            } else {
                numTrees = unchecked((short)(getRandom(unchecked((short)(100 + (terrainTreeLevel * 2)))) + 50));
            }

            Position treePos = new Position(xloc, yloc);

            while (numTrees > 0) {
                Direction2 dir = (Direction2)((int)DIR2_NORTH + getRandom(7));
                treePos.move(dir);

                if (!treePos.testBounds()) {
                    return;
                }

                if ((map[treePos.posX, treePos.posY] & LOMASK) == DIRT) {
                    map[treePos.posX, treePos.posY] = (ushort)(WOODS | BLBNBIT);
                }

                numTrees--;
            }
        }

        /// <summary>Splash trees around the world.</summary>
        public void doTrees()
        {
            short Amount, x, xloc, yloc;

            if (terrainTreeLevel < 0) {
                Amount = unchecked((short)(getRandom(100) + 50));
            } else {
                Amount = unchecked((short)(terrainTreeLevel + 3));
            }

            for (x = 0; x < Amount; x++) {
                xloc = getRandom(WORLD_W - 1);
                yloc = getRandom(WORLD_H - 1);
                treeSplash(xloc, yloc);
            }

            smoothTrees();
            smoothTrees();
        }

        private static readonly short[] smoothRiver_dx = { -1, 0, 1, 0 };
        private static readonly short[] smoothRiver_dy = { 0, 1, 0, -1 };
        private static readonly short[] smoothRiver_REdTab = {
            13 | BULLBIT,   13 | BULLBIT,     17 | BULLBIT,     15 | BULLBIT,
            5 | BULLBIT,    2,                19 | BULLBIT,     17 | BULLBIT,
            9 | BULLBIT,    11 | BULLBIT,     2,                13 | BULLBIT,
            7 | BULLBIT,    9 | BULLBIT,      5 | BULLBIT,      2 };

        public void smoothRiver()
        {
            short bitIndex, z, xTemp, yTemp;
            short temp, x, y;

            for (x = 0; x < WORLD_W; x++) {
                for (y = 0; y < WORLD_H; y++) {

                    if (map[x, y] == REDGE) {
                        bitIndex = 0;

                        for (z = 0; z < 4; z++) {
                            bitIndex = unchecked((short)(bitIndex << 1));
                            xTemp = unchecked((short)(x + smoothRiver_dx[z]));
                            yTemp = unchecked((short)(y + smoothRiver_dy[z]));
                            if (testBounds(xTemp, yTemp) &&
                                ((map[xTemp, yTemp] & LOMASK) != DIRT) &&
                                (((map[xTemp, yTemp] & LOMASK) < WOODS_LOW) ||
                                 ((map[xTemp, yTemp] & LOMASK) > WOODS_HIGH))) {
                                bitIndex++;
                            }
                        }

                        temp = smoothRiver_REdTab[bitIndex & 15];

                        if ((temp != RIVER) &&
                            getRandom(1) != 0) {
                            temp++;
                        }

                        map[x, y] = unchecked((ushort)temp);
                    }
                }
            }
        }

        public bool isTree(ushort cell)
        {
            if ((cell & LOMASK) >= WOODS_LOW && (cell & LOMASK) <= WOODS_HIGH) {
                return true;
            }

            return false;
        }

        public void smoothTrees()
        {
            short x, y;
            for (x = 0; x < WORLD_W; x++) {
                for (y = 0; y < WORLD_H; y++) {
                    if (isTree(map[x, y])) {
                        smoothTreesAt(x, y, false);
                    }
                }
            }
        }

        /// <summary>Temporary function to prevent breaking a lot of code.</summary>
        public void smoothTreesAt(int x, int y, bool preserve)
        {
            ToolEffects effects = new ToolEffects(this);

            smoothTreesAt(x, y, preserve, effects);
            effects.modifyWorld();
        }

        private static readonly short[] smoothTreesAt_dx = { -1, 0, 1, 0 };
        private static readonly short[] smoothTreesAt_dy = { 0, 1, 0, -1 };
        private static readonly short[] smoothTreesAt_treeTable = {
            0,  0,  0,  34,
            0,  0,  36, 35,
            0,  32, 0,  33,
            30, 31, 29, 37,
        };

        /// <summary>Smooth trees at a position.</summary>
        public void smoothTreesAt(int x, int y, bool preserve, ToolEffects effects)
        {
            if (!isTree(effects.getMapValue(x, y))) {
                return;
            }

            int bitIndex = 0;
            int z;
            for (z = 0; z < 4; z++) {
                bitIndex = bitIndex << 1;
                int xTemp = x + smoothTreesAt_dx[z];
                int yTemp = y + smoothTreesAt_dy[z];
                if (testBounds(xTemp, yTemp)
                                    && isTree(effects.getMapValue(xTemp, yTemp))) {
                    bitIndex++;
                }
            }

            int temp = smoothTreesAt_treeTable[bitIndex & 15];
            if (temp != 0) {
                if (temp != WOODS) {
                    if (((x + y) & 1) != 0) {
                        temp = temp - 8;
                    }
                }
                effects.setMapValue(x, y, unchecked((ushort)(temp | BLBNBIT)));
            } else {
                if (!preserve) {
                    effects.setMapValue(x, y, unchecked((ushort)temp));
                }
            }
        }

        /// <summary>Construct rivers.</summary>
        public void doRivers(Position terrainPos)
        {
            Direction2 riverDir;   // Global direction of the river
            Direction2 terrainDir; // Local direction of the river

            riverDir = (Direction2)((int)DIR2_NORTH + (getRandom(3) * 2));
            doBRiver(terrainPos, riverDir, riverDir);

            riverDir = rotate180(riverDir);
            terrainDir = doBRiver(terrainPos, riverDir, riverDir);

            riverDir = (Direction2)((int)DIR2_NORTH + (getRandom(3) * 2));
            doSRiver(terrainPos, riverDir, terrainDir);
        }

        /// <summary>Make a big river. Returns the last used local terrain direction.</summary>
        public Direction2 doBRiver(Position riverPos, Direction2 riverDir, Direction2 terrainDir)
        {
            int rate1, rate2;

            if (terrainCurveLevel < 0) {
                rate1 = 100;
                rate2 = 200;
            } else {
                rate1 = terrainCurveLevel + 10;
                rate2 = terrainCurveLevel + 100;
            }

            Position pos = riverPos;

            while (testBounds(pos.posX + 4, pos.posY + 4)) {
                plopBRiver(pos);
                if (getRandom(unchecked((short)rate1)) < 10) {
                    terrainDir = riverDir;
                } else {
                    if (getRandom(unchecked((short)rate2)) > 90) {
                        terrainDir = rotate45(terrainDir);
                    }
                    if (getRandom(unchecked((short)rate2)) > 90) {
                        terrainDir = rotate45(terrainDir, 7);
                    }
                }
                pos.move(terrainDir);
            }

            return terrainDir;
        }

        /// <summary>Make a small river. Returns the last used local terrain direction.</summary>
        public Direction2 doSRiver(Position riverPos, Direction2 riverDir, Direction2 terrainDir)
        {
            int rate1, rate2;

            if (terrainCurveLevel < 0) {
                rate1 = 100;
                rate2 = 200;
            } else {
                rate1 = terrainCurveLevel + 10;
                rate2 = terrainCurveLevel + 100;
            }

            Position pos = riverPos;

            while (testBounds(pos.posX + 3, pos.posY + 3)) {
                plopSRiver(pos);
                if (getRandom(unchecked((short)rate1)) < 10) {
                    terrainDir = riverDir;
                } else {
                    if (getRandom(unchecked((short)rate2)) > 90) {
                        terrainDir = rotate45(terrainDir);
                    }
                    if (getRandom(unchecked((short)rate2)) > 90) {
                        terrainDir = rotate45(terrainDir, 7);
                    }
                }
                pos.move(terrainDir);
            }

            return terrainDir;
        }

        /// <summary>Put mChar onto the map at (xLoc, yLoc) if possible.</summary>
        public void putOnMap(ushort mChar, short xLoc, short yLoc)
        {
            if (mChar == 0) {
                return;
            }

            if (!testBounds(xLoc, yLoc)) {
                return;
            }

            ushort temp = map[xLoc, yLoc];

            if (temp != DIRT) {
                temp = (ushort)(temp & LOMASK);
                if (temp == RIVER) {
                    if (mChar != CHANNEL) {
                        return;
                    }
                }
                if (temp == CHANNEL) {
                    return;
                }
            }
            map[xLoc, yLoc] = mChar;
        }

        private static readonly ushort[,] plopBRiver_BRMatrix = {
            {     0,       0,       0,   REDGE,   REDGE,   REDGE,       0,       0,       0 },
            {     0,       0,   REDGE,   RIVER,   RIVER,   RIVER,   REDGE,       0,       0 },
            {     0,   REDGE,   RIVER,   RIVER,   RIVER,   RIVER,   RIVER,   REDGE,       0 },
            { REDGE,   RIVER,   RIVER,   RIVER,   RIVER,   RIVER,   RIVER,   RIVER,   REDGE },
            { REDGE,   RIVER,   RIVER,   RIVER, CHANNEL,   RIVER,   RIVER,   RIVER,   REDGE },
            { REDGE,   RIVER,   RIVER,   RIVER,   RIVER,   RIVER,   RIVER,   RIVER,   REDGE },
            {     0,   REDGE,   RIVER,   RIVER,   RIVER,   RIVER,   RIVER,   REDGE,       0 },
            {     0,       0,   REDGE,   RIVER,   RIVER,   RIVER,   REDGE,       0,       0 },
            {     0,       0,       0,   REDGE,   REDGE,   REDGE,       0,       0,       0 },
        };

        /// <summary>Put down a big river diamond-like shape (pos is the top-left).</summary>
        public void plopBRiver(Position pos)
        {
            short x, y;

            for (x = 0; x < 9; x++) {
                for (y = 0; y < 9; y++) {
                    putOnMap(plopBRiver_BRMatrix[y, x],
                             unchecked((short)(pos.posX + x)), unchecked((short)(pos.posY + y)));
                }
            }
        }

        private static readonly ushort[,] plopSRiver_SRMatrix = {
            {     0,     0, REDGE, REDGE,     0,     0 },
            {     0, REDGE, RIVER, RIVER, REDGE,     0 },
            { REDGE, RIVER, RIVER, RIVER, RIVER, REDGE },
            { REDGE, RIVER, RIVER, RIVER, RIVER, REDGE },
            {     0, REDGE, RIVER, RIVER, REDGE,     0 },
            {     0,     0, REDGE, REDGE,     0,     0 },
        };

        /// <summary>Put down a small river diamond-like shape (pos is the top-left).</summary>
        public void plopSRiver(Position pos)
        {
            short x, y;

            for (x = 0; x < 6; x++) {
                for (y = 0; y < 6; y++) {
                    putOnMap(plopSRiver_SRMatrix[y, x],
                             unchecked((short)(pos.posX + x)), unchecked((short)(pos.posY + y)));
                }
            }
        }

        public void smoothWater()
        {
            int x, y;
            ushort tile;
            Direction2 dir;

            for (x = 0; x < WORLD_W; x++) {
                for (y = 0; y < WORLD_H; y++) {

                    tile = (ushort)(map[x, y] & LOMASK);

                    /* If (x, y) is water: */
                    if (tile >= WATER_LOW && tile <= WATER_HIGH) {

                        Position pos = new Position(x, y);
                        for (dir = DIR2_BEGIN; dir < DIR2_END; dir = increment90(dir)) {

                            /* If getting a tile off-map, condition below fails. */
                            tile = getTileFromMap(pos, dir, WATER_LOW);

                            /* If nearest object is not water: */
                            if (tile < WATER_LOW || tile > WATER_HIGH) {
                                map[x, y] = REDGE; /* set river edge */
                                break; // Continue with next tile
                            }
                        }
                    }
                }
            }

            for (x = 0; x < WORLD_W; x++) {
                for (y = 0; y < WORLD_H; y++) {

                    tile = (ushort)(map[x, y] & LOMASK);

                    /* If water which is not a channel: */
                    if (tile != CHANNEL && tile >= WATER_LOW && tile <= WATER_HIGH) {

                        bool makeRiver = true; // make (x, y) a river

                        Position pos = new Position(x, y);
                        for (dir = DIR2_BEGIN; dir < DIR2_END; dir = increment90(dir)) {

                            /* If getting a tile off-map, condition below fails. */
                            tile = getTileFromMap(pos, dir, WATER_LOW);

                            /* If nearest object is not water: */
                            if (tile < WATER_LOW || tile > WATER_HIGH) {
                                makeRiver = false;
                                break;
                            }
                        }

                        if (makeRiver) {
                            map[x, y] = RIVER; /* make it a river */
                        }
                    }
                }
            }

            for (x = 0; x < WORLD_W; x++) {
                for (y = 0; y < WORLD_H; y++) {

                    tile = (ushort)(map[x, y] & LOMASK);

                    /* If woods: */
                    if (tile >= WOODS_LOW && tile <= WOODS_HIGH) {

                        Position pos = new Position(x, y);
                        for (dir = DIR2_BEGIN; dir < DIR2_END; dir = increment90(dir)) {

                            /* If getting a tile off-map, condition below fails. */
                            // TILE_INVALID (-1) passed as an unsigned short MapTile: 0xFFFF.
                            tile = getTileFromMap(pos, dir, unchecked((ushort)TILE_INVALID));

                            if (tile == RIVER || tile == CHANNEL) {
                                map[x, y] = REDGE; /* make it water's edge */
                                break;
                            }
                        }
                    }
                }
            }
        }
    }
}
