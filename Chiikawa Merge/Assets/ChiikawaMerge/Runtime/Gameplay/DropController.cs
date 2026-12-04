using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace UsagiGame
{
    public sealed class DropController : MonoBehaviour
    {
        [SerializeField, Tooltip("게임 규칙 데이터입니다.")] private GameRuleConfig rules;
        [SerializeField, Tooltip("월드 카메라입니다.")] private Camera worldCamera;
        [SerializeField, Tooltip("드롭 아이템 생성기입니다.")] private DropItemSpawner spawner;
        [SerializeField, Tooltip("합체 처리기입니다.")] private MergeResolver mergeResolver;
        [SerializeField, Tooltip("대기 드롭 아이템 표시입니다.")] private SpriteRenderer preview;
        [SerializeField, Tooltip("조준선 표시입니다.")] private SpriteRenderer aimLine;
        [SerializeField, Tooltip("화면 비율에 맞춘 보드 경계입니다.")] private BoardLayout boardLayout;

        private bool running;
        private bool tracking;
        private int pointerId;
        private float aimX;
        private Vector2 colliderExtentsX;
        private float nextDropTime;
        private DropItemActor previousDrop;
        private int previousDropId;

        public void CancelDrag() => tracking = false;

        public void SetRunning(bool value)
        {
            running = value;
            if (!value) tracking = false;
            ShowAim(value && previousDrop == null);
        }

        private void ShowAim(bool visible)
        {
            preview.enabled = visible;
            aimLine.enabled = visible;
        }

        public void ResetController()
        {
            tracking = false;
            previousDrop = null;
            nextDropTime = 0f;
            aimX = 0f;
            RefreshPreview();
        }

        private void OnEnable() => spawner.QueueChanged += OnQueueChanged;
        private void OnDisable() => spawner.QueueChanged -= OnQueueChanged;
        private void OnQueueChanged(DropItemDefinition current, DropItemDefinition next) => RefreshPreview();

        private void Update()
        {
            if (!running || spawner.Current == null) return;
            if (previousDrop != null)
            {
                bool stillFalling = previousDrop.Id == previousDropId && !previousDrop.IsConsumed
                    && previousDrop.isActiveAndEnabled && !previousDrop.HasSettled
                    && previousDrop.Collider.bounds.max.y >= boardLayout.AimY - spawner.GetRadius(spawner.Current);
                if (stillFalling || Time.unscaledTime < nextDropTime) return;
                previousDrop = null;
                ShowAim(true);
            }
            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (!tracking && pointer.press.wasPressedThisFrame)
            {
                if (Time.unscaledTime < nextDropTime || IsOverUi(pointer)) return;
                tracking = true;
                pointerId = pointer.deviceId;
                SetAim(pointer.position.ReadValue());
            }
            else if (tracking && pointer.deviceId == pointerId)
            {
                SetAim(pointer.position.ReadValue());
                if (pointer.press.wasReleasedThisFrame)
                {
                    tracking = false;
                    previousDrop = spawner.Drop(aimX, mergeResolver.PhysicsStep);
                    if (previousDrop != null)
                    {
                        previousDropId = previousDrop.Id;
                        ShowAim(false);
                        SoundManager.PlayDrop();
                        nextDropTime = Time.unscaledTime + rules.DropInterval;
                    }
                }
            }
        }

        private bool IsOverUi(Pointer pointer)
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject(pointer is Touchscreen ? ((Touchscreen)pointer).primaryTouch.touchId.ReadValue() : -1);
        }

        private void SetAim(Vector2 screenPosition)
        {
            Vector3 world = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -worldCamera.transform.position.z));
            aimX = world.x;
            PlaceAim();
        }

        // Re-applied every frame so the preview and aim line follow board changes on resize.
        private void PlaceAim()
        {
            // Leave room for contact generation on both the item and the wall.
            float clearance = 2f * Physics2D.defaultContactOffset;
            aimX = Mathf.Clamp(aimX, boardLayout.Left - colliderExtentsX.x + clearance,
                boardLayout.Right - colliderExtentsX.y - clearance);
            preview.transform.position = new Vector3(aimX, boardLayout.AimY, 0f);
            if (!aimLine.enabled) return;
            FitAimLineLength(boardLayout.AimY - boardLayout.Bottom);
            Vector3 position = aimLine.transform.position;
            position.x += aimX - aimLine.bounds.center.x;
            position.y += boardLayout.AimY - aimLine.bounds.max.y;
            aimLine.transform.position = position;
        }

        // Stretches only the Y axis so the authored line width is preserved.
        private void FitAimLineLength(float worldLength)
        {
            if (aimLine.sprite == null || worldLength <= 0f) return;
            Transform target = aimLine.transform;
            float lossyY = target.lossyScale.y;
            if (Mathf.Abs(lossyY) < .0001f) return;
            if (aimLine.drawMode != SpriteDrawMode.Simple)
            {
                float height = worldLength / lossyY;
                if (!Mathf.Approximately(aimLine.size.y, height)) aimLine.size = new Vector2(aimLine.size.x, height);
                return;
            }
            float ratio = worldLength / (aimLine.sprite.bounds.size.y * lossyY);
            if (Mathf.Approximately(ratio, 1f)) return;
            Vector3 scale = target.localScale;
            scale.y *= ratio;
            target.localScale = scale;
        }

        private void LateUpdate()
        {
            if (!running || !preview.enabled) return;
            PlaceAim();
        }

        private void RefreshPreview()
        {
            DropItemDefinition dropItem = spawner.Current;
            if (dropItem == null) return;
            preview.sprite = dropItem.Sprite;
            preview.transform.localScale = Vector3.one * DropItemActor.GetVisualScale(dropItem, spawner.ItemScale);
            colliderExtentsX = spawner.GetColliderExtentsX(dropItem);
            PlaceAim();
        }
    }
}
