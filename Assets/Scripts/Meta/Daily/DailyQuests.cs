using System;
using UnityEngine;
using Random = System.Random;

namespace ColorMelt.Meta
{
    /// <summary>What a daily quest counts. Gameplay reports these through DailyQuests.Report.</summary>
    public enum QuestStat
    {
        MeltBlocks,
        /// <summary>Blocks of a light colour (a hue with White), e.g. Pink.</summary>
        MeltTints,
        /// <summary>Blocks of a dark colour (a hue with Black), e.g. Navy.</summary>
        MeltShades,
        WinLevels,
        ThreeStarWins,
        /// <summary>Pours that melt two or more blocks at once, cascade included.</summary>
        Combos,
        WinWithoutHints,
        Pours,
        DailyPuzzle,
        ColorQuiz
    }

    /// <summary>
    /// Three quests a day, picked from the date so they are the same all day.
    /// The first two come from ordinary play, the third is the daily puzzle or
    /// the colour quiz. Each pays coins when claimed; claiming all three opens
    /// a bonus chest.
    /// </summary>
    public static class DailyQuests
    {
        public const int Count = 3;
        public const int BonusCoins = 60;
        public const int BonusHints = 2;

        private const string DayKey = "cm.dq.day";
        private const string ProgressKey = "cm.dq.progress.";
        private const string ClaimedKey = "cm.dq.claimed.";
        private const string BonusKey = "cm.dq.bonus";

        private struct Definition
        {
            public readonly QuestStat stat;
            public readonly int[] targets;
            public readonly int[] rewards;

            public Definition(QuestStat stat, int[] targets, int[] rewards)
            {
                this.stat = stat;
                this.targets = targets;
                this.rewards = rewards;
            }
        }

        private static readonly Definition[] PlayQuests =
        {
            new Definition(QuestStat.MeltBlocks, new[] { 15, 25, 40 }, new[] { 30, 45, 70 }),
            new Definition(QuestStat.MeltTints, new[] { 4, 7, 10 }, new[] { 35, 50, 70 }),
            new Definition(QuestStat.MeltShades, new[] { 4, 7, 10 }, new[] { 35, 50, 70 }),
            new Definition(QuestStat.WinLevels, new[] { 2, 3, 5 }, new[] { 30, 45, 70 }),
            new Definition(QuestStat.ThreeStarWins, new[] { 1, 2, 3 }, new[] { 35, 55, 75 }),
            new Definition(QuestStat.Combos, new[] { 1, 2, 3 }, new[] { 40, 60, 80 }),
            new Definition(QuestStat.WinWithoutHints, new[] { 2, 3, 4 }, new[] { 35, 50, 70 }),
            new Definition(QuestStat.Pours, new[] { 25, 40, 60 }, new[] { 25, 40, 60 })
        };

        private static readonly Definition[] SpecialQuests =
        {
            new Definition(QuestStat.DailyPuzzle, new[] { 1 }, new[] { 50 }),
            // Correct answers in one colour quiz round.
            new Definition(QuestStat.ColorQuiz, new[] { 6 }, new[] { 50 })
        };

        public struct Quest
        {
            public QuestStat stat;
            public int target;
            public int reward;
            public int progress;
            public bool claimed;

            public bool IsDone => progress >= target;
            public bool CanClaim => IsDone && !claimed;
        }

        /// <summary>Any progress, claim or new day.</summary>
        public static event Action Changed;
        /// <summary>A quest just reached its target (its reward still waits to be claimed).</summary>
        public static event Action<Quest> Completed;

        private static int _builtDay = int.MinValue;
        private static readonly Quest[] Today = new Quest[Count];

        public static Quest Get(int index)
        {
            EnsureToday();
            return Today[index];
        }

        public static bool AnyToClaim
        {
            get
            {
                EnsureToday();
                foreach (var quest in Today)
                    if (quest.CanClaim) return true;
                return CanClaimBonus;
            }
        }

        public static bool AllClaimed
        {
            get
            {
                EnsureToday();
                foreach (var quest in Today)
                    if (!quest.claimed) return false;
                return true;
            }
        }

        public static bool BonusClaimed
        {
            get
            {
                EnsureToday();
                return PlayerPrefs.GetInt(BonusKey, 0) == 1;
            }
        }

        public static bool CanClaimBonus => AllClaimed && !BonusClaimed;

        /// <summary>Counts progress for today's quests that track this stat.</summary>
        public static void Report(QuestStat stat, int amount = 1)
        {
            if (amount <= 0) return;
            EnsureToday();

            var changed = false;
            for (var index = 0; index < Count; index++)
            {
                var quest = Today[index];
                if (quest.stat != stat || quest.IsDone) continue;

                quest.progress = Mathf.Min(quest.target, quest.progress + amount);
                Today[index] = quest;
                PlayerPrefs.SetInt(ProgressKey + index, quest.progress);
                changed = true;
                if (quest.IsDone) Completed?.Invoke(quest);
            }
            if (!changed) return;

            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Like Report, but keeps the best single result (e.g. a quiz score).</summary>
        public static void ReportBest(QuestStat stat, int value)
        {
            EnsureToday();
            for (var index = 0; index < Count; index++)
                if (Today[index].stat == stat && value > Today[index].progress)
                    Report(stat, value - Today[index].progress);
        }

        public static bool Claim(int index)
        {
            EnsureToday();
            var quest = Today[index];
            if (!quest.CanClaim) return false;

            quest.claimed = true;
            Today[index] = quest;
            PlayerPrefs.SetInt(ClaimedKey + index, 1);
            PlayerPrefs.Save();
            Progress.AddCoins(quest.reward);
            Changed?.Invoke();
            return true;
        }

        public static bool ClaimBonus()
        {
            if (!CanClaimBonus) return false;
            PlayerPrefs.SetInt(BonusKey, 1);
            PlayerPrefs.Save();
            Progress.AddCoins(BonusCoins);
            Progress.AddHints(BonusHints);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Builds today's quests, clearing saved progress when the day has changed.</summary>
        private static void EnsureToday()
        {
            var day = DailyClock.Today;
            if (_builtDay == day) return;
            _builtDay = day;

            if (PlayerPrefs.GetInt(DayKey, int.MinValue) != day)
            {
                PlayerPrefs.SetInt(DayKey, day);
                PlayerPrefs.SetInt(BonusKey, 0);
                for (var index = 0; index < Count; index++)
                {
                    PlayerPrefs.SetInt(ProgressKey + index, 0);
                    PlayerPrefs.SetInt(ClaimedKey + index, 0);
                }
                PlayerPrefs.Save();
            }

            var random = new Random(day * 7919 + 101);
            var first = random.Next(PlayQuests.Length);
            var second = (first + 1 + random.Next(PlayQuests.Length - 1)) % PlayQuests.Length;
            var picks = new[]
            {
                PlayQuests[first],
                PlayQuests[second],
                SpecialQuests[random.Next(SpecialQuests.Length)]
            };

            for (var index = 0; index < Count; index++)
            {
                var definition = picks[index];
                var tier = random.Next(definition.targets.Length);
                Today[index] = new Quest
                {
                    stat = definition.stat,
                    target = definition.targets[tier],
                    reward = definition.rewards[tier],
                    progress = Mathf.Min(definition.targets[tier], PlayerPrefs.GetInt(ProgressKey + index, 0)),
                    claimed = PlayerPrefs.GetInt(ClaimedKey + index, 0) == 1
                };
            }
            Changed?.Invoke();
        }
    }
}
