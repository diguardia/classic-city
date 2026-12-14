using System;
using ClassicCity.Sim;

namespace ClassicCity.Game
{
    /// <summary>
    /// Engine callback turned into C# events. The engine calls these from inside simTick(), on the main thread.
    /// Skins subscribe to what they need; nothing here touches Unity objects.
    /// </summary>
    public sealed class SimEvents : NullSimCallback
    {
        public event Action<string, string, int, int> Sound;          // channel, sound, x, y (tile coords)
        public event Action<int, int, int, bool, bool> Message;       // messageIndex, x, y, picture, important
        public event Action<int, int> DateChanged;                    // year, month
        public event Action<int> FundsChanged;
        public event Action<float, float, float> DemandChanged;       // residential, commercial, industrial
        public event Action BudgetChanged;
        public event Action BudgetNeeded;                             // the engine wants the player to set a budget
        public event Action EvaluationChanged;
        public event Action HistoryChanged;
        public event Action<ZoneStatus> ZoneStatusShown;
        public event Action<int, int, string> AutoGoto;
        public event Action<int> Earthquake;
        public event Action Won;
        public event Action Lost;
        public event Action<string> CityNameChanged;
        public event Action<int> TaxRateChanged;
        public event Action MapChanged;

        public struct ZoneStatus
        {
            public int tileCategory, populationDensity, landValue, crimeRate, pollution, growthRate, x, y;
        }

        public override void makeSound(string channel, string sound, int x, int y) => Sound?.Invoke(channel, sound, x, y);
        public override void sendMessage(int messageIndex, int x, int y, bool picture, bool important) =>
            Message?.Invoke(messageIndex, x, y, picture, important);
        public override void updateDate(int cityYear, int cityMonth) => DateChanged?.Invoke(cityYear, cityMonth);
        public override void updateFunds(int totalFunds) => FundsChanged?.Invoke(totalFunds);
        public override void updateDemand(float r, float c, float i) => DemandChanged?.Invoke(r, c, i);
        public override void updateBudget() => BudgetChanged?.Invoke();
        public override void showBudgetAndWait() => BudgetNeeded?.Invoke();
        public override void updateEvaluation() => EvaluationChanged?.Invoke();
        public override void updateHistory() => HistoryChanged?.Invoke();
        public override void autoGoto(int x, int y, string message) => AutoGoto?.Invoke(x, y, message);
        public override void startEarthquake(int strength) => Earthquake?.Invoke(strength);
        public override void didWinGame() => Won?.Invoke();
        public override void didLoseGame() => Lost?.Invoke();
        public override void updateCityName(string cityName) => CityNameChanged?.Invoke(cityName);
        public override void updateTaxRate(int cityTax) => TaxRateChanged?.Invoke(cityTax);
        public override void updateMap() => MapChanged?.Invoke();

        public override void showZoneStatus(int tileCategoryIndex, int populationDensityIndex, int landValueIndex,
            int crimeRateIndex, int pollutionIndex, int growthRateIndex, int x, int y)
        {
            ZoneStatusShown?.Invoke(new ZoneStatus
            {
                tileCategory = tileCategoryIndex, populationDensity = populationDensityIndex, landValue = landValueIndex,
                crimeRate = crimeRateIndex, pollution = pollutionIndex, growthRate = growthRateIndex, x = x, y = y,
            });
        }
    }
}
