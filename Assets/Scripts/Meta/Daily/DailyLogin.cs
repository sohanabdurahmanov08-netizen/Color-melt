using System;
using UnityEngine;

namespace ColorMelt.Meta
{
    /// <summary>
    /// Seven-day login calendar. One reward can be claimed per day; claiming
    /// on consecutive days walks through the week (day 7 is the big one), and
    /// a missed day starts the week again from day 1.
    /// </summary>
    public static class DailyLogin
    {
        public const int Days = 7;

        private const string LastKey = "cm.daily.login.last";
        private const string StreakKey = "cm.daily.login.streak";

        private static readonly int[] Coins = { 30, 40, 50, 60, 80, 100, 150 };
        private static readonly int[] Hints = { 0, 0, 1, 0, 0, 1, 2 };

        public static event Action Changed;

        public enum DayState
        {
            Claimed,
            /// <summary>Today's reward, waiting to be claimed.</summary>
            Ready,
            Future
        }

        private static int LastClaimDay => PlayerPrefs.GetInt(LastKey, int.MinValue);
        private static int Streak => PlayerPrefs.GetInt(StreakKey, 0);

        public static bool CanClaim => LastClaimDay != DailyClock.Today;

        /// <summary>Index (0-6) of the reward the next claim gives.</summary>
        private static int NextIndex => LastClaimDay == DailyClock.Today - 1 ? Streak % Days : 0;

        public static int CoinsFor(int day) => Coins[day];
        public static int HintsFor(int day) => Hints[day];

        public static DayState StateOf(int day)
        {
            if (CanClaim)
            {
                var next = NextIndex;
                return day < next ? DayState.Claimed : day == next ? DayState.Ready : DayState.Future;
            }
            return day < Streak ? DayState.Claimed : DayState.Future;
        }

        /// <summary>Gives today's reward. Returns its day index, or -1 if it was already claimed.</summary>
        public static int Claim()
        {
            if (!CanClaim) return -1;

            var day = NextIndex;
            PlayerPrefs.SetInt(LastKey, DailyClock.Today);
            PlayerPrefs.SetInt(StreakKey, day + 1);
            PlayerPrefs.Save();

            Progress.AddCoins(Coins[day]);
            if (Hints[day] > 0) Progress.AddHints(Hints[day]);
            Changed?.Invoke();
            return day;
        }
    }
}
