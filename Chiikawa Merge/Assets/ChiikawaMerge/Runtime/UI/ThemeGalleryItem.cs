using UnityEngine;
using UnityEngine.UI;

namespace UsagiGame
{
    public sealed class ThemeGalleryItem : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image room;
        [SerializeField] private Image box;
        [SerializeField] private GameObject glow;
        [SerializeField] private GameObject lockedTint;

        public void Bind(BoardTheme theme, UnityEngine.Events.UnityAction onClick)
        {
            room.sprite = theme.Background;
            box.sprite = theme.Box;
            box.color = new Color(1f, 1f, 1f, theme.BoxOpacity);
            button.onClick.AddListener(onClick);
        }

        public void ShowState(bool highlighted, bool unlocked)
        {
            glow.SetActive(highlighted);
            lockedTint.SetActive(!unlocked);
        }
    }
}
