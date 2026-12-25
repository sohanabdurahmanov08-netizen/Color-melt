using ColorMelt.Gameplay;
using ColorMelt.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ColorMelt.UI
{
    /// <summary>
    /// "Daily" hub opened from the main menu: the 7-day login calendar, three
    /// daily quests with a bonus chest, and the two daily games (the drop of
    /// the day puzzle and the colour quiz). Built in code on its own canvas,
    /// so no scene has to be edited. The content is rebuilt whenever any
    /// daily state changes.
    /// </summary>
    public class DailyWindow : MonoBehaviour
    {
        private const int SortingOrder = 60;
        private const float CardWidth = 1160f;
        private const float InnerWidth = 1060f;

        private static DailyWindow _instance;

        private CanvasGroup _group;
        private RectTransform _card;
        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _timer;
        private Coroutine _animation;
        private int _builtDay;
        private float _nextTimerUpdate;
        private bool _dirty;

        public static bool IsOpen => _instance != null && _instance._group.blocksRaycasts;

        /// <summary>Opens the hub in the current scene, creating it on first use.</summary>
        public static void Open()
        {
            if (_instance == null)
            {
                var canvas = DailyUI.CreateCanvas("Daily Window", SortingOrder);
                _instance = canvas.gameObject.AddComponent<DailyWindow>();
                _instance.Build();
            }
            _instance.Show();
        }

        private void OnEnable()
        {
            DailyLogin.Changed += MarkDirty;
            DailyQuests.Changed += MarkDirty;
            DailyPuzzle.Changed += MarkDirty;
            ColorQuizStats.Changed += MarkDirty;
            Localization.Changed += MarkDirty;
        }

        private void OnDisable()
        {
            DailyLogin.Changed -= MarkDirty;
            DailyQuests.Changed -= MarkDirty;
            DailyPuzzle.Changed -= MarkDirty;
            ColorQuizStats.Changed -= MarkDirty;
            Localization.Changed -= MarkDirty;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void MarkDirty() => _dirty = true;

        private void Update()
        {
            if (!IsOpen) return;

            if (_dirty || _builtDay != DailyClock.Today)
            {
                _dirty = false;
                Rebuild();
            }

            if (Time.unscaledTime >= _nextTimerUpdate)
            {
                _nextTimerUpdate = Time.unscaledTime + 1f;
                _timer.text = Localization.Format("daily.new_in", DailyClock.UntilTomorrowText);
            }
        }

        private void Show()
        {
            transform.SetAsLastSibling();
            Rebuild();
            _scroll.verticalNormalizedPosition = 1f;
            _nextTimerUpdate = 0f;
            AudioManager.PlayPop();
            Animate(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            Animate(false);
        }

        private void Animate(bool open)
        {
            if (_animation != null) StopCoroutine(_animation);
            _animation = StartCoroutine(DailyUI.Pop(_group, _card, open, () => _animation = null));
        }

        // ---------------------------------------------------------------- frame

        private void Build()
        {
            var style = DailyUI.Style;
            var root = (RectTransform)transform;

            var dim = DailyUI.Image(root, "Dim", DailyUI.Square, style.dim, sliced: true);
            DailyUI.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.onClick.AddListener(Close);
            _group = dim.gameObject.AddComponent<CanvasGroup>();

            // The card is a child of the dim layer so both fade together.
            var card = DailyUI.Image(dim.transform, "Card", style.windowCard, Color.white, sliced: true);
            card.raycastTarget = true;
            // Taps on the card must not bubble up to the dim layer, which closes the window.
            card.gameObject.AddComponent<DailyClickBlocker>();
            _card = card.rectTransform;
            _card.anchorMin = new Vector2(0.5f, 0f);
            _card.anchorMax = new Vector2(0.5f, 1f);
            _card.pivot = new Vector2(0.5f, 0.5f);
            _card.sizeDelta = new Vector2(CardWidth, -420f);
            _card.anchoredPosition = new Vector2(0f, -70f);

            var ribbon = DailyUI.Image(_card, "Ribbon", style.ribbon, Color.white, sliced: true);
            DailyUI.Place(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 20f), new Vector2(860f, 190f));
            var title = DailyUI.Text(ribbon.transform, "Title", Localization.Get("daily.title"), 82f, onButton: true);
            DailyUI.Stretch(title.rectTransform, 150f, 40f, 150f, 30f);
            title.gameObject.AddComponent<LocalizedTextBinder>().Bind("daily.title");

            var close = DailyUI.Button(_card, "Close", style.buttonPink, "", 10f, Close);
            DailyUI.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(140f, 140f));
            var cross = DailyUI.Image(close.transform, "Icon", style.iconClose, Color.white);
            DailyUI.Stretch(cross.rectTransform, 34f, 40f, 34f, 28f);

            _timer = DailyUI.Text(_card, "Timer", "", 44f, onButton: false);
            _timer.color = style.mutedInk;
            DailyUI.Place(_timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 60f));

            // Scrolling body.
            var viewport = DailyUI.Rect("Viewport", _card);
            DailyUI.Stretch(viewport, 40f, 50f, 40f, 200f);
            viewport.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 20);
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(1f, 1f, 1f, 0f);

            _content = DailyUI.Rect("Content", viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.sizeDelta = Vector2.zero;
            var column = _content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(10, 10, 10, 30);
            column.spacing = 22f;
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _content;
            _scroll.viewport = viewport;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.decelerationRate = 0.12f;
            _scroll.scrollSensitivity = 40f;

            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private void Rebuild()
        {
            var scrollPosition = _content.anchoredPosition;
            for (var child = _content.childCount - 1; child >= 0; child--)
                Destroy(_content.GetChild(child).gameObject);

            _builtDay = DailyClock.Today;
            BuildLogin();
            BuildQuests();
            BuildGames();

            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            _content.anchoredPosition = scrollPosition;
            _timer.text = Localization.Format("daily.new_in", DailyClock.UntilTomorrowText);
        }

        private TextMeshProUGUI SectionTitle(string key)
        {
            var text = DailyUI.Text(_content, "Section", Localization.Get(key), 54f, onButton: false,
                TextAlignmentOptions.MidlineLeft);
            DailyUI.Layout(text, 80f);
            return text;
        }

        // ---------------------------------------------------------------- login calendar

        private void BuildLogin()
        {
            var style = DailyUI.Style;
            SectionTitle("daily.login_title");

            var row = DailyUI.Rect("Calendar", _content);
            DailyUI.Layout(row, 210f);
            var layout = DailyUI.Row(row, 12f);
            layout.childForceExpandWidth = true;

            var ready = -1;
            for (var day = 0; day < DailyLogin.Days; day++)
            {
                var state = DailyLogin.StateOf(day);
                if (state == DailyLogin.DayState.Ready) ready = day;
                var big = day == DailyLogin.Days - 1;

                var sprite = state == DailyLogin.DayState.Claimed ? style.buttonGreen
                    : state == DailyLogin.DayState.Ready ? style.buttonYellow
                    : big ? style.buttonPurple : style.buttonWhite;
                var onColour = sprite != style.buttonWhite;

                var tile = DailyUI.Image(row, "Day " + (day + 1), sprite, Color.white, sliced: true);
                DailyUI.Layout(tile, 210f);

                var label = DailyUI.Text(tile.transform, "Day", Localization.Format("daily.day", day + 1), 32f, onColour);
                DailyUI.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(130f, 44f));

                var coin = DailyUI.Image(tile.transform, "Coin", style.coin, Color.white);
                DailyUI.Place(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(66f, 66f));

                var amount = DailyUI.Text(tile.transform, "Amount", "+" + DailyLogin.CoinsFor(day), 36f, onColour);
                DailyUI.Place(amount.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(130f, 46f));

                if (DailyLogin.HintsFor(day) > 0)
                {
                    var hint = DailyUI.Image(tile.transform, "Hint", style.iconHint, Color.white);
                    DailyUI.Place(hint.rectTransform, new Vector2(1f, 1f), new Vector2(-8f, 4f), new Vector2(54f, 54f));
                }

                if (state == DailyLogin.DayState.Claimed)
                {
                    coin.color = new Color(1f, 1f, 1f, 0.35f);
                    var check = DailyUI.Image(tile.transform, "Check", style.iconCheck, Color.white);
                    DailyUI.Place(check.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(84f, 84f));
                }
                else if (state == DailyLogin.DayState.Ready)
                {
                    tile.gameObject.AddComponent<DailyPulse>();
                }
            }

            Button claim;
            if (ready >= 0)
            {
                var hints = DailyLogin.HintsFor(ready);
                var text = Localization.Format("daily.claim_coins", DailyLogin.CoinsFor(ready)) +
                           (hints > 0 ? " " + Localization.Plural("daily.plus_hints", hints) : "");
                claim = DailyUI.Button(_content, "Claim", style.buttonGreen, text, 58f, ClaimLogin);
                // On the label: the button's own scale belongs to UIButtonFeedback.
                DailyUI.LabelOf(claim).gameObject.AddComponent<DailyPulse>().amount = 0.05f;
            }
            else
            {
                claim = DailyUI.Button(_content, "Claim", style.buttonGray, Localization.Get("daily.come_back"), 50f, null);
                claim.interactable = false;
            }
            DailyUI.Layout(claim, 150f);
        }

        private void ClaimLogin()
        {
            var day = DailyLogin.Claim();
            if (day < 0) return;
            AudioManager.PlayCoin();
            var hints = DailyLogin.HintsFor(day);
            Toast.Show(Localization.Plural("count.coins_added", DailyLogin.CoinsFor(day)) +
                       (hints > 0 ? "\n" + Localization.Plural("count.hints_added", hints) : ""));
        }

        // ---------------------------------------------------------------- quests

        private void BuildQuests()
        {
            var style = DailyUI.Style;
            SectionTitle("daily.quests_title");

            for (var index = 0; index < DailyQuests.Count; index++)
            {
                var quest = DailyQuests.Get(index);
                var questIndex = index;

                var row = DailyUI.Image(_content, "Quest " + (index + 1), style.well, Color.white, sliced: true);
                DailyUI.Layout(row, 200f);

                var title = DailyUI.Text(row.transform, "Title", DailyText.QuestTitle(quest), 44f, onButton: false,
                    TextAlignmentOptions.MidlineLeft);
                title.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                title.rectTransform.anchorMax = new Vector2(1f, 1f);
                title.rectTransform.offsetMin = new Vector2(36f, 0f);
                title.rectTransform.offsetMax = new Vector2(-320f, -14f);
                if (quest.claimed) title.color = style.mutedInk;

                ProgressBar(row.transform, quest.progress / (float)quest.target, DailyText.Progress(quest));

                var buttonRect = DailyUI.Rect("Action", row.transform);
                DailyUI.Place(buttonRect, new Vector2(1f, 0.5f), new Vector2(-165f, 4f), new Vector2(280f, 150f));
                if (quest.claimed)
                {
                    var check = DailyUI.Image(buttonRect, "Done", style.iconCheck, style.barFill);
                    DailyUI.Place(check.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
                }
                else
                {
                    var button = DailyUI.Button(buttonRect, "Claim", quest.CanClaim ? style.buttonGreen : style.buttonWhite,
                        "", 10f, () => ClaimQuest(questIndex));
                    DailyUI.Stretch((RectTransform)button.transform);
                    button.interactable = quest.CanClaim;
                    var coins = DailyUI.CoinAmount(button.transform, quest.reward, 52f, quest.CanClaim);
                    DailyUI.Stretch(coins, 20f, 24f, 20f, 10f);
                    if (quest.CanClaim) coins.gameObject.AddComponent<DailyPulse>().amount = 0.06f;
                }
            }

            // Bonus chest for finishing all three.
            var bonus = DailyUI.Image(_content, "Bonus", style.well, Color.white, sliced: true);
            DailyUI.Layout(bonus, 170f);
            var bonusText = DailyUI.Text(bonus.transform, "Text",
                Localization.Get("daily.bonus") + "\n<size=80%>" +
                Localization.Plural("count.coins", DailyQuests.BonusCoins) + " + " +
                Localization.Plural("daily.plus_hints", DailyQuests.BonusHints) + "</size>",
                44f, onButton: false, TextAlignmentOptions.MidlineLeft);
            DailyUI.Stretch(bonusText.rectTransform, 36f, 10f, 320f, 10f);

            var bonusAction = DailyUI.Rect("Action", bonus.transform);
            DailyUI.Place(bonusAction, new Vector2(1f, 0.5f), new Vector2(-165f, 4f), new Vector2(280f, 140f));
            if (DailyQuests.BonusClaimed)
            {
                bonusText.color = style.mutedInk;
                var check = DailyUI.Image(bonusAction, "Done", style.iconCheck, style.barFill);
                DailyUI.Place(check.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            }
            else
            {
                var canClaim = DailyQuests.CanClaimBonus;
                var button = DailyUI.Button(bonusAction, "Claim", canClaim ? style.buttonYellow : style.buttonGray,
                    Localization.Get(canClaim ? "daily.open" : "daily.locked"), 46f, ClaimBonus);
                DailyUI.Stretch((RectTransform)button.transform);
                button.interactable = canClaim;
                if (canClaim) DailyUI.LabelOf(button).gameObject.AddComponent<DailyPulse>().amount = 0.06f;
            }
        }

        private void ProgressBar(Transform parent, float fill, string label)
        {
            var style = DailyUI.Style;
            var back = DailyUI.Image(parent, "Bar", DailyUI.Square, style.barBack, sliced: true);
            var rect = back.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(36f, 40f);
            rect.offsetMax = new Vector2(-330f, 84f);

            var bar = DailyUI.Image(back.transform, "Fill", DailyUI.Square, style.barFill, sliced: true);
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
            bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;

            var text = DailyUI.Text(back.transform, "Value", label, 32f, onButton: false);
            DailyUI.Stretch(text.rectTransform);
        }

        private void ClaimQuest(int index)
        {
            var reward = DailyQuests.Get(index).reward;
            if (!DailyQuests.Claim(index)) return;
            AudioManager.PlayCoin();
            Toast.Show(Localization.Plural("count.coins_added", reward));
        }

        private void ClaimBonus()
        {
            if (!DailyQuests.ClaimBonus()) return;
            AudioManager.PlayWin();
            Toast.Show(Localization.Plural("count.coins_added", DailyQuests.BonusCoins) + "\n" +
                       Localization.Plural("count.hints_added", DailyQuests.BonusHints));
        }

        // ---------------------------------------------------------------- daily games

        private void BuildGames()
        {
            var style = DailyUI.Style;
            SectionTitle("daily.games_title");

            var row = DailyUI.Rect("Games", _content);
            DailyUI.Layout(row, 420f);
            var layout = DailyUI.Row(row, 30f);
            layout.childForceExpandWidth = true;

            // Drop of the day.
            string puzzleStatus;
            if (DailyPuzzle.DoneToday)
                puzzleStatus = Localization.Get("daily.puzzle_done");
            else
                puzzleStatus = Localization.Plural("count.coins", DailyPuzzle.RewardCoins) + "\n<size=80%>" +
                               Localization.Plural("daily.plus_hints", DailyPuzzle.RewardHints) + "</size>";
            if (DailyPuzzle.Streak > 1)
                puzzleStatus += "\n<size=70%>" + Localization.Plural("daily.streak", DailyPuzzle.Streak) + "</size>";
            GameTile(row, style.buttonPurple, style.iconDrop, "daily.puzzle_title", puzzleStatus, !DailyPuzzle.DoneToday,
                PlayPuzzle, DailyPuzzle.DoneToday ? DailyPuzzle.StarsToday : -1);

            // Colour quiz.
            var quizStatus = ColorQuizStats.RewardAvailable
                ? Localization.Format("daily.quiz_reward", ColorQuizStats.RewardFor(ColorQuizStats.Questions))
                : Localization.Get("daily.quiz_practice");
            if (ColorQuizStats.Best > 0)
                quizStatus += "\n<size=80%>" + Localization.Format("daily.quiz_best", ColorQuizStats.Best, ColorQuizStats.Questions) + "</size>";
            GameTile(row, style.buttonOrange, style.iconBrush, "daily.quiz_title", quizStatus, ColorQuizStats.RewardAvailable,
                () => ColorQuizWindow.Open());
        }

        private static void GameTile(RectTransform parent, Sprite sprite, Sprite icon, string titleKey, string status,
            bool highlight, UnityEngine.Events.UnityAction onClick, int stars = -1)
        {
            var button = DailyUI.Button(parent, titleKey, sprite, "", 10f, onClick);
            DailyUI.Layout(button, 420f);
            var label = DailyUI.LabelOf(button);
            label.gameObject.SetActive(false);

            var image = DailyUI.Image(button.transform, "Icon", icon, Color.white);
            DailyUI.Place(image.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(120f, 120f));

            var title = DailyUI.Text(button.transform, "Title", Localization.Get(titleKey), 52f, onButton: true);
            DailyUI.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -195f), new Vector2(460f, 70f));

            var text = DailyUI.Text(button.transform, "Status", status, 38f, onButton: true);
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(1f, 0f);
            text.rectTransform.pivot = new Vector2(0.5f, 0f);
            text.rectTransform.offsetMin = new Vector2(24f, 34f);
            text.rectTransform.offsetMax = new Vector2(-24f, stars >= 0 ? 120f : 190f);

            if (stars >= 0)
            {
                var style = DailyUI.Style;
                for (var star = 0; star < 3; star++)
                {
                    var starImage = DailyUI.Image(button.transform, "Star", star < stars ? style.starOn : style.starOff, Color.white);
                    DailyUI.Place(starImage.rectTransform, new Vector2(0.5f, 0f), new Vector2((star - 1) * 86f, 165f),
                        new Vector2(80f, 80f));
                }
            }

            if (highlight)
            {
                var badge = DailyUI.Image(button.transform, "Badge", DailyUI.Circle, new Color32(0xF2, 0x4B, 0x5B, 0xFF));
                DailyUI.Place(badge.rectTransform, new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(64f, 64f));
                var mark = DailyUI.Text(badge.transform, "Mark", "!", 46f, onButton: true);
                DailyUI.Stretch(mark.rectTransform);
            }
        }

        private void PlayPuzzle()
        {
            Close();
            GameSession.PlayDaily();
        }
    }

    /// <summary>Gentle breathing scale that draws the eye to something claimable.</summary>
    internal class DailyPulse : MonoBehaviour
    {
        public float amount = 0.06f;
        public float speed = 4f;

        private void Update()
        {
            transform.localScale = Vector3.one * (1f + amount * Mathf.Sin(Time.unscaledTime * speed));
        }

        private void OnDisable() => transform.localScale = Vector3.one;
    }

    /// <summary>Keeps a label in the current language for windows that are not rebuilt.</summary>
    internal class LocalizedTextBinder : MonoBehaviour
    {
        private string _key;
        private TMP_Text _text;

        public void Bind(string key)
        {
            _key = key;
            _text = GetComponent<TMP_Text>();
            Refresh();
        }

        private void OnEnable() => Localization.Changed += Refresh;
        private void OnDisable() => Localization.Changed -= Refresh;

        private void Refresh()
        {
            if (_text != null && !string.IsNullOrEmpty(_key)) _text.text = Localization.Get(_key);
        }
    }
}
