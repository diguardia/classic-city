// Translated from random.cpp (Micropolis, GPL-3), plus the micropolis.h inlines randomFire()/randomRubble().

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Draw a random number (internal). Returns bits 8..23 of the LCG state.</summary>
        public int simRandom()
        {
            unchecked {
                // UQuad arithmetic (uint on wasm32), wraps mod 2^32.
                nextRandom = nextRandom * 1103515245u + 12345u;
                return (int)((nextRandom & 0xffff00u) >> 8);
            }
        }

        /// <summary>Random number between 0 and range (inclusive).</summary>
        public short getRandom(short range)
        {
            int maxMultiple, rnum;

            // ORIGINAL BUG: increment may overflow range (short wraps, like C++).
            range = unchecked((short)(range + 1));
            maxMultiple = 0xffff / range;
            maxMultiple *= range;

            do {
                rnum = getRandom16();
            } while (rnum >= maxMultiple);

            return unchecked((short)(rnum % range));
        }

        /// <summary>Unsigned 16 bit random number.</summary>
        public int getRandom16()
        {
            return simRandom() & 0x0000ffff;
        }

        /// <summary>Signed 16 bit random number.</summary>
        public int getRandom16Signed()
        {
            int i = getRandom16();

            if (i > 0x7fff) {
                i = 0x7fff - i;
            }

            return i;
        }

        /// <summary>Random number between 0 and limit (inclusive), biased to smaller values.</summary>
        public short getERandom(short limit)
        {
            short z = getRandom(limit);
            short x = getRandom(limit);

            return min(z, x);
        }

        /// <summary>Seed the generator from the clock (gettimeofday emulated with clockMs()).</summary>
        public void randomlySeedRandom()
        {
            long ms = clockMs();
            long tv_sec = ms / 1000;
            long tv_usec = (ms % 1000) * 1000;
            // C++: seedRandom(time.tv_usec ^ time.tv_sec); the result is truncated to int.
            seedRandom(unchecked((int)(tv_usec ^ tv_sec)));
        }

        /// <summary>Set the seed of the random number generator.</summary>
        public void seedRandom(int seed)
        {
            nextRandom = unchecked((uint)seed);
        }

        // ---- micropolis.h inlines ----

        /// <summary>Random fire tile (animated).</summary>
        public ushort randomFire()
        {
            return (ushort)((FIRE + (getRandom16() & 7)) | ANIMBIT);
        }

        /// <summary>Random rubble tile (bulldozable).</summary>
        public ushort randomRubble()
        {
            return (ushort)((RUBBLE + (getRandom16() & 3)) | BULLBIT);
        }
    }
}
