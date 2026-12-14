// Translated from utilities.cpp (Micropolis, GPL-3).

using System.Diagnostics;
using System.Text;
using static ClassicCity.Sim.GameLevel;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Format a string of digits as dollars with thousands separators ("$1,234").</summary>
        public string makeDollarDecimalStr(string numStr)
        {
            short leftMostSet;
            short numOfDigits;
            short numOfCommas;
            short numIndex = 0;
            short x;

            numOfDigits = unchecked((short)numStr.Length);

            StringBuilder dollarStr = new StringBuilder();

            dollarStr.Append('$');

            if (numOfDigits == 1) {
                dollarStr.Append(numStr[0]);
                return dollarStr.ToString();
            } else if (numOfDigits == 2) {
                dollarStr.Append(numStr[0]);
                dollarStr.Append(numStr[1]);
                return dollarStr.ToString();
            } else if (numOfDigits == 3) {
                dollarStr.Append(numStr[0]);
                dollarStr.Append(numStr[1]);
                dollarStr.Append(numStr[2]);
                return dollarStr.ToString();
            } else {
                leftMostSet = (short)(numOfDigits % 3);

                if (leftMostSet == 0) {
                    leftMostSet = 3;
                }

                numOfCommas = (short)((numOfDigits - 1) / 3);

                // (C++ also computes an unused numOfChars.)

                for (x = 1; x <= leftMostSet; x++) {
                    dollarStr.Append(numStr[numIndex++]);
                }

                for (x = 1; x <= numOfCommas; x++) {
                    dollarStr.Append(',');
                    dollarStr.Append(numStr[numIndex++]);
                    dollarStr.Append(numStr[numIndex++]);
                    dollarStr.Append(numStr[numIndex++]);
                }

            }

            // ORIGINAL BUG: an empty numStr reads past the end in C++ (UB); here it throws.
            return dollarStr.ToString();
        }

        /// <summary>Pause the simulation.</summary>
        public void pause()
        {
            if (!simPaused) {
                simPausedSpeed = simSpeedMeta;
                setSpeed(0);
                simPaused = true;
            }

            // Call back even if the state did not change.
            callback.updatePaused(simPaused);
        }

        /// <summary>Resume the simulation after pausing it.</summary>
        public void resume()
        {
            if (simPaused) {
                simPaused = false;
                setSpeed((short)simPausedSpeed);
            }

            // Call back even if the state did not change.
            callback.updatePaused(simPaused);
        }

        public void setSpeed(short speed)
        {
            if (speed < 0) {
                speed = 0;
            } else if (speed > 3) {
                speed = 3;
            }

            simSpeedMeta = speed;

            if (simPaused) {
                simPausedSpeed = simSpeedMeta;
                speed = 0;
            }

            simSpeed = speed;

            callback.updateSpeed(speed);
        }

        public void setPasses(int passes)
        {
            simPasses = passes;
            simPass = 0;
            callback.updatePasses(passes);
        }

        /// <summary>Set the game level and initial funds.</summary>
        public void setGameLevelFunds(GameLevel level)
        {
            switch (level) {

                default:
                case LEVEL_EASY:
                    setFunds(20000);
                    setGameLevel(LEVEL_EASY);
                    break;

                case LEVEL_MEDIUM:
                    setFunds(10000);
                    setGameLevel(LEVEL_MEDIUM);
                    break;

                case LEVEL_HARD:
                    setFunds(5000);
                    setGameLevel(LEVEL_HARD);
                    break;

            }
        }

        /// <summary>Set/change the game level.</summary>
        public void setGameLevel(GameLevel level)
        {
            Debug.Assert(level >= LEVEL_FIRST && level <= LEVEL_LAST);
            gameLevel = level;
            updateGameLevel();
        }

        /// <summary>Report to the front-end that a new game level has been set.</summary>
        public void updateGameLevel()
        {
            callback.updateGameLevel((int)gameLevel);
        }

        /// <summary>Set the city name, replacing every non-alphanumeric char with '_'.</summary>
        public void setCityName(string name)
        {
            // C++ works on the UTF-8 bytes of std::string with isalnum (C locale): every byte that is not
            // [A-Za-z0-9] (including each byte of a multi-byte character) becomes '_'.
            byte[] bytes = Encoding.UTF8.GetBytes(name);
            StringBuilder cleanName = new StringBuilder(bytes.Length);
            int i;
            int n = bytes.Length;

            for (i = 0; i < n; i++) {
                byte ch = bytes[i];
                bool alnum = (ch >= (byte)'0' && ch <= (byte)'9')
                          || (ch >= (byte)'A' && ch <= (byte)'Z')
                          || (ch >= (byte)'a' && ch <= (byte)'z');
                cleanName.Append(alnum ? (char)ch : '_');
            }

            setCleanCityName(cleanName.ToString());
        }

        /// <summary>Set the name of the city.</summary>
        public void setCleanCityName(string name)
        {
            cityName = name;
            callback.updateCityName(cityName);
        }

        public void setYear(int year)
        {
            // Must prevent year from going negative, since it screws up the non-floored modulo arithmetic.
            if (year < startingYear) {
                year = startingYear;
            }

            year = (year - startingYear) - (cityTime / 48);
            cityTime += year * 48;
            doTimeStuff();
        }

        /// <summary>The current game year.</summary>
        public int currentYear()
        {
            return (cityTime / 48) + startingYear;
        }

        /// <summary>Notify the user interface to start a new game.</summary>
        public void doNewGame()
        {
            callback.newGame();
        }

        public void setEnableDisasters(bool value)
        {
            enableDisasters = value;
            mustUpdateOptions = true;
        }

        public void setAutoBudget(bool value)
        {
            autoBudget = value;
            mustUpdateOptions = true;
        }

        public void setAutoBulldoze(bool value)
        {
            autoBulldoze = value;
            mustUpdateOptions = true;
        }

        public void setAutoGoto(bool value)
        {
            autoGoto = value;
            mustUpdateOptions = true;
        }

        public void setEnableSound(bool value)
        {
            enableSound = value;
            mustUpdateOptions = true;
        }

        public void setDoAnimation(bool value)
        {
            doAnimation = value;
            mustUpdateOptions = true;
        }

        public void setDoMessages(bool value)
        {
            doMessages = value;
            mustUpdateOptions = true;
        }

        public void setDoNotices(bool value)
        {
            doNotices = value;
            mustUpdateOptions = true;
        }

        /// <summary>Residential, commercial and industrial demands, from -1 to 1.</summary>
        public void getDemands(out float resDemandResult, out float comDemandResult, out float indDemandResult)
        {
            resDemandResult = (float)resValve / (float)RES_VALVE_RANGE;
            comDemandResult = (float)comValve / (float)COM_VALVE_RANGE;
            indDemandResult = (float)indValve / (float)IND_VALVE_RANGE;
        }
    }
}
