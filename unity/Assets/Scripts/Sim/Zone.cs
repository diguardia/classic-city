// Translated from zone.cpp (Micropolis, GPL-3).
// Zone processing: residential, commercial and industrial growth/decline, hospitals and churches.

using System.Diagnostics;
using static ClassicCity.Sim.ZoneType;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Handle zone.</summary>
        public void doZone(Position pos)
        {
            // Set Power Bit in Map from powerGridMap
            bool zonePowerFlag = setZonePower(pos);

            if (zonePowerFlag) {
                poweredZoneCount++;
            } else {
                unpoweredZoneCount++;
            }

            ushort tile = (ushort)(map[pos.posX, pos.posY] & LOMASK);

            // Do special zones.
            if ((tile > PORTBASE) &&
                (tile < CHURCH1BASE)) {
                doSpecialZone(pos, zonePowerFlag);
                return;
            }

            // Do residential zones.
            if (tile < HOSPITAL) {
                doResidential(pos, zonePowerFlag);
                return;
            }

            // Do hospitals and churches.
            if ((tile < COMBASE) ||
                ((tile >= CHURCH1BASE) &&
                 (tile <= CHURCH7LAST))) {
                doHospitalChurch(pos);
                return;
            }

            // Do commercial zones.
            if (tile < INDBASE) {
                doCommercial(pos, zonePowerFlag);
                return;
            }

            // Do industrial zones.
            if (tile < CHURCH1BASE) {
                doIndustrial(pos, zonePowerFlag);
                return;
            }

            // C++: printf("UNEXPECTED ZONE: %d !!!\n", tile); (dropped)
        }

        /// <summary>Handle repairing or removing of hospitals and churches.</summary>
        public void doHospitalChurch(Position pos)
        {
            ushort tile = (ushort)(map[pos.posX, pos.posY] & LOMASK);

            if (tile == HOSPITAL) {

                hospitalPop++;

                if ((cityTime & 15) == 0) {
                    repairZone(pos, HOSPITAL, 3);
                }

                if (needHospital == -1) { // Too many hospitals!
                    if (getRandom(20) == 0) {
                        zonePlop(pos, RESBASE); // Remove hospital.
                    }
                }

            } else if ((tile == CHURCH0) ||
                       (tile == CHURCH1) ||
                       (tile == CHURCH2) ||
                       (tile == CHURCH3) ||
                       (tile == CHURCH4) ||
                       (tile == CHURCH5) ||
                       (tile == CHURCH6) ||
                       (tile == CHURCH7)) {

                churchPop++;

                bool doSimulate = true;

                if ((cityTime & 15) == 0) {
                    repairZone(pos, tile, 3);
                }

                if (needChurch == -1) { // Too many churches!
                    if (getRandom(20) == 0) {
                        zonePlop(pos, RESBASE); // Remove church.
                        doSimulate = false;
                    }
                }

                if (doSimulate) {
                    int churchNumber = 0;

                    // Note: uses the tile read before repairZone/zonePlop, like the C++.
                    switch (tile) {
                        case CHURCH0:
                            churchNumber = 0;
                            break;
                        case CHURCH1:
                            churchNumber = 1;
                            break;
                        case CHURCH2:
                            churchNumber = 2;
                            break;
                        case CHURCH3:
                            churchNumber = 3;
                            break;
                        case CHURCH4:
                            churchNumber = 4;
                            break;
                        case CHURCH5:
                            churchNumber = 5;
                            break;
                        case CHURCH6:
                            churchNumber = 6;
                            break;
                        case CHURCH7:
                            churchNumber = 7;
                            break;
                        default:
                            Debug.Assert(false); // Unexpected church tile
                            break;
                    }

                    callback.simulateChurch(pos.posX, pos.posY, churchNumber);
                }

            }

        }

        private const int ASCBIT = ANIMBIT | CONDBIT | BURNBIT;
        private const int REGBIT = CONDBIT | BURNBIT;

        // setSmoke tables (C++ static locals, never modified).
        private static readonly bool[] setSmoke_aniThis = { true, false, true, true, false, false, true, true };
        private static readonly short[] setSmoke_dx1 = { -1, 0, 1, 0, 0, 0, 0, 1 };
        private static readonly short[] setSmoke_dy1 = { -1, 0, -1, -1, 0, 0, -1, -1 };
        private static readonly short[] setSmoke_aniTabA = { 0, 0, 32, 40, 0, 0, 48, 56 };
        private static readonly short[] setSmoke_aniTabB = { 0, 0, 36, 44, 0, 0, 52, 60 };
        private static readonly short[] setSmoke_aniTabC = { IND1, 0, IND2, IND4, 0, 0, IND6, IND8 };
        private static readonly short[] setSmoke_aniTabD = { IND1, 0, IND3, IND5, 0, 0, IND7, IND9 };

        /// <summary>Animate (or stop) the smoke stacks of an industrial zone.</summary>
        public void setSmoke(Position pos, bool zonePower)
        {
            ushort tile = (ushort)(map[pos.posX, pos.posY] & LOMASK);

            if (tile < IZB) {
                return;
            }

            int z = (tile - IZB) >> 3; // @todo Why div 8? Industry is 9 tiles long!!
            z = z & 7;

            if (setSmoke_aniThis[z]) {
                int xx = pos.posX + setSmoke_dx1[z];
                int yy = pos.posY + setSmoke_dy1[z];

                if (testBounds(xx, yy)) {

                    if (zonePower) {

                        // C++ assigns the same map position twice.
                        if ((map[xx, yy] & LOMASK) == setSmoke_aniTabC[z]) {
                            map[xx, yy] = (ushort)(ASCBIT | (SMOKEBASE + setSmoke_aniTabA[z]));
                            map[xx, yy] = (ushort)(ASCBIT | (SMOKEBASE + setSmoke_aniTabB[z]));
                        }

                    } else {

                        // C++ assigns the same map position twice.
                        if ((map[xx, yy] & LOMASK) > setSmoke_aniTabC[z]) {
                            map[xx, yy] = (ushort)(REGBIT | setSmoke_aniTabC[z]);
                            map[xx, yy] = (ushort)(REGBIT | setSmoke_aniTabD[z]);
                        }

                    }

                }

            }

        }

        /// <summary>If needed, add a new hospital or a new church.</summary>
        public void makeHospital(Position pos)
        {
            if (needHospital > 0) {
                zonePlop(pos, HOSPITAL - 4);
                needHospital = 0;
                return;
            }

            if (needChurch > 0) {
                int churchType = getRandom(7); // 0 to 7 inclusive
                int tile;
                if (churchType == 0) {
                    tile = CHURCH0;
                } else {
                    tile = CHURCH1 + ((churchType - 1) * 9);
                }

                zonePlop(pos, tile - 4);
                needChurch = 0;
                return;
            }
        }

        /// <summary>Land value at pos minus pollution, as 0 (low) .. 3 (high).</summary>
        public short getLandPollutionValue(Position pos)
        {
            short landVal;

            landVal = landValueMap.worldGet(pos.posX, pos.posY);
            landVal = (short)(landVal - pollutionDensityMap.worldGet(pos.posX, pos.posY));

            if (landVal < 30) {
                return 0;
            }

            if (landVal < 80) {
                return 1;
            }

            if (landVal < 150) {
                return 2;
            }

            return 3;
        }

        /// <summary>Update the rate of growth at pos by amount.</summary>
        public void incRateOfGrowth(Position pos, int amount)
        {
            int value = rateOfGrowthMap.worldGet(pos.posX, pos.posY);

            value = clamp(value + amount * 4, -200, 200);
            rateOfGrowthMap.worldSet(pos.posX, pos.posY, (short)value);
        }

        private static readonly short[] zonePlop_Zx = { -1, 0, 1, -1, 0, 1, -1, 0, 1 };
        private static readonly short[] zonePlop_Zy = { -1, -1, -1, 0, 0, 0, 1, 1, 1 };

        /// <summary>Put down a 3x3 zone around the center tile at pos; base is the top-left tile.</summary>
        // ORIGINAL BUG (documented in C++): allows partial on-map construction.
        public bool zonePlop(Position pos, int @base)
        {
            short z, x;

            for (z = 0; z < 9; z++) {             /* check for fire  */
                int xx = pos.posX + zonePlop_Zx[z];
                int yy = pos.posY + zonePlop_Zy[z];

                if (testBounds(xx, yy)) {
                    x = (short)(map[xx, yy] & LOMASK);

                    if ((x >= FLOOD) && (x < ROADBASE)) {
                        return false;
                    }

                }

            }

            for (z = 0; z < 9; z++) {
                int xx = pos.posX + zonePlop_Zx[z];
                int yy = pos.posY + zonePlop_Zy[z];

                if (testBounds(xx, yy)) {
                    map[xx, yy] = unchecked((ushort)(@base + BNCNBIT));
                }

                @base++;
            }

            setZonePower(pos);
            map[pos.posX, pos.posY] |= (ushort)(ZONEBIT + BULLBIT);

            return true;
        }

        /// <summary>Count the number of single tile houses in a residential zone.</summary>
        public short doFreePop(Position pos)
        {
            short count = 0;

            for (short x = (short)(pos.posX - 1); x <= pos.posX + 1; x++) {
                for (short y = (short)(pos.posY - 1); y <= pos.posY + 1; y++) {
                    if (x >= 0 && x < WORLD_W && y >= 0 && y < WORLD_H) {
                        ushort tile = (ushort)(map[x, y] & LOMASK);
                        if (tile >= LHTHR && tile <= HHTHR) {
                            count++;
                        }
                    }
                }
            }

            return count;
        }

        /// <summary>Copy the powerGridMap value at pos to the map PWRBIT. Returns whether the tile has power.</summary>
        public bool setZonePower(Position pos)
        {
            ushort mapValue = map[pos.posX, pos.posY];
            ushort tile = (ushort)(mapValue & LOMASK);

            if (tile == NUCLEAR || tile == POWERPLANT) {
                map[pos.posX, pos.posY] = (ushort)(mapValue | PWRBIT);
                return true;
            }

            if (powerGridMap.worldGet(pos.posX, pos.posY) != 0) {
                map[pos.posX, pos.posY] = (ushort)(mapValue | PWRBIT);
                return true;
            } else {
                map[pos.posX, pos.posY] = (ushort)(mapValue & (~PWRBIT));
                return false;
            }
        }

        private static readonly short[] buildHouse_ZeX = { 0, -1, 0, 1, -1, 1, -1, 0, 1 };
        private static readonly short[] buildHouse_ZeY = { 0, -1, -1, -1, 0, 0, 1, 1, 1 };

        /// <summary>Try to build a house at the zone at pos.</summary>
        public void buildHouse(Position pos, int value)
        {
            short z, score, hscore, BestLoc;

            BestLoc = 0;
            hscore = 0;

            for (z = 1; z < 9; z++) {
                int xx = pos.posX + buildHouse_ZeX[z];
                int yy = pos.posY + buildHouse_ZeY[z];

                if (testBounds(xx, yy)) {

                    score = evalLot(xx, yy);

                    // @bug score is never 0 !!
                    if (score != 0) {

                        if (score > hscore) {
                            hscore = score;
                            BestLoc = z;
                        }

                        if (score == hscore && (getRandom16() & 7) == 0) {
                            BestLoc = z;
                        }

                    }

                }

            }

            if (BestLoc != 0) {
                int xx = pos.posX + buildHouse_ZeX[BestLoc];
                int yy = pos.posY + buildHouse_ZeY[BestLoc];

                if (testBounds(xx, yy)) {
                    map[xx, yy] = unchecked((ushort)(HOUSE + BLBNCNBIT + getRandom(2) + value * 3));
                }

            }
        }

        private static readonly short[] evalLot_DX = { 0, 1, 0, -1 };
        private static readonly short[] evalLot_DY = { -1, 0, 1, 0 };

        /// <summary>Evaluate suitability of the position for placing a new house.</summary>
        public short evalLot(int x, int y)
        {
            short z, score;

            /* test for clear lot */
            z = (short)(map[x, y] & LOMASK);

            if (z != 0 && (z < RESBASE || z > RESBASE + 8)) {
                return -1;
            }

            score = 1;

            for (z = 0; z < 4; z++) {
                int xx = x + evalLot_DX[z];
                int yy = y + evalLot_DY[z];

                if (testBounds(xx, yy) &&
                    map[xx, yy] != DIRT && (map[xx, yy] & LOMASK) <= LASTROAD) {
                    score++;          /* look for road */
                }

            }

            return score;
        }

        /// <summary>Handle residential zone.</summary>
        public void doResidential(Position pos, bool zonePower)
        {
            short tpop, zscore, locvalve, value, TrfGood;

            resZonePop++;

            ushort tile = (ushort)(map[pos.posX, pos.posY] & LOMASK);

            if (tile == FREEZ) {
                tpop = doFreePop(pos);
            } else {
                tpop = getResZonePop(tile);
            }

            resPop = (short)(resPop + tpop);

            if (tpop > getRandom(35)) {
                /* Try driving from residential to commercial */
                TrfGood = makeTraffic(pos, ZT_COMMERCIAL);
            } else {
                TrfGood = 1;
            }

            if (TrfGood == -1) {
                value = getLandPollutionValue(pos);
                doResOut(pos, tpop, value);
                return;
            }

            if (tile == FREEZ || (getRandom16() & 7) == 0) {

                locvalve = evalRes(pos, TrfGood);
                zscore = (short)(resValve + locvalve);

                if (!zonePower) {
                    zscore = -500;
                }

                if (zscore > -350 &&
                    ((short)(zscore - 26380) > ((short)getRandom16Signed()))) {

                    if (tpop == 0 && (getRandom16() & 3) == 0) {
                        makeHospital(pos);
                        return;
                    }

                    value = getLandPollutionValue(pos);
                    doResIn(pos, tpop, value);
                    return;
                }

                if (zscore < 350 &&
                    (((short)(zscore + 26380)) < ((short)getRandom16Signed()))) {
                    value = getLandPollutionValue(pos);
                    doResOut(pos, tpop, value);
                }
            }
        }

        /// <summary>Perform residential immigration into the current residential tile.</summary>
        public void doResIn(Position pos, int pop, int value)
        {
            short pollution = pollutionDensityMap.worldGet(pos.posX, pos.posY);

            if (pollution > 128) {
                return;
            }

            ushort tile = (ushort)(map[pos.posX, pos.posY] & LOMASK);

            if (tile == FREEZ) {

                if (pop < 8) {
                    buildHouse(pos, value);
                    incRateOfGrowth(pos, 1);
                    return;
                }

                if (populationDensityMap.worldGet(pos.posX, pos.posY) > 64) {
                    resPlop(pos, 0, value);
                    incRateOfGrowth(pos, 8);
                    return;
                }

                return;
            }

            if (pop < 40) {
                resPlop(pos, (pop / 8) - 1, value);
                incRateOfGrowth(pos, 8);
            }

        }

        private static readonly short[] doResOut_Brdr = { 0, 3, 6, 1, 4, 7, 2, 5, 8 };

        /// <summary>Perform residential emigration from the current residential tile.</summary>
        public void doResOut(Position pos, int pop, int value)
        {
            short x, y, loc, z;

            if (pop == 0) {
                return;
            }

            if (pop > 16) {
                resPlop(pos, (pop - 24) / 8, value);
                incRateOfGrowth(pos, -8);
                return;
            }

            if (pop == 16) {
                incRateOfGrowth(pos, -8);
                map[pos.posX, pos.posY] = (ushort)(FREEZ | BLBNCNBIT | ZONEBIT);
                for (x = (short)(pos.posX - 1); x <= pos.posX + 1; x++) {
                    for (y = (short)(pos.posY - 1); y <= pos.posY + 1; y++) {
                        if (testBounds(x, y)) {
                            if ((map[x, y] & LOMASK) != FREEZ) {
                                map[x, y] = unchecked((ushort)(LHTHR + value + getRandom(2) + BLBNCNBIT));
                            }
                        }
                    }
                }
            }

            if (pop < 16) {
                incRateOfGrowth(pos, -1);
                z = 0;
                for (x = (short)(pos.posX - 1); x <= pos.posX + 1; x++) {
                    for (y = (short)(pos.posY - 1); y <= pos.posY + 1; y++) {
                        if (testBounds(x, y)) {
                            loc = (short)(map[x, y] & LOMASK);
                            if ((loc >= LHTHR) && (loc <= HHTHR)) {
                                map[x, y] = (ushort)(doResOut_Brdr[z] + BLBNCNBIT + FREEZ - 4);
                                return;
                            }
                        }
                        z++;
                    }
                }
            }
        }

        /// <summary>Population of a residential zone center tile (16, 24, 32, 40).</summary>
        public short getResZonePop(ushort mapTile)
        {
            short CzDen = (short)(((mapTile - RZB) / 9) % 4);

            return (short)(CzDen * 8 + 16);
        }

        /// <summary>Put down a residential zone.</summary>
        public void resPlop(Position pos, int Den, int Value)
        {
            short @base;

            @base = (short)(((Value * 4 + Den) * 9) + RZB - 4);
            zonePlop(pos, @base);
        }

        /// <summary>Evaluate residential zone.</summary>
        public short evalRes(Position pos, int traf)
        {
            short value;

            if (traf < 0) {
                return -3000;
            }

            value = landValueMap.worldGet(pos.posX, pos.posY);
            value = (short)(value - pollutionDensityMap.worldGet(pos.posX, pos.posY));

            if (value < 0) {
                value = 0;          /* Cap at 0 */
            } else {
                value = (short)min(value * 32, 6000); /* Cap at 6000 */
            }

            value = (short)(value - 3000);

            return value;
        }

        /// <summary>Handle commercial zone.</summary>
        public void doCommercial(Position pos, bool zonePower)
        {
            short tpop, TrfGood;
            short zscore, locvalve, value;

            ushort tile = (ushort)(map[pos.posX, pos.posY] & LOMASK);

            comZonePop++;
            tpop = getComZonePop(tile);
            comPop = (short)(comPop + tpop);

            if (tpop > getRandom(5)) {
                /* Try driving from commercial to industrial */
                TrfGood = makeTraffic(pos, ZT_INDUSTRIAL);
            } else {
                TrfGood = 1;
            }

            if (TrfGood == -1) {
                value = getLandPollutionValue(pos);
                doComOut(pos, tpop, value);
                return;
            }

            if ((getRandom16() & 7) == 0) {

                locvalve = evalCom(pos, TrfGood);
                zscore = (short)(comValve + locvalve);

                if (!zonePower) {
                    zscore = -500;
                }

                if (TrfGood != 0 &&
                    (zscore > -350) &&
                    (((short)(zscore - 26380)) > ((short)getRandom16Signed()))) {
                    value = getLandPollutionValue(pos);
                    doComIn(pos, tpop, value);
                    return;
                }

                if ((zscore < 350) &&
                    (((short)(zscore + 26380)) < ((short)getRandom16Signed()))) {
                    value = getLandPollutionValue(pos);
                    doComOut(pos, tpop, value);
                }

            }

        }

        /// <summary>Handle immigration of commercial zone.</summary>
        public void doComIn(Position pos, int pop, int value)
        {
            short z;

            z = landValueMap.worldGet(pos.posX, pos.posY);
            z = (short)(z >> 5);

            if (pop > z) {
                return;
            }

            if (pop < 5) {
                comPlop(pos, pop, value);
                incRateOfGrowth(pos, 8);
            }
        }

        /// <summary>Handle emigration of commercial zone.</summary>
        public void doComOut(Position pos, int pop, int value)
        {
            if (pop > 1) {
                comPlop(pos, pop - 2, value);
                incRateOfGrowth(pos, -8);
                return;
            }

            if (pop == 1) {
                zonePlop(pos, COMBASE);
                incRateOfGrowth(pos, -8);
            }
        }

        /// <summary>Get commercial zone population number.</summary>
        public short getComZonePop(ushort tile)
        {
            if (tile == COMCLR) {
                return 0;
            }

            short CzDen = (short)(((tile - CZB) / 9) % 5 + 1);
            return CzDen;
        }

        /// <summary>Build a commercial zone.</summary>
        public void comPlop(Position pos, int Den, int Value)
        {
            short @base;

            @base = (short)(((Value * 5) + Den) * 9 + CZB - 4);
            zonePlop(pos, @base);
        }

        /// <summary>Compute evaluation of a commercial zone.</summary>
        public short evalCom(Position pos, int traf)
        {
            short Value;

            if (traf < 0) {
                return -3000;
            }

            Value = comRateMap.worldGet(pos.posX, pos.posY);

            return Value;
        }

        /// <summary>Handle industrial zone.</summary>
        public void doIndustrial(Position pos, bool zonePower)
        {
            short tpop, zscore, TrfGood;

            ushort tile = (ushort)(map[pos.posX, pos.posY] & LOMASK);

            indZonePop++;
            setSmoke(pos, zonePower);
            tpop = getIndZonePop(tile);
            indPop = (short)(indPop + tpop);

            if (tpop > getRandom(5)) {
                /* Try driving from industrial to residential */
                TrfGood = makeTraffic(pos, ZT_RESIDENTIAL);
            } else {
                TrfGood = 1;
            }

            if (TrfGood == -1) {
                doIndOut(pos, tpop, getRandom16() & 1);
                return;
            }

            if ((getRandom16() & 7) == 0) {
                zscore = (short)(indValve + evalInd(TrfGood));

                if (!zonePower) {
                    zscore = -500;
                }

                if (zscore > -350 &&
                    (((short)(zscore - 26380)) > ((short)getRandom16Signed()))) {
                    doIndIn(pos, tpop, getRandom16() & 1);
                    return;
                }

                if (zscore < 350 &&
                    (((short)(zscore + 26380)) < ((short)getRandom16Signed()))) {
                    doIndOut(pos, tpop, getRandom16() & 1);
                }
            }
        }

        /// <summary>Handle immigration of industrial zone.</summary>
        public void doIndIn(Position pos, int pop, int value)
        {
            if (pop < 4) {
                indPlop(pos, pop, value);
                incRateOfGrowth(pos, 8);
            }
        }

        /// <summary>Handle industrial zone emigration.</summary>
        public void doIndOut(Position pos, int pop, int value)
        {
            if (pop > 1) {
                indPlop(pos, pop - 2, value);
                incRateOfGrowth(pos, -8);
                return;
            }

            if (pop == 1) {
                zonePlop(pos, INDBASE); // empty industrial zone
                incRateOfGrowth(pos, -8);
            }
        }

        /// <summary>Get the population value for the given industrial tile.</summary>
        public short getIndZonePop(ushort tile)
        {
            if (tile == INDCLR) {
                return 0;
            }

            short CzDen = (short)((((tile - IZB) / 9) % 4) + 1);
            return CzDen;
        }

        /// <summary>Place an industrial zone around center tile pos.</summary>
        public void indPlop(Position pos, int den, int value)
        {
            short @base = (short)(((value * 4) + den) * 9 + IND1);
            zonePlop(pos, @base);
        }

        /// <summary>Compute evaluation of an industrial zone.</summary>
        public short evalInd(int traf)
        {
            if (traf < 0) {
                return -1000;
            }

            return 0;
        }
    }
}
