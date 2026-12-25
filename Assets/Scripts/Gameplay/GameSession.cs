using ColorMelt.Core;
using ColorMelt.Meta;
using UnityEngine;

namespace ColorMelt.Gameplay
{
    /// <summary>
    /// Scene flow between the menu and the single game scene, with a short
    /// fade. The game scene reads LevelIndex to know which level to build,
    /// or plays the daily puzzle when IsDaily is set.
    /// </summary>
    public static class GameSession
    {
        public const string MenuScene = "Main Menu";
        public const string GameScene = "Game";

        private static int _levelIndex = -1;

        /// <summary>Level to play; defaults to the furthest unlocked one.</summary>
        public static int LevelIndex
        {
            get
            {
                if (_levelIndex < 0)
                    _levelIndex = ContinueLevelIndex;
                return _levelIndex;
            }
            private set => _levelIndex = value;
        }

        public static int LevelCount => LevelDatabase.Instance != null ? LevelDatabase.Instance.Count : 0;

        public static int ContinueLevelIndex => Mathf.Clamp(Progress.UnlockedLevel, 0, Mathf.Max(0, LevelCount - 1));

        /// <summary>True while the daily puzzle is being played instead of a numbered level.</summary>
        public static bool IsDaily { get; private set; }

        public static bool HasNextLevel => !IsDaily && LevelIndex + 1 < LevelCount;

        /// <summary>Marks a level as current without loading (editor test runs).</summary>
        public static void SetCurrent(int index) => LevelIndex = index;

        public static void PlayLevel(int index)
        {
            IsDaily = false;
            LevelIndex = Mathf.Clamp(index, 0, Mathf.Max(0, LevelCount - 1));
            Load(GameScene);
        }

        /// <summary>Plays today's generated puzzle (DailyPuzzle.TodayLevel).</summary>
        public static void PlayDaily()
        {
            IsDaily = true;
            Load(GameScene);
        }

        public static void Restart()
        {
            if (IsDaily) PlayDaily();
            else PlayLevel(LevelIndex);
        }

        public static void NextLevel() => PlayLevel(HasNextLevel ? LevelIndex + 1 : LevelIndex);

        public static void ToMenu()
        {
            IsDaily = false;
            Load(MenuScene);
        }

        private static void Load(string scene)
        {
            Time.timeScale = 1f;
            SceneFader.Instance.FadeTo(scene);
        }
    }
}
