using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UsagiGame
{
    public sealed class ThemePicker : MonoBehaviour
    {
        [SerializeField] private ThemeCatalog catalog;
        [SerializeField] private ThemeGalleryItem itemPrefab;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private GridLayoutGroup grid;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text detail;
        [SerializeField] private Button apply;
        [SerializeField] private TMP_Text applyLabel;
        [SerializeField, Min(.1f), Tooltip("1 = default size. Enlargement is limited to fit two cards per row.")] private float itemScale = 1f;
        private ThemeGalleryItem[] items;
        private int index;
        private Vector2 gallerySize;

        public void Open()
        {
            gameObject.SetActive(true);
            if (items == null)
            {
                items = new ThemeGalleryItem[catalog.Count];
                for (int i = 0; i < items.Length; i++)
                {
                    int itemIndex = i;
                    items[i] = Instantiate(itemPrefab, scroll.content);
                    items[i].Bind(catalog[i], () => Browse(itemIndex));
                }
            }

            Browse(catalog.SelectedIndex);
            Canvas.ForceUpdateCanvases();
            SizeGrid();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.StopMovement();
            float overflow = scroll.content.rect.height - scroll.viewport.rect.height;
            float rowOffset = (index / grid.constraintCount) * (grid.cellSize.y + grid.spacing.y);
            scroll.verticalNormalizedPosition = overflow > 0 ? 1f - Mathf.Clamp01(rowOffset / overflow) : 1f;
        }

        private void LateUpdate()
        {
            if (items != null && gallerySize != ((RectTransform)scroll.transform).rect.size) SizeGrid();
        }

        private void SizeGrid()
        {
            gallerySize = ((RectTransform)scroll.transform).rect.size;
            Vector2 original = ((RectTransform)itemPrefab.transform).sizeDelta;
            float aspect = original.x / original.y;
            float availableWidth = (gallerySize.x - grid.padding.horizontal - grid.spacing.x) / 2f;
            float availableHeight = (gallerySize.y - grid.padding.top - 2f * grid.spacing.y) / 2.5f;
            float height = Mathf.Max(1f, Mathf.Min(availableWidth / aspect, availableHeight));
            Vector2 baseCell = new Vector2(height * aspect, height);

            float width = Mathf.Min(baseCell.x * Mathf.Max(.1f, itemScale), Mathf.Max(1f, availableWidth));
            grid.cellSize = new Vector2(width, width / aspect);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            RectTransform viewport = scroll.viewport;
            viewport.anchorMin = viewport.anchorMax = new Vector2(.5f, .5f);
            viewport.sizeDelta = new Vector2(
                grid.padding.horizontal + grid.spacing.x + 2f * Mathf.Max(width, baseCell.x),
                grid.padding.top + 2f * grid.spacing.y + 2.5f * height);
            int rows = (catalog.Count + 1) / 2;
            float contentHeight = grid.padding.vertical + rows * grid.cellSize.y + Mathf.Max(0, rows - 1) * grid.spacing.y;
            scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(viewport.rect.height, contentHeight));
        }

        private void Browse(int next)
        {
            index = next;
            for (int i = 0; i < items.Length; i++)
                items[i].ShowState(i == index, catalog.IsUnlocked(i));

            BoardTheme theme = catalog[index];
            title.text = theme.DisplayName;
            bool unlocked = catalog.IsUnlocked(index);
            bool equipped = index == catalog.SelectedIndex;
            detail.text = unlocked
                ? (equipped ? "Current theme" : "Ready to apply")
                : $"Unlock at {theme.RequiredHighScore:N0} points  (Best: {LocalSave.HighScore:N0})";
            apply.interactable = unlocked && !equipped;
            applyLabel.text = equipped ? "SELECTED" : "APPLY";
        }

        public void Apply()
        {
            if (catalog.Select(index)) Close();
        }

        public void Close() => gameObject.SetActive(false);
    }
}
