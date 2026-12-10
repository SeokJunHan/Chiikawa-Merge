using UnityEngine;

namespace UsagiGame
{
    [RequireComponent(typeof(Camera))]
    public sealed class ResponsiveCamera : MonoBehaviour
    {
        [SerializeField, Min(1f), Tooltip("세로로 반드시 보여야 하는 월드 절반 높이입니다.")] private float minimumHalfHeight = 5.9f;
        [SerializeField, Min(1f), Tooltip("상자를 찾지 못했을 때 사용하는 보호 영역의 월드 절반 너비입니다.")] private float minimumHalfWidth = 4.6f;
        [SerializeField, Range(.2f, 1f), Tooltip("상자가 차지할 수 있는 화면 가로 비율입니다. 좌우 나머지 영역에 HUD가 놓이므로 GameHudLayout의 좌우 열(약 0~28%, 72~100%)과 겹치지 않게 유지해야 합니다.")]
        private float boardColumn = .44f;

        [SerializeField] private SpriteRenderer tabletop;
        [SerializeField] private CameraBackground box;
        [SerializeField] private ThemeCatalog themes;
        [SerializeField, Tooltip("상자 위 드롭 공간 높이를 제공하는 보드 레이아웃입니다.")] private BoardLayout boardLayout;
        private Camera cachedCamera;
        private int lastWidth;
        private int lastHeight;
        private float lastTopReserve;
        private bool framingHeld;

        private float TopReserve => boardLayout != null ? boardLayout.TopReserve : 0f;

        public void HoldFraming(bool hold)
        {
            framingHeld = hold;
            if (box != null) box.HoldFollow(hold);
            if (!hold && cachedCamera != null) Resize();
        }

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
            if (framingHeld) return;
            if (lastWidth != Screen.width || lastHeight != Screen.height || !Mathf.Approximately(lastTopReserve, TopReserve)) Resize();
        }

        private void Resize()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            lastTopReserve = TopReserve;
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 9f / 16f;
            // float halfHeight = Mathf.Max(minimumHalfHeight, minimumHalfWidth / (.44f * aspect));
            // The box is centered on the camera, so the reserve above it also costs the same space below.
            Vector2 boxHalf = box != null && box.VisibleBounds.size.x > 0f
                ? (Vector2)box.VisibleBounds.extents
                : new Vector2(minimumHalfWidth, minimumHalfHeight);
            float halfHeight = Mathf.Max(minimumHalfHeight, boxHalf.y + lastTopReserve, boxHalf.x / (boardColumn * aspect));
            // float halfHeight = aspect >= 1.2f
            //     ? Mathf.Max(minimumHalfHeight, minimumHalfWidth / (.44f * aspect))
            //     : Mathf.Max(7.45f, (minimumHalfWidth + .55f) / aspect);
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
