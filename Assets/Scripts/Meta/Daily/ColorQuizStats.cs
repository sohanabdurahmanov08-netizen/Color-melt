using System;
using UnityEngine;

namespace ColorMelt.Meta
{
    /// <summary>
    /// Saved results of the colour quiz mini-game: the best score ever and
    /// whether today's paid round has been played. Only the first round of
    /// the day pays coins; later rounds are for practice and the record.
    /// </summary>
    public static class ColorQuizStats
    {
        public const int Questions = 10;
        public const int CoinsPerCorrect = 6;
        public const int PerfectBonus = 40;

        private const string BestKey = "cm.quiz.best";
        private const string PaidDayKey = "cm.quiz.paid";

        public static event Action Changed;

        public static int Best => PlayerPrefs.GetInt(BestKey, 0);

        public static bool RewardAvailable => PlayerPrefs.GetInt(PaidDayKey, int.MinValue) != DailyClock.Today;

        public static int RewardFor(int correct) => correct * CoinsPerCorrect + (correct >= Questions ? PerfectBonus : 0);

        /// <summary>Saves a finished round. Returns the coins paid (0 after today's first round).</summary>
        public static int Finish(int correct)
        {
            var paid = 0;
            if (RewardAvailable)
            {
                paid = RewardFor(correct);
                PlayerPrefs.SetInt(PaidDayKey, DailyClock.Today);
                Progress.AddCoins(paid);
            }
            if (correct > Best) PlayerPrefs.SetInt(BestKey, correct);
            PlayerPrefs.Save();

            DailyQuests.ReportBest(QuestStat.ColorQuiz, correct);
            Changed?.Invoke();
            return paid;
        }
    }
}
