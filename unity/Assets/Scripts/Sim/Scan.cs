// Translated from scan.cpp (Micropolis, GPL-3).
// Pollution, crime, land value and population density scans; smoothing of reduced-resolution maps.

using System.Diagnostics;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Smooth a station map (C++ file-static smoothStationMap).</summary>
        private static void smoothStationMap(MapShort8 map)
        {
            short x, y, edge;
            MapShort8 tempMap = new MapShort8(map);

            for (x = 0; x < tempMap.MAP_W; x++) {
                for (y = 0; y < tempMap.MAP_H; y++) {
                    edge = 0;
                    if (x > 0) {
                        edge = (short)(edge + tempMap.get(x - 1, y));
                    }
                    if (x < tempMap.MAP_W - 1) {
                        edge = (short)(edge + tempMap.get(x + 1, y));
                    }
                    if (y > 0) {
                        edge = (short)(edge + tempMap.get(x, y - 1));
                    }
                    if (y < tempMap.MAP_H - 1) {
                        edge = (short)(edge + tempMap.get(x, y + 1));
                    }
                    edge = (short)(tempMap.get(x, y) + edge / 4);
                    map.set(x, y, (short)(edge / 2));
                }
            }
        }

        /// <summary>Smooth the fire station map and copy it to the effect map.</summary>
        public void fireAnalysis()
        {
            smoothStationMap(fireStationMap);
            smoothStationMap(fireStationMap);
            smoothStationMap(fireStationMap);

            fireStationEffectMap.assign(fireStationMap);

            newMapFlags[MAP_TYPE_FIRE_RADIUS] = 1;
            newMapFlags[MAP_TYPE_DYNAMIC] = 1;
        }

        /// <summary>Compute populationDensityMap, comRateMap and the city center.</summary>
        public void populationDensityScan()
        {
            tempMap1.clear();
            int Xtot = 0;
            int Ytot = 0;
            int Ztot = 0;
            for (int x = 0; x < WORLD_W; x++) {
                for (int y = 0; y < WORLD_H; y++) {
                    ushort mapValue = map[x, y];
                    if ((mapValue & ZONEBIT) != 0) {
                        ushort mapTile = (ushort)(mapValue & LOMASK);
                        int pop = getPopulationDensity(new Position(x, y), mapTile) * 8;
                        pop = min(pop, 254);

                        tempMap1.worldSet(x, y, unchecked((byte)pop));
                        Xtot += x;
                        Ytot += y;
                        Ztot++;
                    }
                }
            }

            doSmooth1(); // tempMap1 -> tempMap2
            doSmooth2(); // tempMap2 -> tempMap1
            doSmooth1(); // tempMap1 -> tempMap2

            Debug.Assert(populationDensityMap.MAP_W == tempMap2.MAP_W);
            Debug.Assert(populationDensityMap.MAP_H == tempMap2.MAP_H);

            // Copy tempMap2 to populationDensityMap, multiplying by 2
            byte[] srcMap = tempMap2.getBase();
            byte[] destMap = populationDensityMap.getBase();
            for (int i = 0; i < tempMap2.MAP_W * tempMap2.MAP_H; i++) {
                destMap[i] = unchecked((byte)(srcMap[i] * 2));
            }

            computeComRateMap();

            // Compute new city center
            if (Ztot > 0) {
                cityCenterX = unchecked((short)(Xtot / Ztot));
                cityCenterY = unchecked((short)(Ytot / Ztot));
            } else {
                cityCenterX = WORLD_W / 2;
                cityCenterY = WORLD_H / 2;
            }

            newMapFlags[MAP_TYPE_POPULATION_DENSITY] = 1;
            newMapFlags[MAP_TYPE_RATE_OF_GROWTH] = 1;
            newMapFlags[MAP_TYPE_DYNAMIC] = 1;
        }

        /// <summary>Population of a zone center tile.</summary>
        public int getPopulationDensity(Position pos, ushort tile)
        {
            int pop;

            if (tile == FREEZ) {
                pop = doFreePop(pos);
                return pop;
            }

            if (tile < COMBASE) {
                pop = getResZonePop(tile);
                return pop;
            }

            if (tile < INDBASE) {
                pop = getComZonePop(tile) * 8;
                return pop;
            }

            if (tile < PORTBASE) {
                pop = getIndZonePop(tile) * 8;
                return pop;
            }

            return 0;
        }

        /// <summary>Pollution, terrain and land value scan.</summary>
        public void pollutionTerrainLandValueScan()
        {
            int ptot, LVtot;
            int x, y, z, dis;
            int pollutionLevel, loc, worldX, worldY, Mx, My, pnum, LVnum, pmax;

            // tempMap3 is a map of development density, smoothed into terrainMap.
            tempMap3.clear();

            LVtot = 0;
            LVnum = 0;

            for (x = 0; x < landValueMap.MAP_W; x++) {
                for (y = 0; y < landValueMap.MAP_H; y++) {
                    pollutionLevel = 0;
                    bool landValueFlag = false;
                    worldX = x * 2;
                    worldY = y * 2;

                    for (Mx = worldX; Mx <= worldX + 1; Mx++) {
                        for (My = worldY; My <= worldY + 1; My++) {
                            loc = (map[Mx, My] & LOMASK);
                            if (loc != 0) {
                                if (loc < RUBBLE) {
                                    // Increment terrain memory.
                                    byte value = tempMap3.get(x >> 1, y >> 1);
                                    tempMap3.set(x >> 1, y >> 1, unchecked((byte)(value + 15)));
                                    continue;
                                }
                                pollutionLevel += getPollutionValue(loc);
                                if (loc >= ROADBASE) {
                                    landValueFlag = true;
                                }
                            }
                        }
                    }

                    pollutionLevel = min(pollutionLevel, 255);
                    tempMap1.set(x, y, unchecked((byte)pollutionLevel));

                    if (landValueFlag) { /* LandValue Equation */
                        dis = 34 - getCityCenterDistance(worldX, worldY) / 2;
                        dis = dis << 2;
                        dis += terrainDensityMap.get(x >> 1, y >> 1);
                        dis -= pollutionDensityMap.get(x, y);
                        if (crimeRateMap.get(x, y) > 190) {
                            dis -= 20;
                        }
                        dis = clamp(dis, 1, 250);
                        landValueMap.set(x, y, unchecked((byte)dis));
                        LVtot += dis;
                        LVnum++;
                    } else {
                        landValueMap.set(x, y, 0);
                    }
                }
            }

            if (LVnum > 0) {
                landValueAverage = unchecked((short)(LVtot / LVnum));
            } else {
                landValueAverage = 0;
            }

            doSmooth1(); // tempMap1 -> tempMap2
            doSmooth2(); // tempMap2 -> tempMap1

            pmax = 0;
            pnum = 0;
            ptot = 0;

            for (x = 0; x < WORLD_W; x += pollutionDensityMap.MAP_BLOCKSIZE) {
                for (y = 0; y < WORLD_H; y += pollutionDensityMap.MAP_BLOCKSIZE) {
                    z = tempMap1.worldGet(x, y);
                    pollutionDensityMap.worldSet(x, y, unchecked((byte)z));

                    if (z != 0) { /*  get pollute average  */
                        pnum++;
                        ptot += z;
                        /* find max pol for monster  */
                        if (z > pmax || (z == pmax && (getRandom16() & 3) == 0)) {
                            pmax = z;
                            pollutionMaxX = (short)x;
                            pollutionMaxY = (short)y;
                        }
                    }
                }
            }
            if (pnum != 0) {
                pollutionAverage = unchecked((short)(ptot / pnum));
            } else {
                pollutionAverage = 0;
            }

            smoothTerrain();

            newMapFlags[MAP_TYPE_POLLUTION] = 1;
            newMapFlags[MAP_TYPE_LAND_VALUE] = 1;
            newMapFlags[MAP_TYPE_DYNAMIC] = 1;
        }

        /// <summary>Pollution generated by a tile.</summary>
        public int getPollutionValue(int loc)
        {
            if (loc < POWERBASE) {

                if (loc >= HTRFBASE) {
                    return /* 25 */ 75;     /* heavy traf  */
                }

                if (loc >= LTRFBASE) {
                    return /* 10 */ 50;     /* light traf  */
                }

                if (loc < ROADBASE) {

                    if (loc > FIREBASE) {
                        return /* 60 */ 90;
                    }

                    if (loc >= RADTILE) {
                        return /* -40 */ 255; /* radioactivity  */
                    }

                }
                return 0;
            }

            if (loc <= LASTIND) {
                return 0;
            }

            if (loc < PORTBASE) {
                return 50;        /* Ind  */
            }

            if (loc <= LASTPOWERPLANT) {
                return /* 60 */ 100;      /* prt, aprt, cpp */
            }

            return 0;
        }

        /// <summary>Manhattan distance to the city center, capped at 64.</summary>
        public int getCityCenterDistance(int x, int y)
        {
            int xDis, yDis;

            if (x > cityCenterX) {
                xDis = x - cityCenterX;
            } else {
                xDis = cityCenterX - x;
            }

            if (y > cityCenterY) {
                yDis = y - cityCenterY;
            } else {
                yDis = cityCenterY - y;
            }

            return min(xDis + yDis, 64);
        }

        /// <summary>Compute the crime rate map.</summary>
        public void crimeScan()
        {
            smoothStationMap(policeStationMap);
            smoothStationMap(policeStationMap);
            smoothStationMap(policeStationMap);

            int totz = 0;
            int numz = 0;
            int cmax = 0;

            for (int x = 0; x < WORLD_W; x += crimeRateMap.MAP_BLOCKSIZE) {
                for (int y = 0; y < WORLD_H; y += crimeRateMap.MAP_BLOCKSIZE) {
                    int z = landValueMap.worldGet(x, y);
                    if (z > 0) {
                        ++numz;
                        z = 128 - z;
                        z += populationDensityMap.worldGet(x, y);
                        z = min(z, 300);
                        z -= policeStationMap.worldGet(x, y);
                        z = clamp(z, 0, 250);
                        crimeRateMap.worldSet(x, y, unchecked((byte)z));
                        totz += z;

                        // Update new crime hot-spot
                        if (z > cmax || (z == cmax && (getRandom16() & 3) == 0)) {
                            cmax = z;
                            crimeMaxX = (short)x;
                            crimeMaxY = (short)y;
                        }

                    } else {
                        crimeRateMap.worldSet(x, y, 0);
                    }
                }
            }

            if (numz > 0) {
                crimeAverage = unchecked((short)(totz / numz));
            } else {
                crimeAverage = 0;
            }

            policeStationEffectMap.assign(policeStationMap);

            newMapFlags[MAP_TYPE_CRIME] = 1;
            newMapFlags[MAP_TYPE_POLICE_RADIUS] = 1;
            newMapFlags[MAP_TYPE_DYNAMIC] = 1;
        }

        /// <summary>Smooth tempMap3 into terrainDensityMap.</summary>
        public void smoothTerrain()
        {
            if ((donDither & 1) != 0) {
                int x, y = 0, dir = 1;
                uint z = 0;

                for (x = 0; x < terrainDensityMap.MAP_W; x++) {
                    for (; y != terrainDensityMap.MAP_H && y != -1; y += dir) {
                        z = unchecked(z + (uint)(
                            tempMap3.get((x == 0) ? x : (x - 1), y) +
                            tempMap3.get((x == (terrainDensityMap.MAP_W - 1)) ? x : (x + 1), y) +
                            tempMap3.get(x, (y == 0) ? (0) : (y - 1)) +
                            tempMap3.get(x, (y == (terrainDensityMap.MAP_H - 1)) ? y : (y + 1)) +
                            (tempMap3.get(x, y) << 2)));
                        byte val = unchecked((byte)(z / 8));
                        terrainDensityMap.set(x, y, val);
                        z &= 0x7;
                    }
                    dir = -dir;
                    y += dir;
                }
            } else {
                short x, y;

                for (x = 0; x < terrainDensityMap.MAP_W; x++) {
                    for (y = 0; y < terrainDensityMap.MAP_H; y++) {
                        uint z = 0;
                        if (x > 0) {
                            z += tempMap3.get(x - 1, y);
                        }
                        if (x < (terrainDensityMap.MAP_W - 1)) {
                            z += tempMap3.get(x + 1, y);
                        }
                        if (y > 0) {
                            z += tempMap3.get(x, y - 1);
                        }
                        if (y < (terrainDensityMap.MAP_H - 1)) {
                            z += tempMap3.get(x, y + 1);
                        }
                        // ORIGINAL BUG: the (Byte) cast applies before the "/ 2", so the sum can wrap at 256.
                        byte val = unchecked((byte)(((byte)(z / 4 + tempMap3.get(x, y))) / 2));
                        terrainDensityMap.set(x, y, val);
                    }
                }
            }
        }

        /// <summary>Smooth srcMap into destMap (C++ file-static smoothDitherMap).</summary>
        private static void smoothDitherMap(MapByte2 srcMap, MapByte2 destMap, bool ditherFlag)
        {
            if (ditherFlag) {
                int x, y = 0, z = 0, dir = 1;

                for (x = 0; x < srcMap.MAP_W; x++) {
                    for (; y != srcMap.MAP_H && y != -1; y += dir) {
                        z +=
                            srcMap.get((x == 0) ? x : (x - 1), y) +
                            srcMap.get((x == srcMap.MAP_W - 1) ? x : (x + 1), y) +
                            srcMap.get(x, (y == 0) ? (0) : (y - 1)) +
                            srcMap.get(x, (y == (srcMap.MAP_H - 1)) ? y : (y + 1)) +
                            srcMap.get(x, y);
                        byte val = unchecked((byte)(z / 4));
                        destMap.set(x, y, val);
                        z &= 3;
                    }
                    dir = -dir;
                    y += dir;
                }
            } else {
                short x, y, z;

                for (x = 0; x < srcMap.MAP_W; x++) {
                    for (y = 0; y < srcMap.MAP_H; y++) {
                        z = 0;
                        if (x > 0) {
                            z = (short)(z + srcMap.get(x - 1, y));
                        }
                        if (x < srcMap.MAP_W - 1) {
                            z = (short)(z + srcMap.get(x + 1, y));
                        }
                        if (y > 0) {
                            z = (short)(z + srcMap.get(x, y - 1));
                        }
                        if (y < (srcMap.MAP_H - 1)) {
                            z = (short)(z + srcMap.get(x, y + 1));
                        }
                        z = (short)((z + srcMap.get(x, y)) >> 2);
                        if (z > 255) {
                            z = 255;
                        }
                        destMap.set(x, y, unchecked((byte)z));
                    }
                }
            }
        }

        /// <summary>Smooth tempMap1 to tempMap2.</summary>
        public void doSmooth1()
        {
            smoothDitherMap(tempMap1, tempMap2, (donDither & 2) != 0);
        }

        /// <summary>Smooth tempMap2 to tempMap1.</summary>
        public void doSmooth2()
        {
            smoothDitherMap(tempMap2, tempMap1, (donDither & 4) != 0);
        }

        /// <summary>Compute the commercial rate map (distance to city center).</summary>
        public void computeComRateMap()
        {
            short x, y, z;

            for (x = 0; x < comRateMap.MAP_W; x++) {
                for (y = 0; y < comRateMap.MAP_H; y++) {
                    z = (short)(getCityCenterDistance(x * 8, y * 8) / 2); // 0..32
                    z = (short)(z * 4);  // 0..128
                    z = (short)(64 - z); // 64..-64
                    comRateMap.set(x, y, z);
                }
            }
        }
    }
}
