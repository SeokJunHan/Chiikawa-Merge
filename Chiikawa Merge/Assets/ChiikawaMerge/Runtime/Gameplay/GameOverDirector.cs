using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace UsagiGame
{
    [DefaultExecutionOrder(500)]
    public sealed class GameOverDirector : MonoBehaviour
    {
        [SerializeField, Tooltip("줌인할 게임 카메라입니다.")] private Camera gameCamera;
        [SerializeField, Tooltip("연출 중 해상도 맞춤이 카메라를 되돌리지 않도록 잠시 멈출 프레이밍입니다.")] private ResponsiveCamera framing;
        [SerializeField, Range(0.05f, 1f), Tooltip("게임오버 연출 동안 적용할 시간 배율입니다.")] private float slowTimeScale = 0.25f;
        [SerializeField, Min(0.1f), Tooltip("슬로우 모션을 보여주는 실제 시간(초)입니다.")] private float presentationSeconds = 2f;
        [SerializeField, Min(0.05f), Tooltip("문제 지점까지 줌인하는 실제 시간(초)입니다. 남은 시간은 클로즈업을 유지합니다.")] private float zoomSeconds = 1.05f;
        [SerializeField, Range(0.15f, 0.8f), Tooltip("문제 아이템이 화면 높이에서 차지할 비율입니다.")] private float screenFill = 0.4f;
        [SerializeField, Min(0.5f), Tooltip("줌인 시 카메라 절반 높이의 하한입니다.")] private float minimumHalfHeight = 1.7f;

        private OverflowCause cause;
        private Vector3 homePosition;
        private Vector2 followPoint;
        private float homeSize;
        private float targetSize;
        private float elapsed;
        private bool active;
        private bool shifted;

        public float SlowTimeScale => Mathf.Clamp(slowTimeScale, 0.05f, 1f);
        public bool CanPlay => gameCamera != null;

        private void Awake()
        {
            if (gameCamera == null && framing != null) gameCamera = framing.GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (!active) return;
            float step = Time.unscaledDeltaTime;
            if (step > 0.05f) step = 0.05f;
            elapsed += step;
            Apply();
        }

        public async UniTask Play(OverflowCause overflow, CancellationToken token)
        {
            Begin(overflow);
            float seconds = presentationSeconds < 0.1f ? 0.1f : presentationSeconds;
            try
            {
                while (active && elapsed < seconds)
                {
                    token.ThrowIfCancellationRequested();
                    await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate, token);
                }
            }
            finally
            {
                active = false;
            }
        }

        public void Restore()
        {
            active = false;
            if (!shifted) return;
            shifted = false;
            if (gameCamera != null) gameCamera.transform.position = homePosition;
            if (framing != null) framing.HoldFraming(false);
            else if (gameCamera != null) gameCamera.orthographicSize = homeSize;
        }

        private void Begin(OverflowCause overflow)
        {
            cause = overflow;
            elapsed = 0f;
            if (gameCamera == null) return;

            if (!shifted)
            {
                homePosition = gameCamera.transform.position;
                homeSize = gameCamera.orthographicSize;
                shifted = true;
                if (framing != null) framing.HoldFraming(true);
            }

            followPoint = (Vector2)homePosition;
            float radius = 0.8f;
            if (cause.Actor != null && cause.Actor.Collider != null)
            {
                Bounds bounds = cause.Actor.Collider.bounds;
                followPoint = GameOverFraming.FocusPoint(cause.Actor.transform.position, bounds.min, bounds.max, cause.DangerY, cause.Escaped);
                radius = GameOverFraming.SubjectRadius(bounds.extents, cause.Actor.Radius);
            }

            targetSize = GameOverFraming.HalfHeight(radius, homeSize, screenFill, minimumHalfHeight);
            active = true;
            Apply();
        }

        private void Apply()
        {
            if (gameCamera == null) return;
            if (cause.Actor != null && cause.Actor.Collider != null)
            {
                Bounds bounds = cause.Actor.Collider.bounds;
                followPoint = GameOverFraming.FocusPoint(cause.Actor.transform.position, bounds.min, bounds.max, cause.DangerY, cause.Escaped);
            }

            float zoomWindow = zoomSeconds < 0.05f ? 0.05f : zoomSeconds;
            float total = presentationSeconds < 0.1f ? 0.1f : presentationSeconds;
            if (zoomWindow > total) zoomWindow = total;
            float t = Mathf.SmoothStep(0f, 1f, zoomWindow <= 0f ? 1f : elapsed / zoomWindow);
            Vector3 home = homePosition;
            gameCamera.transform.position = new Vector3(
                Mathf.Lerp(home.x, followPoint.x, t),
                Mathf.Lerp(home.y, followPoint.y, t),
                home.z);
            gameCamera.orthographicSize = Mathf.Lerp(homeSize, targetSize, t);
        }
    }
}
