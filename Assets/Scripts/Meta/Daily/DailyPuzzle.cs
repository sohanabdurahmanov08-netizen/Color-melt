using System;
using ColorMelt.Core;
using UnityEngine;

namespace ColorMelt.Meta
{
    /// <summary>
    /// "Drop of the day": one generated level per calendar day, the same for
    /// everyone on that date. Beating it the first time each day pays a bonus
    /// on top of the usual level coins.
    /// </summary>
    public static class DailyPuzzle
    {
        public const int RewardCoins = 80;
        public const int RewardHints = 1;
        public const int PerfectBonusCoins = 40;

        private const string DoneDayKey = "cm.daily.puzzle.day";
        private const string StarsKey = "cm.daily.puzzle.stars";
        private const string StreakKey = "cm.daily.puzzle.streak";

        private static readonly LevelGenerator.Settings Normal = new LevelGenerator.Settings
        {
            routes = 5, minBlocks = 5, maxBlocks = 6, minOptimal = 5, maxOptimal = 6, extraMoves = 2, maxAttempts = 4000
        };

        private static readonly LevelGenerator.Settings Relaxed = new LevelGenerator.Settings
        {
            routes = 4, minBlocks = 4, maxBlocks = 5, minOptimal = 3, maxOptimal = 7, extraMoves = 2, maxAttempts = 4000
        };

        private static int _levelDay = int.MinValue;
        private static LevelData _level;

        public static event Action Changed;

        public static bool DoneToday => PlayerPrefs.GetInt(DoneDayKey, int.MinValue) == DailyClock.Today;

        /// <summary>Best stars today, 0 if not beaten yet.</summary>
        public static int StarsToday => DoneToday ? PlayerPrefs.GetInt(StarsKey, 0) : 0;

        /// <summary>Days in a row the puzzle was beaten, counting today or yesterday.</summary>
        public static int Streak
        {
            get
            {
                var last = PlayerPrefs.GetInt(DoneDayKey, int.MinValue);
                return last >= DailyClock.Today - 1 ? PlayerPrefs.GetInt(StreakKey, 0) : 0;
            }
        }

        /// <summary>Today's level, generated on first use and kept for the rest of the day.</summary>
        public static LevelData TodayLevel
        {
            get
            {
                var day = DailyClock.Today;
                if (_level != null && _levelDay == day) return _level;

                if (_level != null) UnityEngine.Object.Destroy(_level);
                var seed = day * 31337 + 7;
                _level = LevelGenerator.Generate(seed, Normal) ?? LevelGenerator.Generate(seed + 1, Relaxed);
                if (_level == null)
                {
                    // Never expected; fall back to a regular level so the button still works.
                    var database = LevelDatabase.Instance;
                    _level = UnityEngine.Object.Instantiate(database.Get(20 + day % Mathf.Max(1, database.Count - 20)));
                }
                _level.name = "Daily " + day;
                _levelDay = day;
                return _level;
            }
        }

        /// <summary>Records a win. Returns the bonus coins paid now (0 if the puzzle was already beaten today).</summary>
        public static int Complete(int stars)
        {
            var today = DailyClock.Today;
            var first = !DoneToday;
            var bonus = 0;

            if (first)
            {
                var last = PlayerPrefs.GetInt(DoneDayKey, int.MinValue);
                var streak = last == today - 1 ? PlayerPrefs.GetInt(StreakKey, 0) + 1 : 1;
                PlayerPrefs.SetInt(StreakKey, streak);
                PlayerPrefs.SetInt(DoneDayKey, today);
                PlayerPrefs.SetInt(StarsKey, stars);
                bonus = RewardCoins + (stars >= 3 ? PerfectBonusCoins : 0);
                Progress.AddCoins(bonus);
                Progress.AddHints(RewardHints);
                DailyQuests.Report(QuestStat.DailyPuzzle);
            }
            else if (stars > PlayerPrefs.GetInt(StarsKey, 0))
            {
                PlayerPrefs.SetInt(StarsKey, stars);
            }

            PlayerPrefs.Save();
            Changed?.Invoke();
            return bonus;
        }
    }
}
