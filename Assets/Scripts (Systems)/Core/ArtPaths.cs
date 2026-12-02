using Whisperbough.Climate;
using Whisperbough.Plants;

namespace Whisperbough.Core
{
    /// <summary>
    /// Single place that maps game concepts to art files under Assets/Resources/Art/.
    /// Replace a PNG with the SAME FILE NAME and the game picks it up. See Docs/ASSET_CHECKLIST.md.
    /// </summary>
    public static class ArtPaths
    {
        public static string Mood(PlantMood m) => "Moods/mood_" + m.ToString().ToLowerInvariant();
        public static string WeatherIcon(WeatherType w) => "Weather/weather_" + w.ToString().ToLowerInvariant();
        public static string SeasonIcon(Season s) => "Seasons/season_" + s.ToString().ToLowerInvariant();
        public static string Trait(PlantTrait t) => "Traits/trait_" + t.ToString().ToLowerInvariant();
        public static string Stage(GrowthStage s) => "Plants/plant_" + s.ToString().ToLowerInvariant();

        public const string SoilPlot = "Plants/soil_plot";
        public const string SoilFertility = "Soil/soil_fertility";
        public const string SoilMoisture = "Soil/soil_moisture";
        public const string SoilMagic = "Soil/soil_magic";
        public const string HeartFull = "UI/ui_heart_full";
        public const string HeartEmpty = "UI/ui_heart_empty";
    }
}
