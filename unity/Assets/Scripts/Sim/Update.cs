// Translated from update.cpp (Micropolis, GPL-3).

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        public void doUpdateHeads()
        {
            showValves();
            doTimeStuff();
            reallyUpdateFunds();
            updateOptions();
        }

        public void updateMaps()
        {
            invalidateMaps();
            doUpdateHeads();
        }

        public void updateGraphs()
        {
            changeCensus();
        }

        public void updateEvaluation()
        {
            changeEval();
        }

        public void updateHeads()
        {
            mustUpdateFunds = true;
            valveFlag = true;
            cityTimeLast = cityYearLast = cityMonthLast = totalFundsLast =
              resLast = comLast = indLast = -999999;
            doUpdateHeads();
        }

        /// <summary>Set a flag that the funds display is out of date.</summary>
        public void updateFunds()
        {
            mustUpdateFunds = true;
        }

        public void reallyUpdateFunds()
        {
            if (!mustUpdateFunds) {
                return;
            }

            mustUpdateFunds = false;

            if (totalFunds != totalFundsLast) {
                totalFundsLast = totalFunds;
                callback.updateFunds(totalFunds);
            }
        }

        public void doTimeStuff()
        {
            updateDate();
        }

        /// <summary>Update the city date. ORIGINAL BUG (documented in C++): the message sent is wrong.</summary>
        public void updateDate()
        {
            int megalinium = 1000000;

            cityTimeLast = cityTime >> 2;

            cityYear = ((int)cityTime / 48) + (int)startingYear;
            cityMonth = ((int)cityTime % 48) >> 2;

            if (cityYear >= megalinium) {
                setYear(startingYear);
                cityYear = startingYear;
                // ORIGINAL BUG: sends MESSAGE_NOT_ENOUGH_POWER on year overflow.
                sendMessage(MESSAGE_NOT_ENOUGH_POWER, NOWHERE, NOWHERE, true);
            }

            if ((cityYearLast != cityYear) ||
                (cityMonthLast != cityMonth)) {

                cityYearLast = cityYear;
                cityMonthLast = cityMonth;

                callback.updateDate(cityYear, cityMonth);
            }
        }

        public void showValves()
        {
            if (valveFlag) {
                drawValve();
                valveFlag = false;
            }
        }

        public void drawValve()
        {
            float r, c, i;

            r = resValve;

            if (r < -1500) {
                r = -1500;
            }

            if (r > 1500) {
                r = 1500;
            }

            c = comValve;

            if (c < -1500) {
                c = -1500;
            }

            if (c > 1500) {
                c = 1500;
            }

            i = indValve;

            if (i < -1500) {
                i = -1500;
            }

            if (i > 1500) {
                i = 1500;
            }

            if ((r != resLast) ||
                (c != comLast) ||
                (i != indLast)) {

                resLast = (int)r;
                comLast = (int)c;
                indLast = (int)i;

                setDemand(r, c, i);
            }
        }

        public void setDemand(float r, float c, float i)
        {
            callback.updateDemand(r, c, i);
        }

        public void updateOptions()
        {
            if (mustUpdateOptions) {
                mustUpdateOptions = false;
                callback.updateOptions();
            }
        }

        /// <summary>Send pending updates to the user interface (empty in C++).</summary>
        public void updateUserInterface()
        {
        }
    }
}
