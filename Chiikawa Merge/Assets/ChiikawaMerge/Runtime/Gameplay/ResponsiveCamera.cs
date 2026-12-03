using UnityEngine;

namespace UsagiGame
{
    [RequireComponent(typeof(Camera))]
    public sealed class ResponsiveCamera : MonoBehaviour
    {
        [SerializeField, Min(1f), Tooltip("세로로 반드시 보여야 하는 월드 절반 높이입니다.")] private float minimumHalfHeight = 5.9f;
        [SerializeField, Min(1f), Tooltip("가로로 반드시 보여야 하는 월드 절반 너비입니다.")] private float minimumHalfWidth = 4.6f;

        [SerializeField] private SpriteRenderer tabletop;
        [SerializeField] private CameraBackground box;
        [SerializeField] private ThemeCatalog themes;
        private Camera cachedCamera;
        private int lastWidth;
        private int lastHeight;

        private void Awake()
        {
            cachedCamera = GetComponent<Camera>();
            if (themes != null && themes.Count > 0)
            {
                BoardTheme theme = themes[themes.SelectedIndex];
                tabletop.sprite = theme.Background;
                box.ApplyBox(theme);
            }
            Resize();
        }

        private void Update()
        {
            if (lastWidth != Screen.width || lastHeight != Screen.height) Resize();
        }

        private void Resize()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 9f / 16f;
            float halfHeight = aspect >= 1.2f
                ? Mathf.Max(minimumHalfHeight, minimumHalfWidth / (.44f * aspect))
                : Mathf.Max(7.45f, (minimumHalfWidth + .55f) / aspect);
            cachedCamera.orthographicSize = halfHeight;
            if (tabletop != null && tabletop.sprite != null)
            {
                Vector2 size = tabletop.sprite.bounds.size;
                float scale = Mathf.Max(2f * halfHeight * aspect / size.x, 2f * halfHeight / size.y);
                tabletop.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
