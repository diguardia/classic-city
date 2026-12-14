// Translated from simulate.cpp (Micropolis, GPL-3).
// Main simulation loop: the 16-phase simulate() cycle, valves, census, taxes, map scan and per-tile handlers.

using System.Diagnostics;
using static ClassicCity.Sim.Scenario;
using static ClassicCity.Sim.CityClass;
using static ClassicCity.Sim.GameLevel;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>How often to perform the short term census.</summary>
        private const int CENSUS_FREQUENCY_10 = 4;

        /// <summary>How often to perform the long term census.</summary>
        private const int CENSUS_FREQUENCY_120 = CENSUS_FREQUENCY_10 * 12;

        /// <summary>How often to collect taxes.</summary>
        private const int TAX_FREQUENCY = 48;

        /// <summary>Advance the simulation one frame, depending on simSpeed.</summary>
        public void simFrame()
        {
            if (simSpeed == 0) {
                return;
            }

            if (++speedCycle > 1023) {
                speedCycle = 0;
            }

            if (simSpeed == 1 && (speedCycle % 5) != 0) {
                return;
            }

            if (simSpeed == 2 && (speedCycle % 3) != 0) {
                return;
            }

            simulate();
        }

        // simulate() tables (C++ static const locals).
        private static readonly short[] simulate_speedPowerScan = { 2, 4, 5 };
        private static readonly short[] simulate_SpeedPollutionTerrainLandValueScan = { 2, 7, 17 };
        private static readonly short[] simulate_speedCrimeScan = { 1, 8, 18 };
        private static readonly short[] simulate_speedPopulationDensityScan = { 1, 9, 19 };
        private static readonly short[] simulate_speedFireAnalysis = { 1, 10, 20 };

        /// <summary>Run one of the 16 simulation phases (phaseCycle).</summary>
        public void simulate()
        {
            short speedIndex = clamp((short)(simSpeed - 1), (short)0, (short)2);

            // The simulator has 16 different phases, which we cycle through
            // according to phaseCycle, which is incremented and wrapped at
            // the end of this switch.

            if (initSimLoad != 0) {
                phaseCycle = 0;
            } else {
                phaseCycle = (short)(phaseCycle & 15);
            }

            switch (phaseCycle) {

                case 0:

                    if (++simCycle > 1023) {
                        simCycle = 0; // This is cosmic!
                    }

                    if (doInitialEval) {
                        doInitialEval = false;
                        cityEvaluation();
                    }

                    cityTime++;
                    cityTaxAverage = (short)(cityTaxAverage + cityTax);

                    if ((simCycle & 1) == 0) {
                        setValves();
                    }

                    clearCensus();

                    break;

                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                case 7:
                case 8:

                    // Scan 1/8 of the map for each of the 8 phases 1..8:
                    mapScan((phaseCycle - 1) * WORLD_W / 8, phaseCycle * WORLD_W / 8);

                    break;

                case 9:
                    if (cityTime % CENSUS_FREQUENCY_10 == 0) {
                        take10Census();
                    }

                    if (cityTime % CENSUS_FREQUENCY_120 == 0) {
                        take120Census();
                    }

                    if (cityTime % TAX_FREQUENCY == 0) {
                        collectTax();
                        cityEvaluation();
                    }

                    break;

                case 10:

                    if ((simCycle % 5) == 0) {
                        decRateOfGrowthMap();
                    }

                    decTrafficMap();

                    newMapFlags[MAP_TYPE_TRAFFIC_DENSITY] = 1;
                    newMapFlags[MAP_TYPE_ROAD] = 1;
                    newMapFlags[MAP_TYPE_ALL] = 1;
                    newMapFlags[MAP_TYPE_RES] = 1;
                    newMapFlags[MAP_TYPE_COM] = 1;
                    newMapFlags[MAP_TYPE_IND] = 1;
                    newMapFlags[MAP_TYPE_DYNAMIC] = 1;

                    sendMessages();

                    break;

                case 11:

                    if ((simCycle % simulate_speedPowerScan[speedIndex]) == 0) {
                        doPowerScan();
                        newMapFlags[MAP_TYPE_POWER] = 1;
                        newPower = true; /* post-release change */
                    }

                    break;

                case 12:

                    if ((simCycle % simulate_SpeedPollutionTerrainLandValueScan[speedIndex]) == 0) {
                        pollutionTerrainLandValueScan();
                    }

                    break;

                case 13:

                    if ((simCycle % simulate_speedCrimeScan[speedIndex]) == 0) {
                        crimeScan();
                    }

                    break;

                case 14:

                    if ((simCycle % simulate_speedPopulationDensityScan[speedIndex]) == 0) {
                        populationDensityScan();
                    }

                    break;

                case 15:

                    if ((simCycle % simulate_speedFireAnalysis[speedIndex]) == 0) {
                        fireAnalysis();
                    }

                    doDisasters();

                    break;

            }

            // Go on the the next phase.
            phaseCycle = (short)((phaseCycle + 1) & 15);
        }

        /// <summary>Initialize simulation.</summary>
        public void doSimInit()
        {
            phaseCycle = 0;
            simCycle = 0;

            if (initSimLoad == 2) {
                /* if new city */
                initSimMemory();
            }

            if (initSimLoad == 1) {
                /* if city just loaded */
                simLoadInit();
            }

            setValves();
            clearCensus();
            mapScan(0, WORLD_W);
            doPowerScan();
            newPower = true;         /* post rel */
            pollutionTerrainLandValueScan();
            crimeScan();
            populationDensityScan();
            fireAnalysis();
            newMap = 1;
            censusChanged = true;
            totalPop = 1;
            doInitialEval = true;
        }

        /// <summary>Copy bits from powerGridMap to the PWRBIT in the map for all zones in the world.</summary>
        public void doNilPower()
        {
            short x, y;

            for (x = 0; x < WORLD_W; x++) {
                for (y = 0; y < WORLD_H; y++) {
                    ushort z = map[x, y];
                    if ((z & ZONEBIT) != 0) {
                        setZonePower(new Position(x, y));
                    }
                }
            }
        }

        /// <summary>Decrease traffic memory.</summary>
        public void decTrafficMap()
        {
            /* tends to empty trafficDensityMap */
            short x, y, z;

            for (x = 0; x < WORLD_W; x = (short)(x + trafficDensityMap.MAP_BLOCKSIZE)) {
                for (y = 0; y < WORLD_H; y = (short)(y + trafficDensityMap.MAP_BLOCKSIZE)) {
                    z = trafficDensityMap.worldGet(x, y);
                    if (z == 0) {
                        continue;
                    }

                    if (z <= 24) {
                        trafficDensityMap.worldSet(x, y, 0);
                        continue;
                    }

                    if (z > 200) {
                        trafficDensityMap.worldSet(x, y, unchecked((byte)(z - 34)));
                    } else {
                        trafficDensityMap.worldSet(x, y, unchecked((byte)(z - 24)));
                    }
                }
            }
        }

        /// <summary>Decrease rate of growth.</summary>
        public void decRateOfGrowthMap()
        {
            /* tends to empty rateOfGrowthMap */
            short x, y, z;

            for (x = 0; x < rateOfGrowthMap.MAP_W; x++) {
                for (y = 0; y < rateOfGrowthMap.MAP_H; y++) {
                    z = rateOfGrowthMap.get(x, y);
                    if (z == 0) {
                        continue;
                    }

                    if (z > 0) {
                        z--;
                        z = clamp(z, (short)-200, (short)200);
                        rateOfGrowthMap.set(x, y, z);
                        continue;
                    }

                    if (z < 0) {
                        z++;
                        z = clamp(z, (short)-200, (short)200);
                        rateOfGrowthMap.set(x, y, z);
                    }
                }
            }
        }

        /// <summary>Initialize simulator memory for a new city.</summary>
        public void initSimMemory()
        {
            setCommonInits();

            for (short x = 0; x < 240; x++) {
                resHist[x] = 0;
                comHist[x] = 0;
                indHist[x] = 0;
                moneyHist[x] = 128;
                crimeHist[x] = 0;
                pollutionHist[x] = 0;
            }

            crimeRamp = 0;
            pollutionRamp = 0;
            totalPop = 0;
            resValve = 0;
            comValve = 0;
            indValve = 0;
            resCap = false; // Do not block residential growth
            comCap = false; // Do not block commercial growth
            indCap = false; // Do not block industrial growth

            externalMarket = (float)6.0;
            disasterEvent = SC_NONE;
            scoreType = SC_NONE;

            /* This clears powermem */
            powerStackPointer = 0;
            doPowerScan();
            newPower = true; /* post rel */

            initSimLoad = 0;
        }

        // Disaster delay table for each scenario.
        private static readonly short[] simLoadInit_disasterWaitTable = {
            0,          // No scenario (free playing)
            2,          // Dullsville (boredom)
            10,         // San francisco (earth quake)
            4 * 10,     // Hamburg (fire bombs)
            20,         // Bern (traffic)
            3,          // Tokyo (scary monster)
            5,          // Detroit (crime)
            5,          // Boston (nuclear meltdown)
            2 * 48,     // Rio (flooding)
        };

        // Time to wait before score calculation for each scenario.
        private static readonly short[] simLoadInit_scoreWaitTable = {
            0,          // No scenario (free playing)
            30 * 48,    // Dullsville (boredom)
            5 * 48,     // San francisco (earth quake)
            5 * 48,     // Hamburg (fire bombs)
            10 * 48,    // Bern (traffic)
            5 * 48,     // Tokyo (scary monster)
            10 * 48,    // Detroit (crime)
            5 * 48,     // Boston (nuclear meltdown)
            10 * 48,    // Rio (flooding)
        };

        /// <summary>Initialize the simulator after loading a city.</summary>
        public void simLoadInit()
        {
            externalMarket = (float)miscHist[1];
            resPop = miscHist[2];
            comPop = miscHist[3];
            indPop = miscHist[4];
            resValve = miscHist[5];
            comValve = miscHist[6];
            indValve = miscHist[7];
            crimeRamp = miscHist[10];
            pollutionRamp = miscHist[11];
            landValueAverage = miscHist[12];
            crimeAverage = miscHist[13];
            pollutionAverage = miscHist[14];
            gameLevel = (GameLevel)miscHist[15];

            if (cityTime < 0) {
                cityTime = 0;
            }

            if (externalMarket == 0) {
                externalMarket = (float)4.0;
            }

            // Set game level
            if (gameLevel > LEVEL_LAST || gameLevel < LEVEL_FIRST) {
                gameLevel = LEVEL_FIRST;
            }
            setGameLevel(gameLevel);

            setCommonInits();

            // Load cityClass
            cityClass = (CityClass)(miscHist[16]);
            if (cityClass > CC_MEGALOPOLIS || cityClass < CC_VILLAGE) {
                cityClass = CC_VILLAGE;
            }

            cityScore = miscHist[17];
            if (cityScore > 999 || cityScore < 1) {
                cityScore = 500;
            }

            resCap = false;
            comCap = false;
            indCap = false;

            cityTaxAverage = (short)((cityTime % 48) * 7);  /* post */

            // Set power map.
            // @todo What purpose does this serve? Weird...
            powerGridMap.fill(1);

            doNilPower();

            roadEffect = MAX_ROAD_EFFECT;
            policeEffect = MAX_POLICE_STATION_EFFECT;
            fireEffect = MAX_FIRE_STATION_EFFECT;
            initSimLoad = 0;

            if (scenario >= SC_COUNT) {
                scenario = SC_NONE;
            }

            if (scenario != SC_NONE) {
                Debug.Assert(simLoadInit_disasterWaitTable.Length == (int)SC_COUNT);
                Debug.Assert(simLoadInit_scoreWaitTable.Length == (int)SC_COUNT);

                disasterEvent = scenario;
                disasterWait = simLoadInit_disasterWaitTable[(int)disasterEvent];
                scoreType = disasterEvent;
                scoreWait = simLoadInit_scoreWaitTable[(int)disasterEvent];

                doStartScenario((int)scenario);
            } else {
                disasterEvent = SC_NONE;
                disasterWait = 0;
                scoreType = SC_NONE;
                scoreWait = 0;
            }

            doStartGame();
        }

        /// <summary>Initializations common to new and loaded cities.</summary>
        public void setCommonInits()
        {
            evalInit();
            roadEffect = MAX_ROAD_EFFECT;
            policeEffect = MAX_POLICE_STATION_EFFECT;
            fireEffect = MAX_FIRE_STATION_EFFECT;
            taxFlag = false;
            taxFund = 0;
        }

        // setValves() tables (C++ static const locals).
        private static readonly short[] setValves_taxTable = {
            200, 150, 120, 100, 80, 50, 30, 0, -10, -40, -100,
            -150, -200, -250, -300, -350, -400, -450, -500, -550, -600,
        };
        private static readonly float[] setValves_extMarketParamTable = {
            1.2f, 1.1f, 0.98f,
        };

        /// <summary>Update the res/com/ind demand valves.</summary>
        public void setValves()
        {
            Debug.Assert((int)LEVEL_COUNT == setValves_extMarketParamTable.Length);

            // Float constants: C++ initializes float from double literals, (float)<double> reproduces that.
            short resPopDenom = 8;
            float birthRate = (float)0.02;
            float laborBaseMax = (float)1.3;
            float internalMarketDenom = (float)3.7;
            float projectedIndPopMin = (float)5.0;
            float resRatioDefault = (float)1.3;
            float resRatioMax = 2;
            float comRatioMax = 2;
            float indRatioMax = 2;
            short taxMax = 20;
            float taxTableScale = 600;

            float employment, migration, births, laborBase, internalMarket;
            float resRatio, comRatio, indRatio;
            float normalizedResPop, projectedResPop, projectedComPop, projectedIndPop;

            miscHist[1] = unchecked((short)externalMarket);
            miscHist[2] = resPop;
            miscHist[3] = comPop;
            miscHist[4] = indPop;
            miscHist[5] = resValve;
            miscHist[6] = comValve;
            miscHist[7] = indValve;
            miscHist[10] = crimeRamp;
            miscHist[11] = pollutionRamp;
            miscHist[12] = landValueAverage;
            miscHist[13] = crimeAverage;
            miscHist[14] = pollutionAverage;
            miscHist[15] = (short)gameLevel;
            miscHist[16] = (short)cityClass;
            miscHist[17] = cityScore;

            normalizedResPop = (float)resPop / (float)resPopDenom;
            totalPopLast = totalPop;
            totalPop = unchecked((short)(normalizedResPop + comPop + indPop));

            if (resPop > 0) {
                employment = (comHist[1] + indHist[1]) / normalizedResPop;
            } else {
                employment = 1;
            }

            migration = normalizedResPop * (employment - 1);
            births = normalizedResPop * birthRate;
            projectedResPop = normalizedResPop + migration + births;   // Projected res pop.

            // Compute laborBase
            float temp = comHist[1] + indHist[1];
            if (temp > 0.0) {
                laborBase = (resHist[1] / temp);
            } else {
                laborBase = 1;
            }
            laborBase = clamp(laborBase, 0.0f, laborBaseMax);

            internalMarket = (float)(normalizedResPop + comPop + indPop) / internalMarketDenom;

            projectedComPop = internalMarket * laborBase;

            Debug.Assert(gameLevel >= LEVEL_FIRST && gameLevel <= LEVEL_LAST);
            projectedIndPop = indPop * laborBase * setValves_extMarketParamTable[(int)gameLevel];
            projectedIndPop = max(projectedIndPop, projectedIndPopMin);

            if (normalizedResPop > 0) {
                resRatio = (float)projectedResPop / (float)normalizedResPop; // projected -vs- actual.
            } else {
                resRatio = resRatioDefault;
            }

            if (comPop > 0) {
                comRatio = (float)projectedComPop / (float)comPop;
            } else {
                comRatio = (float)projectedComPop;
            }

            if (indPop > 0) {
                indRatio = (float)projectedIndPop / (float)indPop;
            } else {
                indRatio = (float)projectedIndPop;
            }

            resRatio = min(resRatio, resRatioMax);
            comRatio = min(comRatio, comRatioMax);
            indRatio = min(indRatio, indRatioMax);

            // Global tax and game level effects.
            short z = min((short)(cityTax + (int)gameLevel), taxMax);
            resRatio = (resRatio - 1) * taxTableScale + setValves_taxTable[z];
            comRatio = (comRatio - 1) * taxTableScale + setValves_taxTable[z];
            indRatio = (indRatio - 1) * taxTableScale + setValves_taxTable[z];

            // Ratios are velocity changes to valves.
            unchecked {
                resValve = (short)clamp(resValve + (short)resRatio, -RES_VALVE_RANGE, RES_VALVE_RANGE);
                comValve = (short)clamp(comValve + (short)comRatio, -COM_VALVE_RANGE, COM_VALVE_RANGE);
                indValve = (short)clamp(indValve + (short)indRatio, -IND_VALVE_RANGE, IND_VALVE_RANGE);
            }

            if (resCap && resValve > 0) {
                resValve = 0; // Need a stadium, so cap resValve.
            }

            if (comCap && comValve > 0) {
                comValve = 0; // Need a airport, so cap comValve.
            }

            if (indCap && indValve > 0) {
                indValve = 0; // Need an seaport, so cap indValve.
            }

            valveFlag = true;
        }

        /// <summary>Clear the census counters before a map scan.</summary>
        public void clearCensus()
        {
            poweredZoneCount = 0;
            unpoweredZoneCount = 0;
            firePop = 0;
            roadTotal = 0;
            railTotal = 0;
            resPop = 0;
            comPop = 0;
            indPop = 0;
            resZonePop = 0;
            comZonePop = 0;
            indZonePop = 0;
            hospitalPop = 0;
            churchPop = 0;
            policeStationPop = 0;
            fireStationPop = 0;
            stadiumPop = 0;
            coalPowerPop = 0;
            nuclearPowerPop = 0;
            seaportPop = 0;
            airportPop = 0;
            powerStackPointer = 0; /* Reset before Mapscan */

            fireStationMap.clear();
            //fireStationEffectMap.clear(); // Added in rev293
            policeStationMap.clear();
            //policeStationEffectMap.clear(); // Added in rev293
        }

        /// <summary>Take monthly snapshot for the historic graphs; update hospital/church needs.</summary>
        public void take10Census()
        {
            int resPopDenom = 8;

            short x;

            /* put census#s in Historical Graphs and scroll data  */
            resHist10Max = 0;
            comHist10Max = 0;
            indHist10Max = 0;

            for (x = 118; x >= 0; x--) {

                resHist10Max = max(resHist10Max, resHist[x]);
                comHist10Max = max(comHist10Max, comHist[x]);
                indHist10Max = max(indHist10Max, indHist[x]);

                resHist[x + 1] = resHist[x];
                comHist[x + 1] = comHist[x];
                indHist[x + 1] = indHist[x];
                crimeHist[x + 1] = crimeHist[x];
                pollutionHist[x + 1] = pollutionHist[x];
                moneyHist[x + 1] = moneyHist[x];

            }

            graph10Max = resHist10Max;
            graph10Max = max(graph10Max, comHist10Max);
            graph10Max = max(graph10Max, indHist10Max);

            resHist[0] = (short)(resPop / resPopDenom);
            comHist[0] = comPop;
            indHist[0] = indPop;

            crimeRamp = (short)(crimeRamp + (crimeAverage - crimeRamp) / 4);
            crimeHist[0] = min(crimeRamp, (short)255);

            pollutionRamp = (short)(pollutionRamp + (pollutionAverage - pollutionRamp) / 4);
            pollutionHist[0] = min(pollutionRamp, (short)255);

            x = (short)((cashFlow / 20) + 128);    /* scale to 0..255  */
            moneyHist[0] = clamp(x, (short)0, (short)255);

            changeCensus();

            short resPopScaled = (short)(resPop >> 8);

            if (hospitalPop < resPopScaled) {
                needHospital = 1;
            }

            if (hospitalPop > resPopScaled) {
                needHospital = -1;
            }

            if (hospitalPop == resPopScaled) {
                needHospital = 0;
            }

            int faithfulPop = resPopScaled + faith;

            if (churchPop < faithfulPop) {
                needChurch = 1;
            }

            if (churchPop > faithfulPop) {
                needChurch = -1;
            }

            if (churchPop == faithfulPop) {
                needChurch = 0;
            }
        }

        /// <summary>Take the long term (yearly) census.</summary>
        public void take120Census()
        {
            int resPopDenom = 8;

            /* Long Term Graphs */
            short x;

            resHist120Max = 0;
            comHist120Max = 0;
            indHist120Max = 0;

            for (x = 238; x >= 120; x--) {

                resHist120Max = max(resHist120Max, resHist[x]);
                comHist120Max = max(comHist120Max, comHist[x]);
                indHist120Max = max(indHist120Max, indHist[x]);

                resHist[x + 1] = resHist[x];
                comHist[x + 1] = comHist[x];
                indHist[x + 1] = indHist[x];
                crimeHist[x + 1] = crimeHist[x];
                pollutionHist[x + 1] = pollutionHist[x];
                moneyHist[x + 1] = moneyHist[x];

            }

            graph120Max = resHist120Max;
            graph120Max = max(graph120Max, comHist120Max);
            graph120Max = max(graph120Max, indHist120Max);

            resHist[120] = (short)(resPop / resPopDenom);
            comHist[120] = comPop;
            indHist[120] = indPop;
            crimeHist[120] = crimeHist[0];
            pollutionHist[120] = pollutionHist[0];
            moneyHist[120] = moneyHist[0];
            changeCensus();
        }

        // collectTax() tables (C++ static const float locals initialized from double literals).
        private static readonly float[] collectTax_RLevels = { (float)0.7, (float)0.9, (float)1.2 };
        private static readonly float[] collectTax_FLevels = { (float)1.4, (float)1.2, (float)0.8 };

        /// <summary>Collect taxes.</summary>
        public void collectTax()
        {
            short z;

            Debug.Assert((int)LEVEL_COUNT == collectTax_RLevels.Length);
            Debug.Assert((int)LEVEL_COUNT == collectTax_FLevels.Length);

            cashFlow = 0;

            if (!taxFlag) { // If the Tax Port is clear

                // @todo Do something with z? Check old Mac code to see if it's used.
                z = (short)(cityTaxAverage / 48);  // post release

                cityTaxAverage = 0;

                unchecked {
                    policeFund = (int)policeStationPop * 100;
                    fireFund = (int)fireStationPop * 100;
                    roadFund = (int)((roadTotal + (railTotal * 2)) * collectTax_RLevels[(int)gameLevel]);
                    taxFund = (int)((((int)totalPop * landValueAverage) / 120) * cityTax * collectTax_FLevels[(int)gameLevel]);

                    if (totalPop > 0) {
                        /* There are people to tax. */
                        cashFlow = (short)(taxFund - (policeFund + fireFund + roadFund));
                        doBudget();
                    } else {
                        /* Nobody lives here. */
                        roadEffect = MAX_ROAD_EFFECT;
                        policeEffect = MAX_POLICE_STATION_EFFECT;
                        fireEffect = MAX_FIRE_STATION_EFFECT;
                    }
                }
            }
        }

        /// <summary>Update effects of (possibly reduced) funding for roads, police and fire.</summary>
        public void updateFundEffects()
        {
            unchecked {
                // Compute road effects of funding
                roadEffect = MAX_ROAD_EFFECT;
                if (roadFund > 0) {
                    // Multiply with funding fraction
                    roadEffect = (short)((float)roadEffect * (float)roadSpend / (float)roadFund);
                }

                // Compute police station effects of funding
                policeEffect = MAX_POLICE_STATION_EFFECT;
                if (policeFund > 0) {
                    // Multiply with funding fraction
                    policeEffect = (short)((float)policeEffect * (float)policeSpend / (float)policeFund);
                }

                // Compute fire station effects of funding
                fireEffect = MAX_FIRE_STATION_EFFECT;
                if (fireFund > 0) {
                    // Multiply with funding fraction
                    fireEffect = (short)((float)fireEffect * (float)fireSpend / (float)fireFund);
                }
            }

            mustDrawBudget = 1;
        }

        /// <summary>Scan the map columns x1..x2-1 and process each tile.</summary>
        public void mapScan(int x1, int x2)
        {
            short x, y;

            for (x = (short)x1; x < x2; x++) {
                for (y = 0; y < WORLD_H; y++) {

                    ushort mapVal = map[x, y];
                    ushort tile = (ushort)(mapVal & LOMASK);  /* Mask off status bits  */

                    if (tile == DIRT) {
                        continue;
                    }

                    if (tile < FLOOD) {
                        continue;
                    }

                    // tile >= FLOOD

                    Position pos = new Position(x, y);

                    if (tile < ROADBASE) {

                        if (tile >= FIREBASE) {
                            firePop++;
                            if ((getRandom16() & 3) == 0) {
                                doFire(pos);    /* 1 in 4 times */
                            }
                            continue;
                        }

                        if (tile < RADTILE) {
                            doFlood(pos);
                        } else {
                            doRadTile(pos);
                        }

                        continue;
                    }

                    if (newPower && (mapVal & CONDBIT) != 0) {
                        // Copy PWRBIT from powerGridMap
                        setZonePower(pos);
                    }

                    if (tile >= ROADBASE && tile < POWERBASE) {
                        doRoad(pos);
                        continue;
                    }

                    if ((mapVal & ZONEBIT) != 0) { /* process Zones */
                        doZone(pos);
                        continue;
                    }

                    if (tile >= RAILBASE && tile < RESBASE) {
                        doRail(pos);
                        continue;
                    }

                    if (tile >= SOMETINYEXP && tile <= LASTTINYEXP) {
                        /* clear AniRubble */
                        map[x, y] = randomRubble();
                    }
                }
            }
        }

        /// <summary>Handle rail track: generate a train, and handle deterioration.</summary>
        public void doRail(Position pos)
        {
            railTotal++;

            generateTrain(pos.posX, pos.posY);

            if (roadEffect < (15 * MAX_ROAD_EFFECT / 16)) {

                // roadEffect < 15/16 of max road, enable deteriorating rail
                if ((getRandom16() & 511) == 0) {

                    ushort curValue = map[pos.posX, pos.posY];
                    if ((curValue & CONDBIT) == 0) {

                        // Otherwise the '(getRandom16() & 31)' makes no sense
                        Debug.Assert(MAX_ROAD_EFFECT == 32);
                        if (roadEffect < (getRandom16() & 31)) {
                            ushort tile = (ushort)(curValue & LOMASK);
                            if (tile < RAILBASE + 2) {
                                map[pos.posX, pos.posY] = RIVER;
                            } else {
                                map[pos.posX, pos.posY] = randomRubble();
                            }
                            return;
                        }
                    }
                }
            }
        }

        /// <summary>Handle decay of radio-active tile.</summary>
        public void doRadTile(Position pos)
        {
            if ((getRandom16() & 4095) == 0) {
                map[pos.posX, pos.posY] = DIRT; /* Radioactive decay */
            }
        }

        private static readonly short[] doRoad_densityTable = { ROADBASE, LTRFBASE, HTRFBASE };

        /// <summary>Handle road tile.</summary>
        public void doRoad(Position pos)
        {
            short tden, z;

            roadTotal++;

            ushort mapValue = map[pos.posX, pos.posY];
            ushort tile = (ushort)(mapValue & LOMASK);

            /* generateBus(pos.posX, pos.posY); */

            if (roadEffect < (15 * MAX_ROAD_EFFECT / 16)) {
                // roadEffect < 15/16 of max road, enable deteriorating road
                if ((getRandom16() & 511) == 0) {
                    if ((mapValue & CONDBIT) == 0) {
                        Debug.Assert(MAX_ROAD_EFFECT == 32); // Otherwise the '(getRandom16() & 31)' makes no sense
                        if (roadEffect < (getRandom16() & 31)) {
                            if ((tile & 15) < 2 || (tile & 15) == 15) {
                                map[pos.posX, pos.posY] = RIVER;
                            } else {
                                map[pos.posX, pos.posY] = randomRubble();
                            }
                            return;
                        }
                    }
                }
            }

            if ((mapValue & BURNBIT) == 0) { /* If Bridge */
                roadTotal += 4; // Bridge counts as 4 road tiles
                if (doBridge(new Position(pos.posX, pos.posY), tile)) {
                    return;
                }
            }

            if (tile < LTRFBASE) {
                tden = 0;
            } else if (tile < HTRFBASE) {
                tden = 1;
            } else {
                roadTotal++; // Heavy traffic counts as 2 roads.
                tden = 2;
            }

            short trafficDensity = (short)(trafficDensityMap.worldGet(pos.posX, pos.posY) >> 6);

            if (trafficDensity > 1) {
                trafficDensity--;
            }

            if (tden != trafficDensity) { /* tden 0..2   */
                unchecked {
                    z = (short)(((tile - ROADBASE) & 15) + doRoad_densityTable[trafficDensity]);
                    z = (short)((ushort)z | (mapValue & (ALLBITS - ANIMBIT)));

                    if (trafficDensity > 0) {
                        z = (short)((ushort)z | ANIMBIT);
                    }

                    map[pos.posX, pos.posY] = (ushort)z;
                }
            }
        }

        // doBridge() tables (C++ static locals, never modified).
        private static readonly short[] doBridge_HDx = { -2, 2, -2, -1, 0, 1, 2 };
        private static readonly short[] doBridge_HDy = { -1, -1, 0, 0, 0, 0, 0 };
        private static readonly short[] doBridge_HBRTAB = {
            HBRDG1 | BULLBIT, HBRDG3 | BULLBIT, HBRDG0 | BULLBIT,
            RIVER, BRWH | BULLBIT, RIVER, HBRDG2 | BULLBIT,
        };
        private static readonly short[] doBridge_HBRTAB2 = {
            RIVER, RIVER, HBRIDGE | BULLBIT, HBRIDGE | BULLBIT, HBRIDGE | BULLBIT,
            HBRIDGE | BULLBIT, HBRIDGE | BULLBIT,
        };
        private static readonly short[] doBridge_VDx = { 0, 1, 0, 0, 0, 0, 1 };
        private static readonly short[] doBridge_VDy = { -2, -2, -1, 0, 1, 2, 2 };
        private static readonly short[] doBridge_VBRTAB = {
            VBRDG0 | BULLBIT, VBRDG1 | BULLBIT, RIVER, BRWV | BULLBIT,
            RIVER, VBRDG2 | BULLBIT, VBRDG3 | BULLBIT,
        };
        private static readonly short[] doBridge_VBRTAB2 = {
            VBRIDGE | BULLBIT, RIVER, VBRIDGE | BULLBIT, VBRIDGE | BULLBIT,
            VBRIDGE | BULLBIT, VBRIDGE | BULLBIT, RIVER,
        };

        /// <summary>Handle a (drawbridge) bridge. Returns true if the tile was handled as a bridge.</summary>
        public bool doBridge(Position pos, ushort tile)
        {
            int z, x, y, MPtem;

            if (tile == BRWV) { /*  Vertical bridge close */

                if (((getRandom16() & 3) == 0) && getBoatDistance(pos) > 340) {

                    for (z = 0; z < 7; z++) { /* Close */

                        x = pos.posX + doBridge_VDx[z];
                        y = pos.posY + doBridge_VDy[z];

                        if (testBounds(x, y)) {

                            if ((map[x, y] & LOMASK) == (doBridge_VBRTAB[z] & LOMASK)) {
                                map[x, y] = (ushort)doBridge_VBRTAB2[z];
                            }

                        }
                    }
                }
                return true;
            }

            if (tile == BRWH) { /*  Horizontal bridge close  */

                if (((getRandom16() & 3) == 0) && getBoatDistance(pos) > 340) {

                    for (z = 0; z < 7; z++) { /* Close */

                        x = pos.posX + doBridge_HDx[z];
                        y = pos.posY + doBridge_HDy[z];

                        if (testBounds(x, y)) {

                            if ((map[x, y] & LOMASK) == (doBridge_HBRTAB[z] & LOMASK)) {

                                map[x, y] = (ushort)doBridge_HBRTAB2[z];

                            }
                        }
                    }
                }
                return true;
            }

            if (getBoatDistance(pos) < 300 || ((getRandom16() & 7) == 0)) {
                if ((tile & 1) != 0) {
                    if (pos.posX < WORLD_W - 1) {
                        if (map[pos.posX + 1, pos.posY] == CHANNEL) { /* Vertical open */

                            for (z = 0; z < 7; z++) {

                                x = pos.posX + doBridge_VDx[z];
                                y = pos.posY + doBridge_VDy[z];

                                if (testBounds(x, y)) {

                                    MPtem = map[x, y];
                                    if (MPtem == CHANNEL || ((MPtem & 15) == (doBridge_VBRTAB2[z] & 15))) {
                                        map[x, y] = (ushort)doBridge_VBRTAB[z];
                                    }
                                }
                            }
                            return true;
                        }
                    }
                    return false;

                } else {

                    if (pos.posY > 0) {
                        if (map[pos.posX, pos.posY - 1] == CHANNEL) {

                            /* Horizontal open  */
                            for (z = 0; z < 7; z++) {

                                x = pos.posX + doBridge_HDx[z];
                                y = pos.posY + doBridge_HDy[z];

                                if (testBounds(x, y)) {

                                    MPtem = map[x, y];
                                    if (((MPtem & 15) == (doBridge_HBRTAB2[z] & 15)) || MPtem == CHANNEL) {
                                        map[x, y] = (ushort)doBridge_HBRTAB[z];
                                    }
                                }
                            }
                            return true;
                        }
                    }
                    return false;
                }

            }
            return false;
        }

        /// <summary>Compute distance to nearest boat from a given bridge.</summary>
        public int getBoatDistance(Position pos)
        {
            int sprDist;
            SimSprite sprite;

            int dist = 99999;
            int mx = pos.posX * 16 + 8;
            int my = pos.posY * 16 + 8;

            for (sprite = spriteList; sprite != null; sprite = sprite.next) {
                if (sprite.type == SPRITE_SHIP && sprite.frame != 0) {

                    sprDist = absoluteValue(sprite.x + sprite.xHot - mx)
                            + absoluteValue(sprite.y + sprite.yHot - my);

                    dist = min(dist, sprDist);
                }
            }
            return dist;
        }

        private static readonly short[] doFire_DX = { -1, 0, 1, 0 };
        private static readonly short[] doFire_DY = { 0, -1, 0, 1 };

        /// <summary>Handle tile being on fire.</summary>
        public void doFire(Position pos)
        {
            // Try to set neighbouring tiles on fire as well
            for (short z = 0; z < 4; z++) {

                if ((getRandom16() & 7) == 0) {

                    short xTem = (short)(pos.posX + doFire_DX[z]);
                    short yTem = (short)(pos.posY + doFire_DY[z]);

                    if (testBounds(xTem, yTem)) {

                        ushort c = map[xTem, yTem];
                        if ((c & BURNBIT) == 0) {
                            continue;
                        }

                        if ((c & ZONEBIT) != 0) {
                            // Neighbour is a zone and burnable
                            fireZone(new Position(xTem, yTem), c);

                            if ((c & LOMASK) > IZB) { /* Explode */
                                makeExplosionAt(xTem * 16 + 8, yTem * 16 + 8);
                            }
                        }

                        map[xTem, yTem] = randomFire();
                    }
                }
            }

            // Compute likelyhood of fire running out of fuel
            short rate = 10; // Likelyhood of extinguishing (bigger means less chance)
            short z2 = fireStationEffectMap.worldGet(pos.posX, pos.posY);

            if (z2 > 0) {
                rate = 3;
                if (z2 > 20) {
                    rate = 2;
                }
                if (z2 > 100) {
                    rate = 1;
                }
            }

            // Decide whether to put out the fire.
            if (getRandom(rate) == 0) {
                map[pos.posX, pos.posY] = randomRubble();
            }
        }

        /// <summary>Handle a zone on fire: decrease growth, make remaining tiles bulldozable.</summary>
        public void fireZone(Position pos, ushort ch)
        {
            short XYmax;

            int value = rateOfGrowthMap.worldGet(pos.posX, pos.posY);
            value = clamp(value - 20, -200, 200);
            rateOfGrowthMap.worldSet(pos.posX, pos.posY, (short)value);

            ch = (ushort)(ch & LOMASK);

            if (ch < PORTBASE) {
                XYmax = 2;
            } else {
                if (ch == AIRPORT) {
                    XYmax = 5;
                } else {
                    XYmax = 4;
                }
            }

            // Make remaining tiles of the zone bulldozable
            for (short x = -1; x < XYmax; x++) {
                for (short y = -1; y < XYmax; y++) {

                    short xTem = (short)(pos.posX + x);
                    short yTem = (short)(pos.posY + y);

                    if (!testBounds(xTem, yTem)) {
                        continue;
                    }

                    if ((ushort)(map[xTem, yTem] & LOMASK) >= ROADBASE) {
                        /* post release */
                        map[xTem, yTem] |= (ushort)BULLBIT;
                    }

                }
            }
        }

        /// <summary>Repair a zone at pos (center tile zCent, zone size zSize).</summary>
        public void repairZone(Position pos, ushort zCent, short zSize)
        {
            ushort tile = unchecked((ushort)(zCent - 2 - zSize));

            // y and x loops one position shifted to compensate for the center-tile position.
            for (short y = -1; y < zSize - 1; y++) {
                for (short x = -1; x < zSize - 1; x++) {

                    int xx = pos.posX + x;
                    int yy = pos.posY + y;

                    tile++;

                    if (testBounds(xx, yy)) {

                        ushort mapValue = map[xx, yy];

                        if ((mapValue & ZONEBIT) != 0) {
                            continue;
                        }

                        if ((mapValue & ANIMBIT) != 0) {
                            continue;
                        }

                        ushort mapTile = (ushort)(mapValue & LOMASK);

                        if (mapTile < RUBBLE || mapTile >= ROADBASE) {
                            map[xx, yy] = (ushort)(tile | CONDBIT | BURNBIT);
                        }
                    }
                }
            }
        }

        // Bigger numbers reduce chance of nuclear melt down.
        private static readonly short[] doSpecialZone_meltdownTable = { 30000, 20000, 10000 };

        /// <summary>Update special zones (power plants, stations, stadium, airport, port).</summary>
        public void doSpecialZone(Position pos, bool powerOn)
        {
            ushort tile = (ushort)(map[pos.posX, pos.posY] & LOMASK);

            switch (tile) {

                case POWERPLANT:

                    coalPowerPop++;

                    if ((cityTime & 7) == 0) {
                        repairZone(pos, POWERPLANT, 4); /* post */
                    }

                    pushPowerStack(pos);
                    coalSmoke(pos);

                    return;

                case NUCLEAR:

                    Debug.Assert((int)LEVEL_COUNT == doSpecialZone_meltdownTable.Length);

                    if (enableDisasters && getRandom(doSpecialZone_meltdownTable[(int)gameLevel]) == 0) {
                        doMeltdown(pos);
                        return;
                    }

                    nuclearPowerPop++;

                    if ((cityTime & 7) == 0) {
                        repairZone(pos, NUCLEAR, 4); /* post */
                    }

                    pushPowerStack(pos);

                    return;

                case FIRESTATION: {

                    int z;

                    fireStationPop++;

                    if ((cityTime & 7) == 0) {
                        repairZone(pos, FIRESTATION, 3); /* post */
                    }

                    if (powerOn) {
                        z = fireEffect;                   /* if powered get effect  */
                    } else {
                        z = fireEffect / 2;               /* from the funding ratio  */
                    }

                    Position pos2 = pos;
                    bool foundRoad = findPerimeterRoad(ref pos2);

                    if (!foundRoad) {
                        z = z / 2;                        /* post FD's need roads  */
                    }

                    int value = fireStationMap.worldGet(pos2.posX, pos2.posY);
                    value += z;
                    fireStationMap.worldSet(pos2.posX, pos2.posY, unchecked((short)value));

                    return;
                }

                case POLICESTATION: {

                    int z;

                    policeStationPop++;

                    if ((cityTime & 7) == 0) {
                        repairZone(pos, POLICESTATION, 3); /* post */
                    }

                    if (powerOn) {
                        z = policeEffect;
                    } else {
                        z = policeEffect / 2;
                    }

                    Position pos2 = pos;
                    bool foundRoad = findPerimeterRoad(ref pos2);

                    if (!foundRoad) {
                        z = z / 2; /* post PD's need roads */
                    }

                    int value = policeStationMap.worldGet(pos2.posX, pos2.posY);
                    value += z;
                    policeStationMap.worldSet(pos2.posX, pos2.posY, unchecked((short)value));

                    return;
                }

                case STADIUM:  // Empty stadium

                    stadiumPop++;

                    if ((cityTime & 15) == 0) {
                        repairZone(pos, STADIUM, 4);
                    }

                    if (powerOn) {
                        // Every now and then, display a match
                        if (((cityTime + pos.posX + pos.posY) & 31) == 0) {
                            drawStadium(pos, FULLSTADIUM);
                            map[pos.posX + 1, pos.posY] = FOOTBALLGAME1 + ANIMBIT;
                            map[pos.posX + 1, pos.posY + 1] = FOOTBALLGAME2 + ANIMBIT;
                        }
                    }

                    return;

                case FULLSTADIUM:  // Full stadium

                    stadiumPop++;

                    if (((cityTime + pos.posX + pos.posY) & 7) == 0) {
                        // Stop the match
                        drawStadium(pos, STADIUM);
                    }

                    return;

                case AIRPORT:

                    airportPop++;

                    if ((cityTime & 7) == 0) {
                        repairZone(pos, AIRPORT, 6);
                    }

                    // If powered, display a rotating radar
                    if (powerOn) {
                        if ((map[pos.posX + 1, pos.posY - 1] & LOMASK) == RADAR) {
                            map[pos.posX + 1, pos.posY - 1] = RADAR0 + ANIMBIT + CONDBIT + BURNBIT;
                        }
                    } else {
                        map[pos.posX + 1, pos.posY - 1] = RADAR + CONDBIT + BURNBIT;
                    }

                    if (powerOn) { // Handle the airport only if there is power
                        doAirport(pos);
                    }

                    return;

                case PORT:

                    seaportPop++;

                    if ((cityTime & 15) == 0) {
                        repairZone(pos, PORT, 4);
                    }

                    // If port has power and there is no ship, generate one
                    if (powerOn && getSprite(SPRITE_SHIP) == null) {
                        generateShip();
                    }

                    return;
            }
        }

        /// <summary>Draw a stadium (either full or empty) around center, base tile z.</summary>
        public void drawStadium(Position center, ushort z)
        {
            int x, y;

            z = (ushort)(z - 5);

            for (y = center.posY - 1; y < center.posY + 3; y++) {
                for (x = center.posX - 1; x < center.posX + 3; x++) {
                    map[x, y] = (ushort)(z | BNCNBIT);
                    z++;
                }
            }

            map[center.posX, center.posY] |= (ushort)(ZONEBIT | PWRBIT);
        }

        /// <summary>Generate an airplane or helicopter every now and then.</summary>
        public void doAirport(Position pos)
        {
            if (getRandom(5) == 0) {
                generatePlane(pos);
                return;
            }

            if (getRandom(12) == 0) {
                generateCopter(pos);
            }
        }

        private static readonly short[] coalSmoke_SmTb = {
            COALSMOKE1, COALSMOKE2,
            COALSMOKE3, COALSMOKE4,
        };
        private static readonly short[] coalSmoke_dx = { 1, 2, 1, 2 };
        private static readonly short[] coalSmoke_dy = { -1, -1, 0, 0 };

        /// <summary>Draw coal smoke tiles around a coal power plant.</summary>
        public void coalSmoke(Position pos)
        {
            for (short x = 0; x < 4; x++) {
                map[pos.posX + coalSmoke_dx[x], pos.posY + coalSmoke_dy[x]] =
                    (ushort)(coalSmoke_SmTb[x] | ANIMBIT | CONDBIT | PWRBIT | BURNBIT);
            }
        }

        /// <summary>Perform a nuclear melt-down disaster.</summary>
        public void doMeltdown(Position pos)
        {
            makeExplosion(pos.posX - 1, pos.posY - 1);
            makeExplosion(pos.posX - 1, pos.posY + 2);
            makeExplosion(pos.posX + 2, pos.posY - 1);
            makeExplosion(pos.posX + 2, pos.posY + 2);

            // Whole power plant is at fire
            for (int x = pos.posX - 1; x < pos.posX + 3; x++) {
                for (int y = pos.posY - 1; y < pos.posY + 3; y++) {
                    map[x, y] = randomFire();
                }
            }

            // Add lots of radiation tiles around the plant
            for (int z = 0; z < 200; z++) {

                int x = pos.posX - 20 + getRandom(40);
                int y = pos.posY - 15 + getRandom(30);

                if (!testBounds(x, y)) { // Ignore off-map positions
                    continue;
                }

                ushort t = map[x, y];

                if ((t & ZONEBIT) != 0) {
                    continue; // Ignore zones
                }

                if ((t & BURNBIT) != 0 || t == DIRT) {
                    map[x, y] = RADTILE; // Make tile radio-active
                }

            }

            // Report disaster to the user
            sendMessage(MESSAGE_NUCLEAR_MELTDOWN, (short)pos.posX, (short)pos.posY, true, true);
        }
    }
}
