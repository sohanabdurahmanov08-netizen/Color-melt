using System.Collections;
using System.Collections.Generic;
using ColorMelt.Core;
using ColorMelt.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ColorMelt.UI
{
    /// <summary>
    /// "Guess the colour" mini-game: ten quick questions about the game's own
    /// mixing rules, with a timer each. Half ask which colour two paints make
    /// (pick a swatch), half ask what a colour is mixed from (pick a recipe).
    /// Questions get harder as the round goes on. The first round of the day
    /// pays coins; later rounds count towards the record only.
    /// </summary>
    public class ColorQuizWindow : MonoBehaviour
    {
        private const int SortingOrder = 70;
        private const float QuestionTime = 8f;
        private const float RevealTime = 1.1f;

        private static readonly Color Correct = new Color32(0x4C, 0xC9, 0x6B, 0xFF);
        private static readonly Color Wrong = new Color32(0xF2, 0x4B, 0x5B, 0xFF);

        private static ColorQuizWindow _instance;

        private CanvasGroup _group;
        private RectTransform _card;
        private TextMeshProUGUI _counter;
        private TextMeshProUGUI _score;
        private RectTransform _timerFill;
        private RectTransform _timerBar;
        private TextMeshProUGUI _prompt;
        private RectTransform _question;
        private RectTransform _answers;
        private Coroutine _round;
        private Coroutine _animation;

        private readonly List<Button> _options = new List<Button>();
        private int _answered = -1;

        /// <summary>Colours the quiz asks about: everything mixed from two or more pigments.</summary>
        private static List<ColorType> _mixed;

        public static void Open()
        {
            if (_instance == null)
            {
                var canvas = DailyUI.CreateCanvas("Color Quiz", SortingOrder);
                _instance = canvas.gameObject.AddComponent<ColorQuizWindow>();
                _instance.Build();
            }
            _instance.StartRound();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Close()
        {
            if (_round != null) StopCoroutine(_round);
            _round = null;
            if (_animation != null) StopCoroutine(_animation);
            _animation = StartCoroutine(DailyUI.Pop(_group, _card, false));
        }

        // ---------------------------------------------------------------- frame

        private void Build()
        {
            var style = DailyUI.Style;
            var root = (RectTransform)transform;

            var dim = DailyUI.Image(root, "Dim", DailyUI.Square, style.dim, sliced: true);
            DailyUI.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            _group = dim.gameObject.AddComponent<CanvasGroup>();

            var card = DailyUI.Image(dim.transform, "Card", style.windowCard, Color.white, sliced: true);
            card.raycastTarget = true;
            _card = DailyUI.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1160f, 1720f));

            var ribbon = DailyUI.Image(_card, "Ribbon", style.ribbonAlt, Color.white, sliced: true);
            DailyUI.Place(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 20f), new Vector2(860f, 190f));
            var title = DailyUI.Text(ribbon.transform, "Title", Localization.Get("quiz.title"), 80f, onButton: true);
            DailyUI.Stretch(title.rectTransform, 150f, 40f, 150f, 30f);
            title.gameObject.AddComponent<LocalizedTextBinder>().Bind("quiz.title");

            var close = DailyUI.Button(_card, "Close", style.buttonPink, "", 10f, Close);
            DailyUI.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(140f, 140f));
            var cross = DailyUI.Image(close.transform, "Icon", style.iconClose, Color.white);
            DailyUI.Stretch(cross.rectTransform, 34f, 40f, 34f, 28f);

            _counter = DailyUI.Text(_card, "Counter", "", 46f, onButton: false, TextAlignmentOptions.MidlineLeft);
            DailyUI.Place(_counter.rectTransform, new Vector2(0.5f, 1f), new Vector2(-230f, -175f), new Vector2(560f, 64f));
            _score = DailyUI.Text(_card, "Score", "", 46f, onButton: false, TextAlignmentOptions.MidlineRight);
            DailyUI.Place(_score.rectTransform, new Vector2(0.5f, 1f), new Vector2(230f, -175f), new Vector2(560f, 64f));

            var bar = DailyUI.Image(_card, "Timer", DailyUI.Square, style.barBack, sliced: true);
            _timerBar = DailyUI.Place(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -235f), new Vector2(1020f, 26f));
            var fill = DailyUI.Image(bar.transform, "Fill", DailyUI.Square, style.barFill, sliced: true);
            _timerFill = fill.rectTransform;
            _timerFill.anchorMin = Vector2.zero;
            _timerFill.anchorMax = Vector2.one;
            _timerFill.offsetMin = _timerFill.offsetMax = Vector2.zero;

            _prompt = DailyUI.Text(_card, "Prompt", "", 52f, onButton: false);
            DailyUI.Place(_prompt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Vector2(1020f, 110f));

            _question = DailyUI.Rect("Question", _card);
            DailyUI.Place(_question, new Vector2(0.5f, 1f), new Vector2(0f, -530f), new Vector2(1020f, 280f));

            _answers = DailyUI.Rect("Answers", _card);
            _answers.anchorMin = new Vector2(0.5f, 0f);
            _answers.anchorMax = new Vector2(0.5f, 0f);
            _answers.pivot = new Vector2(0.5f, 0f);
            _answers.anchoredPosition = new Vector2(0f, 70f);
            _answers.sizeDelta = new Vector2(1020f, 960f);

            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        private void StartRound()
        {
            transform.SetAsLastSibling();
            if (_round != null) StopCoroutine(_round);
            if (_animation != null) StopCoroutine(_animation);
            _animation = StartCoroutine(DailyUI.Pop(_group, _card, true));
            AudioManager.PlayPop();
            _round = StartCoroutine(Round());
        }

        // ---------------------------------------------------------------- round

        private IEnumerator Round()
        {
            var questions = MakeQuestions(new System.Random());
            var correct = 0;
            _timerBar.gameObject.SetActive(true);

            for (var index = 0; index < questions.Count; index++)
            {
                var question = questions[index];
                _counter.text = Localization.Format("quiz.question", index + 1, questions.Count);
                _score.text = Localization.Format("quiz.score", correct);
                ShowQuestion(question);

                _answered = -1;
                var time = 0f;
                while (_answered < 0 && time < QuestionTime)
                {
                    time += Time.unscaledDeltaTime;
                    _timerFill.anchorMax = new Vector2(1f - time / QuestionTime, 1f);
                    yield return null;
                }

                foreach (var option in _options) option.interactable = false;
                var right = _answered == question.answer;
                if (right)
                {
                    correct++;
                    AudioManager.PlayCoin();
                }
                else
                {
                    AudioManager.PlayLose();
                    if (_answered >= 0) Tint(_options[_answered], Wrong);
                }
                Tint(_options[question.answer], Correct);
                if (_answered < 0) _prompt.text = Localization.Get("quiz.time_up");
                _score.text = Localization.Format("quiz.score", correct);
                yield return new WaitForSecondsRealtime(RevealTime);
            }

            var paid = ColorQuizStats.Finish(correct);
            ShowResult(correct, questions.Count, paid);
            _round = null;
        }

        private static void Tint(Button button, Color color)
        {
            var image = button.targetGraphic as Image;
            if (image != null) image.color = color;
            var colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
        }

        private void ShowResult(int correct, int total, int paid)
        {
            var style = DailyUI.Style;
            ClearQuestion();
            _timerBar.gameObject.SetActive(false);
            _counter.text = "";
            _score.text = "";
            _prompt.text = Localization.Get(correct >= total ? "quiz.perfect" : correct >= total * 0.6f ? "quiz.good" : "quiz.try_again");

            var big = DailyUI.Text(_question, "Result", Localization.Format("quiz.result", correct, total), 140f, onButton: false);
            DailyUI.Stretch(big.rectTransform);

            var lines = paid > 0
                ? Localization.Plural("count.coins_added", paid)
                : Localization.Get("quiz.no_reward");
            lines += "\n<size=80%>" + Localization.Format("daily.quiz_best", ColorQuizStats.Best, total) + "</size>";
            var info = DailyUI.Text(_answers, "Info", lines, 56f, onButton: false);
            DailyUI.Place(info.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1000f, 220f));
            if (paid > 0) AudioManager.PlayWin();

            var again = DailyUI.Button(_answers, "Again", style.buttonOrange, Localization.Get("quiz.again"), 60f, StartRound);
            DailyUI.Place((RectTransform)again.transform, new Vector2(0.5f, 0f), new Vector2(0f, 330f), new Vector2(720f, 170f));
            var done = DailyUI.Button(_answers, "Done", style.buttonGreen, Localization.Get("quiz.done"), 60f, Close);
            DailyUI.Place((RectTransform)done.transform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(720f, 170f));
        }

        // ---------------------------------------------------------------- questions

        private struct Question
        {
            /// <summary>True: show a recipe, pick the colour. False: show a colour, pick its recipe.</summary>
            public bool pickColour;
            public ColorType target;
            public List<ColorType> choices;
            public int answer;
        }

        private static List<ColorType> Mixed
        {
            get
            {
                if (_mixed != null) return _mixed;
                _mixed = new List<ColorType>();
                foreach (ColorType color in System.Enum.GetValues(typeof(ColorType)))
                    if (color != ColorType.Mud && color.PigmentCount() >= 2)
                        _mixed.Add(color);
                return _mixed;
            }
        }

        private static List<Question> MakeQuestions(System.Random random)
        {
            // Easy first: two-pigment colours, then tints and shades of mixes, then three-pigment ones.
            var pool = new List<ColorType>(Mixed);
            Shuffle(pool, random);
            pool.Sort((a, b) => a.PigmentCount().CompareTo(b.PigmentCount()));

            var questions = new List<Question>();
            var used = new HashSet<ColorType>();
            for (var index = 0; index < ColorQuizStats.Questions; index++)
            {
                // Walk the sorted pool so later questions use harder colours.
                var from = Mathf.Min(pool.Count - 1, index * pool.Count / ColorQuizStats.Questions);
                var target = pool[from];
                for (var step = 0; step < pool.Count && used.Contains(target); step++)
                    target = pool[(from + step) % pool.Count];
                used.Add(target);

                var choices = new List<ColorType> { target };
                foreach (var other in Distractors(target, random))
                {
                    if (choices.Count >= 4) break;
                    choices.Add(other);
                }
                Shuffle(choices, random);
                questions.Add(new Question
                {
                    pickColour = index % 2 == 0,
                    target = target,
                    choices = choices,
                    answer = choices.IndexOf(target)
                });
            }
            return questions;
        }

        /// <summary>Wrong answers, preferring colours that share an ingredient with the target so the choice is not obvious.</summary>
        private static IEnumerable<ColorType> Distractors(ColorType target, System.Random random)
        {
            var recipe = target.Recipe();
            var close = new List<ColorType>();
            var far = new List<ColorType>();
            foreach (var color in Mixed)
            {
                if (color == target) continue;
                var shares = false;
                foreach (var part in color.Recipe())
                    if (recipe.Contains(part)) shares = true;
                (shares ? close : far).Add(color);
            }
            Shuffle(close, random);
            Shuffle(far, random);
            foreach (var color in close) yield return color;
            foreach (var color in far) yield return color;
        }

        private static void Shuffle<T>(IList<T> list, System.Random random)
        {
            for (var index = list.Count - 1; index > 0; index--)
            {
                var other = random.Next(index + 1);
                (list[index], list[other]) = (list[other], list[index]);
            }
        }

        // ---------------------------------------------------------------- question views

        private void ClearQuestion()
        {
            for (var child = _question.childCount - 1; child >= 0; child--)
                Destroy(_question.GetChild(child).gameObject);
            for (var child = _answers.childCount - 1; child >= 0; child--)
                Destroy(_answers.GetChild(child).gameObject);
            _options.Clear();
        }

        private void ShowQuestion(Question question)
        {
            ClearQuestion();
            _timerFill.anchorMax = Vector2.one;

            if (question.pickColour)
            {
                _prompt.text = Localization.Get("quiz.which_colour");
                Recipe(_question, question.target, 58f, 120f, withResult: true);

                // 2 x 2 swatches without names.
                for (var index = 0; index < question.choices.Count; index++)
                {
                    var button = Option(index, new Vector2(490f, 440f), Grid(index, 490f, 440f, 2));
                    var swatch = Swatch(button.transform, question.choices[index], 250f);
                    DailyUI.Place(swatch, new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(250f, 250f));
                }
            }
            else
            {
                _prompt.text = Localization.Get("quiz.which_recipe");
                var swatch = Swatch(_question, question.target, 200f);
                DailyUI.Place(swatch, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(200f, 200f));
                var name = DailyUI.Text(_question, "Name", question.target.DisplayName(), 54f, onButton: false);
                DailyUI.Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -20f), new Vector2(900f, 70f));

                // Four recipe rows.
                for (var index = 0; index < question.choices.Count; index++)
                {
                    var button = Option(index, new Vector2(1000f, 210f), new Vector2(0f, -110f - index * 235f));
                    var recipe = DailyUI.Rect("Recipe", button.transform);
                    DailyUI.Stretch(recipe, 30f, 26f, 30f, 10f);
                    Recipe(recipe, question.choices[index], 46f, 90f, withResult: false);
                }
            }
        }

        private static Vector2 Grid(int index, float width, float height, int columns)
        {
            var column = index % columns;
            var row = index / columns;
            const float gap = 30f;
            return new Vector2((column - (columns - 1) * 0.5f) * (width + gap), -height * 0.5f - row * (height + gap));
        }

        private Button Option(int index, Vector2 size, Vector2 position)
        {
            var answer = index;
            var button = DailyUI.Button(_answers, "Option " + (index + 1), DailyUI.Style.buttonWhite, "", 10f, () =>
            {
                if (_answered < 0) _answered = answer;
            });
            DailyUI.LabelOf(button).gameObject.SetActive(false);
            DailyUI.Place((RectTransform)button.transform, new Vector2(0.5f, 1f), position, size);
            _options.Add(button);
            return button;
        }

        /// <summary>A paint blob: a dark ring around the colour, so white and cream stay visible on white.</summary>
        private static RectTransform Swatch(Transform parent, ColorType color, float size)
        {
            var ring = DailyUI.Image(parent, "Swatch", DailyUI.Circle, DailyUI.Style.ink);
            var inner = DailyUI.Image(ring.transform, "Paint", DailyUI.Circle, color.ToUnityColor());
            DailyUI.Stretch(inner.rectTransform, size * 0.05f, size * 0.05f, size * 0.05f, size * 0.05f);
            return ring.rectTransform;
        }

        /// <summary>"[dot] RED + [dot] WHITE" (and "= ?" when the result is the question).</summary>
        private static void Recipe(RectTransform parent, ColorType color, float fontSize, float dot, bool withResult)
        {
            var row = DailyUI.Rect("Row", parent);
            DailyUI.Stretch(row);
            var layout = DailyUI.Row(row, fontSize * 0.3f);
            layout.childForceExpandHeight = false;

            var parts = color.Recipe();
            for (var index = 0; index < parts.Count; index++)
            {
                if (index > 0) Word(row, "+", fontSize);
                var swatch = Swatch(row, parts[index], dot);
                DailyUI.Layout(swatch, dot, dot);
                Word(row, parts[index].DisplayName(), fontSize);
            }

            if (withResult)
            {
                Word(row, "=", fontSize);
                var unknown = DailyUI.Image(row, "Unknown", DailyUI.Circle, DailyUI.Style.barBack);
                DailyUI.Layout(unknown, dot, dot);
                var mark = DailyUI.Text(unknown.transform, "Mark", "?", dot * 0.6f, onButton: false);
                DailyUI.Stretch(mark.rectTransform);
            }

            // Long colour names: shrink the whole row instead of letting it spill out.
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
            var needed = LayoutUtility.GetPreferredWidth(row);
            var available = parent.rect.width;
            if (needed > available && needed > 0f)
                row.localScale = Vector3.one * (available / needed);
        }

        private static void Word(RectTransform parent, string text, float size)
        {
            var label = DailyUI.Text(parent, "Word", text, size, onButton: false);
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            DailyUI.Layout(label, size * 1.3f, label.GetPreferredValues(text).x + 2f);
        }
    }
}
