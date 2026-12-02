namespace Whisperbough.Plants
{
    /// <summary>Icons: Resources/Art/Moods/mood_&lt;name&gt;.png (lowercase enum name).</summary>
    public enum PlantMood { Calm, Angry, Lonely, Dreamy, Blooming, Stunned, Thirsty, Soggy }

    public static class PlantMoodInfo
    {
        public static string Describe(PlantMood mood)
        {
            switch (mood)
            {
                case PlantMood.Calm: return "Settled and content.";
                case PlantMood.Angry: return "Cross with you. Gains less affection.";
                case PlantMood.Lonely: return "Misses you. Soaks up attention.";
                case PlantMood.Dreamy: return "Drifting in a daydream.";
                case PlantMood.Blooming: return "Happy and thriving!";
                case PlantMood.Stunned: return "Frozen stiff. No growth today.";
                case PlantMood.Thirsty: return "The soil is too dry.";
                case PlantMood.Soggy: return "Waterlogged. Easy on the water!";
                default: return "";
            }
        }
    }
}
