using ColorMelt.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ColorMelt.UI
{
    /// <summary>Coin sink: buy hint packs. The old free-coins-for-an-ad button stays hidden.</summary>
    public class ShopUI : MonoBehaviour
    {
        [SerializeField] private UIWindow window;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text hintsText;
        [SerializeField] private Button buyHintsButton;
        [SerializeField] private TMP_Text buyHintsLabel;
        [Tooltip("Old free-coins-for-an-ad button. The game has no ads, so it stays hidden.")]
        [SerializeField] private Button freeCoinsButton;

        private void Awake()
        {
            closeButton?.onClick.AddListener(() => window?.Close());
            buyHintsButton?.onClick.AddListener(BuyHints);
            HideFreeCoins();
        }

        /// <summary>Hides the ad button and moves the hint pack into the middle of the space both used.</summary>
        private void HideFreeCoins()
        {
            if (freeCoinsButton == null) return;
            freeCoinsButton.gameObject.SetActive(false);
            if (buyHintsButton == null) return;

            var buy = (RectTransform)buyHintsButton.transform;
            var free = (RectTransform)freeCoinsButton.transform;
            if (buy.parent == free.parent)
                buy.anchoredPosition = (buy.anchoredPosition + free.anchoredPosition) * 0.5f;
        }

        private void OnEnable()
        {
            Progress.HintsChanged += OnChanged;
            Localization.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Progress.HintsChanged -= OnChanged;
            Localization.Changed -= Refresh;
        }

        private void OnChanged(int _) => Refresh();

        private void Refresh()
        {
            var config = GameConfig.Instance;
            if (hintsText != null) hintsText.text = Localization.Plural("count.hints_owned", Progress.Hints);
            if (buyHintsLabel != null)
                buyHintsLabel.text = $"{Localization.Plural("count.hint_pack", config.hintPackSize)}\n" +
                                     $"<size=70%>{Localization.Plural("count.coins", config.hintPackCost)}</size>";
        }

        private void BuyHints()
        {
            var config = GameConfig.Instance;
            if (!Progress.TrySpendCoins(config.hintPackCost))
            {
                Toast.Show(Localization.Get("toast.not_enough_coins"));
                return;
            }

            Progress.AddHints(config.hintPackSize);
            Achievements.Add(AchievementStat.HintPacksBought);
            Toast.Show(Localization.Plural("count.hints_added", config.hintPackSize));
        }
    }
}
