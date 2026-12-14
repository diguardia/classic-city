// Translated from budget.cpp (Micropolis, GPL-3).

using System.Diagnostics;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        public void initFundingLevel()
        {
            firePercent = 1.0f;
            fireValue = 0;
            policePercent = 1.0f;
            policeValue = 0;
            roadPercent = 1.0f;
            roadValue = 0;
            mustDrawBudget = 1;
        }

        /// <summary>Game decided to show the budget window.</summary>
        public void doBudget()
        {
            doBudgetNow(false);
        }

        /// <summary>User queried the budget window.</summary>
        public void doBudgetFromMenu()
        {
            doBudgetNow(true);
        }

        /// <summary>Handle budget window: assign funds to road, fire and police.</summary>
        public void doBudgetNow(bool fromMenu)
        {
            int fireInt   = (int)(fireFund   * firePercent);
            int policeInt = (int)(policeFund * policePercent);
            int roadInt   = (int)(roadFund   * roadPercent);

            int total = fireInt + policeInt + roadInt;

            int yumDuckets = taxFund + totalFunds;

            if (yumDuckets > total) {

                // Enough yumDuckets to fully fund fire, police and road.

                fireValue = fireInt;
                policeValue = policeInt;
                roadValue = roadInt;

            } else if (total > 0) {

                Debug.Assert(yumDuckets <= total);

                // Not enough yumDuckets to fund everything.
                // First spend on roads, then on fire, then on police.

                if (yumDuckets > roadInt) {

                    // Enough yumDuckets to fully fund roads.

                    roadValue = roadInt;
                    yumDuckets -= roadInt;

                    if (yumDuckets > fireInt) {

                        // Enough yumDuckets to fully fund fire.

                        fireValue = fireInt;
                        yumDuckets -= fireInt;

                        if (yumDuckets > policeInt) {

                            // Should never get here (yumDuckets > total was tested above).

                            policeValue = policeInt;
                            yumDuckets -= policeInt;

                        } else {

                            // Fully funded roads and fire. Partially fund police.

                            policeValue = yumDuckets;

                            if (yumDuckets > 0) {
                                // Scale back police percentage to available cash.
                                policePercent = ((float)yumDuckets) / ((float)policeFund);
                            } else {
                                // Exactly nothing left, so scale back police percentage to zero.
                                policePercent = 0.0f;
                            }

                        }

                    } else {

                        // Not enough yumDuckets to fully fund fire.

                        fireValue = yumDuckets;

                        // No police after funding roads and fire.

                        policeValue = 0;
                        policePercent = 0.0f;

                        if (yumDuckets > 0) {
                            // Scale back fire percentage to available cash.
                            firePercent =
                                ((float)yumDuckets) / ((float)fireFund);
                        } else {
                            // Exactly nothing left, so scale back fire percentage to zero.
                            firePercent = 0.0f;
                        }

                    }

                } else {

                    // Not enough yumDuckets to fully fund roads.

                    roadValue = yumDuckets;

                    // No fire or police after funding roads.

                    fireValue = 0;
                    policeValue = 0;
                    firePercent = 0.0f;
                    policePercent = 0.0f;

                    if (yumDuckets > 0) {
                        // Scale back road percentage to available cash.
                        roadPercent = ((float)yumDuckets) / ((float)roadFund);
                    } else {
                        // Exactly nothing left, so scale back road percentage to zero.
                        roadPercent = 0.0f;
                    }

                }

            } else {

                Debug.Assert(yumDuckets == total);
                Debug.Assert(total == 0);

                // Zero funding, so no values but full percentages.

                fireValue = 0;
                policeValue = 0;
                roadValue = 0;
                firePercent = 1.0f;
                policePercent = 1.0f;
                roadPercent = 1.0f;

            }

        noMoney:

            if (!autoBudget || fromMenu) {

                // C++ FIXME: this used to block on the Mac; now it is asynchronous.
                showBudgetWindowAndStartWaiting();

                // C++ FIXME: Only do this AFTER the budget window is accepted.

                if (!fromMenu) {

                    fireSpend = fireValue;
                    policeSpend = policeValue;
                    roadSpend = roadValue;

                    total = fireSpend + policeSpend + roadSpend;
                    int moreDough = (int)(taxFund - total);
                    spend(-moreDough);

                }

                mustDrawBudget = 1;
                doUpdateHeads();

            } else { /* autoBudget & !fromMenu */

                // C++ FIXME: yumDuckets may have had spending subtracted above (not if fully funded).

                if (yumDuckets > total) {

                    int moreDough = (int)(taxFund - total);
                    spend(-moreDough);

                    fireSpend = fireFund;
                    policeSpend = policeFund;
                    roadSpend = roadFund;

                    mustDrawBudget = 1;
                    doUpdateHeads();

                } else {

                    setAutoBudget(false); /* force autobudget */
                    mustUpdateOptions = true;
                    sendMessage(MESSAGE_NO_MONEY, NOWHERE, NOWHERE, false, true);
                    goto noMoney;

                }

            }
        }

        public void updateBudget()
        {
            if (mustDrawBudget != 0) {
                callback.updateBudget();
                mustDrawBudget = 0;
            }
        }

        public void showBudgetWindowAndStartWaiting()
        {
            callback.showBudgetAndWait();
        }

        public void setCityTax(short tax)
        {
            cityTax = tax;
            callback.updateTaxRate(cityTax);
        }
    }
}
