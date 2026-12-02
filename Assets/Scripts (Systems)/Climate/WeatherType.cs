using Whisperbough.Core;

namespace Whisperbough.Climate
{
    public enum WeatherType { Clear, Fog, SoftRain, HeavyRain, WarmWind, Frost }

    /// <summary>Numbers a day's weather applies to plants and soil. Tweak them in WeatherTable.</summary>
    public struct WeatherModifiers
    {
        /// <summary>Multiplies every affection gain from the player (soft rain = cozy boost).</summary>
        public float affectionGainMult;
        /// <summary>Multiplies nightly growth (warm wind = faster).</summary>
        public float growthMult;
        /// <summary>Added to soil moisture when the day starts (rain).</summary>
        public float moistureChange;
        /// <summary>Base chance each plant is stunned when the day starts (frost).</summary>
        public float frostStunChance;
        /// <summary>Multiplies nightly evaporation.</summary>
        public float evaporationMult;
    }

    public static class WeatherTable
    {
        public static WeatherModifiers Get(WeatherType weather)
        {
            switch (weather)
            {
                case WeatherType.Fog:
                    return new WeatherModifiers { affectionGainMult = 1.1f, growthMult = 1.0f, moistureChange = 5f, frostStunChance = 0f, evaporationMult = 0.6f };
                case WeatherType.SoftRain:
                    return new WeatherModifiers { affectionGainMult = 1.5f, growthMult = 1.05f, moistureChange = 25f, frostStunChance = 0f, evaporationMult = 0.5f };
                case WeatherType.HeavyRain:
                    return new WeatherModifiers { affectionGainMult = 0.9f, growthMult = 0.9f, moistureChange = 55f, frostStunChance = 0f, evaporationMult = 0.3f };
                case WeatherType.WarmWind:
                    return new WeatherModifiers { affectionGainMult = 1.0f, growthMult = 1.25f, moistureChange = -10f, frostStunChance = 0f, evaporationMult = 1.6f };
                case WeatherType.Frost:
                    return new WeatherModifiers { affectionGainMult = 0.8f, growthMult = 0.5f, moistureChange = 0f, frostStunChance = 0.35f, evaporationMult = 1.0f };
                default: // Clear
                    return new WeatherModifiers { affectionGainMult = 1.0f, growthMult = 1.0f, moistureChange = 0f, frostStunChance = 0f, evaporationMult = 1.0f };
            }
        }

        public static string DisplayName(WeatherType weather)
        {
            switch (weather)
            {
                case WeatherType.SoftRain: return "Soft rain";
                case WeatherType.HeavyRain: return "Heavy rain";
                case WeatherType.WarmWind: return "Warm wind";
                default: return weather.ToString();
            }
        }

        public static string Description(WeatherType weather)
        {
            switch (weather)
            {
                case WeatherType.Clear: return "A quiet, ordinary day.";
                case WeatherType.Fog: return "Misty and hushed. Plants feel a little dreamy.";
                case WeatherType.SoftRain: return "Cozy rain: affection gains x1.5.";
                case WeatherType.HeavyRain: return "Downpour! Watch out for overwatering.";
                case WeatherType.WarmWind: return "A warm breeze: everything grows faster.";
                case WeatherType.Frost: return "Sudden frost: some plants may be stunned.";
                default: return "";
            }
        }

        /// <summary>Relative chance of each weather per season: Clear, Fog, SoftRain, HeavyRain, WarmWind, Frost.</summary>
        public static float Weight(WeatherType weather, Season season)
        {
            float[] weights;
            switch (season)
            {
                case Season.Spring: weights = new[] { 30f, 15f, 30f, 10f, 15f, 4f }; break;
                case Season.Summer: weights = new[] { 40f, 5f, 15f, 10f, 30f, 0f }; break;
                case Season.Autumn: weights = new[] { 25f, 30f, 25f, 15f, 5f, 6f }; break;
                default:            weights = new[] { 20f, 20f, 10f, 5f, 0f, 45f }; break; // Winter
            }
            return weights[(int)weather];
        }
    }
}
