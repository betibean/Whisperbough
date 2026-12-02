using System;
using Whisperbough.Core;

namespace Whisperbough.Climate
{
    /// <summary>Rolls weather per day and keeps a one-day forecast, so the player can prepare for frost.</summary>
    public class WeatherSystem
    {
        private readonly Random random;

        public WeatherType Today { get; private set; }
        public WeatherType Tomorrow { get; private set; }
        public WeatherModifiers TodayMods => WeatherTable.Get(Today);

        public WeatherSystem(Random random, Season startSeason)
        {
            this.random = random;
            Today = Roll(startSeason);
            Tomorrow = Roll(startSeason);
        }

        /// <summary>Tomorrow's forecast becomes today; a new forecast is rolled.</summary>
        public void Advance(Season seasonOfNewDay)
        {
            Today = Tomorrow;
            Tomorrow = Roll(seasonOfNewDay);
        }

        /// <summary>Debug: change what tomorrow will bring.</summary>
        public void ForceTomorrow(WeatherType weather)
        {
            Tomorrow = weather;
        }

        public WeatherType Roll(Season season)
        {
            // Add up all the weights, then pick a random point along that total.
            float totalWeight = 0f;
            foreach (WeatherType weather in Enum.GetValues(typeof(WeatherType)))
            {
                totalWeight += WeatherTable.Weight(weather, season);
            }

            double pick = random.NextDouble() * totalWeight;
            foreach (WeatherType weather in Enum.GetValues(typeof(WeatherType)))
            {
                pick -= WeatherTable.Weight(weather, season);
                if (pick <= 0)
                {
                    return weather;
                }
            }

            return WeatherType.Clear;
        }
    }
}
