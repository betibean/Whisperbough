using Whisperbough.Climate;

namespace Whisperbough.Core
{
    /// <summary>Everything a plant/soil needs to know about "today". Built once per action.</summary>
    public struct DayContext
    {
        public Season Season;
        public WeatherType Weather;
        public WeatherModifiers Mods;
        public System.Random Rng;

        /// <summary>Extra chance of Magical fruit (hook for the shooting-star event later).</summary>
        public float MagicalFruitBonus;
    }
}
