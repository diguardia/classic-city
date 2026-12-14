// Translated from fileio.cpp (Micropolis, GPL-3).
//
// .cty format: a stream of big-endian 16-bit words:
//   resHist, comHist, indHist, crimeHist, pollutionHist, moneyHist (240 shorts each), miscHist (120 shorts),
//   map (WORLD_W * WORLD_H shorts, linear order x * WORLD_H + y), and optionally mop (same size).
// The C++ code reads the words into host memory and byte-swaps them on little-endian hosts (WASM included), so the
// in-memory short values equal the big-endian file words; this file decodes big-endian directly to the same values.
// 32-bit values stored in miscHist short pairs are read the way a little-endian host reads `*(Quad *)(miscHist + i)`
// (low word = miscHist[i], high word = miscHist[i + 1]), followed by HALF_SWAP_LONGS where C++ does it.
//
// The C++ FILE* API is replaced by streams. Entry points:
//   loadCity(path) / loadCityFromBytes(bytes, filename)   load a city and start it (C++ loadCity)
//   loadFile(path) / loadFileFromBytes(bytes)              load and init without the city name / callbacks
//   loadFileData(path) / loadFileDataFromBytes(bytes) / loadFileDataFromStream(stream)   raw data only
//   saveFile(path) / saveFileToStream(stream) / saveCityToBytes(out bytes)              raw save
//   saveCity() / saveCityAs(path)                          C++ behavior with callbacks
//   loadScenario(s) reads "cities/scenario_xxx.cty" through resourceLoader (or the file system if it is null).

using System;
using System.IO;
using static ClassicCity.Sim.Scenario;
using static ClassicCity.Sim.GameLevel;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>
        /// Loads a resource file by relative name (e.g. "cities/scenario_dullsville.cty"); used by loadScenario.
        /// Returns null if the resource does not exist. When this field is null, the file system is used (path
        /// relative to the current directory).
        /// </summary>
        public Func<string, byte[]> resourceLoader;

        // ---------------------------------------------------------------------------------------------------------
        // Low level helpers (C++ static functions load_short/save_short/swap_shorts/half_swap_longs).
        // ---------------------------------------------------------------------------------------------------------

        /// <summary>Read exactly count bytes (fewer only at end of stream). Returns the number of bytes read.</summary>
        private static int fileIoReadFully(Stream f, byte[] buffer, int count)
        {
            int total = 0;
            while (total < count) {
                int n = f.Read(buffer, total, count - total);
                if (n <= 0) {
                    break;
                }
                total += n;
            }
            return total;
        }

        /// <summary>
        /// C++ load_short: read len shorts (file big-endian) into buf[0..len). On a short read, C++ fread has
        /// already stored the complete shorts it got without swapping them; same here.
        /// </summary>
        private static bool load_short(short[] buf, int len, Stream f)
        {
            byte[] bytes = new byte[len * 2];
            int got = fileIoReadFully(f, bytes, bytes.Length);

            if (got != bytes.Length) {
                for (int i = 0; i < got / 2; i++) {
                    // Host (little-endian) order, not swapped.
                    buf[i] = unchecked((short)(bytes[2 * i] | (bytes[2 * i + 1] << 8)));
                }
                return false;
            }

            for (int i = 0; i < len; i++) {
                buf[i] = unchecked((short)((bytes[2 * i] << 8) | bytes[2 * i + 1]));  /* file big-endian -> host */
            }

            return true;
        }

        /// <summary>C++ load_short over a whole tile map, in linear order x * WORLD_H + y.</summary>
        private static bool load_short(ushort[,] tiles, Stream f)
        {
            int len = WORLD_W * WORLD_H;
            byte[] bytes = new byte[len * 2];
            int got = fileIoReadFully(f, bytes, bytes.Length);
            bool complete = got == bytes.Length;
            int count = complete ? len : got / 2;

            for (int i = 0; i < count; i++) {
                int x = i / WORLD_H;
                int y = i % WORLD_H;
                if (complete) {
                    tiles[x, y] = (ushort)((bytes[2 * i] << 8) | bytes[2 * i + 1]);
                } else {
                    tiles[x, y] = (ushort)(bytes[2 * i] | (bytes[2 * i + 1] << 8));
                }
            }

            return complete;
        }

        /// <summary>C++ save_short: write len shorts as big-endian words. Memory is left unchanged.</summary>
        private static bool save_short(short[] buf, int len, Stream f)
        {
            byte[] bytes = new byte[len * 2];
            for (int i = 0; i < len; i++) {
                bytes[2 * i] = (byte)((buf[i] >> 8) & 0xFF);
                bytes[2 * i + 1] = (byte)(buf[i] & 0xFF);
            }
            try {
                f.Write(bytes, 0, bytes.Length);
            } catch (IOException) {
                return false;
            }
            return true;
        }

        /// <summary>C++ save_short over a whole tile map, in linear order x * WORLD_H + y.</summary>
        private static bool save_short(ushort[,] tiles, Stream f)
        {
            byte[] bytes = new byte[WORLD_W * WORLD_H * 2];
            int i = 0;
            for (int x = 0; x < WORLD_W; x++) {
                for (int y = 0; y < WORLD_H; y++) {
                    ushort v = tiles[x, y];
                    bytes[i++] = (byte)(v >> 8);
                    bytes[i++] = (byte)(v & 0xFF);
                }
            }
            try {
                f.Write(bytes, 0, bytes.Length);
            } catch (IOException) {
                return false;
            }
            return true;
        }

        /// <summary>C++ HALF_SWAP_LONGS on one 32-bit value (little-endian host): swap its 16-bit halves.</summary>
        private static int half_swap_long(int l)
        {
            uint u = unchecked((uint)l);
            return unchecked((int)(((u & 0x0000ffffu) << 16) | ((u & 0xffff0000u) >> 16)));
        }

        /// <summary>C++ `*(Quad *)(miscHist + index)` on a little-endian host.</summary>
        private int readMiscHistQuad(int index)
        {
            return unchecked((int)((uint)(ushort)miscHist[index] | ((uint)(ushort)miscHist[index + 1] << 16)));
        }

        /// <summary>C++ `*(Quad *)(miscHist + index) = n` on a little-endian host.</summary>
        private void writeMiscHistQuad(int index, int n)
        {
            miscHist[index] = unchecked((short)(n & 0xffff));
            miscHist[index + 1] = unchecked((short)((uint)n >> 16));
        }

        // ---------------------------------------------------------------------------------------------------------
        // Loading
        // ---------------------------------------------------------------------------------------------------------

        /// <summary>Load the raw city data (histories, map, optional mop) from a file.</summary>
        public bool loadFileData(string filename)
        {
            FileStream f;

            // Open the file; open() failed: report failure.
            try {
                f = new FileStream(filename, FileMode.Open, FileAccess.Read);
            } catch (Exception) {
                return false;
            }

            using (f) {
                return loadFileDataFromStream(f);
            }
        }

        /// <summary>loadFileData from an in-memory .cty file.</summary>
        public bool loadFileDataFromBytes(byte[] data)
        {
            using (MemoryStream f = new MemoryStream(data, false)) {
                return loadFileDataFromStream(f);
            }
        }

        /// <summary>loadFileData from a stream (read from its start if seekable, else from the current position).</summary>
        public bool loadFileDataFromStream(Stream f)
        {
            if (!f.CanSeek) {
                MemoryStream copy = new MemoryStream();
                f.CopyTo(copy);
                copy.Position = 0;
                f = copy;
            }

            long size = f.Length;
            f.Seek(0L, SeekOrigin.Begin);

            int mapSizeShort = // 12000
                WORLD_W * WORLD_H;
            int mapSize = // 24000
                mapSizeShort * 2;
            int historySize = // 3120
                (6 * HISTORY_LENGTH) +
                MISC_HISTORY_LENGTH;
            int mapFileSize = // 27120
                historySize + mapSize;
            int mopFileSize = // 51120
                historySize + mapSize + mapSize;
            bool hasMop =
                size == mopFileSize;
            bool isValid =
                hasMop || (size == mapFileSize);

            bool result =
                isValid &&
                load_short(resHist, HISTORY_LENGTH / 2, f) &&
                load_short(comHist, HISTORY_LENGTH / 2, f) &&
                load_short(indHist, HISTORY_LENGTH / 2, f) &&
                load_short(crimeHist, HISTORY_LENGTH / 2, f) &&
                load_short(pollutionHist, HISTORY_LENGTH / 2, f) &&
                load_short(moneyHist, HISTORY_LENGTH / 2, f) &&
                load_short(miscHist, MISC_HISTORY_LENGTH / 2, f) &&
                // Map memory order is map[x][y], linear index x * WORLD_H + y.
                load_short(map, f) &&
                (hasMop
                    ? load_short(mop, f)
                    : true);

            if (!hasMop) {
                Array.Clear(mop, 0, mop.Length);
            }

            return result;
        }

        /// <summary>Load a file, and initialize the game variables.</summary>
        public bool loadFile(string filename)
        {
            if (!loadFileData(filename)) {
                return false;
            }

            loadFileInitGame();
            return true;
        }

        /// <summary>loadFile from an in-memory .cty file.</summary>
        public bool loadFileFromBytes(byte[] data)
        {
            if (!loadFileDataFromBytes(data)) {
                return false;
            }

            loadFileInitGame();
            return true;
        }

        /// <summary>Second half of C++ loadFile(): initialize the game from the loaded data.</summary>
        private void loadFileInitGame()
        {
            int n;

            // 32-bit miscHist fields are pairs of big-endian 16-bit words: funds (50/51), cityTime (8/9), and the
            // fixed-point funding percentages (58/59, 60/61, 62/63) as int(percent * 65536).

            n = readMiscHistQuad(50);
            n = half_swap_long(n);
            setFunds(n);

            n = readMiscHistQuad(8);
            n = half_swap_long(n);
            cityTime = n;

            setAutoBulldoze(miscHist[52] != 0);   // flag for autoBulldoze
            setAutoBudget(miscHist[53] != 0);     // flag for autoBudget
            setAutoGoto(miscHist[54] != 0);       // flag for auto-goto
            setEnableSound(miscHist[55] != 0);    // flag for the sound on/off
            setCityTax(miscHist[56]);
            //setSpeed(miscHist[57]);
            setSpeed(3); // Naw let's reset the speed to 3 after loading a city.
            changeCensus();
            mustUpdateOptions = true;

            n = readMiscHistQuad(58);
            n = half_swap_long(n);
            policePercent = ((float)n) / ((float)65536);

            n = readMiscHistQuad(60);
            n = half_swap_long(n);
            firePercent = (float)n / (float)65536.0;

            n = readMiscHistQuad(62);
            n = half_swap_long(n);
            roadPercent = (float)n / (float)65536.0;

            // ORIGINAL BUG: the percentages are computed again WITHOUT the half swap, overwriting the correct values
            // above with word-swapped ones (the following initFundingLevel() call resets them anyway).
            policePercent =
                (float)(readMiscHistQuad(58)) /
                (float)65536.0;   /* and 59 */
            firePercent =
                (float)(readMiscHistQuad(60)) /
                (float)65536.0;   /* and 61 */
            roadPercent =
                (float)(readMiscHistQuad(62)) /
                (float)65536.0;   /* and 63 */

            cityTime = max(0, cityTime);

            // If the tax is nonsensical, set it to a reasonable value.
            if (cityTax > 20 || cityTax < 0) {
                setCityTax(7);
            }

            // If the speed is nonsensical, set it to a reasonable value.
            if (simSpeed < 0 || simSpeed > 3) {
                simSpeed = 3;
            }

            setSpeed(simSpeed);
            setPasses(1);
            initFundingLevel();

            // Set the scenario id to 0.
            initWillStuff();
            scenario = SC_NONE;
            initSimLoad = 1;
            doInitialEval = false;
            doSimInit();
            invalidateMaps();
        }

        // ---------------------------------------------------------------------------------------------------------
        // Saving
        // ---------------------------------------------------------------------------------------------------------

        /// <summary>Save a game to disk.</summary>
        public bool saveFile(string filename)
        {
            FileStream f;

            try {
                f = new FileStream(filename, FileMode.Create, FileAccess.Write);
            } catch (Exception) {
                return false;
            }

            using (f) {
                return saveFileToStream(f);
            }
        }

        /// <summary>Save the game (.cty format, with mop) into a byte array. Same side effects as saveFile.</summary>
        public bool saveCityToBytes(out byte[] data)
        {
            using (MemoryStream f = new MemoryStream()) {
                bool result = saveFileToStream(f);
                data = f.ToArray();
                return result;
            }
        }

        /// <summary>Save the game (.cty format, with mop) to a stream. Updates miscHist like C++ saveFile.</summary>
        public bool saveFileToStream(Stream f)
        {
            int n;

            // Store 32-bit values back into miscHist as big-endian word pairs.

            n = totalFunds;
            n = half_swap_long(n);
            writeMiscHistQuad(50, n);

            n = cityTime;
            n = half_swap_long(n);
            writeMiscHistQuad(8, n);

            miscHist[52] = (short)(autoBulldoze ? 1 : 0);   // flag for autoBulldoze
            miscHist[53] = (short)(autoBudget ? 1 : 0);     // flag for autoBudget
            miscHist[54] = (short)(autoGoto ? 1 : 0);       // flag for auto-goto
            miscHist[55] = (short)(enableSound ? 1 : 0);    // flag for the sound on/off
            miscHist[57] = simSpeed;
            miscHist[56] = cityTax;        /* post release */

            n = (int)(policePercent * 65536);
            n = half_swap_long(n);
            writeMiscHistQuad(58, n);

            n = (int)(firePercent * 65536);
            n = half_swap_long(n);
            writeMiscHistQuad(60, n);

            n = (int)(roadPercent * 65536);
            n = half_swap_long(n);
            writeMiscHistQuad(62, n);

            bool result =
                save_short(resHist, HISTORY_LENGTH / 2, f) &&
                save_short(comHist, HISTORY_LENGTH / 2, f) &&
                save_short(indHist, HISTORY_LENGTH / 2, f) &&
                save_short(crimeHist, HISTORY_LENGTH / 2, f) &&
                save_short(pollutionHist, HISTORY_LENGTH / 2, f) &&
                save_short(moneyHist, HISTORY_LENGTH / 2, f) &&
                save_short(miscHist, MISC_HISTORY_LENGTH / 2, f) &&
                // Map in the engine's native linear order: map[x][y], linear index x * WORLD_H + y.
                save_short(map, f) &&
                save_short(mop, f);

            return result;
        }

        // ---------------------------------------------------------------------------------------------------------
        // Scenarios
        // ---------------------------------------------------------------------------------------------------------

        /// <summary>Load a scenario. s cannot be SC_NONE (falls back to Dullsville).</summary>
        public void loadScenario(Scenario s)
        {
            // C++ initializes these std::strings from NULL (undefined behavior); all paths assign them below.
            string name = "";
            string fname = "";

            cityFileName = "";

            setGameLevel(LEVEL_EASY);

            if (s < SC_DULLSVILLE || s > SC_RIO) {
                s = SC_DULLSVILLE;
            }

            switch (s) {
                case SC_DULLSVILLE:
                    name = "Dullsville";
                    fname = "cities/scenario_dullsville.cty";
                    scenario = SC_DULLSVILLE;
                    cityTime = ((1900 - 1900) * 48) + 2;
                    setFunds(5000);
                    break;
                case SC_SAN_FRANCISCO:
                    name = "San Francisco";
                    fname = "cities/scenario_san_francisco.cty";
                    scenario = SC_SAN_FRANCISCO;
                    cityTime = ((1906 - 1900) * 48) + 2;
                    setFunds(20000);
                    break;
                case SC_HAMBURG:
                    name = "Hamburg";
                    fname = "cities/scenario_hamburg.cty";
                    scenario = SC_HAMBURG;
                    cityTime = ((1944 - 1900) * 48) + 2;
                    setFunds(20000);
                    break;
                case SC_BERN:
                    name = "Bern";
                    fname = "cities/scenario_bern.cty";
                    scenario = SC_BERN;
                    cityTime = ((1965 - 1900) * 48) + 2;
                    setFunds(20000);
                    break;
                case SC_TOKYO:
                    name = "Tokyo";
                    fname = "cities/scenario_tokyo.cty";
                    scenario = SC_TOKYO;
                    cityTime = ((1957 - 1900) * 48) + 2;
                    setFunds(20000);
                    break;
                case SC_DETROIT:
                    name = "Detroit";
                    fname = "cities/scenario_detroit.cty";
                    scenario = SC_DETROIT;
                    cityTime = ((1972 - 1900) * 48) + 2;
                    setFunds(20000);
                    break;
                case SC_BOSTON:
                    name = "Boston";
                    fname = "cities/scenario_boston.cty";
                    scenario = SC_BOSTON;
                    cityTime = ((2010 - 1900) * 48) + 2;
                    setFunds(20000);
                    break;
                case SC_RIO:
                    name = "Rio de Janeiro";
                    fname = "cities/scenario_rio_de_janeiro.cty";
                    scenario = SC_RIO;
                    cityTime = ((2047 - 1900) * 48) + 2;
                    setFunds(20000);
                    break;
                default:
                    throw new InvalidOperationException("NOT_REACHED: loadScenario");
            }

            setCleanCityName(name);
            setSpeed(3);
            setCityTax(7);

            // The result is ignored, as in C++.
            loadScenarioFileData(fname);

            initWillStuff();
            initFundingLevel();
            updateFunds();
            invalidateMaps();
            initSimLoad = 1;
            doInitialEval = false;
            doSimInit();
            didLoadScenario((int)s, name, fname);
        }

        /// <summary>loadFileData for a scenario resource, through resourceLoader when set.</summary>
        private bool loadScenarioFileData(string fname)
        {
            if (resourceLoader == null) {
                return loadFileData(fname);
            }

            byte[] data = resourceLoader(fname);
            if (data == null) {
                return false;  // like a failed fopen(): nothing is touched
            }

            return loadFileDataFromBytes(data);
        }

        /// <summary>Report to the front-end that the scenario was loaded.</summary>
        public void didLoadScenario(int s, string name, string fname)
        {
            callback.didLoadScenario(name, fname);
        }

        // ---------------------------------------------------------------------------------------------------------
        // Cities
        // ---------------------------------------------------------------------------------------------------------

        /// <summary>
        /// City name from a file name: the part between the last '/' and the last '.'.
        /// ORIGINAL BUG (documented in C++): if the last '.' is before the last '/', the size_t length wraps and
        /// substr() returns everything after the slash. Only '/' is a separator.
        /// </summary>
        private static string cityNameFromFileName(string fileName)
        {
            int lastSlash = fileName.LastIndexOf('/');
            int pos = (lastSlash < 0) ? 0 : lastSlash + 1;

            int lastDot = fileName.LastIndexOf('.');
            int last = (lastDot < 0) ? fileName.Length : lastDot;

            if (last < pos) {
                return fileName.Substring(pos);
            }
            return fileName.Substring(pos, last - pos);
        }

        /// <summary>Try to load a new game from disk.</summary>
        public bool loadCity(string filename)
        {
            return loadCityFinish(loadFile(filename), filename);
        }

        /// <summary>
        /// Same as loadCity, but the .cty file contents come from memory. filename is used for the city name and
        /// the callbacks, as in loadCity.
        /// </summary>
        public bool loadCityFromBytes(byte[] data, string filename)
        {
            return loadCityFinish(loadFileFromBytes(data), filename);
        }

        /// <summary>Rest of C++ loadCity() after loadFile().</summary>
        private bool loadCityFinish(bool loaded, string filename)
        {
            if (loaded) {

                cityFileName = filename;

                string newCityName = cityNameFromFileName(cityFileName);
                setCityName(newCityName);

                doSimInit();

                didLoadCity(filename);

                return true;

            } else {

                didntLoadCity(filename);

                return false;
            }
        }

        /// <summary>Report to the frontend that the game was successfully loaded.</summary>
        public void didLoadCity(string filename)
        {
            callback.didLoadCity(filename);
        }

        /// <summary>Report to the frontend that the game failed to load.</summary>
        public void didntLoadCity(string msg)
        {
            callback.didntLoadCity(msg);
        }

        /// <summary>
        /// Try to save the game. With a file name it only asks the front-end (saveCityAs callback); without one,
        /// saveFile("") fails and didntSaveCity is reported (as in C++).
        /// </summary>
        public void saveCity()
        {
            if (cityFileName.Length > 0) {

                doSaveCityAs(cityFileName);

            } else {
                if (saveFile(cityFileName)) {

                    didSaveCity(cityFileName);

                } else {

                    didntSaveCity(cityFileName);
                }
            }
        }

        /// <summary>Report to the frontend that the city is being saved.</summary>
        public void doSaveCityAs(string filename)
        {
            callback.saveCityAs(filename);
        }

        /// <summary>Report to the frontend that the city was saved successfully.</summary>
        public void didSaveCity(string filename)
        {
            callback.didSaveCity(filename);
        }

        /// <summary>Report to the frontend that the city could not be saved.</summary>
        public void didntSaveCity(string msg)
        {
            callback.didntSaveCity(msg);
        }

        /// <summary>Save the city under a new file name.</summary>
        public void saveCityAs(string filename)
        {
            cityFileName = filename;

            if (saveFile(cityFileName)) {

                string newCityName = cityNameFromFileName(cityFileName);

                setCityName(newCityName);

                // Note: C++ reports cityName here, not the file name.
                didSaveCity(cityName);

            } else {

                didntSaveCity(cityFileName);
            }
        }
    }
}
