// Translated from graph.cpp (Micropolis, GPL-3).

using System;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Copy history data to a byte array (reversed), scaling as needed.</summary>
        public void drawMonth(short[] hist, byte[] s, float scale)
        {
            int val, x;

            for (x = 0; x < 120; x++) {
                val = (int)(hist[x] * scale);
                s[119 - x] = (byte)clamp(val, 0, 255);
            }
        }

        /// <summary>Set flag that graph data has been changed.</summary>
        public void changeCensus()
        {
            censusChanged = true;
        }

        /// <summary>If graph data has changed, tell the front-end.</summary>
        public void graphDoer()
        {
            if (censusChanged) {
                callback.updateHistory();
                censusChanged = false;
            }
        }

        /// <summary>Initialize graphs.</summary>
        public void initGraphs()
        {
            if (!historyInitialized) {
                historyInitialized = true;
            }
        }

        /// <summary>Compute various max ranges of graphs.</summary>
        public void initGraphMax()
        {
            int x;

            resHist10Max = 0;
            comHist10Max = 0;
            indHist10Max = 0;

            for (x = 118; x >= 0; x--) {

                if (resHist[x] < 0) {
                    resHist[x] = 0;
                }
                if (comHist[x] < 0) {
                    comHist[x] = 0;
                }
                if (indHist[x] < 0) {
                    indHist[x] = 0;
                }

                resHist10Max = max(resHist10Max, resHist[x]);
                comHist10Max = max(comHist10Max, comHist[x]);
                indHist10Max = max(indHist10Max, indHist[x]);

            }

            graph10Max =
                max(resHist10Max,
                    max(comHist10Max,
                        indHist10Max));

            resHist120Max = 0;
            comHist120Max = 0;
            indHist120Max = 0;

            for (x = 238; x >= 120; x--) {

                if (resHist[x] < 0) {
                    resHist[x] = 0;
                }
                if (comHist[x] < 0) {
                    comHist[x] = 0;
                }
                if (indHist[x] < 0) {
                    indHist[x] = 0;
                }

                resHist120Max = max(resHist120Max, resHist[x]);
                comHist120Max = max(comHist120Max, comHist[x]);
                indHist120Max = max(indHist120Max, indHist[x]);

            }

            graph120Max =
                max(resHist120Max,
                    max(comHist120Max,
                        indHist120Max));
        }

        /// <summary>History array of a HistoryType (C++ switch duplicated in three functions).</summary>
        private short[] historyArray(int historyType)
        {
            switch (historyType) {
                case HISTORY_TYPE_RES:
                    return resHist;
                case HISTORY_TYPE_COM:
                    return comHist;
                case HISTORY_TYPE_IND:
                    return indHist;
                case HISTORY_TYPE_MONEY:
                    return moneyHist;
                case HISTORY_TYPE_CRIME:
                    return crimeHist;
                case HISTORY_TYPE_POLLUTION:
                    return pollutionHist;
                default:
                    throw new InvalidOperationException("NOT_REACHED");
            }
        }

        /// <summary>Offset of a HistoryScale in the history arrays.</summary>
        private static int historyOffset(int historyScale)
        {
            switch (historyScale) {
                case HISTORY_SCALE_SHORT:
                    return 0;
                case HISTORY_SCALE_LONG:
                    return 120;
                default:
                    throw new InvalidOperationException("NOT_REACHED");
            }
        }

        /// <summary>Minimal and maximal values of a historic graph.</summary>
        public void getHistoryRange(int historyType, int historyScale, out short minValResult, out short maxValResult)
        {
            if (historyType < 0 || historyType >= HISTORY_TYPE_COUNT
                    || historyScale < 0 || historyScale >= HISTORY_SCALE_COUNT) {
                minValResult = 0;
                maxValResult = 0;
                return;
            }

            short[] history = historyArray(historyType);
            int offset = historyOffset(historyScale);

            short minVal = 32000;
            short maxVal = -32000;

            for (int i = 0; i < HISTORY_COUNT; i++) {
                short val = history[i + offset];

                minVal = min(val, minVal);
                maxVal = max(val, maxVal);
            }

            minValResult = minVal;
            maxValResult = maxVal;
        }

        /// <summary>Get a value from the history tables.</summary>
        public short getHistory(int historyType, int historyScale, int historyIndex)
        {
            if (historyType < 0 || historyType >= HISTORY_TYPE_COUNT
                    || historyScale < 0 || historyScale >= HISTORY_SCALE_COUNT
                    || historyIndex < 0 || historyIndex >= HISTORY_COUNT) {
                return 0;
            }

            short[] history = historyArray(historyType);
            int offset = historyOffset(historyScale);

            short result = history[historyIndex + offset];
            return result;
        }

        /// <summary>Store a value into the history tables.</summary>
        public void setHistory(int historyType, int historyScale, int historyIndex, short historyValue)
        {
            if (historyType < 0 || historyType >= HISTORY_TYPE_COUNT
                    || historyScale < 0 || historyScale >= HISTORY_SCALE_COUNT
                    || historyIndex < 0 || historyIndex >= HISTORY_COUNT) {
                return;
            }

            short[] history = historyArray(historyType);
            int offset = historyOffset(historyScale);

            history[historyIndex + offset] = historyValue;
        }
    }
}
