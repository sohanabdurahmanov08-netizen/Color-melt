using System.Collections.Generic;
using ColorMelt.Gameplay;
using ColorMelt.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ColorMelt.UI
{
    /// <summary>
    /// Fills the level grid from the LevelDatabase using a template button:
    /// number, earned stars and a locked look for levels not reached yet.
    /// The grid scrolls vertically (the scroll view is added in code, around
    /// the grid's own rect) and opens at the furthest unlocked level.
    /// </summary>
    public class LevelSelectUI : MonoBehaviour
    {
        [SerializeField] private RectTransform grid;
        [Tooltip("Inactive button used as the template. Needs a TMP label child.")]
        [SerializeField] private Button template;
        [SerializeField] private Sprite starOn;
        [SerializeField] private Sprite starOff;
        [SerializeField] private Button closeButton;
        [SerializeField] private UIWindow window;
        [SerializeField, Range(0f, 1f)] private float lockedAlpha = 0.4f;
        [Tooltip("Sprite for levels not reached yet. Without it they are faded by lockedAlpha.")]
        [SerializeField] private Sprite lockedSprite;
        [Tooltip("Room under the last row for its stars, which hang below the buttons.")]
        [SerializeField, Min(0f)] private float bottomPadding = 70f;

        private readonly List<Button> _buttons = new List<Button>();
        private ScrollRect _scroll;

        private void Awake()
        {
            closeButton?.onClick.AddListener(() => window?.Close());
            WrapInScrollView();
            if (template != null) template.gameObject.SetActive(false);
            if (window != null) window.Opened += Build;
        }

        private void Start() => Build();

        private void Build()
        {
            foreach (var button in _buttons)
                Destroy(button.gameObject);
            _buttons.Clear();

            if (template == null || grid == null) return;

            for (var index = 0; index < GameSession.LevelCount; index++)
            {
                var levelIndex = index;
                var unlocked = index <= Progress.UnlockedLevel;
                var button = Instantiate(template, grid);
                button.name = $"Level {index + 1}";
                button.gameObject.SetActive(true);
                button.interactable = unlocked;

                var label = button.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = (index + 1).ToString();

                // Unity's fake-null objects break '??', so check explicitly.
                var group = button.GetComponent<CanvasGroup>();
                if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
                var showLock = !unlocked && lockedSprite != null && button.image != null;
                if (showLock) button.image.sprite = lockedSprite;
                group.alpha = unlocked || showLock ? 1f : lockedAlpha;

                AddStars(button.transform, Progress.GetStars(index), unlocked);
                button.onClick.AddListener(() => GameSession.PlayLevel(levelIndex));
                _buttons.Add(button);
            }

            CentreRows();
            ScrollToUnlocked();
        }

        /// <summary>
        /// Puts the grid inside a clipped, vertically scrolling viewport that
        /// takes over the grid's place and size in the window.
        /// </summary>
        private void WrapInScrollView()
        {
            if (grid == null) return;
            _scroll = grid.GetComponentInParent<ScrollRect>(true);
            if (_scroll != null) return;

            var viewport = new GameObject("Levels Scroll", typeof(RectTransform), typeof(RectMask2D), typeof(Image),
                typeof(ScrollRect)).GetComponent<RectTransform>();
            viewport.SetParent(grid.parent, false);
            viewport.SetSiblingIndex(grid.GetSiblingIndex());
            viewport.anchorMin = grid.anchorMin;
            viewport.anchorMax = grid.anchorMax;
            viewport.pivot = grid.pivot;
            viewport.anchoredPosition = grid.anchoredPosition;
            viewport.sizeDelta = grid.sizeDelta;
            viewport.GetComponent<RectMask2D>().softness = new Vector2Int(0, 24);
            // Invisible, but catches drags that start between the buttons.
            viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);

            grid.SetParent(viewport, false);
            grid.anchorMin = new Vector2(0f, 1f);
            grid.anchorMax = new Vector2(1f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            grid.anchoredPosition = Vector2.zero;
            grid.sizeDelta = new Vector2(0f, viewport.sizeDelta.y);

            _scroll = viewport.GetComponent<ScrollRect>();
            _scroll.content = grid;
            _scroll.viewport = viewport;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.elasticity = 0.1f;
            _scroll.inertia = true;
            _scroll.decelerationRate = 0.12f;
            _scroll.scrollSensitivity = 40f;
        }

        /// <summary>Scrolls so the row of the furthest unlocked level is in the middle of the view.</summary>
        private void ScrollToUnlocked()
        {
            var layout = grid.GetComponent<GridLayoutGroup>();
            if (_scroll == null || layout == null || _buttons.Count == 0) return;

            var columns = Mathf.Max(1, layout.constraintCount);
            var row = Mathf.Min(Progress.UnlockedLevel, _buttons.Count - 1) / columns;
            var centre = layout.padding.top + layout.cellSize.y * 0.5f + row * (layout.cellSize.y + layout.spacing.y);
            var view = ((RectTransform)_scroll.transform).rect.height;
            var maxOffset = Mathf.Max(0f, grid.sizeDelta.y - view);
            _scroll.StopMovement();
            grid.anchoredPosition = new Vector2(0f, Mathf.Clamp(centre - view * 0.5f, 0f, maxOffset));
        }

        /// <summary>
        /// Lays the buttons out like the grid's GridLayoutGroup, but centres a
        /// short last row instead of leaving it flush left.
        /// </summary>
        private void CentreRows()
        {
            var layout = grid.GetComponent<GridLayoutGroup>();
            if (layout == null || layout.constraint != GridLayoutGroup.Constraint.FixedColumnCount) return;
            layout.enabled = false;

            var columns = layout.constraintCount;
            var cell = layout.cellSize;
            var step = cell + layout.spacing;
            for (var index = 0; index < _buttons.Count; index++)
            {
                var row = index / columns;
                var inRow = Mathf.Min(columns, _buttons.Count - row * columns);
                var rect = (RectTransform)_buttons[index].transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = cell;
                rect.anchoredPosition = new Vector2((index % columns - (inRow - 1) * 0.5f) * step.x,
                    -layout.padding.top - cell.y * 0.5f - row * step.y);
            }

            // The grid is the scroll content: make it as tall as its rows.
            var rows = (_buttons.Count + columns - 1) / columns;
            var height = layout.padding.top + rows * cell.y + Mathf.Max(0, rows - 1) * layout.spacing.y +
                         Mathf.Max(layout.padding.bottom, bottomPadding);
            grid.sizeDelta = new Vector2(grid.sizeDelta.x, height);
        }

        private void AddStars(Transform parent, int earned, bool unlocked)
        {
            if (starOn == null || !unlocked) return;

            var row = new GameObject("Stars", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            var rect = (RectTransform)row.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, 60f);
            rect.anchoredPosition = new Vector2(0f, 10f);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = -6f;
            layout.childControlWidth = layout.childControlHeight = false;

            for (var star = 0; star < 3; star++)
            {
                var image = new GameObject("Star", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(rect, false);
                image.sprite = star < earned ? starOn : starOff;
                image.raycastTarget = false;
                image.rectTransform.sizeDelta = new Vector2(56f, 56f);
            }
        }
    }
}
