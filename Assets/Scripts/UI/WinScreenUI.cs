using System.Collections;
using ColorMelt.Gameplay;
using ColorMelt.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ColorMelt.UI
{
    /// <summary>
    /// Victory window: after the WinCelebration (paint pouring into the jar)
    /// the results rise out of the jar, stars pop in one by one and the coin
    /// reward counts up.
    /// </summary>
    public class WinScreenUI : MonoBehaviour
    {
        [SerializeField] private LevelController level;
        [SerializeField] private UIWindow window;
        [SerializeField, Min(0f)] private float showDelay = 0.6f;
        [Tooltip("Optional: plays before the window and is where the results rise from.")]
        [SerializeField] private WinCelebration celebration;
        [SerializeField] private TMP_Text subtitleText;

        [Header("Stars")]
        [SerializeField] private Image[] stars;
        [SerializeField] private Sprite starOn;
        [SerializeField] private Sprite starOff;

        [Header("Reward")]
        [SerializeField] private TMP_Text rewardText;
        [Tooltip("Old \"x2 for an ad\" button. The game has no ads, so it stays hidden.")]
        [SerializeField] private Button doubleButton;

        [Header("Navigation")]
        [SerializeField] private Button nextButton;
        [SerializeField] private Button menuButton;

        private LevelResult _result;

        private void Awake()
        {
            nextButton?.onClick.AddListener(() =>
            {
                if (GameSession.HasNextLevel) GameSession.NextLevel();
                else GameSession.ToMenu();
            });
            menuButton?.onClick.AddListener(GameSession.ToMenu);
            if (doubleButton != null) doubleButton.gameObject.SetActive(false);
        }

        private void OnEnable() => level.Won += OnWon;
        private void OnDisable() => level.Won -= OnWon;

        private void OnWon(LevelResult result)
        {
            _result = result;
            StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            if (celebration != null)
                yield return celebration.Play(_result);
            else
                yield return new WaitForSeconds(showDelay);

            foreach (var star in stars)
            {
                star.sprite = starOff;
                star.transform.localScale = Vector3.one;
            }
            if (rewardText != null) rewardText.text = "+0";
            if (subtitleText != null) subtitleText.text = Subtitle();

            if (celebration != null) window.OpenFrom(celebration.MouthPoint);
            else window.Open();
            AudioManager.PlayWin();
            yield return new WaitForSecondsRealtime(0.35f);

            for (var index = 0; index < stars.Length && index < _result.stars; index++)
            {
                yield return PopStar(stars[index]);
                yield return new WaitForSecondsRealtime(0.12f);
            }

            yield return CountReward(0, _result.reward);
        }

        private string Subtitle()
        {
            if (!level.IsDaily)
                return GameSession.HasNextLevel
                    ? Localization.Format("win.subtitle", level.LevelIndex + 1)
                    : Localization.Get("win.all_done");

            var text = Localization.Get("win.daily_subtitle");
            if (_result.dailyBonus > 0)
                text += "\n<size=70%>" + Localization.Get("win.daily_bonus") + " " +
                        Localization.Plural("count.coins", _result.dailyBonus) + ", " +
                        Localization.Plural("daily.plus_hints", DailyPuzzle.RewardHints) + "</size>";
            return text;
        }

        private IEnumerator PopStar(Image star)
        {
            star.sprite = starOn;
            AudioManager.PlayPop();
            const float duration = 0.3f;
            for (var time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                var t = time / duration;
                star.transform.localScale = Vector3.one * (t < 0.6f ? Mathf.Lerp(0.2f, 1.35f, t / 0.6f) : Mathf.Lerp(1.35f, 1f, (t - 0.6f) / 0.4f));
                yield return null;
            }
            star.transform.localScale = Vector3.one;
        }

        private IEnumerator CountReward(int from, int to)
        {
            if (rewardText == null) yield break;
            const float duration = 0.5f;
            for (var time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                rewardText.text = "+" + Mathf.RoundToInt(Mathf.Lerp(from, to, time / duration));
                yield return null;
            }
            rewardText.text = "+" + to;
        }
    }
}
