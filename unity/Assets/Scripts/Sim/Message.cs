// Translated from message.cpp (Micropolis, GPL-3).
// Advisor messages, city growth messages, scenario score, sounds for messages.

using System;
using System.Diagnostics;
using static ClassicCity.Sim.Scenario;
using static ClassicCity.Sim.CityClass;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Check the city and send advisor messages.</summary>
        public void sendMessages()
        {
            short PowerPop;
            float TM;

            // Running a scenario, and waiting it to 'end' so we can give a score
            if (scenario > SC_NONE && scoreType > SC_NONE && scoreWait > 0) {
                scoreWait--;
                if (scoreWait == 0) {
                    doScenarioScore(scoreType);
                }
            }

            checkGrowth();

            unchecked {
                totalZonePop = (short)(resZonePop + comZonePop + indZonePop);
                PowerPop = (short)(nuclearPowerPop + coalPowerPop);
            }

            switch (cityTime & 63) {

            case 1:
                if (totalZonePop / 4 >= resZonePop) {
                    sendMessage(MESSAGE_NEED_MORE_RESIDENTIAL);
                }
                break;

            case 5:
                if (totalZonePop / 8 >= comZonePop) {
                    sendMessage(MESSAGE_NEED_MORE_COMMERCIAL);
                }
                break;

            case 10:
                if (totalZonePop / 8 >= indZonePop) {
                    sendMessage(MESSAGE_NEED_MORE_INDUSTRIAL);
                }
                break;

            case 14:
                if (totalZonePop > 10 && totalZonePop * 2 > roadTotal) {
                    sendMessage(MESSAGE_NEED_MORE_ROADS);
                }
                break;

            case 18:
                if (totalZonePop > 50 && totalZonePop > railTotal) {
                    sendMessage(MESSAGE_NEED_MORE_RAILS);
                }
                break;

            case 22:
                if (totalZonePop > 10 && PowerPop == 0) {
                    sendMessage(MESSAGE_NEED_ELECTRICITY);
                }
                break;

            case 26:
                if (resPop > 500 && stadiumPop == 0) {
                    sendMessage(MESSAGE_NEED_STADIUM);
                    resCap = true;
                } else {
                    resCap = false;
                }
                break;

            case 28:
                if (indPop > 70 && seaportPop == 0) {
                    sendMessage(MESSAGE_NEED_SEAPORT);
                    indCap = true;
                } else {
                    indCap = false;
                }
                break;

            case 30:
                if (comPop > 100 && airportPop == 0) {
                    sendMessage(MESSAGE_NEED_AIRPORT);
                    comCap = true;
                } else {
                    comCap = false;
                }
                break;

            case 32:
                TM = (float)(unpoweredZoneCount + poweredZoneCount); /* dec score for unpowered zones */
                if (TM > 0) {
                    if (poweredZoneCount / TM < 0.7) {
                        sendMessage(MESSAGE_BLACKOUTS_REPORTED);
                    }
                }
                break;

            case 35:
                if (pollutionAverage > /* 80 */ 60) {
                    sendMessage(MESSAGE_HIGH_POLLUTION, -1, -1, true);
                }
                break;

            case 42:
                if (crimeAverage > 100) {
                    sendMessage(MESSAGE_HIGH_CRIME, -1, -1, true);
                }
                break;

            case 45:
                if (totalPop > 60 && fireStationPop == 0) {
                    sendMessage(MESSAGE_NEED_FIRE_STATION);
                }
                break;

            case 48:
                if (totalPop > 60 && policeStationPop == 0) {
                    sendMessage(MESSAGE_NEED_POLICE_STATION);
                }
                break;

            case 51:
                if (cityTax > 12) {
                    sendMessage(MESSAGE_TAX_TOO_HIGH);
                }
                break;

            case 54:
                // If roadEffect < 5/8 of max effect
                if (roadEffect < (5 * MAX_ROAD_EFFECT / 8) && roadTotal > 30) {
                    sendMessage(MESSAGE_ROAD_NEEDS_FUNDING);
                }
                break;

            case 57:
                // If fireEffect < 0.7 of max effect
                if (fireEffect < (7 * MAX_FIRE_STATION_EFFECT / 10) && totalPop > 20) {
                    sendMessage(MESSAGE_FIRE_STATION_NEEDS_FUNDING);
                }
                break;

            case 60:
                // If policeEffect < 0.7 of max effect
                if (policeEffect < (7 * MAX_POLICE_STATION_EFFECT / 10)
                                                                && totalPop > 20) {
                    sendMessage(MESSAGE_POLICE_NEEDS_FUNDING);
                }
                break;

            case 63:
                if (trafficAverage > 60) {
                    sendMessage(MESSAGE_TRAFFIC_JAMS, -1, -1, true);
                }
                break;

            }
        }

        /// <summary>Detect a change of city class and send a message.</summary>
        public void checkGrowth()
        {
            if ((cityTime & 3) == 0) {
                short category = 0;
                int thisCityPop = getPopulation();

                if (cityPopLast > 0) {

                    CityClass lastClass = getCityClass(cityPopLast);
                    CityClass newClass = getCityClass(thisCityPop);

                    if (lastClass != newClass) {

                        // Switched class, find appropiate message.
                        switch (newClass) {

                            case CC_VILLAGE:
                                // Don't mention it.
                                break;

                            case CC_TOWN:
                                category = MESSAGE_REACHED_TOWN;
                                break;

                            case CC_CITY:
                                category = MESSAGE_REACHED_CITY;
                                break;

                            case CC_CAPITAL:
                                category = MESSAGE_REACHED_CAPITAL;
                                break;

                            case CC_METROPOLIS:
                                category = MESSAGE_REACHED_METROPOLIS;
                                break;

                            case CC_MEGALOPOLIS:
                                category = MESSAGE_REACHED_MEGALOPOLIS;
                                break;

                            default:
                                throw new InvalidOperationException("checkGrowth: unknown city class");

                        }
                    }
                }

                if (category > 0 && category != categoryLast) {
                    sendMessage(category, NOWHERE, NOWHERE, true);
                    categoryLast = category;
                }

                cityPopLast = thisCityPop;
            }
        }

        /// <summary>Compute the score of a finished scenario.</summary>
        public void doScenarioScore(Scenario type)
        {
            short z = MESSAGE_SCENARIO_LOST;     /* you lose */

            switch (type) {

            case SC_DULLSVILLE:
                if (cityClass >= CC_METROPOLIS) {
                    z = MESSAGE_SCENARIO_WON;
                }
                break;

            case SC_SAN_FRANCISCO:
                if (cityClass >= CC_METROPOLIS) {
                    z = MESSAGE_SCENARIO_WON;
                }
                break;

            case SC_HAMBURG:
                if (cityClass >= CC_METROPOLIS) {
                    z = MESSAGE_SCENARIO_WON;
                }
                break;

            case SC_BERN:
                if (trafficAverage < 80) {
                    z = MESSAGE_SCENARIO_WON;
                }
                break;

            case SC_TOKYO:
                if (cityScore > 500) {
                    z = MESSAGE_SCENARIO_WON;
                }
                break;

            case SC_DETROIT:
                if (crimeAverage < 60) {
                    z = MESSAGE_SCENARIO_WON;
                }
                break;

            case SC_BOSTON:
                if (cityScore > 500) {
                    z = MESSAGE_SCENARIO_WON;
                }
                break;

            case SC_RIO:
                if (cityScore > 500) {
                    z = MESSAGE_SCENARIO_WON;
                }
                break;

            default:
                throw new InvalidOperationException("doScenarioScore: unknown scenario");

            }

            sendMessage(z, NOWHERE, NOWHERE, true, true);

            if (z == MESSAGE_SCENARIO_LOST) {
                doLoseGame();
            }
        }

        /// <summary>Send a message to the front-end.</summary>
        public void sendMessage(short messageIndex, short x = NOWHERE, short y = NOWHERE, bool picture = false, bool important = false)
        {
            callback.sendMessage(messageIndex, x, y, picture, important);
        }

        /// <summary>Make the sound that goes with a message.</summary>
        public void doMakeSound(int mesgNum, int x, int y)
        {
            Debug.Assert(mesgNum >= 0);

            switch (mesgNum) {

                case MESSAGE_TRAFFIC_JAMS:
                    if (getRandom(5) == 1) {
                        makeSound("city", "HonkHonkMed", x, y);
                    } else if (getRandom(5) == 1) {
                        makeSound("city", "HonkHonkLow", x, y);
                    } else if (getRandom(5) == 1) {
                        makeSound("city", "HonkHonkHigh", x, y);
                    }
                    break;

                case MESSAGE_HIGH_CRIME:
                case MESSAGE_FIRE_REPORTED:
                case MESSAGE_TORNADO_SIGHTED:
                case MESSAGE_EARTHQUAKE:
                case MESSAGE_PLANE_CRASHED:
                case MESSAGE_SHIP_CRASHED:
                case MESSAGE_TRAIN_CRASHED:
                case MESSAGE_HELICOPTER_CRASHED:
                    makeSound("city", "Siren", x, y);
                    break;

                case MESSAGE_MONSTER_SIGHTED:
                    makeSound("city", "Monster", x, y);
                    break;

                case MESSAGE_FIREBOMBING:
                    makeSound("city", "ExplosionLow", x, y);
                    makeSound("city", "Siren", x, y);
                    break;

                case MESSAGE_NUCLEAR_MELTDOWN:
                    makeSound("city", "ExplosionHigh", x, y);
                    makeSound("city", "ExplosionLow", x, y);
                    makeSound("city", "Siren", x, y);
                    break;

                case MESSAGE_RIOTS_REPORTED:
                    makeSound("city", "Siren", x, y);
                    break;

            }
        }

        /// <summary>Ask the front-end to move the view to (x, y).</summary>
        public void doAutoGoto(short x, short y, string message)
        {
            callback.autoGoto(x, y, message);
        }

        /// <summary>Tell the front-end the game is lost.</summary>
        public void doLoseGame()
        {
            callback.didLoseGame();
        }

        /// <summary>Tell the front-end the game is won.</summary>
        public void doWinGame()
        {
            callback.didWinGame();
        }
    }
}
