using System;

namespace ColorMelt.Meta
{
    /// <summary>
    /// Calendar days for the daily content. A day starts at local midnight and
    /// is counted from 2000-01-01, so "yesterday" is simply Today - 1.
    /// </summary>
    public static class DailyClock
    {
        private static readonly DateTime Epoch = new DateTime(2000, 1, 1);

        public static int Today => DayNumber(DateTime.Now);

        public static int DayNumber(DateTime time) => (int)(time.Date - Epoch).TotalDays;

        public static TimeSpan UntilTomorrow => DateTime.Now.Date.AddDays(1) - DateTime.Now;

        /// <summary>"5:42" or "0:07": hours and minutes left until the daily content changes.</summary>
        public static string UntilTomorrowText
        {
            get
            {
                var left = UntilTomorrow;
                return $"{(int)left.TotalHours}:{left.Minutes:00}";
            }
        }
    }
}
