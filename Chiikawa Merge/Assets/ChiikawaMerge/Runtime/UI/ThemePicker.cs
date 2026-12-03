using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UsagiGame
{
    public sealed class ThemePicker : MonoBehaviour
    {
        [SerializeField] private ThemeCatalog catalog;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Image room;
        [SerializeField] private Image box;
        [SerializeField] private Button apply;
        [SerializeField] private TMP_Text applyLabel;
        private int index;

        public void Open()
        {
            index = catalog.SelectedIndex;
            Refresh();
            panel.SetActive(true);
        }

        public void Previous() => Browse(-1);
        public void Next() => Browse(1);
        public void Close() => panel.SetActive(false);

        private void Browse(int direction)
        {
            index = (index + direction + catalog.Count) % catalog.Count;
            Refresh();
        }

        public void Apply()
        {
            if (catalog.Select(index)) Close();
        }

        private void Refresh()
        {
            BoardTheme theme = catalog[index];
            title.text = theme.DisplayName;
            room.sprite = theme.Background;
            box.sprite = theme.Box;
            box.color = new Color(1f, 1f, 1f, theme.BoxOpacity);
            apply.interactable = catalog.IsUnlocked(index);
            applyLabel.text = apply.interactable
                ? (index == catalog.SelectedIndex ? "SELECTED" : "APPLY")
                : $"BEST {LocalSave.HighScore:N0} / {theme.RequiredHighScore:N0}";
        }
    }
}
