// Translated from power.cpp (Micropolis, GPL-3).
// Power distribution: flood fill from the power plants over conductive tiles.

using System.Diagnostics;
using static ClassicCity.Sim.Direction2;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Number of tiles that a coal power plant can supply power to.</summary>
        private const int COAL_POWER_STRENGTH = 700;

        /// <summary>Number of tiles that a nuclear power plant can supply power to.</summary>
        private const int NUCLEAR_POWER_STRENGTH = 2000;

        /// <summary>Check at pos for a power-less conducting tile in direction testDir.</summary>
        public bool testForConductive(Position pos, Direction2 testDir)
        {
            Position movedPos = pos;

            if (movedPos.move(testDir)) {
                if ((map[movedPos.posX, movedPos.posY] & CONDBIT) == CONDBIT) {
                    if (powerGridMap.worldGet(movedPos.posX, movedPos.posY) == 0) {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Scan the map for powered tiles and copy them to powerGridMap.</summary>
        public void doPowerScan()
        {
            Direction2 anyDir, dir;
            int conNum;

            // Clear power map.
            powerGridMap.clear();

            // Power that the combined coal and nuclear power plants can deliver.
            int maxPower = coalPowerPop * COAL_POWER_STRENGTH +
                           nuclearPowerPop * NUCLEAR_POWER_STRENGTH;

            int numPower = 0; // Amount of power used.

            while (powerStackPointer > 0) {
                Position pos = pullPowerStack();
                anyDir = DIR2_INVALID;
                do {
                    numPower++;
                    if (numPower > maxPower) {
                        sendMessage(MESSAGE_NOT_ENOUGH_POWER);
                        return;
                    }
                    if (anyDir != DIR2_INVALID) {
                        pos.move(anyDir);
                    }
                    powerGridMap.worldSet(pos.posX, pos.posY, 1);
                    conNum = 0;
                    dir = DIR2_BEGIN;
                    while (dir < DIR2_END && conNum < 2) {
                        if (testForConductive(pos, dir)) {
                            conNum++;
                            anyDir = dir;
                        }
                        dir = increment90(dir);
                    }
                    if (conNum > 1) {
                        pushPowerStack(pos);
                    }
                } while (conNum != 0);
            }
        }

        /// <summary>Push pos onto the power stack if there is room.</summary>
        public void pushPowerStack(Position pos)
        {
            if (powerStackPointer < (POWER_STACK_SIZE - 2)) {
                powerStackPointer++;
                powerStackXY[powerStackPointer] = pos;
            }
        }

        /// <summary>Pull a position from the power stack. Stack must be non-empty.</summary>
        public Position pullPowerStack()
        {
            Debug.Assert(powerStackPointer > 0);
            powerStackPointer--;
            return powerStackXY[powerStackPointer + 1];
        }
    }
}
