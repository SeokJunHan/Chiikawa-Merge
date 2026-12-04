using System;
using UnityEngine;

namespace UsagiGame
{
    [CreateAssetMenu(menuName = "Chiikawa Merge/Theme Catalog")]
    public sealed class ThemeCatalog : ScriptableObject
    {
        private const string SelectionKey = "usagi.boardTheme";
        [SerializeField, Tooltip("첫 항목은 항상 사용할 수 있는 기본 테마입니다.")]
        private BoardTheme[] themes = Array.Empty<BoardTheme>();

        public int Count => themes.Length;
        public BoardTheme this[int index] => themes[index];

        public bool IsUnlocked(int index) =>
            index == 0 || LocalSave.HighScore >= themes[index].RequiredHighScore;

        public int SelectedIndex
        {
            get
            {
                string id = BrowserPrefs.GetString(SelectionKey);
                int index = Array.FindIndex(themes, theme => theme != null && theme.Id == id);
                return index >= 0 && IsUnlocked(index) ? index : 0;
            }
        }

        public bool Select(int index)
        {
            if (index < 0 || index >= Count || themes[index] == null || !IsUnlocked(index)) return false;
            BrowserPrefs.SetString(SelectionKey, themes[index].Id);
            BrowserPrefs.Save();
            return true;
        }
    }
}
