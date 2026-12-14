// Translated from evaluate.cpp (Micropolis, GPL-3).
// City evaluation: score, population class, problem votes, mayor approval.

using static ClassicCity.Sim.CityClass;

namespace ClassicCity.Sim
{
    public partial class Micropolis
    {
        /// <summary>Evaluate the city.</summary>
        public void cityEvaluation()
        {
            if (totalPop > 0) {
                short[] problemTable = new short[PROBNUM]; // Score for each problem, higher the more severe.
                for (int z = 0; z < PROBNUM; z++) {
                    problemTable[z] = 0;
                }

                getAssessedValue();
                doPopNum();
                doProblems(problemTable);
                getScore(problemTable);
                doVotes();  // How well is the mayor doing?
                changeEval();
            } else {
                evalInit();
                cityYes = 50; // No population => no voting. Let's say 50/50.
                changeEval();
            }
        }

        /// <summary>Initialize evaluation variables.</summary>
        public void evalInit()
        {
            cityYes = 0;
            cityPop = 0;
            cityPopDelta = 0;
            cityAssessedValue = 0;
            cityClass = CC_VILLAGE;
            cityScore = 500;
            cityScoreDelta = 0;
            for (int i = 0; i < PROBNUM; i++) {
                problemVotes[i] = 0;
            }
            for (int i = 0; i < CVP_PROBLEM_COMPLAINTS; i++) {
                problemOrder[i] = CVP_NUMPROBLEMS;
            }
        }

        /// <summary>Compute the assessed value of the city.</summary>
        public void getAssessedValue()
        {
            int z;

            unchecked {
                z = roadTotal * 5;
                z += railTotal * 10;
                z += policeStationPop * 1000;
                z += fireStationPop * 1000;
                z += hospitalPop * 400;
                z += stadiumPop * 3000;
                z += seaportPop * 5000;
                z += airportPop * 10000;
                z += coalPowerPop * 3000;
                z += nuclearPowerPop * 6000;

                cityAssessedValue = z * 1000;
            }
        }

        /// <summary>Compute city population, its delta and class.</summary>
        public void doPopNum()
        {
            int oldCityPop = cityPop;

            cityPop = getPopulation();

            if (oldCityPop == -1) {
                oldCityPop = cityPop;
            }

            cityPopDelta = unchecked(cityPop - oldCityPop);
            cityClass = getCityClass(cityPop);
        }

        /// <summary>City population.</summary>
        public int getPopulation()
        {
            int pop = unchecked((resPop + (comPop + indPop) * 8) * 20);
            return pop;
        }

        /// <summary>Classify a city by population.</summary>
        public CityClass getCityClass(int cityPopulation)
        {
            CityClass cityClassification = CC_VILLAGE;

            if (cityPopulation > 2000) {
                cityClassification = CC_TOWN;
            }
            if (cityPopulation > 10000) {
                cityClassification = CC_CITY;
            }
            if (cityPopulation > 50000) {
                cityClassification = CC_CAPITAL;
            }
            if (cityPopulation > 100000) {
                cityClassification = CC_METROPOLIS;
            }
            if (cityPopulation > 500000) {
                cityClassification = CC_MEGALOPOLIS;
            }

            return cityClassification;
        }

        /// <summary>Compute problem severities, vote, and order the worst problems.</summary>
        public void doProblems(short[] problemTable)
        {
            bool[] problemTaken = new bool[PROBNUM]; // Which problems are taken?

            for (int z = 0; z < PROBNUM; z++) {
                problemTaken[z] = false;
                problemTable[z] = 0;
            }

            unchecked {
                problemTable[CVP_CRIME]        = crimeAverage;                       /* Crime */
                problemTable[CVP_POLLUTION]    = pollutionAverage;                   /* Pollution */
                problemTable[CVP_HOUSING]      = (short)(landValueAverage * 7 / 10); /* Housing */
                problemTable[CVP_TAXES]        = (short)(cityTax * 10);              /* Taxes */
                problemTable[CVP_TRAFFIC]      = getTrafficAverage();                /* Traffic */
                problemTable[CVP_UNEMPLOYMENT] = getUnemployment();                  /* Unemployment */
                problemTable[CVP_FIRE]         = getFireSeverity();                  /* Fire */
            }
            voteProblems(problemTable);

            for (int z = 0; z < CVP_PROBLEM_COMPLAINTS; z++) {
                // Find biggest problem not taken yet
                int maxVotes = 0;
                int bestProblem = CVP_NUMPROBLEMS;
                for (int i = 0; i < CVP_NUMPROBLEMS; i++) {
                    if ((problemVotes[i] > maxVotes) && (!problemTaken[i])) {
                        bestProblem = i;
                        maxVotes = problemVotes[i];
                    }
                }

                // bestProblem == CVP_NUMPROBLEMS means no problem found
                problemOrder[z] = (short)bestProblem;
                if (bestProblem < CVP_NUMPROBLEMS) {
                    problemTaken[bestProblem] = true;
                }
            }
        }

        /// <summary>Let 100 citizens vote on the problems.</summary>
        public void voteProblems(short[] problemTable)
        {
            for (int z = 0; z < PROBNUM; z++) {
                problemVotes[z] = 0;
            }

            int problem = 0; // Problem to vote for
            int voteCount = 0; // Number of votes
            int loopCount = 0; // Number of attempts
            while (voteCount < 100 && loopCount < 600) {
                // ORIGINAL BUG: the wrap test below is "> PROBNUM", so problem reaches PROBNUM and C++ reads
                // problemTable[PROBNUM] (one past the end, stack memory of cityEvaluation) and would increment
                // problemVotes[PROBNUM] (which aliases problemOrder[0], overwritten later by doProblems anyway).
                // We assume that out-of-bounds value is <= 0, so it never gets a vote. getRandom is still called,
                // so the random sequence is the same.
                short severity = problem < problemTable.Length ? problemTable[problem] : (short)0;
                if (getRandom(300) < severity) {
                    if (problem < PROBNUM) {
                        problemVotes[problem]++;
                    } else {
                        problemOrder[0]++;
                    }
                    voteCount++;
                }
                problem++;
                if (problem > PROBNUM) {
                    problem = 0;
                }
                loopCount++;
            }
        }

        /// <summary>Average traffic density over developed land.</summary>
        public short getTrafficAverage()
        {
            int trafficTotal;
            short x, y, count;

            trafficTotal = 0;
            count = 1;
            for (x = 0; x < WORLD_W; x = (short)(x + landValueMap.MAP_BLOCKSIZE)) {
                for (y = 0; y < WORLD_H; y = (short)(y + landValueMap.MAP_BLOCKSIZE)) {
                    if (landValueMap.worldGet(x, y) > 0) {
                        trafficTotal += trafficDensityMap.worldGet(x, y);
                        count++;
                    }
                }
            }

            trafficAverage = unchecked((short)(int)((trafficTotal / count) * 2.4));

            return trafficAverage;
        }

        /// <summary>Unemployment severity.</summary>
        public short getUnemployment()
        {
            short b = unchecked((short)((comPop + indPop) * 8));

            if (b == 0) {
                return 0;
            }

            // Ratio total people / working. At least 1.
            float r = ((float)resPop) / b;

            b = unchecked((short)(int)((r - 1) * 255)); // (r - 1) is the fraction unemployed people
            return min(b, (short)255);
        }

        /// <summary>Fire severity.</summary>
        public short getFireSeverity()
        {
            return (short)min(firePop * 5, 255);
        }

        /// <summary>Compute the city score.</summary>
        public void getScore(short[] problemTable)
        {
            int x, z;
            short cityScoreLast;

            cityScoreLast = cityScore;
            x = 0;

            for (z = 0; z < CVP_NUMPROBLEMS; z++) {
                x += problemTable[z];       /* add 7 probs */
            }

            x = x / 3;                    /* 7 + 2 average */
            x = min(x, 256);

            z = clamp((256 - x) * 4, 0, 1000);

            if (resCap) {
                z = (int)(z * .85);
            }

            if (comCap) {
                z = (int)(z * .85);
            }

            if (indCap) {
                z = (int)(z * .85);
            }

            if (roadEffect < MAX_ROAD_EFFECT) {
                z -= MAX_ROAD_EFFECT - roadEffect;
            }

            if (policeEffect < MAX_POLICE_STATION_EFFECT) {
                // 10.0001 = 10000.1 / 1000, 1/10.0001 is about 0.1
                z = (int)(z * (0.9 + (policeEffect / (10.0001 * MAX_POLICE_STATION_EFFECT))));
            }

            if (fireEffect < MAX_FIRE_STATION_EFFECT) {
                // 10.0001 = 10000.1 / 1000, 1/10.0001 is about 0.1
                z = (int)(z * (0.9 + (fireEffect / (10.0001 * MAX_FIRE_STATION_EFFECT))));
            }

            if (resValve < -1000) {
                z = (int)(z * .85);
            }

            if (comValve < -1000) {
                z = (int)(z * .85);
            }

            if (indValve < -1000) {
                z = (int)(z * .85);
            }

            float SM = 1.0f;
            if (cityPop == 0 || cityPopDelta == 0) {
                SM = 1.0f; // there is nobody or no migration happened

            } else if (cityPopDelta == cityPop) {
                SM = 1.0f; // city sprang into existence or doubled in size

            } else if (cityPopDelta > 0) {
                SM = ((float)cityPopDelta / cityPop) + 1.0f;

            } else if (cityPopDelta < 0) {
                SM = 0.95f + ((float)cityPopDelta / (cityPop - cityPopDelta));
            }

            z = (int)(z * SM);
            z = z - getFireSeverity() - cityTax; // dec score for fires and taxes

            float TM = unpoweredZoneCount + poweredZoneCount;   // dec score for unpowered zones
            if (TM > 0.0) {
                z = (int)(z * (float)(poweredZoneCount / TM));
            }

            z = clamp(z, 0, 1000);

            cityScore = unchecked((short)((cityScore + z) / 2));

            cityScoreDelta = unchecked((short)(cityScore - cityScoreLast));
        }

        /// <summary>Ask 100 citizens whether the mayor is doing a good job.</summary>
        public void doVotes()
        {
            int z;

            cityYes = 0;

            for (z = 0; z < 100; z++) {
                if (getRandom(1000) < cityScore) {
                    cityYes++;
                }
            }
        }

        /// <summary>Push the evaluation to the front-end.</summary>
        public void doScoreCard()
        {
            callback.updateEvaluation();
        }

        /// <summary>Mark the evaluation as changed.</summary>
        public void changeEval()
        {
            evalChanged = true;
        }

        /// <summary>Update the score card if the evaluation changed.</summary>
        public void scoreDoer()
        {
            if (evalChanged) {
                doScoreCard();
                evalChanged = false;
            }
        }

        /// <summary>Number of problems in problemOrder.</summary>
        public int countProblems()
        {
            int i;
            for (i = 0; i < CVP_PROBLEM_COMPLAINTS; i++) {
                if (problemOrder[i] == CVP_NUMPROBLEMS) {
                    break;
                }
            }
            return i;
        }

        /// <summary>Problem number of the i-th worst problem, or -1.</summary>
        public int getProblemNumber(int i)
        {
            if (i < 0 || i >= CVP_PROBLEM_COMPLAINTS
                                || problemOrder[i] == CVP_NUMPROBLEMS) {
                return -1;
            } else {
                return problemOrder[i];
            }
        }

        /// <summary>Votes for the i-th worst problem, or -1.</summary>
        public int getProblemVotes(int i)
        {
            if (i < 0 || i >= CVP_PROBLEM_COMPLAINTS
                                || problemOrder[i] == CVP_NUMPROBLEMS) {
                return -1;
            } else {
                return problemVotes[problemOrder[i]];
            }
        }
    }
}
