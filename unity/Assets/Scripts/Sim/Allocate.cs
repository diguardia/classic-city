// Translated from allocate.cpp (Micropolis, GPL-3).
// mapBase/mopBase do not exist in C#: map/mop are the storage.

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Allocate and initialize arrays for the maps.</summary>
        public void initMapArrays()
        {
            if (map == null) {
                map = new ushort[WORLD_W, WORLD_H];
            }

            if (mop == null) {
                mop = new ushort[WORLD_W, WORLD_H];
            }

            // C++ allocates HISTORY_LENGTH bytes (uninitialized) every call; C# zero-fills.
            resHist = new short[HISTORY_LENGTH / 2];
            comHist = new short[HISTORY_LENGTH / 2];
            indHist = new short[HISTORY_LENGTH / 2];
            moneyHist = new short[HISTORY_LENGTH / 2];
            pollutionHist = new short[HISTORY_LENGTH / 2];
            crimeHist = new short[HISTORY_LENGTH / 2];
            miscHist = new short[MISC_HISTORY_LENGTH / 2];
        }

        /// <summary>Free all map arrays.</summary>
        public void destroyMapArrays()
        {
            map = null;
            mop = null;

            populationDensityMap.clear();
            trafficDensityMap.clear();
            pollutionDensityMap.clear();
            landValueMap.clear();
            crimeRateMap.clear();

            tempMap1.clear();
            tempMap2.clear();
            tempMap3.clear();

            terrainDensityMap.clear();

            resHist = null;
            comHist = null;
            indHist = null;
            moneyHist = null;
            pollutionHist = null;
            crimeHist = null;
            miscHist = null;
        }
    }
}
