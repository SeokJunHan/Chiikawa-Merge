using UnityEngine;

namespace UsagiGame
{
    [CreateAssetMenu(menuName = "Chiikawa Merge/Board Theme")]
    public sealed class BoardTheme : ScriptableObject
    {
        [SerializeField, Tooltip("저장에 사용하는 고유 ID입니다. 출시 후에는 유지하세요.")] private string themeId;
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public Sprite Background { get; private set; }
        [field: SerializeField] public Sprite Box { get; private set; }
        [field: SerializeField, Range(0, 1)] public float BoxOpacity { get; private set; } = .55f;
        [field: SerializeField, Min(0)] public int RequiredHighScore { get; private set; }
        public string Id => themeId;
    }
}
