// Translated from disasters.cpp (Micropolis, GPL-3).
// Random and scenario disasters: fire, flood, earthquake, meltdown, fire bombs.

using System;
using System.Diagnostics;
using static ClassicCity.Sim.Scenario;
using static ClassicCity.Sim.GameLevel;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /* Chance of disasters at lev 0 1 2 */
        private static readonly short[] disasterChance = {
            10 * 48, // Game level 0
            5 * 48,  // Game level 1
            60,      // Game level 2
        };

        private static readonly short[] makeFloodDx = { 0, 1, 0, -1 };
        private static readonly short[] makeFloodDy = { -1, 0, 1, 0 };

        private static readonly short[] doFloodDx = { 0, 1, 0, -1 };
        private static readonly short[] doFloodDy = { -1, 0, 1, 0 };

        /// <summary>Let disasters happen.</summary>
        public void doDisasters()
        {
            Debug.Assert((int)LEVEL_COUNT == disasterChance.Length);

            if (floodCount != 0) {
                floodCount--;
            }

            if (disasterEvent != SC_NONE) {
                scenarioDisaster();
            }

            if (!enableDisasters) { // Disasters have been disabled
                return;
            }

            int x = (int)gameLevel;
            if (x > (int)LEVEL_LAST) {
                x = (int)LEVEL_EASY;
            }

            if (getRandom(disasterChance[x]) == 0) {
                switch (getRandom(8)) {
                    case 0:
                    case 1:
                        setFire();  // 2/9 chance a fire breaks out
                        break;

                    case 2:
                    case 3:
                        makeFlood(); // 2/9 chance for a flood
                        break;

                    case 4:
                        // 1/9 chance nothing happens (was airplane crash)
                        break;

                    case 5:
                        makeTornado(); // 1/9 chance tornado
                        break;

                    case 6:
                        makeEarthquake(); // 1/9 chance earthquake
                        break;

                    case 7:
                    case 8:
                        // 2/9 chance a scary monster arrives in a dirty town
                        if (pollutionAverage > /* 80 */ 60) {
                            makeMonster();
                        }
                        break;
                }
            }
        }

        /// <summary>Let disasters of the scenario happen.</summary>
        public void scenarioDisaster()
        {
            switch (disasterEvent) {
                case SC_DULLSVILLE:
                    break;

                case SC_SAN_FRANCISCO:
                    if (disasterWait == 1) {
                        makeEarthquake();
                    }
                    break;

                case SC_HAMBURG:
                    if (disasterWait % 10 == 0) {
                        makeFireBombs();
                    }
                    break;

                case SC_BERN:
                    break;

                case SC_TOKYO:
                    if (disasterWait == 1) {
                        makeMonster();
                    }
                    break;

                case SC_DETROIT:
                    break;

                case SC_BOSTON:
                    if (disasterWait == 1) {
                        makeMeltdown();
                    }
                    break;

                case SC_RIO:
                    if ((disasterWait % 24) == 0) {
                        makeFlood();
                    }
                    break;

                default:
                    throw new InvalidOperationException("scenarioDisaster: unknown scenario");
            }

            if (disasterWait > 0) {
                disasterWait--;
            } else {
                disasterEvent = SC_NONE;
            }
        }

        /// <summary>Make a nuclear power plant (the first one found) melt down.</summary>
        public void makeMeltdown()
        {
            short x, y;

            for (x = 0; x < (WORLD_W - 1); x++) {
                for (y = 0; y < (WORLD_H - 1); y++) {
                    if ((map[x, y] & LOMASK) == NUCLEAR) {
                        doMeltdown(new Position(x, y));
                        return;
                    }
                }
            }
        }

        /// <summary>Drop one fire bomb at a random place.</summary>
        public void fireBomb()
        {
            int crashX = getRandom(WORLD_W - 1);
            int crashY = getRandom(WORLD_H - 1);
            makeExplosion(crashX, crashY);
            sendMessage(MESSAGE_FIREBOMBING, (short)crashX, (short)crashY, true, true);
        }

        /// <summary>Drop 2 or 3 fire bombs.</summary>
        public void makeFireBombs()
        {
            int count = 2 + (getRandom16() & 1);

            while (count > 0) {
                fireBomb();
                count--;
            }
        }

        /// <summary>Make an earthquake.</summary>
        public void makeEarthquake()
        {
            short x, y, z;

            int strength = getRandom(700) + 300; // strength/duration of the earthquake

            doEarthquake(strength);

            sendMessage(MESSAGE_EARTHQUAKE, cityCenterX, cityCenterY, true);

            for (z = 0; z < strength; z++) {
                x = getRandom(WORLD_W - 1);
                y = getRandom(WORLD_H - 1);

                if (vulnerable(map[x, y])) {

                    if ((z & 0x3) != 0) { // 3 of 4 times reduce to rubble
                        map[x, y] = randomRubble();
                    } else {
                        // 1 of 4 times start fire
                        map[x, y] = randomFire();
                    }
                }
            }
        }

        /// <summary>Start a fire at a random place (random disaster).</summary>
        public void setFire()
        {
            short x, y, z;

            x = getRandom(WORLD_W - 1);
            y = getRandom(WORLD_H - 1);
            z = unchecked((short)map[x, y]);

            if ((z & ZONEBIT) == 0) {
                z = (short)(z & LOMASK);
                if (z > LHTHR && z < LASTZONE) {
                    map[x, y] = randomFire();
                    sendMessage(MESSAGE_FIRE_REPORTED, x, y, true);
                }
            }
        }

        /// <summary>Start a fire at a random place (requested by the user).</summary>
        public void makeFire()
        {
            short t, x, y, z;

            for (t = 0; t < 40; t++) {
                x = getRandom(WORLD_W - 1);
                y = getRandom(WORLD_H - 1);
                z = unchecked((short)map[x, y]);

                if (((z & ZONEBIT) == 0) && ((z & BURNBIT) != 0)) {
                    z = (short)(z & LOMASK);
                    if ((z > 21) && (z < LASTZONE)) {
                        map[x, y] = randomFire();
                        sendMessage(MESSAGE_FIRE_REPORTED, x, y);
                        return;
                    }
                }
            }
        }

        /// <summary>Is the tile vulnerable to an earthquake?</summary>
        public bool vulnerable(int tem)
        {
            int tem2 = tem & LOMASK;

            if (tem2 < RESBASE || tem2 > LASTZONE || (tem & ZONEBIT) != 0) {
                return false;
            }

            return true;
        }

        /// <summary>Start a flood next to a river edge.</summary>
        public void makeFlood()
        {
            short xx, yy, c;
            short z, t, x, y;

            for (z = 0; z < 300; z++) {
                x = getRandom(WORLD_W - 1);
                y = getRandom(WORLD_H - 1);
                c = (short)(map[x, y] & LOMASK);

                if (c > CHANNEL && c <= WATER_HIGH) { /* if riveredge  */
                    for (t = 0; t < 4; t++) {
                        xx = (short)(x + makeFloodDx[t]);
                        yy = (short)(y + makeFloodDy[t]);
                        if (testBounds(xx, yy)) {
                            c = unchecked((short)map[xx, yy]);

                            /* tile is floodable */
                            if (c == DIRT
                                  || (c & (BULLBIT | BURNBIT)) == (BULLBIT | BURNBIT)) {
                                map[xx, yy] = FLOOD;
                                floodCount = 30;
                                sendMessage(MESSAGE_FLOODING_REPORTED, xx, yy, true);
                                return;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>Spread or recede a flood tile.</summary>
        public void doFlood(Position pos)
        {
            if (floodCount > 0) {
                // Flood is not over yet
                for (int z = 0; z < 4; z++) {
                    if ((getRandom16() & 7) == 0) { // 12.5% chance
                        int xx = pos.posX + doFloodDx[z];
                        int yy = pos.posY + doFloodDy[z];
                        if (testBounds(xx, yy)) {
                            ushort c = map[xx, yy];
                            int t = c & LOMASK;

                            if ((c & BURNBIT) == BURNBIT || c == DIRT
                                                    || (t >= WOODS5 && t < FLOOD)) {
                                if ((c & ZONEBIT) == ZONEBIT) {
                                    fireZone(new Position(xx, yy), c);
                                }
                                map[xx, yy] = (ushort)(FLOOD + getRandom(2));
                            }
                        }
                    }
                }
            } else {
                if ((getRandom16() & 15) == 0) { // 1/16 chance
                    map[pos.posX, pos.posY] = DIRT;
                }
            }
        }
    }
}
