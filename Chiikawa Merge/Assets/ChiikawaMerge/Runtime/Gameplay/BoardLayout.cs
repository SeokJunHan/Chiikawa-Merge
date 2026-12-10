using UnityEngine;

namespace UsagiGame
{
    [DefaultExecutionOrder(-100)]
    public sealed class BoardLayout : MonoBehaviour
    {
        [SerializeField, Tooltip("보드를 표시하는 월드 카메라입니다.")] private Camera worldCamera;
        [SerializeField, Tooltip("보드 외곽의 기준이 되는 카메라 배경입니다.")] private CameraBackground cameraBackground;
        [SerializeField, Tooltip("바닥입니다.")] private SpriteRenderer floor;
        [SerializeField, Tooltip("왼쪽 벽입니다.")] private SpriteRenderer leftWall;
        [SerializeField, Tooltip("오른쪽 벽입니다.")] private SpriteRenderer rightWall;
        [SerializeField, Tooltip("위험선입니다.")] private SpriteRenderer dangerLine;
        // [SerializeField, Range(.6f, .98f), Tooltip("조준 위치의 화면 높이 비율입니다.")] private float aimViewport = .92f;
        [SerializeField, Min(0f), Tooltip("상자 윗면에서 드롭 시작 위치(대기 아이템 중심)까지의 월드 높이입니다. 해상도와 무관하게 유지됩니다.")]
        private float dropHeadroom = 1.4f;
        [SerializeField, Min(0f), Tooltip("드롭 시작 위치 위로 화면에 반드시 남길 월드 여백입니다. 대기 아이템 최대 반지름보다 커야 잘리지 않습니다.")]
        private float topPadding = .8f;
        [SerializeField, Min(.05f), Tooltip("벽과 바닥 두께입니다.")] private float thickness = .35f;
        [SerializeField, Tooltip("상자 이미지 윗변에서 드롭 기준면까지 안쪽으로 내릴 월드 거리입니다. 벽 윗변은 위험선 높이에 맞춥니다. 음수면 상자 위로 올라갑니다.")]
        private float topMargin;
        [SerializeField, Tooltip("상자 이미지 아랫변에서 바닥 중심까지 안쪽으로 올릴 월드 거리입니다. 음수면 상자 아래로 내려갑니다.")]
        private float bottomMargin;
        [SerializeField, Tooltip("벽 안쪽 면에서 위험선 양 끝까지 비워 둘 월드 거리입니다. 음수면 벽 위로 걸쳐 그려집니다.")]
        [UnityEngine.Serialization.FormerlySerializedAs("dangerLineInset")]
        private float dangerLineHorizontalInset = .2f;
        [SerializeField, Min(0f), Tooltip("드롭 시작 높이에서 위험선을 아래로 내릴 월드 거리입니다.")]
        private float dangerLineVerticalOffset = .2f;

        // private int lastWidth;
        // private int lastHeight;
        // private float lastOrthographicSize;
        private Bounds lastBounds;
        private Vector4 lastSettings;
        private Vector2 lastDangerLineSettings;
        private BoxCollider2D floorCollider;
        private BoxCollider2D leftWallCollider;
        private BoxCollider2D rightWallCollider;

        public float Left { get; private set; }
        public float Right { get; private set; }
        public float Bottom { get; private set; }
        public float DangerY { get; private set; }
        public float AimY { get; private set; }
        public float Width => Right - Left;
        /// <summary>
        /// 상자 윗면 위로 화면에 확보해야 하는 월드 높이입니다. 카메라 프레이밍이 이 영역까지 보호합니다.
        /// </summary>
        public float TopReserve => dropHeadroom + topPadding - topMargin;

        private void Awake()
        {
            floorCollider = GetCollider(floor);
            leftWallCollider = GetCollider(leftWall);
            rightWallCollider = GetCollider(rightWall);
            Refresh(true);
        }
        private void LateUpdate() => Refresh(false);

        public void Refresh(bool force)
        {
            if (!Application.isPlaying && floorCollider == null)
            {
                floorCollider = GetCollider(floor);
                leftWallCollider = GetCollider(leftWall);
                rightWallCollider = GetCollider(rightWall);
            }
            // if (!force && lastWidth == Screen.width && lastHeight == Screen.height && Mathf.Approximately(lastOrthographicSize, worldCamera.orthographicSize)) return;
            // lastWidth = Screen.width;
            // lastHeight = Screen.height;
            // lastOrthographicSize = worldCamera.orthographicSize;

            Bounds bounds = cameraBackground != null
                ? cameraBackground.VisibleBounds
                : new Bounds(worldCamera.transform.position, new Vector3(worldCamera.orthographicSize * 2f * worldCamera.aspect, worldCamera.orthographicSize * 2f));
            Vector4 settings = new(topMargin, bottomMargin, dropHeadroom, thickness);
            Vector2 dangerLineSettings = new(dangerLineHorizontalInset, dangerLineVerticalOffset);
            if (!force && bounds == lastBounds && settings == lastSettings && dangerLineSettings == lastDangerLineSettings) return;
            lastBounds = bounds;
            lastSettings = settings;
            lastDangerLineSettings = dangerLineSettings;
            float centerX = bounds.center.x;
            float backgroundWidth = bounds.size.x;
            float halfThickness = thickness * .5f;
            float floorY = bounds.min.y + bottomMargin;
            float topY = bounds.max.y - topMargin;
            Left = bounds.min.x + halfThickness;
            Right = bounds.max.x - halfThickness;
            // Bottom = bounds.min.y + halfThickness;
            Bottom = floorY + halfThickness;
            // AimY = worldCamera.ViewportToWorldPoint(new Vector3(.5f, aimViewport, -worldCamera.transform.position.z)).y;
            // DangerY = Mathf.Min(bounds.max.y, AimY - worldCamera.orthographicSize * .28f);
            // DangerY = bounds.max.y;
            AimY = topY + dropHeadroom;
            DangerY = AimY - dangerLineVerticalOffset;

            float width = Mathf.Max(1f, Right - Left);
            float wallTopY = DangerY;
            float wallCenterY = (floorY + wallTopY) * .5f;
            float wallHeight = Mathf.Max(thickness, wallTopY - floorY);
            // SetTransform(floor, floorCollider, new Vector2(centerX, bounds.min.y), new Vector2(backgroundWidth, thickness));
            // SetTransform(leftWall, leftWallCollider, new Vector2(bounds.min.x, bounds.center.y), new Vector2(thickness, bounds.size.y));
            // SetTransform(rightWall, rightWallCollider, new Vector2(bounds.max.x, bounds.center.y), new Vector2(thickness, bounds.size.y));
            SetTransform(floor, floorCollider, new Vector2(centerX, floorY), new Vector2(backgroundWidth, thickness));
            SetTransform(leftWall, leftWallCollider, new Vector2(bounds.min.x, wallCenterY), new Vector2(thickness, wallHeight));
            SetTransform(rightWall, rightWallCollider, new Vector2(bounds.max.x, wallCenterY), new Vector2(thickness, wallHeight));
            Vector3 linePosition = dangerLine.transform.position;
            linePosition.x = centerX;
            linePosition.y = DangerY;
            dangerLine.transform.position = linePosition;
            // FitLength(dangerLine, width);
            // FitLength(dangerLine, backgroundWidth + thickness);
            FitLength(dangerLine, Mathf.Max(.01f, width - dangerLineHorizontalInset * 2f));
        }

        private static void SetTransform(SpriteRenderer renderer, BoxCollider2D boxCollider, Vector2 position, Vector2 scale)
        {
            if (renderer == null) return;
            Transform target = renderer.transform;
            target.position = new Vector3(position.x, position.y, target.position.z);
            Vector2 spriteSize = renderer != null && renderer.sprite != null
                ? renderer.sprite.bounds.size
                : Vector2.one;
            spriteSize.x = Mathf.Max(.0001f, spriteSize.x);
            spriteSize.y = Mathf.Max(.0001f, spriteSize.y);
            target.localScale = new Vector3(scale.x / spriteSize.x, scale.y / spriteSize.y, 1f);

            if (boxCollider != null) boxCollider.size = spriteSize;
        }

        // Stretches only the X axis so the authored line thickness is preserved.
        private static void FitLength(SpriteRenderer line, float worldLength)
        {
            if (line == null || line.sprite == null) return;
            Transform target = line.transform;
            Vector3 lossy = target.lossyScale;
            if (Mathf.Abs(lossy.x) < .0001f) return;
            if (line.drawMode != SpriteDrawMode.Simple)
            {
                line.size = new Vector2(worldLength / lossy.x, line.size.y);
                return;
            }
            Vector3 scale = target.localScale;
            scale.x *= worldLength / (line.sprite.bounds.size.x * lossy.x);
            target.localScale = scale;
        }

        private static BoxCollider2D GetCollider(SpriteRenderer renderer) =>
            renderer != null ? renderer.GetComponent<BoxCollider2D>() : null;
    }
}
