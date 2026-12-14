// Translated from traffic.cpp (Micropolis, GPL-3).
// Traffic generation: random drive from a zone perimeter road to a destination zone.

using System.Diagnostics;
using static ClassicCity.Sim.ZoneType;
using static ClassicCity.Sim.Direction2;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        private static readonly short[] trafficPerimX = { -1, 0, 1, 2, 2, 2, 1, 0, -1, -2, -2, -2 };
        private static readonly short[] trafficPerimY = { -2, -2, -2, -1, 0, 1, 2, 2, 2, 1, 0, -1 };

        // driveDone tables: commercial, industrial, residential destinations
        private static readonly ushort[] driveDoneTargetLow = { COMBASE, LHTHR, LHTHR };
        private static readonly ushort[] driveDoneTargetHigh = { NUCLEAR, PORT, COMBASE };

        /// <summary>Try to drive from (x, y) to a zone of type dest. Returns 1 on success, 0 on failure.</summary>
        public short makeTrafficAt(int x, int y, ZoneType dest)
        {
            Position pos = new Position();
            pos.posX = x;
            pos.posY = y;

            if (tryDrive(pos, dest)) { /* attempt to drive somewhere */
                addToTrafficDensityMap(); /* if sucessful, inc trafdensity */
                return 1;             /* traffic passed */
            }

            return 0;                 /* traffic failed */
        }

        /// <summary>Find a perimeter road around (x, y) and drive from it.</summary>
        public short makeTraffic(int x, int y, ZoneType dest)
        {
            Position startPos = new Position();
            startPos.posX = x;
            startPos.posY = y;
            return makeTraffic(startPos, dest);
        }

        /// <summary>Find a perimeter road around startPos and drive. 1 = passed, 0 = failed, -1 = no road.</summary>
        public short makeTraffic(Position startPos, ZoneType dest)
        {
            curMapStackPointer = 0; // Clear position stack

            Position pos = new Position(startPos);

            if (findPerimeterRoad(ref pos)) { /* look for road on zone perimeter */

                if (tryDrive(pos, dest)) { /* attempt to drive somewhere */
                    addToTrafficDensityMap(); /* if sucessful, inc trafdensity */
                    return 1;             /* traffic passed */
                }

                return 0;                 /* traffic failed */
            } else {
                return -1;                /* no road found */
            }
        }

        /// <summary>Add the saved drive positions to the traffic density map.</summary>
        public void addToTrafficDensityMap()
        {
            /* For each saved position of the drive */
            while (curMapStackPointer > 0) {

                Position pos = pullPos();
                if (pos.testBounds()) {

                    int tile = map[pos.posX, pos.posY] & LOMASK;

                    if (tile >= ROADBASE && tile < POWERBASE) {
                        SimSprite sprite;

                        // Update traffic density.
                        int traffic = trafficDensityMap.worldGet(pos.posX, pos.posY);
                        traffic += 50;
                        traffic = min(traffic, 240);
                        trafficDensityMap.worldSet(pos.posX, pos.posY, unchecked((byte)traffic));

                        // Check for heavy traffic.
                        if (traffic >= 240 && getRandom(5) == 0) {

                            trafMaxX = unchecked((short)pos.posX);
                            trafMaxY = unchecked((short)pos.posY);

                            /* Direct helicopter towards heavy traffic */
                            sprite = getSprite(SPRITE_HELICOPTER);
                            if (sprite != null && sprite.control == -1) {

                                sprite.destX = trafMaxX * 16;
                                sprite.destY = trafMaxY * 16;

                            }
                        }
                    }
                }
            }
        }

        /// <summary>Push a position on the drive stack.</summary>
        public void pushPos(Position pos)
        {
            curMapStackPointer++;
            Debug.Assert(curMapStackPointer < MAX_TRAFFIC_DISTANCE + 1);
            curMapStackXY[curMapStackPointer] = pos;
        }

        /// <summary>Pull a position from the drive stack.</summary>
        public Position pullPos()
        {
            Debug.Assert(curMapStackPointer > 0);
            curMapStackPointer--;
            return curMapStackXY[curMapStackPointer + 1];
        }

        /// <summary>Look for a road on the edges of a 3x3 zone; moves pos there if found.</summary>
        public bool findPerimeterRoad(ref Position pos)
        {
            short tx, ty;

            for (short z = 0; z < 12; z++) {

                tx = unchecked((short)(pos.posX + trafficPerimX[z]));
                ty = unchecked((short)(pos.posY + trafficPerimY[z]));

                if (testBounds(tx, ty)) {

                    if (roadTest(map[tx, ty])) {

                        pos.posX = tx;
                        pos.posY = ty;

                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Look for telecom on the edges of a zone (unused).</summary>
        public bool findPerimeterTelecom(Position pos)
        {
            short tx, ty, tile;

            for (short z = 0; z < 12; z++) {

                tx = unchecked((short)(pos.posX + trafficPerimX[z]));
                // ORIGINAL BUG: uses posX instead of posY.
                ty = unchecked((short)(pos.posX + trafficPerimY[z]));

                if (testBounds(tx, ty)) {

                    tile = (short)(map[tx, ty] & LOMASK);
                    if (tile >= TELEBASE && tile <= TELELAST) {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Try to drive to a destination zone.</summary>
        public bool tryDrive(Position startPos, ZoneType destZone)
        {
            Direction2 dirLast = DIR2_INVALID;
            Position drivePos = new Position(startPos);

            /* Maximum distance to try */
            for (short dist = 0; dist < MAX_TRAFFIC_DISTANCE; dist++) {

                Direction2 dir = tryGo(drivePos, dirLast);
                if (dir != DIR2_INVALID) { // we found a road
                    drivePos.move(dir);
                    dirLast = rotate180(dir);

                    /* Save pos every other move. */
                    if ((dist & 1) != 0) {
                        pushPos(drivePos);
                    }

                    if (driveDone(drivePos, destZone)) { // if destination is reached
                        return true; /* pass */
                    }

                } else {

                    if (curMapStackPointer > 0) { /* dead end, backup */
                        curMapStackPointer--;
                        dist = (short)(dist + 3);
                    } else {
                        return false; /* give up at start  */
                    }

                }
            }

            return false; /* gone MAX_TRAFFIC_DISTANCE */
        }

        /// <summary>Pick a road direction to go from pos (not back to dirLast).</summary>
        public Direction2 tryGo(Position pos, Direction2 dirLast)
        {
            Direction2[] directions = new Direction2[4];

            // Find connections from current position.
            Direction2 dir = DIR2_NORTH;
            int count = 0;
            for (int i = 0; i < 4; i++) {
                if (dir != dirLast && roadTest(getTileFromMap(pos, dir, DIRT))) {
                    // found a road in an allowed direction
                    directions[i] = dir;
                    count++;
                } else {
                    directions[i] = DIR2_INVALID;
                }

                dir = rotate90(dir);
            }

            if (count == 0) { // dead end
                return DIR2_INVALID;
            }

            // We have at least one way to go.

            if (count == 1) { // only one solution
                for (int i = 0; i < 4; i++) {
                    if (directions[i] != DIR2_INVALID) {
                        return directions[i];
                    }
                }
            }

            // more than one choice, draw a random number.
            int j = getRandom16() & 3;
            while (directions[j] == DIR2_INVALID) {
                j = (j + 1) & 3;
            }
            return directions[j];
        }

        /// <summary>Tile (LOMASK'ed) next to pos in direction dir, or defaultTile if off the map.</summary>
        public ushort getTileFromMap(Position pos, Direction2 dir, ushort defaultTile)
        {
            switch (dir) {

                case DIR2_NORTH:
                    if (pos.posY > 0) {
                        return (ushort)(map[pos.posX, pos.posY - 1] & LOMASK);
                    }

                    return defaultTile;

                case DIR2_EAST:
                    if (pos.posX < WORLD_W - 1) {
                        return (ushort)(map[pos.posX + 1, pos.posY] & LOMASK);
                    }

                    return defaultTile;

                case DIR2_SOUTH:
                    if (pos.posY < WORLD_H - 1) {
                        return (ushort)(map[pos.posX, pos.posY + 1] & LOMASK);
                    }

                    return defaultTile;

                case DIR2_WEST:
                    if (pos.posX > 0) {
                        return (ushort)(map[pos.posX - 1, pos.posY] & LOMASK);
                    }

                    return defaultTile;

                default:
                    return defaultTile;

            }
        }

        /// <summary>Has the drive reached a zone of type destZone?</summary>
        public bool driveDone(Position pos, ZoneType destZone)
        {
            Debug.Assert((int)ZT_NUM_DESTINATIONS == driveDoneTargetLow.Length);
            Debug.Assert((int)ZT_NUM_DESTINATIONS == driveDoneTargetHigh.Length);

            ushort l = driveDoneTargetLow[(int)destZone]; // Lowest acceptable tile value
            ushort h = driveDoneTargetHigh[(int)destZone]; // Highest acceptable tile value

            if (pos.posY > 0) {
                int z = map[pos.posX, pos.posY - 1] & LOMASK;
                if (z >= l && z <= h) {
                    return true;
                }
            }

            if (pos.posX < (WORLD_W - 1)) {
                int z = map[pos.posX + 1, pos.posY] & LOMASK;
                if (z >= l && z <= h) {
                    return true;
                }
            }

            if (pos.posY < (WORLD_H - 1)) {
                int z = map[pos.posX, pos.posY + 1] & LOMASK;
                if (z >= l && z <= h) {
                    return true;
                }
            }

            if (pos.posX > 0) {
                int z = map[pos.posX - 1, pos.posY] & LOMASK;
                if (z >= l && z <= h) {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Can traffic drive on this tile (road or rail, not power line)?</summary>
        public bool roadTest(ushort mv)
        {
            int tile = mv & LOMASK;

            if (tile < ROADBASE || tile > LASTRAIL) {
                return false;
            }

            if (tile >= POWERBASE && tile < LASTPOWER) {
                return false;
            }

            return true;
        }
    }
}
