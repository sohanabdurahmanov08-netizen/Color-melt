using ColorMelt.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ColorMelt.UI
{
    /// <summary>
    /// "Daily" button in the main menu, created in code between the Play
    /// button and the bottom row. A pulsing red badge shows when
    /// something is waiting: the login gift, a quest reward, the drop of the
    /// day or the quiz's daily reward. The hub also opens by itself once a
    /// day when the login gift is ready.
    /// </summary>
    public class DailyMenuButton : MonoBehaviour
    {
        private const string AutoOpenKey = "cm.daily.autoopen";
        /// <summary>New players see the daily hub only after this many finished levels.</summary>
        private const int AutoOpenAfterLevels = 2;

        private RectTransform _above;
        private RectTransform _below;
        private GameObject _badge;
        private TextMeshProUGUI _label;
        private bool _placed;
        private float _nextCheck;

        /// <summary>Adds the button to the canvas of `above`, centred in the gap down to `below`.</summary>
        public static DailyMenuButton Create(RectTransform above, RectTransform below)
        {
            if (above == null) return null;
            var style = DailyUI.Style;

            var button = DailyUI.Button(above.parent, "Daily Button", style.buttonOrange, "", 10f, DailyWindow.Open);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(700f, 190f);
            rect.SetSiblingIndex(above.GetSiblingIndex() + 1);

            var label = DailyUI.LabelOf(button);
            label.text = Localization.Get("daily.button");
            label.fontSize = label.fontSizeMax = 70f;
            label.rectTransform.offsetMin = new Vector2(170f, 22f);
            label.rectTransform.offsetMax = new Vector2(-40f, -10f);

            var icon = DailyUI.Image(button.transform, "Icon", style.iconFlag, Color.white);
            DailyUI.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(100f, 8f), new Vector2(110f, 110f));

            var badge = DailyUI.Image(button.transform, "Badge", DailyUI.Circle, new Color32(0xF2, 0x4B, 0x5B, 0xFF));
            DailyUI.Place(badge.rectTransform, new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(76f, 76f));
            var mark = DailyUI.Text(badge.transform, "Mark", "!", 54f, onButton: true);
            DailyUI.Stretch(mark.rectTransform);

            var menuButton = button.gameObject.AddComponent<DailyMenuButton>();
            menuButton._above = above;
            menuButton._below = below;
            menuButton._badge = badge.gameObject;
            menuButton._label = label;
            return menuButton;
        }

        private void OnEnable()
        {
            DailyLogin.Changed += Refresh;
            DailyQuests.Changed += Refresh;
            DailyPuzzle.Changed += Refresh;
            ColorQuizStats.Changed += Refresh;
            Localization.Changed += RefreshLabel;
        }

        private void OnDisable()
        {
            DailyLogin.Changed -= Refresh;
            DailyQuests.Changed -= Refresh;
            DailyPuzzle.Changed -= Refresh;
            ColorQuizStats.Changed -= Refresh;
            Localization.Changed -= RefreshLabel;
        }

        private void Start()
        {
            Refresh();
            TryAutoOpen();
        }

        private void LateUpdate()
        {
            if (!_placed) Place();

            // The day can change while the menu is open.
            if (Time.unscaledTime >= _nextCheck)
            {
                _nextCheck = Time.unscaledTime + 5f;
                Refresh();
            }

            // Only the badge pulses: the button's own scale belongs to UIButtonFeedback.
            if (_badge.activeSelf)
                _badge.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 4f));
        }

        /// <summary>Centres the button between the two neighbours once the canvas has its final size.</summary>
        private void Place()
        {
            var parent = transform.parent as RectTransform;
            if (parent == null || parent.rect.height <= 0f) return;
            _placed = true;

            var rect = (RectTransform)transform;
            var top = Edge(_above, bottom: true, parent);
            var bottom = _below != null ? Edge(_below, bottom: false, parent) : top - 400f;
            var gap = top - bottom;
            var height = Mathf.Clamp(gap * 0.7f, 120f, 190f);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x * height / 190f, height);
            rect.localPosition = new Vector3(0f, (top + bottom) * 0.5f, 0f);
        }

        /// <summary>Top or bottom edge of a rect in the parent's local space.</summary>
        private static float Edge(RectTransform rect, bool bottom, RectTransform parent)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            // Corners: 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right.
            return parent.InverseTransformPoint(corners[bottom ? 0 : 1]).y;
        }

        private void Refresh()
        {
            if (_badge == null) return;
            _badge.SetActive(DailyLogin.CanClaim || DailyQuests.AnyToClaim || !DailyPuzzle.DoneToday ||
                             ColorQuizStats.RewardAvailable);
        }

        private void RefreshLabel()
        {
            if (_label != null) _label.text = Localization.Get("daily.button");
        }

        private static void TryAutoOpen()
        {
            if (!DailyLogin.CanClaim || Progress.UnlockedLevel < AutoOpenAfterLevels) return;
            if (PlayerPrefs.GetInt(AutoOpenKey, int.MinValue) == DailyClock.Today) return;
            PlayerPrefs.SetInt(AutoOpenKey, DailyClock.Today);
            PlayerPrefs.Save();
            DailyWindow.Open();
        }
    }
}
