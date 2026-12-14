// Translated from micropolis.cpp (Micropolis, GPL-3).
// Constructor, init(), the main simulation loop entry points and the map accessors used by the front-end.

using System;
using static ClassicCity.Sim.Scenario;
using static ClassicCity.Sim.CityClass;
using static ClassicCity.Sim.GameLevel;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>
        /// Constructor. The C++ one builds the reduced maps with default value 0 (done by the field initializers)
        /// and allocates the map arrays. callback starts as a NullSimCallback (field initializer).
        /// </summary>
        public Micropolis()
        {
            initMapArrays();
        }

        /// <summary>Set the front-end callback (null -> NullSimCallback, so callback is never null).</summary>
        public void setCallback(ISimCallback callback)
        {
            this.callback = callback ?? new NullSimCallback();
        }

        /// <summary>Initialize all simulator variables to a sane default.</summary>
        public void init()
        {
            // (C++ printf("init") dropped.)

            // allocate.cpp

            roadTotal = 0;
            railTotal = 0;
            firePop = 0;
            resPop = 0;
            comPop = 0;
            indPop = 0;
            totalPop = 0;
            totalPopLast = 0;
            resZonePop = 0;
            comZonePop = 0;
            indZonePop = 0;
            totalZonePop = 0;
            hospitalPop = 0;
            churchPop = 0;
            faith = 0;
            stadiumPop = 0;
            policeStationPop = 0;
            fireStationPop = 0;
            coalPowerPop = 0;
            nuclearPowerPop = 0;
            seaportPop = 0;
            airportPop = 0;
            needHospital = 0;
            needChurch = 0;
            crimeAverage = 0;
            pollutionAverage = 0;
            landValueAverage = 0;
            cityTime = 0;
            cityMonth = 0;
            cityYear = 0;
            startingYear = 0;
            resHist10Max = 0;
            resHist120Max = 0;
            comHist10Max = 0;
            comHist120Max = 0;
            indHist10Max = 0;
            indHist120Max = 0;
            censusChanged = false;
            roadSpend = 0;
            policeSpend = 0;
            fireSpend = 0;
            roadFund = 0;
            policeFund = 0;
            fireFund = 0;
            roadEffect   = 0;
            policeEffect = 0;
            fireEffect   = 0;
            taxFund = 0;
            cityTax = 0;
            taxFlag = false;

            populationDensityMap.clear();
            trafficDensityMap.clear();
            pollutionDensityMap.clear();
            landValueMap.clear();
            crimeRateMap.clear();
            powerGridMap.clear();
            terrainDensityMap.clear();
            rateOfGrowthMap.clear();
            fireStationMap.clear();
            fireStationEffectMap.clear();
            policeStationMap.clear();
            policeStationEffectMap.clear();
            comRateMap.clear();

            // budget.cpp

            roadPercent = (float)0.0;
            policePercent = (float)0.0;
            firePercent = (float)0.0;
            roadValue = 0;
            policeValue = 0;
            fireValue = 0;
            mustDrawBudget = 0;

            // disasters.cpp

            floodCount = 0;

            // evaluate.cpp

            cityYes = 0;
            Array.Clear(problemVotes, 0, PROBNUM);
            Array.Clear(problemOrder, 0, CVP_PROBLEM_COMPLAINTS);
            cityPop = 0;
            cityPopDelta = 0;
            cityAssessedValue = 0;
            cityClass = CC_VILLAGE;
            cityScore = 0;
            cityScoreDelta = 0;
            trafficAverage = 0;

            // generate.cpp

            terrainTreeLevel = -1;
            terrainLakeLevel = -1;
            terrainCurveLevel = -1;
            terrainCreateIsland = -1;

            // graph.cpp

            graph10Max = 0;
            graph120Max = 0;

            // main.cpp

            simLoops = 0;
            simPasses = 0;
            simPass = 0;
            simPaused = false; // Simulation is running
            simPausedSpeed = 0;
            heatSteps = 0;
            heatFlow = -7;
            heatRule = 0;
            heatWrap = 3;
            cityFileName = "";
            cityName = "";
            tilesAnimated = false;
            doAnimation = true;
            doMessages = true;
            doNotices = true;
            cellSrc = null;
            cellDst = null;

            // message.cpp

            cityPopLast = 0;
            categoryLast = 0;
            autoGoto = false;

            // power.cpp

            powerStackPointer = 0;
            for (int i = 0; i < POWER_STACK_SIZE; i++) {
                powerStackXY[i] = new Position();
            }

            // random.cpp

            nextRandom = 1;

            // scan.cpp

            newMap = 0;
            Array.Clear(newMapFlags, 0, MAP_TYPE_COUNT);
            cityCenterX = 0;
            cityCenterY = 0;
            pollutionMaxX = 0;
            pollutionMaxY = 0;
            crimeMaxX = 0;
            crimeMaxY = 0;
            donDither = 0;

            // simulate.cpp

            valveFlag = false;
            crimeRamp = 0;
            pollutionRamp = 0;
            resCap = false; // Do not block residential growth
            comCap = false; // Do not block commercial growth
            indCap = false; // Do not block industrial growth
            cashFlow = 0;
            externalMarket = (float)4.0;
            disasterEvent = SC_NONE;
            disasterWait = 0;
            scoreType = SC_NONE;
            scoreWait = 0;
            poweredZoneCount = 0;
            unpoweredZoneCount = 0;
            newPower = false;
            cityTaxAverage = 0;
            simCycle = 0;
            phaseCycle = 0;
            speedCycle = 0;
            doInitialEval = false;
            mapSerial = 1;
            resValve = 0;
            comValve = 0;
            indValve = 0;

            // sprite.cpp

            spriteList = null;
            freeSprites = null;
            Array.Clear(globalSprites, 0, SPRITE_COUNT);
            absDist = 0;
            spriteCycle = 0;

            // stubs.cpp

            totalFunds = 0;
            autoBulldoze = true;
            autoBudget = true;
            gameLevel = LEVEL_EASY;
            initSimLoad = 0;
            scenario = SC_NONE;
            simSpeed = 0;
            simSpeedMeta = 0;
            enableSound = false;
            enableDisasters = true;
            evalChanged = false;
            blinkFlag = 0;

            // traffic.cpp

            curMapStackPointer = 0;
            for (int i = 0; i < MAX_TRAFFIC_DISTANCE + 1; i++) {
                curMapStackXY[i] = new Position();
            }
            trafMaxX = 0;
            trafMaxY = 0;

            // update.cpp

            mustUpdateFunds = false;
            mustUpdateOptions = false;
            cityTimeLast = 0;
            cityYearLast = 0;
            cityMonthLast = 0;
            totalFundsLast = 0;
            resLast = 0;
            comLast = 0;
            indLast = 0;

            simInit();
            doSimInit();
        }

        public void destroy()
        {
            destroyMapArrays();
        }

        /// <summary>Initialize the game (called from init()).</summary>
        public void simInit()
        {
            setEnableSound(true); // Enable sound
            mustUpdateOptions = true; // Update options displayed at user
            scenario = SC_NONE;
            startingYear = 1900;
            simPasses = 1;
            simPass = 0;
            setAutoGoto(true); // Enable auto-goto
            setCityTax(7);
            cityTime = 50;
            setEnableDisasters(true); // Enable disasters
            setAutoBulldoze(true); // Enable auto bulldoze
            setAutoBudget(true); // Enable auto-budget
            blinkFlag = 1;
            changeEval();
            simPaused = false; // Simulation is running
            simLoops = 0;
            initSimLoad = 2;

            initGraphs();
            initFundingLevel();
            resetMapState();
            resetEditorState();
            clearMap();
            initWillStuff();
            setFunds(5000);
            setGameLevelFunds(LEVEL_EASY);
            setSpeed(3);
            setPasses(1);
        }

        /// <summary>Update the front-end (not the simulation).</summary>
        public void simUpdate()
        {
            blinkFlag = (short)(((tickCount() % 60) < 30) ? 1 : -1);

            if (simSpeed != 0 && heatSteps == 0) {
                tilesAnimated = false;
            }

            doUpdateHeads();
            graphDoer();
            updateBudget();
            scoreDoer();
        }

        /// <summary>C++ `static int a` local of simHeat (shared by all instances, like the C++ static).</summary>
        private static int simHeatA = 0;

        /// <summary>
        /// Cellular automata "heat" simulation over the tile map (only when heatSteps != 0).
        /// C++ uses cellDst = &amp;map[0][0] as a flat short array; here dst is a linear index d into map
        /// (map[d / WORLD_H, d % WORLD_H], same memory layout) and src an index into cellSrc.
        /// </summary>
        public void simHeat()
        {
            int x, y;
            int fl = heatFlow;

            const int SRCCOL = WORLD_H + 2;
            const int DSTCOL = WORLD_H;

            if (cellSrc == null) {
                cellSrc = new short[(WORLD_W + 2) * (WORLD_H + 2)];  // C++ malloc (uninitialized)
            }

            short[] S = cellSrc;
            int src = SRCCOL + 1;
            int dst = 0;

            switch (heatWrap) {
                case 0:
                    break;
                case 1:
                    for (x = 0; x < WORLD_W; x++) {
                        heatCopyColumn(src, dst);
                        src += SRCCOL;
                        dst += DSTCOL;
                    }
                    break;
                case 2:
                    for (x = 0; x < WORLD_W; x++) {
                        S[src - 1] = S[src + WORLD_H - 1];
                        S[src + WORLD_H] = S[src + 0];
                        src += SRCCOL;
                        dst += DSTCOL;
                    }
                    Array.Copy(S, SRCCOL * WORLD_W, S, 0, SRCCOL);
                    Array.Copy(S, SRCCOL, S, SRCCOL * (WORLD_W + 1), SRCCOL);
                    break;
                case 3:
                    for (x = 0; x < WORLD_W; x++) {
                        heatCopyColumn(src, dst);
                        S[src - 1] = S[src + WORLD_H - 1];
                        S[src + WORLD_H] = S[src + 0];
                        src += SRCCOL;
                        dst += DSTCOL;
                    }
                    Array.Copy(S, SRCCOL * WORLD_W, S, 0, SRCCOL);
                    Array.Copy(S, SRCCOL, S, SRCCOL * (WORLD_W + 1), SRCCOL);
                    break;
                case 4:
                    S[src + 0] =
                        heatDstGet(dst + 0);
                    S[src + 1 + WORLD_H] =
                        heatDstGet(dst + WORLD_H - 1);
                    // ORIGINAL BUG: the next two writes are past the end of cellSrc in C++ (heap overflow).
                    // They cannot be reproduced; they are skipped when out of range.
                    if (src + (1 + WORLD_W) * SRCCOL < S.Length) {
                        S[src + (1 + WORLD_W) * SRCCOL] =
                            heatDstGet(dst + (WORLD_W - 1) * DSTCOL);
                    }
                    if (src + ((2 + WORLD_W) * SRCCOL) - 1 < S.Length) {
                        S[src + ((2 + WORLD_W) * SRCCOL) - 1] =
                            heatDstGet(dst + (WORLD_W * WORLD_H) - 1);
                    }
                    for (x = 0; x < WORLD_W; x++) {
                        heatCopyColumn(src, dst);
                        S[src - 1] = S[src + 0];
                        S[src + WORLD_H] = S[src + WORLD_H - 1];
                        src += SRCCOL;
                        dst += DSTCOL;
                    }
                    Array.Copy(S, SRCCOL * WORLD_W, S, SRCCOL * (WORLD_W + 1), SRCCOL);
                    Array.Copy(S, SRCCOL, S, 0, SRCCOL);
                    break;
                default:
                    throw new InvalidOperationException("NOT_REACHED");
            }

            switch (heatRule) {
                case 0:
                case 1:
                    break;
                default:
                    throw new InvalidOperationException("NOT_REACHED");
            }

            int rule = heatRule;

            // CLIPPER_LOOP_BODY: serpentine walk, down one column and up the next.
            for (x = 0; x < WORLD_W;) {
                short nw, n, ne, w, c, e, sw, s, se;

                src = x * SRCCOL;
                dst = x * DSTCOL;
                w = S[src + 0]; c = S[src + SRCCOL]; e = S[src + 2 * SRCCOL];
                sw = S[src + 1]; s = S[src + SRCCOL + 1]; se = S[src + (2 * SRCCOL) + 1];

                for (y = 0; y < WORLD_H; y++) {
                    nw = w; w = sw; sw = S[src + 2];
                    n = c; c = s; s = S[src + SRCCOL + 2];
                    ne = e; e = se; se = S[src + (2 * SRCCOL) + 2];
                    heatDstSet(dst, heatCell(rule, fl, nw, n, ne, w, c, e, sw, s, se));
                    src++; dst++;
                }

                x++;

                src = ((x + 1) * SRCCOL) - 3;
                dst = ((x + 1) * DSTCOL) - 1;
                nw = S[src + 1]; n = S[src + SRCCOL + 1]; ne = S[src + (2 * SRCCOL) + 1];
                w = S[src + 2]; c = S[src + SRCCOL + 2]; e = S[src + (2 * SRCCOL) + 2];

                for (y = WORLD_H - 1; y >= 0; y--) {
                    sw = w; w = nw; nw = S[src + 0];
                    s = c; c = n; n = S[src + SRCCOL];
                    se = e; e = ne; ne = S[src + 2 * SRCCOL];
                    heatDstSet(dst, heatCell(rule, fl, nw, n, ne, w, c, e, sw, s, se));
                    src--; dst--;
                }

                x++;
            }
        }

        /// <summary>memcpy(src, dst, WORLD_H * sizeof(short)) of simHeat: one map column into cellSrc.</summary>
        private void heatCopyColumn(int src, int dst)
        {
            for (int k = 0; k < WORLD_H; k++) {
                cellSrc[src + k] = heatDstGet(dst + k);
            }
        }

        private short heatDstGet(int d)
        {
            return unchecked((short)map[d / WORLD_H, d % WORLD_H]);
        }

        private void heatDstSet(int d, int value)
        {
            map[d / WORLD_H, d % WORLD_H] = unchecked((ushort)value);
        }

        /// <summary>
        /// The HEAT (rule 0) / ECO (rule 1) cell code of simHeat. ECO modifies the neighbourhood by -fl and restores
        /// it (+fl) afterwards; with 16-bit wrap that is an exact round trip, so locals are enough here.
        /// </summary>
        private static int heatCell(int rule, int fl,
                                    short nw, short n, short ne, short w, short c, short e,
                                    short sw, short s, short se)
        {
            unchecked {
                if (rule == 0) {
                    // HEAT
                    simHeatA += nw + n + ne + w + e + sw + s + se + fl;
                    int result = ((simHeatA >> 3) & LOMASK) | ANIMBIT | BURNBIT | BULLBIT;
                    simHeatA &= 7;
                    return result;
                }

                // ECO
                const int ECOMASK = 0x3fc;

                c = (short)(c - fl); n = (short)(n - fl); s = (short)(s - fl); e = (short)(e - fl); w = (short)(w - fl);
                ne = (short)(ne - fl); nw = (short)(nw - fl); se = (short)(se - fl); sw = (short)(sw - fl);

                // anneal
                int sum =
                    (c & 1) + (n & 1) + (s & 1) + (e & 1) + (w & 1) +
                    (ne & 1) + (nw & 1) + (se & 1) + (sw & 1), cell;

                if (((sum > 5) || (sum == 4))) {
                    // brian's brain
                    cell =
                        ((c << 1) & (0x3fc)) |
                        (((((c >> 1) & 3) == 0) &&
                          (((n & 2) + (s & 2) + (e & 2) + (w & 2) +
                            (ne & 2) + (nw & 2) + (se & 2) + (sw & 2)) == (2 << 1))
                         ) ? 2 : 0) |
                        1;
                    cell &= 0x00f;
                } else {
                    // anti-life
                    sum =
                        ((n & 2) + (s & 2) + (e & 2) + (w & 2) +
                         (ne & 2) + (nw & 2) + (se & 2) + (sw & 2)) >> 1;
                    cell =
                        (((c ^ 2) << 1) & ECOMASK) |
                        ((c & 2) != 0
                           ? ((sum != 5) ? 2 : 0)
                           : (((sum != 5) && (sum != 6)) ? 2 : 0));
                    cell &= 0x00f;
                }

                return ((fl + cell) & LOMASK) | ANIMBIT | BURNBIT | BULLBIT;
            }
        }

        /// <summary>Simulate one pass (or heatSteps heat steps).</summary>
        public void simLoop(bool doSim)
        {
            if (heatSteps != 0) {
                int j;

                for (j = 0; j < heatSteps; j++) {
                    simHeat();
                }

                moveObjects();
                simulateRobots();

                newMap = 1;

            } else {

                if (doSim) {
                    simFrame();
                }

                moveObjects();
                simulateRobots();
            }

            simLoops++;
        }

        /// <summary>Move simulation forward: simPasses passes (if not paused), then update the front-end.</summary>
        public void simTick()
        {
            if (simSpeed != 0) {
                for (simPass = 0; simPass < simPasses; simPass++) {
                    simLoop(true);
                }
            }
            simUpdate();
        }

        public void simulateRobots()
        {
            callback.simulateRobots();
        }

        /// <summary>Spend some money.</summary>
        public void spend(int dollars)
        {
            setFunds(totalFunds - dollars);
        }

        /// <summary>Set the amount of funds.</summary>
        public void setFunds(int dollars)
        {
            totalFunds = dollars;
            updateFunds();
        }

        /// <summary>Time in 1/60 s (gettimeofday emulated with clockMs()).</summary>
        public int tickCount()
        {
            long ms = clockMs();
            long tv_sec = ms / 1000;
            long tv_usec = (ms % 1000) * 1000;
            // (Quad)((time.tv_sec * 60) + (time.tv_usec * 60) / 1000000), truncated to 32 bits.
            return unchecked((int)((tv_sec * 60) + (tv_usec * 60) / 1000000));
        }

        public void doStartScenario(int scenario)
        {
            callback.startScenario(scenario);
        }

        public void doStartGame()
        {
            callback.startGame();
        }

        public void doEarthquake(int strength)
        {
            makeSound("city", "ExplosionLow"); // Make the sound all over.

            callback.startEarthquake(strength);
        }

        /// <summary>Tell the front-end the maps changed.</summary>
        public void invalidateMaps()
        {
            mapSerial++;
            callback.updateMap();
        }

        /// <summary>Make a sound (only when enableSound).</summary>
        public void makeSound(string channel, string sound, int x = -1, int y = -1)
        {
            if (enableSound) {
                callback.makeSound(channel, sound, x, y);
            }
        }

        /// <summary>Tile at (x, y), or DIRT if off the map.</summary>
        public int getTile(int x, int y)
        {
            if (!testBounds(x, y)) {
                return DIRT;
            }

            return map[x, y];
        }

        public void setTile(int x, int y, int tile)
        {
            if (!testBounds(x, y)) {
                return;
            }

            map[x, y] = unchecked((ushort)tile);
        }

        public ushort[,] getMapBuffer()
        {
            return map;
        }

        public int getPowerGrid(int x, int y)
        {
            return powerGridMap.worldGet(x, y);
        }

        public void setPowerGrid(int x, int y, int power)
        {
            powerGridMap.worldSet(x, y, unchecked((byte)power));
        }

        public byte[] getPowerGridMapBuffer()
        {
            return powerGridMap.getBase();
        }

        public int getPopulationDensity(int x, int y)
        {
            return populationDensityMap.get(x, y);
        }

        public void setPopulationDensity(int x, int y, int density)
        {
            populationDensityMap.set(x, y, unchecked((byte)density));
        }

        public byte[] getPopulationDensityMapBuffer()
        {
            return populationDensityMap.getBase();
        }

        public int getRateOfGrowth(int x, int y)
        {
            return rateOfGrowthMap.get(x, y);
        }

        public void setRateOfGrowth(int x, int y, int rate)
        {
            rateOfGrowthMap.set(x, y, unchecked((short)rate));
        }

        public short[] getRateOfGrowthMapBuffer()
        {
            return rateOfGrowthMap.getBase();
        }

        public int getTrafficDensity(int x, int y)
        {
            return trafficDensityMap.get(x, y);
        }

        public void setTrafficDensity(int x, int y, int density)
        {
            trafficDensityMap.set(x, y, unchecked((byte)density));
        }

        public byte[] getTrafficDensityMapBuffer()
        {
            return trafficDensityMap.getBase();
        }

        public int getPollutionDensity(int x, int y)
        {
            return pollutionDensityMap.get(x, y);
        }

        public void setPollutionDensity(int x, int y, int density)
        {
            pollutionDensityMap.set(x, y, unchecked((byte)density));
        }

        public byte[] getPollutionDensityMapBuffer()
        {
            return pollutionDensityMap.getBase();
        }

        public int getCrimeRate(int x, int y)
        {
            return crimeRateMap.get(x, y);
        }

        public void setCrimeRate(int x, int y, int rate)
        {
            crimeRateMap.set(x, y, unchecked((byte)rate));
        }

        public byte[] getCrimeRateMapBuffer()
        {
            return crimeRateMap.getBase();
        }

        public int getLandValue(int x, int y)
        {
            return landValueMap.get(x, y);
        }

        public void setLandValue(int x, int y, int value)
        {
            landValueMap.set(x, y, unchecked((byte)value));
        }

        public byte[] getLandValueMapBuffer()
        {
            return landValueMap.getBase();
        }

        public int getFireCoverage(int x, int y)
        {
            return fireStationEffectMap.get(x, y);
        }

        public void setFireCoverage(int x, int y, int coverage)
        {
            fireStationEffectMap.set(x, y, unchecked((short)coverage));
        }

        public short[] getFireCoverageMapBuffer()
        {
            return fireStationEffectMap.getBase();
        }

        public int getPoliceCoverage(int x, int y)
        {
            return policeStationEffectMap.get(x, y);
        }

        public void setPoliceCoverage(int x, int y, int coverage)
        {
            policeStationEffectMap.set(x, y, unchecked((short)coverage));
        }

        public short[] getPoliceCoverageMapBuffer()
        {
            return policeStationEffectMap.getBase();
        }

        /// <summary>C++ returns the wasm heap address of mapBase; there is no such address in C#.</summary>
        public int getMapAddress()
        {
            return 0;
        }

        public int getMapSize()
        {
            return WORLD_W * WORLD_H * sizeof(short);
        }

        /// <summary>C++ returns the wasm heap address of mopBase; there is no such address in C#.</summary>
        public int getMopAddress()
        {
            return 0;
        }

        public int getMopSize()
        {
            return WORLD_W * WORLD_H * sizeof(short);
        }
    }
}
