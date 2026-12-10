using UnityEngine;

namespace UsagiGame
{
    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CameraBackground : MonoBehaviour
    {
        [SerializeField, Tooltip("배경을 맞출 카메라입니다.")] private Camera targetCamera;
        private SpriteRenderer spriteRenderer;
        private bool followHeld;

        public Bounds VisibleBounds { get; private set; }

        public void HoldFollow(bool hold)
        {
            followHeld = hold;
            if (!hold) Refresh();
        }

        public void Configure(Camera camera) => targetCamera = camera;

        public void ApplyBox(BoardTheme theme)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            Vector2 oldSize = spriteRenderer.sprite.bounds.size;
            Vector2 newSize = theme.Box.bounds.size;
            Vector3 scale = transform.localScale;
            transform.localScale = new Vector3(scale.x * oldSize.x / newSize.x,
                scale.y * oldSize.y / newSize.y, scale.z);
            spriteRenderer.sprite = theme.Box;
            spriteRenderer.color = new Color(1f, 1f, 1f, theme.BoxOpacity);
            Refresh();
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            Refresh();
        }

        private void LateUpdate()
        {
            if (!followHeld) Refresh();
        }

        public void Refresh()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (targetCamera == null || spriteRenderer == null || spriteRenderer.sprite == null) return;
            Vector3 pivotOffset = transform.TransformVector(spriteRenderer.sprite.bounds.center);
            transform.position = new Vector3(targetCamera.transform.position.x, targetCamera.transform.position.y, 5f) - pivotOffset;
            VisibleBounds = spriteRenderer.bounds;
        }
    }
}
