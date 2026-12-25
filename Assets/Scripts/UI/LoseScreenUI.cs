using System.Collections;
using ColorMelt.Gameplay;
using ColorMelt.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ColorMelt.UI
{
    /// <summary>
    /// Defeat window with a second chance: extra moves for coins.
    /// </summary>
    public class LoseScreenUI : MonoBehaviour
    {
        [SerializeField] private LevelController level;
        [SerializeField] private UIWindow window;
        [SerializeField, Min(0f)] private float showDelay = 0.5f;

        [SerializeField] private Button retryButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueLabel;
        [Tooltip("Shows how close the player got, e.g. \"Only 2 blocks left!\"")]
        [SerializeField] private TMP_Text detailText;

        private void Awake()
        {
            retryButton?.onClick.AddListener(GameSession.Restart);
            menuButton?.onClick.AddListener(GameSession.ToMenu);
            continueButton?.onClick.AddListener(Continue);
        }

        private void OnEnable() => level.Lost += OnLost;
        private void OnDisable() => level.Lost -= OnLost;

        private void OnLost() => StartCoroutine(ShowRoutine());

        private IEnumerator ShowRoutine()
        {
            yield return new WaitForSeconds(showDelay);
            RefreshContinue();
            RefreshDetail();
            window.Open();
            AudioManager.PlayLose();
        }

        private void RefreshContinue()
        {
            if (continueLabel == null) return;
            var config = GameConfig.Instance;
            var price = Localization.Plural("count.coins", config.continueCost);
            continueLabel.text = $"{Localization.Plural("count.moves_reward", config.continueMoves)}\n<size=70%>{price}</size>";
        }

        private void RefreshDetail()
        {
            if (detailText == null) return;
            var left = level.Model.IntactBlockCount;
            detailText.text = $"{Localization.Get("lose.out_of_moves")}\n" +
                              $"<size=75%>{Localization.Plural("lose.blocks_left", left)}</size>";
        }

        private void Continue()
        {
            var config = GameConfig.Instance;
            if (!Progress.TrySpendCoins(config.continueCost))
            {
                Toast.Show(Localization.Get("toast.not_enough_coins"));
                return;
            }
            Resume(config.continueMoves);
        }

        private void Resume(int moves)
        {
            window.Close();
            level.Continue(moves);
            Achievements.Add(AchievementStat.Continues);
        }
    }
}
