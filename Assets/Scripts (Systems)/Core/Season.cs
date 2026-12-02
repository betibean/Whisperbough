namespace Whisperbough.Core
{
    public enum Season { Spring, Summer, Autumn, Winter }

    public static class SeasonExtensions
    {
        // Goes Spring, Summer, Autumn, Winter, then back to Spring.
        public static Season Next(this Season season)
        {
            return (Season)(((int)season + 1) % 4);
        }
    }
}
