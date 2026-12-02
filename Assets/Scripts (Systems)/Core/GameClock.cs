using System;

namespace Whisperbough.Core
{
    /// <summary>Plain-C# calendar: 28 days per season, 4 seasons per year.</summary>
    public class GameClock
    {
        public const int DaysPerSeason = 28;

        public Season Season { get; private set; } = Season.Spring;
        public int DayOfSeason { get; private set; } = 1;
        public int Year { get; private set; } = 1;
        public int TotalDays { get; private set; } = 1;

        /// <summary>Fired after the calendar moved to the next day.</summary>
        public event Action<GameClock> NewDay;

        public void AdvanceDay()
        {
            TotalDays++;
            DayOfSeason++;

            // A new season starts after the last day of the old one.
            if (DayOfSeason > DaysPerSeason)
            {
                DayOfSeason = 1;
                Season = Season.Next();

                if (Season == Season.Spring)
                {
                    Year++;
                }
            }

            NewDay?.Invoke(this);
        }

        /// <summary>Debug helper: jump straight to a season.</summary>
        public void SetSeason(Season newSeason)
        {
            Season = newSeason;
            DayOfSeason = 1;
        }
    }
}
