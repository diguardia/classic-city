// Translated from callback.h (Micropolis, GPL-3).
// interface ISimCallback = C++ class Callback, without the Micropolis* and emscripten::val parameters.
// C++ `callback->sendMessage(this, callbackVal, ...)` becomes `callback.sendMessage(...)`.
// NullSimCallback ignores everything (the default value of Micropolis.callback).

namespace ClassicCity.Sim
{
    /// <summary>Notifications from the simulator to the front-end.</summary>
    public interface ISimCallback
    {
        void autoGoto(int x, int y, string message);
        void didGenerateMap(int seed);
        void didLoadCity(string filename);
        void didLoadScenario(string name, string fname);
        void didLoseGame();
        void didSaveCity(string filename);
        void didTool(string name, int x, int y);
        void didWinGame();
        void didntLoadCity(string filename);
        void didntSaveCity(string filename);
        void makeSound(string channel, string sound, int x, int y);
        void newGame();
        void saveCityAs(string filename);
        void sendMessage(int messageIndex, int x, int y, bool picture, bool important);
        void showBudgetAndWait();
        void showZoneStatus(int tileCategoryIndex, int populationDensityIndex, int landValueIndex, int crimeRateIndex, int pollutionIndex, int growthRateIndex, int x, int y);
        void simulateRobots();
        void simulateChurch(int posX, int posY, int churchNumber);
        void startEarthquake(int strength);
        void startGame();
        void startScenario(int scenario);
        void updateBudget();
        void updateCityName(string cityName);
        void updateDate(int cityYear, int cityMonth);
        void updateDemand(float r, float c, float i);
        void updateEvaluation();
        void updateFunds(int totalFunds);
        void updateGameLevel(int gameLevel);
        void updateHistory();
        void updateMap();
        void updateOptions();
        void updatePasses(int passes);
        void updatePaused(bool simPaused);
        void updateSpeed(int speed);
        void updateTaxRate(int cityTax);
    }

    /// <summary>Callback that does nothing.</summary>
    public class NullSimCallback : ISimCallback
    {
        public virtual void autoGoto(int x, int y, string message) { }
        public virtual void didGenerateMap(int seed) { }
        public virtual void didLoadCity(string filename) { }
        public virtual void didLoadScenario(string name, string fname) { }
        public virtual void didLoseGame() { }
        public virtual void didSaveCity(string filename) { }
        public virtual void didTool(string name, int x, int y) { }
        public virtual void didWinGame() { }
        public virtual void didntLoadCity(string filename) { }
        public virtual void didntSaveCity(string filename) { }
        public virtual void makeSound(string channel, string sound, int x, int y) { }
        public virtual void newGame() { }
        public virtual void saveCityAs(string filename) { }
        public virtual void sendMessage(int messageIndex, int x, int y, bool picture, bool important) { }
        public virtual void showBudgetAndWait() { }
        public virtual void showZoneStatus(int tileCategoryIndex, int populationDensityIndex, int landValueIndex, int crimeRateIndex, int pollutionIndex, int growthRateIndex, int x, int y) { }
        public virtual void simulateRobots() { }
        public virtual void simulateChurch(int posX, int posY, int churchNumber) { }
        public virtual void startEarthquake(int strength) { }
        public virtual void startGame() { }
        public virtual void startScenario(int scenario) { }
        public virtual void updateBudget() { }
        public virtual void updateCityName(string cityName) { }
        public virtual void updateDate(int cityYear, int cityMonth) { }
        public virtual void updateDemand(float r, float c, float i) { }
        public virtual void updateEvaluation() { }
        public virtual void updateFunds(int totalFunds) { }
        public virtual void updateGameLevel(int gameLevel) { }
        public virtual void updateHistory() { }
        public virtual void updateMap() { }
        public virtual void updateOptions() { }
        public virtual void updatePasses(int passes) { }
        public virtual void updatePaused(bool simPaused) { }
        public virtual void updateSpeed(int speed) { }
        public virtual void updateTaxRate(int cityTax) { }
    }
}
