// Translated from sprite.cpp (Micropolis, GPL-3).
// Sprites (trains, helicopter, airplane, ship, monster, tornado, explosions, bus).
// The linked list (spriteList), the free pool (freeSprites) and the global sprite table keep the exact C++ order,
// because sprite iteration order determines the order of random number calls.

using static ClassicCity.Sim.Scenario;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        public const int TRA_GROOVE_X = -39;
        public const int TRA_GROOVE_Y = 6;
        public const int BUS_GROOVE_X = -39;
        public const int BUS_GROOVE_Y = 6;

        /// <summary>Create and initialize a sprite, reusing one from the free pool if available.</summary>
        public SimSprite newSprite(string name, int type, int x, int y)
        {
            SimSprite sprite;

            // If a sprite is available at the pool, use one, else allocate a new one.
            // Note: a reused sprite keeps the values of fields that initSprite() does not set (as in C++).
            if (freeSprites != null) {
                sprite = freeSprites;
                freeSprites = sprite.next;
            } else {
                sprite = new SimSprite();
            }

            sprite.name = name;
            sprite.type = type;

            initSprite(sprite, x, y);

            sprite.next = spriteList;
            spriteList = sprite;

            return sprite;
        }

        /// <summary>Re-initialize an existing sprite.</summary>
        public void initSprite(SimSprite sprite, int x, int y)
        {
            sprite.x = x;
            sprite.y = y;
            sprite.frame = 0;
            sprite.origX = 0;
            sprite.origY = 0;
            sprite.destX = 0;
            sprite.destY = 0;
            sprite.count = 0;
            sprite.soundCount = 0;
            sprite.dir = 0;
            sprite.newDir = 0;
            sprite.step = 0;
            sprite.flag = 0;
            sprite.control = -1;
            sprite.turn = 0;
            sprite.accel = 0;
            sprite.speed = 100;

            if (globalSprites[sprite.type] == null) {
                globalSprites[sprite.type] = sprite;
            }

            switch (sprite.type) {

                case SPRITE_TRAIN:
                    sprite.width = 32;
                    sprite.height = 32;
                    sprite.xOffset = 32;
                    sprite.yOffset = -16;
                    sprite.xHot = 40;
                    sprite.yHot = -8;
                    sprite.frame = 1;
                    sprite.dir = 4;
                    break;

                case SPRITE_SHIP:
                    sprite.width = 48;
                    sprite.height = 48;
                    sprite.xOffset = 32;
                    sprite.yOffset = -16;
                    sprite.xHot = 48;
                    sprite.yHot = 0;

                    if (x < (4 << 4)) {
                        sprite.frame = 3;
                    } else if (x >= ((WORLD_W - 4) << 4)) {
                        sprite.frame = 7;
                    } else if (y < (4 << 4)) {
                        sprite.frame = 5;
                    } else if (y >= ((WORLD_H - 4) << 4)) {
                        sprite.frame = 1;
                    } else {
                        sprite.frame = 3;
                    }

                    sprite.newDir = sprite.frame;
                    sprite.dir = 10;
                    sprite.count = 1;
                    break;

                case SPRITE_MONSTER:
                    sprite.width = 48;
                    sprite.height = 48;
                    sprite.xOffset = 24;
                    sprite.yOffset = 0;
                    sprite.xHot = 40;
                    sprite.yHot = 16;

                    if (x > ((WORLD_W << 4) / 2)) {
                        if (y > ((WORLD_H << 4) / 2)) {
                            sprite.frame = 10;
                        } else {
                            sprite.frame = 7;
                        }
                    } else if (y > ((WORLD_H << 4) / 2)) {
                        sprite.frame = 1;
                    } else {
                        sprite.frame = 4;
                    }

                    sprite.count = 1000;
                    sprite.destX = pollutionMaxX << 4;
                    sprite.destY = pollutionMaxY << 4;
                    sprite.origX = sprite.x;
                    sprite.origY = sprite.y;
                    break;

                case SPRITE_HELICOPTER:
                    sprite.width = 32;
                    sprite.height = 32;
                    sprite.xOffset = 32;
                    sprite.yOffset = -16;
                    sprite.xHot = 40;
                    sprite.yHot = -8;
                    sprite.frame = 5;
                    sprite.count = 1500;
                    sprite.destX = getRandom((WORLD_W << 4) - 1);
                    sprite.destY = getRandom((WORLD_H << 4) - 1);
                    sprite.origX = x - 30;
                    sprite.origY = y;
                    break;

                case SPRITE_AIRPLANE:
                    sprite.width = 48;
                    sprite.height = 48;
                    sprite.xOffset = 24;
                    sprite.yOffset = 0;
                    sprite.xHot = 48;
                    sprite.yHot = 16;
                    if (x > ((WORLD_W - 20) << 4)) {
                        sprite.x -= 100 + 48;
                        sprite.destX = sprite.x - 200;
                        sprite.frame = 7;
                    } else {
                        sprite.destX = sprite.x + 200;
                        sprite.frame = 11;
                    }
                    sprite.destY = sprite.y;
                    break;

                case SPRITE_TORNADO:
                    sprite.width = 48;
                    sprite.height = 48;
                    sprite.xOffset = 24;
                    sprite.yOffset = 0;
                    sprite.xHot = 40;
                    sprite.yHot = 36;
                    sprite.frame = 1;
                    sprite.count = 200;
                    break;

                case SPRITE_EXPLOSION:
                    sprite.width = 48;
                    sprite.height = 48;
                    sprite.xOffset = 24;
                    sprite.yOffset = 0;
                    sprite.xHot = 40;
                    sprite.yHot = 16;
                    sprite.frame = 1;
                    break;

                case SPRITE_BUS:
                    sprite.width = 32;
                    sprite.height = 32;
                    sprite.xOffset = 30;
                    sprite.yOffset = -18;
                    sprite.xHot = 40;
                    sprite.yHot = -8;
                    sprite.frame = 1;
                    sprite.dir = 1;
                    break;
            }
        }

        /// <summary>Destroy all sprites by de-activating them all (frame = 0).</summary>
        public void destroyAllSprites()
        {
            SimSprite sprite;

            for (sprite = spriteList; sprite != null; sprite = sprite.next) {
                sprite.frame = 0;
            }
        }

        /// <summary>Destroy the sprite by taking it out of the active list and putting it in the free pool.</summary>
        public void destroySprite(SimSprite sprite)
        {
            if (globalSprites[sprite.type] == sprite) {
                globalSprites[sprite.type] = null;
            }

            // C++ walks a SimSprite** over the list; same unlink here.
            if (spriteList != null) {
                if (spriteList == sprite) {
                    spriteList = sprite.next;
                } else {
                    for (SimSprite prev = spriteList; prev.next != null; prev = prev.next) {
                        if (prev.next == sprite) {
                            prev.next = sprite.next;
                            break;
                        }
                    }
                }
            }

            sprite.next = freeSprites;
            freeSprites = sprite;
        }

        /// <summary>Return the active sprite of the given type, or null.</summary>
        public SimSprite getSprite(int type)
        {
            SimSprite sprite = globalSprites[type];
            if (sprite == null || sprite.frame == 0) {
                return null;
            } else {
                return sprite;
            }
        }

        /// <summary>Make a sprite either by re-using the old one, or by making a new one.</summary>
        public SimSprite makeSprite(int type, int x, int y)
        {
            SimSprite sprite;

            sprite = globalSprites[type];
            if (sprite == null) {
                sprite = newSprite("", type, x, y);
            } else {
                initSprite(sprite, x, y);
            }
            return sprite;
        }

        /// <summary>Tile (LOMASK part) at pixel coordinates, or -1 if off-map.</summary>
        public short getChar(int x, int y)
        {
            // Convert sprite coordinates to tile coordinates.
            x >>= 4;
            y >>= 4;

            if (!testBounds(x, y)) {
                return -1;
            } else {
                return (short)(map[x, y] & LOMASK);
            }
        }

        /// <summary>Turn from present direction p towards destination direction d (both 1..8).</summary>
        public short turnTo(int p, int d)
        {
            if (p == d) {
                return unchecked((short)p);
            }

            if (p < d) {
                if (d - p < 4) {
                    p++;
                } else {
                    p--;
                }
            } else {
                if (p - d < 4) {
                    p--;
                } else {
                    p++;
                }
            }

            if (p > 8) {
                p = 1;
            }

            if (p < 1) {
                p = 8;
            }

            return unchecked((short)p);
        }

        public bool tryOther(int Tpoo, int Told, int Tnew)
        {
            short z;

            z = unchecked((short)(Told + 4));

            if (z > 8) {
                z -= 8;
            }

            if (Tnew != z) {
                return false;
            }

            if (Tpoo == POWERBASE || Tpoo == POWERBASE + 1
                  || Tpoo == RAILBASE || Tpoo == RAILBASE + 1) {
                return true;
            }

            return false;
        }

        /// <summary>Is the sprite (its hot spot) off-map?</summary>
        public bool spriteNotInBounds(SimSprite sprite)
        {
            int x = sprite.x + sprite.xHot;
            int y = sprite.y + sprite.yHot;

            return x < 0 || y < 0 || x >= (WORLD_W << 4) || y >= (WORLD_H << 4);
        }

        private static readonly short[] getDir_Gdtab = { 0, 3, 2, 1, 3, 4, 5, 7, 6, 5, 7, 8, 1 };

        /// <summary>Direction to go from origin to destination. Also sets absDist.</summary>
        public short getDir(int orgX, int orgY, int desX, int desY)
        {
            int dispX, dispY, z;

            dispX = desX - orgX;
            dispY = desY - orgY;

            if (dispX < 0) {
                if (dispY < 0) {
                    z = 11;
                } else {
                    z = 8;
                }
            } else {
                if (dispY < 0) {
                    z = 2;
                } else {
                    z = 5;
                }
            }

            dispX = absoluteValue(dispX);
            dispY = absoluteValue(dispY);
            absDist = dispX + dispY;

            if (dispX * 2 < dispY) {
                z++;
            } else if (dispY * 2 < dispY) {  // ORIGINAL BUG: this never holds (should compare with dispX).
                z--;
            }

            if (z < 0 || z > 12) {
                z = 0;
            }

            return getDir_Gdtab[z];
        }

        /// <summary>Manhattan distance between two points.</summary>
        public int getDistance(int x1, int y1, int x2, int y2)
        {
            return absoluteValue(x1 - x2) + absoluteValue(y1 - y2);
        }

        /// <summary>Do two sprites collide?</summary>
        public bool checkSpriteCollision(SimSprite s1, SimSprite s2)
        {
            return s1.frame != 0 && s2.frame != 0 &&
                   getDistance(s1.x + s1.xHot, s1.y + s1.yHot,
                               s2.x + s2.xHot, s2.y + s2.yHot) < 30;
        }

        /// <summary>Move all sprites. Sprites with frame == 0 are removed.</summary>
        public void moveObjects()
        {
            SimSprite sprite;

            if (simSpeed == 0) {
                return;
            }

            spriteCycle++;

            for (sprite = spriteList; sprite != null;) {
                if (sprite.frame > 0) {
                    switch (sprite.type) {

                        case SPRITE_TRAIN:
                            doTrainSprite(sprite);
                            break;

                        case SPRITE_HELICOPTER:
                            doCopterSprite(sprite);
                            break;

                        case SPRITE_AIRPLANE:
                            doAirplaneSprite(sprite);
                            break;

                        case SPRITE_SHIP:
                            doShipSprite(sprite);
                            break;

                        case SPRITE_MONSTER:
                            doMonsterSprite(sprite);
                            break;

                        case SPRITE_TORNADO:
                            doTornadoSprite(sprite);
                            break;

                        case SPRITE_EXPLOSION:
                            doExplosionSprite(sprite);
                            break;

                        case SPRITE_BUS:
                            doBusSprite(sprite);
                            break;
                    }

                    sprite = sprite.next;

                } else {

                    // C++: sprite->name[0] == '\0' (empty name).
                    if (string.IsNullOrEmpty(sprite.name)) {
                        SimSprite s = sprite;
                        sprite = sprite.next;
                        destroySprite(s);
                    } else {
                        sprite = sprite.next;
                    }
                }
            }
        }

        // doTrainSprite tables.
        /* Offset in pixels of sprite x and y to map tile */
        private static readonly short[] doTrainSprite_Cx = { 0, 16, 0, -16 };
        private static readonly short[] doTrainSprite_Cy = { -16, 0, 16, 0 };
        /* X and Y movement of the sprite in pixels */
        private static readonly short[] doTrainSprite_Dx = { 0, 4, 0, -4, 0 };
        private static readonly short[] doTrainSprite_Dy = { -4, 0, 4, 0, 0 };
        private static readonly short[] doTrainSprite_TrainPic2 = { 1, 2, 1, 2, 5 };

        /// <summary>Move train sprite.</summary>
        public void doTrainSprite(SimSprite sprite)
        {
            short z, dir, dir2;
            short c;

            if (sprite.frame == 3 || sprite.frame == 4) {
                sprite.frame = doTrainSprite_TrainPic2[sprite.dir];
            }

            sprite.x += doTrainSprite_Dx[sprite.dir];
            sprite.y += doTrainSprite_Dy[sprite.dir];

            if ((spriteCycle & 3) == 0) {

                dir = unchecked((short)(getRandom16() & 3));
                for (z = dir; z < dir + 4; z++) {
                    dir2 = (short)(z & 3);

                    if (sprite.dir != 4) {
                        if (dir2 == ((sprite.dir + 2) & 3)) {
                            continue;
                        }
                    }

                    c = getChar(sprite.x + doTrainSprite_Cx[dir2] + 48, sprite.y + doTrainSprite_Cy[dir2]);

                    if ((c >= RAILBASE && c <= LASTRAIL) /* track? */
                              || c == RAILVPOWERH || c == RAILHPOWERV) {

                        if (sprite.dir != dir2 && sprite.dir != 4) {

                            if (sprite.dir + dir2 == 3) {
                                sprite.frame = 3;
                            } else {
                                sprite.frame = 4;
                            }

                        } else {
                            sprite.frame = doTrainSprite_TrainPic2[dir2];
                        }

                        if (c == HRAIL || c == VRAIL) {
                            sprite.frame = 5;
                        }

                        sprite.dir = dir2;
                        return;
                    }
                }

                if (sprite.dir == 4) {
                    sprite.frame = 0;
                    return;
                }

                sprite.dir = 4;
            }
        }

        private static readonly short[] doCopterSprite_CDx = { 0, 0, 3, 5, 3, 0, -3, -5, -3 };
        private static readonly short[] doCopterSprite_CDy = { 0, -5, -3, 0, 3, 5, 3, 0, -3 };

        /// <summary>Move helicopter sprite.</summary>
        public void doCopterSprite(SimSprite sprite)
        {
            if (sprite.soundCount > 0) {
                sprite.soundCount--;
            }

            if (sprite.control < 0) {

                if (sprite.count > 0) {
                    sprite.count--;
                }

                if (sprite.count == 0) {

                    /* Attract copter to monster so it blows up more often */
                    SimSprite s = getSprite(SPRITE_MONSTER);

                    if (s != null) {
                        sprite.destX = s.x;
                        sprite.destY = s.y;
                    } else {

                        /* Attract copter to tornado so it blows up more often */
                        s = getSprite(SPRITE_TORNADO);

                        if (s != null) {
                            sprite.destX = s.x;
                            sprite.destY = s.y;
                        } else {
                            sprite.destX = sprite.origX;
                            sprite.destY = sprite.origY;
                        }
                    }
                }

                if (sprite.count == 0) { /* land */
                    getDir(sprite.x, sprite.y, sprite.origX, sprite.origY);

                    if (absDist < 30) {
                        sprite.frame = 0;
                        return;
                    }
                }

            } else {

                getDir(sprite.x, sprite.y, sprite.destX, sprite.destY);

                if (absDist < 16) {
                    sprite.destX = sprite.origX;
                    sprite.destY = sprite.origY;
                    sprite.control = -1;
                }
            }

            if (sprite.soundCount == 0) { /* send report  */

                // Convert sprite coordinates to world coordinates.
                short x = unchecked((short)((sprite.x + 48) / 16));
                short y = unchecked((short)(sprite.y / 16));

                if (x >= 0 && x < WORLD_W && y >= 0 && y < WORLD_H) {

                    /* Don changed from 160 to 170 to shut the #$%#$% thing up! */

                    int chopperX = x + 1;
                    int chopperY = y + 1;
                    if (trafficDensityMap.worldGet(x, y) > 170 && (getRandom16() & 7) == 0) {
                        sendMessage(MESSAGE_HEAVY_TRAFFIC, unchecked((short)chopperX), unchecked((short)chopperY), true);
                        makeSound("city", "HeavyTraffic", chopperX, chopperY); /* chopper */
                        sprite.soundCount = 200;
                    }
                }
            }

            short z = unchecked((short)sprite.frame);

            if ((spriteCycle & 3) == 0) {
                short d = getDir(sprite.x, sprite.y, sprite.destX, sprite.destY);
                z = turnTo(z, d);
                sprite.frame = z;
            }

            sprite.x += doCopterSprite_CDx[z];
            sprite.y += doCopterSprite_CDy[z];
        }

        private static readonly short[] doAirplaneSprite_CDx = { 0, 0, 6, 8, 6, 0, -6, -8, -6, 8, 8, 8 };
        private static readonly short[] doAirplaneSprite_CDy = { 0, -8, -6, 0, 6, 8, 6, 0, -6, 0, 0, 0 };

        /// <summary>Move airplane sprite.</summary>
        public void doAirplaneSprite(SimSprite sprite)
        {
            short z = unchecked((short)sprite.frame);

            if ((spriteCycle % 5) == 0) {

                if (z > 8) { /* TakeOff  */
                    z--;
                    if (z < 9) {
                        z = 3;
                    }
                    sprite.frame = z;
                } else { /* goto destination */
                    short d = getDir(sprite.x, sprite.y, sprite.destX, sprite.destY);
                    z = turnTo(z, d);
                    sprite.frame = z;
                }
            }

            // ORIGINAL BUG (documented in C++): absDist is whatever the last getDir() call left, possibly from
            // another sprite.
            if (absDist < 50) { /* at destination  */
                sprite.destX = getRandom((WORLD_W * 16) + 100) - 50;
                sprite.destY = getRandom((WORLD_H * 16) + 100) - 50;
            }

            /* deh added test for enableDisasters */
            if (enableDisasters) {
                SimSprite s;
                bool explode = false;

                /* Check whether another sprite is near enough to collide with */
                for (s = spriteList; s != null; s = s.next) {
                    if (s.frame == 0 || s == sprite) {
                        /* Non-active sprite, or self: skip */
                        continue;
                    }

                    if ((s.type == SPRITE_HELICOPTER || s.type == SPRITE_AIRPLANE)
                                                  && checkSpriteCollision(sprite, s)) {
                        explodeSprite(s);
                        explode = true;
                    }
                }

                if (explode) {
                    explodeSprite(sprite);
                }
            }

            sprite.x += doAirplaneSprite_CDx[z];
            sprite.y += doAirplaneSprite_CDy[z];

            if (spriteNotInBounds(sprite)) {
                sprite.frame = 0;
            }
        }

        private static readonly short[] doShipSprite_BDx = { 0, 0, 1, 1, 1, 0, -1, -1, -1 };
        private static readonly short[] doShipSprite_BDy = { 0, -1, -1, 0, 1, 1, 1, 0, -1 };
        private static readonly short[] doShipSprite_BPx = { 0, 0, 2, 2, 2, 0, -2, -2, -2 };
        private static readonly short[] doShipSprite_BPy = { 0, -2, -2, 0, 2, 2, 2, 0, -2 };
        private static readonly short[] doShipSprite_BtClrTab = { RIVER, CHANNEL, POWERBASE, POWERBASE + 1,
                                                                  RAILBASE, RAILBASE + 1, BRWH, BRWV };

        /// <summary>Move ship sprite.</summary>
        public void doShipSprite(SimSprite sprite)
        {
            short x, y, z, t = RIVER;
            short tem, pem;

            if (sprite.soundCount > 0) {
                sprite.soundCount--;
            }

            if (sprite.soundCount == 0) {

                if ((getRandom16() & 3) == 1) {

                    // Convert sprite coordinates to tile coordinates.
                    int shipX = sprite.x >> 4;
                    int shipY = sprite.y >> 4;

                    if (scenario == SC_SAN_FRANCISCO && getRandom(10) < 5) {
                        makeSound("city", "FogHornLow", shipX, shipY);
                    } else {
                        makeSound("city", "HonkHonkLow", shipX, shipY);
                    }
                }

                sprite.soundCount = 200;
            }

            if (sprite.count > 0) {
                sprite.count--;
            }

            if (sprite.count == 0) {

                sprite.count = 9;

                if (sprite.frame != sprite.newDir) {
                    sprite.frame = turnTo(sprite.frame, sprite.newDir);
                    return;
                }

                tem = unchecked((short)(getRandom16() & 7));

                for (pem = tem; pem < (tem + 8); pem++) {

                    z = (short)((pem & 7) + 1);

                    if (z == sprite.dir) {
                        continue;
                    }

                    x = unchecked((short)(((sprite.x + (48 - 1)) >> 4) + doShipSprite_BDx[z]));
                    y = unchecked((short)((sprite.y >> 4) + doShipSprite_BDy[z]));

                    if (testBounds(x, y)) {

                        t = (short)(map[x, y] & LOMASK);

                        if (t == CHANNEL || t == BRWH || t == BRWV
                                                            || tryOther(t, sprite.dir, z)) {

                            sprite.newDir = z;
                            sprite.frame = turnTo(sprite.frame, sprite.newDir);
                            sprite.dir = z + 4;

                            if (sprite.dir > 8) {
                                sprite.dir -= 8;
                            }

                            break;
                        }
                    }
                }

                if (pem == (tem + 8)) {
                    sprite.dir = 10;
                    sprite.newDir = (getRandom16() & 7) + 1;
                }

            } else {

                z = unchecked((short)sprite.frame);

                if (z == sprite.newDir) {
                    sprite.x += doShipSprite_BPx[z];
                    sprite.y += doShipSprite_BPy[z];
                }
            }

            if (spriteNotInBounds(sprite)) {
                sprite.frame = 0;
                return;
            }

            for (z = 0; z < 8; z++) {

                if (t == doShipSprite_BtClrTab[z]) {
                    break;
                }

                if (z == 7) {
                    explodeSprite(sprite);
                    destroyMapTile(sprite.x + 48, sprite.y);
                }
            }
        }

        private static readonly short[] doMonsterSprite_Gx = { 2, 2, -2, -2, 0 };
        private static readonly short[] doMonsterSprite_Gy = { -2, 2, 2, -2, 0 };
        private static readonly short[] doMonsterSprite_ND1 = { 0, 1, 2, 3 };
        private static readonly short[] doMonsterSprite_ND2 = { 1, 2, 3, 0 };
        private static readonly short[] doMonsterSprite_nn1 = { 2, 5, 8, 11 };
        private static readonly short[] doMonsterSprite_nn2 = { 11, 2, 5, 8 };

        /// <summary>Move monster sprite.</summary>
        public void doMonsterSprite(SimSprite sprite)
        {
            short d, z, c;

            if (sprite.soundCount > 0) {
                sprite.soundCount--;
            }

            if (sprite.control < 0) {
                /* business as usual */

                if (sprite.control == -2) {
                    // Only reachable when the front-end sets control (the engine never does).

                    d = unchecked((short)((sprite.frame - 1) / 3));
                    z = unchecked((short)((sprite.frame - 1) % 3));

                    if (z == 2) {
                        sprite.step = 0;
                    }

                    if (z == 0) {
                        sprite.step = 1;
                    }

                    if (sprite.step != 0) {
                        z++;
                    } else {
                        z--;
                    }

                    c = getDir(sprite.x, sprite.y, sprite.destX, sprite.destY);

                    if (absDist < 18) {

                        sprite.control = -1;
                        sprite.count = 1000;
                        sprite.flag = 1;
                        sprite.destX = sprite.origX;
                        sprite.destY = sprite.origY;

                    } else {

                        c = (short)((c - 1) / 2);

                        if ((c != d && getRandom(5) == 0) || getRandom(20) == 0) {

                            int diff = (c - d) & 3;

                            if (diff == 1 || diff == 3) {
                                d = c;
                            } else {

                                if ((getRandom16() & 1) != 0) {
                                    d++;
                                } else {
                                    d--;
                                }

                                d &= 3;
                            }
                        } else {

                            if (getRandom(20) == 0) {

                                if ((getRandom16() & 1) != 0) {
                                    d++;
                                } else {
                                    d--;
                                }

                                d &= 3;
                            }
                        }
                    }
                } else {

                    d = unchecked((short)((sprite.frame - 1) / 3));

                    if (d < 4) { /* turn n s e w */

                        z = unchecked((short)((sprite.frame - 1) % 3));

                        if (z == 2) {
                            sprite.step = 0;
                        }

                        if (z == 0) {
                            sprite.step = 1;
                        }

                        if (sprite.step != 0) {
                            z++;
                        } else {
                            z--;
                        }

                        getDir(sprite.x, sprite.y, sprite.destX, sprite.destY);

                        if (absDist < 60) {

                            if (sprite.flag == 0) {

                                sprite.flag = 1;
                                sprite.destX = sprite.origX;
                                sprite.destY = sprite.origY;

                            } else {

                                sprite.frame = 0;
                                return;
                            }
                        }

                        c = getDir(sprite.x, sprite.y, sprite.destX, sprite.destY);
                        c = (short)((c - 1) / 2);

                        if ((c != d) && (getRandom(10) == 0)) {

                            if ((getRandom16() & 1) != 0) {
                                z = doMonsterSprite_ND1[d];
                            } else {
                                z = doMonsterSprite_ND2[d];
                            }

                            d = 4;

                            if (sprite.soundCount == 0) {
                                // Convert sprite coordinates to tile coordinates.
                                int monsterX = sprite.x >> 4;
                                int monsterY = sprite.y >> 4;
                                makeSound("city", "Monster", monsterX, monsterY); /* monster */
                                sprite.soundCount = 50 + getRandom(100);
                            }
                        }

                    } else {

                        d = 4;
                        c = unchecked((short)sprite.frame);
                        z = (short)((c - 13) & 3);

                        if ((getRandom16() & 3) == 0) {

                            if ((getRandom16() & 1) != 0) {
                                z = doMonsterSprite_nn1[z];
                            } else {
                                z = doMonsterSprite_nn2[z];
                            }

                            d = (short)((z - 1) / 3);
                            z = (short)((z - 1) % 3);
                        }
                    }
                }

            } else {

                /* somebody's taken control of the monster */

                d = unchecked((short)sprite.control);
                z = unchecked((short)((sprite.frame - 1) % 3));

                if (z == 2) {
                    sprite.step = 0;
                }

                if (z == 0) {
                    sprite.step = 1;
                }

                if (sprite.step != 0) {
                    z++;
                } else {
                    z--;
                }
            }

            z = unchecked((short)(d * 3 + z + 1));

            if (z > 16) {
                z = 16;
            }

            sprite.frame = z;

            // ORIGINAL BUG: with front-end control (control == -2 or >= 0), d can be outside 0..4 and C++ reads
            // past the end of Gx/Gy (undefined behavior). The engine never sets control, so here an out-of-range d
            // just moves by 0 instead of crashing.
            sprite.x += (d >= 0 && d < doMonsterSprite_Gx.Length) ? doMonsterSprite_Gx[d] : 0;
            sprite.y += (d >= 0 && d < doMonsterSprite_Gy.Length) ? doMonsterSprite_Gy[d] : 0;

            if (sprite.count > 0) {
                sprite.count--;
            }

            c = getChar(sprite.x + sprite.xHot, sprite.y + sprite.yHot);

            if (c == -1
                  || (c == RIVER && sprite.count != 0 && sprite.control == -1)) {
                sprite.frame = 0; /* kill scary monster */
            }

            {
                SimSprite s;
                for (s = spriteList; s != null; s = s.next) {
                    if (s.frame != 0 &&
                        (s.type == SPRITE_AIRPLANE || s.type == SPRITE_HELICOPTER
                         || s.type == SPRITE_SHIP || s.type == SPRITE_TRAIN) &&
                        checkSpriteCollision(sprite, s)) {
                        explodeSprite(s);
                    }
                }
            }

            destroyMapTile(sprite.x + 48, sprite.y + 16);
        }

        // C++ declares these with size 9 (the last 3 entries are 0).
        private static readonly short[] doTornadoSprite_CDx = { 2, 3, 2, 0, -2, -3, 0, 0, 0 };
        private static readonly short[] doTornadoSprite_CDy = { -2, 0, 2, 3, 2, 0, 0, 0, 0 };

        /// <summary>Move tornado.</summary>
        public void doTornadoSprite(SimSprite sprite)
        {
            short z;

            z = unchecked((short)sprite.frame);

            if (z == 2) {

                /* cycle animation... post Rel */

                if (sprite.flag != 0) {
                    z = 3;
                } else {
                    z = 1;
                }

            } else {

                if (z == 1) {
                    sprite.flag = 1;
                } else {
                    sprite.flag = 0;
                }

                z = 2;
            }

            if (sprite.count > 0) {
                sprite.count--;
            }

            sprite.frame = z;

            {
                SimSprite s;
                for (s = spriteList; s != null; s = s.next) {
                    if (s.frame != 0 &&
                        (s.type == SPRITE_AIRPLANE || s.type == SPRITE_HELICOPTER
                         || s.type == SPRITE_SHIP || s.type == SPRITE_TRAIN) &&
                        checkSpriteCollision(sprite, s)) {
                        explodeSprite(s);
                    }
                }
            }

            z = getRandom(5);
            sprite.x += doTornadoSprite_CDx[z];
            sprite.y += doTornadoSprite_CDy[z];

            if (spriteNotInBounds(sprite)) {
                sprite.frame = 0;
            }

            if (sprite.count != 0 && getRandom(500) == 0) {
                sprite.frame = 0;
            }

            destroyMapTile(sprite.x + 48, sprite.y + 40);
        }

        /// <summary>'Move' explosion sprite.</summary>
        public void doExplosionSprite(SimSprite sprite)
        {
            short x, y;

            if ((spriteCycle & 1) == 0) {

                if (sprite.frame == 1) {
                    // Convert sprite coordinates to tile coordinates.
                    int explosionX = sprite.x >> 4;
                    int explosionY = sprite.y >> 4;
                    makeSound("city", "ExplosionHigh", explosionX, explosionY); /* explosion */
                    x = unchecked((short)((sprite.x >> 4) + 3));
                    y = unchecked((short)(sprite.y >> 4));
                    sendMessage(MESSAGE_EXPLOSION_REPORTED, x, y);
                }

                sprite.frame++;
            }

            if (sprite.frame > 6) {
                sprite.frame = 0;

                startFire(sprite.x + 48 - 8, sprite.y + 16);
                startFire(sprite.x + 48 - 24, sprite.y);
                startFire(sprite.x + 48 + 8, sprite.y);
                startFire(sprite.x + 48 - 24, sprite.y + 32);
                startFire(sprite.x + 48 + 8, sprite.y + 32);
            }
        }

        private static readonly short[] doBusSprite_Dx = { 0, 1, 0, -1, 0 };
        private static readonly short[] doBusSprite_Dy = { -1, 0, 1, 0, 0 };
        private static readonly short[] doBusSprite_Dir2Frame = { 1, 2, 1, 2 };
        private const int AHEAD = 8;

        /// <summary>Move bus sprite.</summary>
        public void doBusSprite(SimSprite sprite)
        {
            int dx, dy, tx, ty, otx, oty;
            int turned = 0;
            int speed = 0;
            int z;

            if (sprite.turn != 0) {

                if (sprite.turn < 0) { /* ccw */

                    if ((sprite.dir & 1) != 0) { /* up or down */
                        sprite.frame = 4;
                    } else { /* left or right */
                        sprite.frame = 3;
                    }

                    sprite.turn++;
                    sprite.dir = (sprite.dir - 1) & 3;

                } else { /* cw */

                    if ((sprite.dir & 1) != 0) { /* up or down */
                        sprite.frame = 3;
                    } else { /* left or right */
                        sprite.frame = 4;
                    }

                    sprite.turn--;
                    sprite.dir = (sprite.dir + 1) & 3;
                }

                turned = 1;

            } else {

                /* finish turn */
                if ((sprite.frame == 3) ||
                    (sprite.frame == 4)) {
                    turned = 1;
                    sprite.frame = doBusSprite_Dir2Frame[sprite.dir];
                }
            }

            if (sprite.speed == 0) {

                /* brake */
                dx = 0; dy = 0;

            } else { /* cruise at traffic speed */

                tx = (sprite.x + sprite.xHot) >> 5;
                ty = (sprite.y + sprite.yHot) >> 5;

                if (tx >= 0 && tx < WORLD_W_2 && ty >= 0 && ty < WORLD_H_2) {

                    z = trafficDensityMap.worldGet(tx << 1, ty << 1) >> 6;

                    if (z > 1) {
                        z--;
                    }

                } else {

                    z = 0;
                }

                switch (z) {

                    case 0:
                        speed = 8;
                        break;

                    case 1:
                        speed = 4;
                        break;

                    case 2:
                        speed = 1;
                        break;
                }

                /* govern speed */
                if (speed > sprite.speed) {
                    speed = sprite.speed;
                }

                if (turned != 0) {

                    if (speed > 1) {
                        speed = 1;
                    }

                    dx = doBusSprite_Dx[sprite.dir] * speed;
                    dy = doBusSprite_Dy[sprite.dir] * speed;

                } else {

                    dx = doBusSprite_Dx[sprite.dir] * speed;
                    dy = doBusSprite_Dy[sprite.dir] * speed;

                    tx = (sprite.x + sprite.xHot) >> 4;
                    ty = (sprite.y + sprite.yHot) >> 4;

                    /* drift into the right lane */
                    switch (sprite.dir) {

                        case 0: /* up */

                            z = ((tx << 4) + 4) - (sprite.x + sprite.xHot);

                            if (z < 0) {
                                dx = -1;
                            } else if (z > 0) {
                                dx = 1;
                            }

                            break;

                        case 1: /* right */

                            z = ((ty << 4) + 4) - (sprite.y + sprite.yHot);

                            if (z < 0) {
                                dy = -1;
                            } else if (z > 0) {
                                dy = 1;
                            }

                            break;

                        case 2: /* down */

                            z = (tx << 4) - (sprite.x + sprite.xHot);

                            if (z < 0) {
                                dx = -1;
                            } else if (z > 0) {
                                dx = 1;
                            }

                            break;

                        case 3: /* left */

                            z = (ty << 4) - (sprite.y + sprite.yHot);

                            if (z < 0) {
                                dy = -1;
                            } else if (z > 0) {
                                dy = 1;
                            }

                            break;
                    }
                }
            }

            otx = (sprite.x + sprite.xHot + (doBusSprite_Dx[sprite.dir] * AHEAD)) >> 4;
            oty = (sprite.y + sprite.yHot + (doBusSprite_Dy[sprite.dir] * AHEAD)) >> 4;

            otx = clamp(otx, 0, WORLD_W - 1);
            oty = clamp(oty, 0, WORLD_H - 1);

            tx = (sprite.x + sprite.xHot + dx + (doBusSprite_Dx[sprite.dir] * AHEAD)) >> 4;
            ty = (sprite.y + sprite.yHot + dy + (doBusSprite_Dy[sprite.dir] * AHEAD)) >> 4;

            tx = clamp(tx, 0, WORLD_W - 1);
            ty = clamp(ty, 0, WORLD_H - 1);

            if (tx != otx || ty != oty) {

                z = canDriveOn(tx, ty);

                if (z == 0) {

                    /* can't drive forward into a new tile */
                    if (speed == 8) {
                        bulldozerTool(unchecked((short)tx), unchecked((short)ty));
                    }

                } else {

                    /* drive forward into a new tile */
                    if (z > 0) {
                        /* smooth */
                    } else {
                        /* bumpy */
                        dx /= 2;
                        dy /= 2;
                    }
                }
            }

            tx = (sprite.x + sprite.xHot + dx) >> 4;
            ty = (sprite.y + sprite.yHot + dy) >> 4;

            z = canDriveOn(tx, ty);
            // (the C++ code does nothing with z here)

            sprite.x += dx;
            sprite.y += dy;

            if (enableDisasters) {
                SimSprite s;
                int explode = 0;

                for (s = spriteList; s != null; s = s.next) {
                    if (sprite != s && s.frame != 0
                            && (s.type == SPRITE_BUS
                                || (s.type == SPRITE_TRAIN && s.frame != 5))
                            && checkSpriteCollision(sprite, s)) {
                        explodeSprite(s);
                        explode = 1;
                    }
                }

                if (explode != 0) {
                    explodeSprite(sprite);
                }
            }
        }

        /// <summary>Can one drive at the tile? 0 if not, 1 if you can, -1 if bumpy.</summary>
        public int canDriveOn(int x, int y)
        {
            int tile;

            if (!testBounds(x, y)) {
                return 0;
            }

            tile = map[x, y] & LOMASK;

            if ((tile >= ROADBASE && tile <= LASTROAD && tile != BRWH && tile != BRWV)
                      || tile == HRAILROAD || tile == VRAILROAD) {
                return 1;
            }

            if (tile == DIRT || tally(unchecked((short)tile))) {
                return -1;
            }

            return 0;
        }

        /// <summary>Handle explosion of a sprite (mostly due to collision).</summary>
        public void explodeSprite(SimSprite sprite)
        {
            int x, y;

            sprite.frame = 0;

            x = sprite.x + sprite.xHot;
            y = sprite.y + sprite.yHot;
            makeExplosionAt(x, y);

            x = (x >> 4);
            y = (y >> 4);

            switch (sprite.type) {

                case SPRITE_AIRPLANE:
                    sendMessage(MESSAGE_PLANE_CRASHED, unchecked((short)x), unchecked((short)y), true);
                    break;

                case SPRITE_SHIP:
                    sendMessage(MESSAGE_SHIP_CRASHED, unchecked((short)x), unchecked((short)y), true);
                    break;

                case SPRITE_TRAIN:
                    sendMessage(MESSAGE_TRAIN_CRASHED, unchecked((short)x), unchecked((short)y), true);
                    break;

                case SPRITE_HELICOPTER:
                    sendMessage(MESSAGE_HELICOPTER_CRASHED, unchecked((short)x), unchecked((short)y), true);
                    break;

                case SPRITE_BUS:
                    sendMessage(MESSAGE_TRAIN_CRASHED, unchecked((short)x), unchecked((short)y), true); /* XXX for now */
                    break;
            }

            makeSound("city", "ExplosionHigh", x, y); /* explosion */
        }

        public bool checkWet(int x)
        {
            if (x == HPOWER || x == VPOWER || x == HRAIL || x == VRAIL
                      || x == BRWH || x == BRWV) {
                return true;
            } else {
                return false;
            }
        }

        /// <summary>
        /// Destroy a map tile at pixel coordinates (ox, oy).
        /// (The C++ name is destroyMapTile; the method list in Micropolis.Fields.cs shows it as "destroyushort" by
        /// mistake.)
        /// </summary>
        public void destroyMapTile(int ox, int oy)
        {
            short t, z, x, y;

            x = unchecked((short)(ox >> 4));
            y = unchecked((short)(oy >> 4));

            if (!testBounds(x, y)) {
                return;
            }

            z = unchecked((short)map[x, y]);
            t = (short)(z & LOMASK);

            if (t >= TREEBASE) {
                if ((z & BURNBIT) == 0) {

                    if (t >= ROADBASE && t <= LASTROAD) {
                        map[x, y] = RIVER;
                    }

                    return;
                }

                if ((z & ZONEBIT) != 0) {

                    startFireInZone(x, y, z);

                    if (t > RZB) {
                        makeExplosionAt(ox, oy);
                    }
                }

                if (checkWet(t)) {
                    map[x, y] = RIVER;
                } else {
                    map[x, y] = (ushort)((doAnimation ? TINYEXP : (LASTTINYEXP - 3))
                              | BULLBIT | ANIMBIT);
                }
            }
        }

        /// <summary>Start a fire in a zone (map coordinates; ch is the map value at the zone center).</summary>
        public void startFireInZone(int Xloc, int Yloc, int ch)
        {
            short Xtem, Ytem;
            short x, y, XYmax;

            int value = rateOfGrowthMap.worldGet(Xloc, Yloc);
            value = clamp(value - 20, -200, 200);
            rateOfGrowthMap.worldSet(Xloc, Yloc, unchecked((short)value));

            ch &= LOMASK;

            if (ch < PORTBASE) {
                XYmax = 2;
            } else {
                if (ch == AIRPORT) {
                    XYmax = 5;
                } else {
                    XYmax = 4;
                }
            }

            for (x = -1; x < XYmax; x++) {
                for (y = -1; y < XYmax; y++) {

                    Xtem = unchecked((short)(Xloc + x));
                    Ytem = unchecked((short)(Yloc + y));

                    if (testBounds(Xtem, Ytem) && (map[Xtem, Ytem] & LOMASK) >= ROADBASE) {
                        map[Xtem, Ytem] = (ushort)(map[Xtem, Ytem] | BULLBIT);
                    }
                }
            }
        }

        /// <summary>Start a fire at a single tile (pixel coordinates).</summary>
        public void startFire(int x, int y)
        {
            int t, z;

            x >>= 4;
            y >>= 4;

            if (!testBounds(x, y)) {
                return;
            }

            z = map[x, y];
            t = z & LOMASK;

            if ((z & BURNBIT) == 0 && t != DIRT) {
                return;
            }

            if ((z & ZONEBIT) != 0) {
                return;
            }

            map[x, y] = randomFire();
        }

        /// <summary>Try to start a new train sprite at the given map tile.</summary>
        public void generateTrain(int x, int y)
        {
            if (totalPop > 20 && getSprite(SPRITE_TRAIN) == null && getRandom(25) == 0) {
                makeSprite(SPRITE_TRAIN, (x << 4) + TRA_GROOVE_X, (y << 4) + TRA_GROOVE_Y);
            }
        }

        /// <summary>Try to start a new bus sprite at the given map tile.</summary>
        public void generateBus(int x, int y)
        {
            if (getSprite(SPRITE_BUS) == null && getRandom(25) == 0) {
                makeSprite(SPRITE_BUS, (x << 4) + BUS_GROOVE_X, (y << 4) + BUS_GROOVE_Y);
            }
        }

        /// <summary>Try to construct a new ship sprite.</summary>
        public void generateShip()
        {
            short x, y;

            if ((getRandom16() & 3) == 0) {
                for (x = 4; x < WORLD_W - 2; x++) {
                    if (map[x, 0] == CHANNEL) {
                        makeShipHere(x, 0);
                        return;
                    }
                }
            }

            if ((getRandom16() & 3) == 0) {
                for (y = 1; y < WORLD_H - 2; y++) {
                    if (map[0, y] == CHANNEL) {
                        makeShipHere(0, y);
                        return;
                    }
                }
            }

            if ((getRandom16() & 3) == 0) {
                for (x = 4; x < WORLD_W - 2; x++) {
                    if (map[x, WORLD_H - 1] == CHANNEL) {
                        makeShipHere(x, WORLD_H - 1);
                        return;
                    }
                }
            }

            if ((getRandom16() & 3) == 0) {
                for (y = 1; y < WORLD_H - 2; y++) {
                    if (map[WORLD_W - 1, y] == CHANNEL) {
                        makeShipHere(WORLD_W - 1, y);
                        return;
                    }
                }
            }
        }

        /// <summary>Start a new ship sprite at the given map tile.</summary>
        public void makeShipHere(int x, int y)
        {
            makeSprite(SPRITE_SHIP, (x << 4) - (48 - 1), (y << 4));
        }

        /// <summary>Start a new monster sprite (or re-target the existing one).</summary>
        public void makeMonster()
        {
            int x, y, z, done = 0;
            SimSprite sprite;

            sprite = getSprite(SPRITE_MONSTER);
            if (sprite != null) {
                sprite.soundCount = 1;
                sprite.count = 1000;
                sprite.destX = pollutionMaxX << 4;
                sprite.destY = pollutionMaxY << 4;
                return;
            }

            for (z = 0; z < 300; z++) {

                x = getRandom(WORLD_W - 20) + 10;
                y = getRandom(WORLD_H - 10) + 5;

                if (map[x, y] == RIVER || map[x, y] == RIVER + BULLBIT) {
                    makeMonsterAt(x, y);
                    done = 1;
                    break;
                }
            }

            if (done == 0) {
                makeMonsterAt(60, 50);
            }
        }

        /// <summary>Start a new monster sprite at the given map tile.</summary>
        public void makeMonsterAt(int x, int y)
        {
            makeSprite(SPRITE_MONSTER, (x << 4) + 48, (y << 4));
            sendMessage(MESSAGE_MONSTER_SIGHTED, unchecked((short)(x + 5)), unchecked((short)y), true, true);
        }

        /// <summary>Ensure a helicopter sprite exists (created at pos, map coordinates).</summary>
        public void generateCopter(Position pos)
        {
            if (getSprite(SPRITE_HELICOPTER) != null) {
                return;
            }

            makeSprite(SPRITE_HELICOPTER, (pos.posX << 4), (pos.posY << 4) + 30);
        }

        /// <summary>Ensure an airplane sprite exists (created at pos, map coordinates).</summary>
        public void generatePlane(Position pos)
        {
            if (getSprite(SPRITE_AIRPLANE) != null) {
                return;
            }

            makeSprite(SPRITE_AIRPLANE, (pos.posX << 4) + 48, (pos.posY << 4) + 12);
        }

        /// <summary>Ensure a tornado sprite exists.</summary>
        public void makeTornado()
        {
            short x, y;
            SimSprite sprite;

            sprite = getSprite(SPRITE_TORNADO);
            if (sprite != null) {
                sprite.count = 200;
                return;
            }

            x = unchecked((short)(getRandom((WORLD_W << 4) - 800) + 400));
            y = unchecked((short)(getRandom((WORLD_H << 4) - 200) + 100));

            makeSprite(SPRITE_TORNADO, x, y);
            sendMessage(MESSAGE_TORNADO_SIGHTED, unchecked((short)((x >> 4) + 3)), unchecked((short)((y >> 4) + 2)),
                        true, true);
        }

        /// <summary>Construct an explosion sprite (map coordinates).</summary>
        public void makeExplosion(int x, int y)
        {
            if (testBounds(x, y)) {
                makeExplosionAt((x << 4) + 8, (y << 4) + 8);
            }
        }

        /// <summary>Construct an explosion sprite (pixel coordinates).</summary>
        public void makeExplosionAt(int x, int y)
        {
            newSprite("", SPRITE_EXPLOSION, x - 40, y - 16);
        }
    }
}
