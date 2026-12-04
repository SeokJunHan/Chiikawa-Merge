using System.Collections.Generic;
using UnityEngine;

namespace UsagiGame
{
    [DisallowMultipleComponent]
    public sealed class DropItemActor : MonoBehaviour
    {
        private enum ColliderShape { Polygon, Circle }

        [SerializeField] private ColliderShape colliderShape;
        [SerializeField, HideInInspector] private CircleCollider2D circleCollider;
        [SerializeField, Tooltip("물리 강체입니다.")] private Rigidbody2D body;
        [SerializeField, Tooltip("스프라이트 외곽 충돌체입니다.")] private PolygonCollider2D spriteCollider;
        [SerializeField, Tooltip("드롭 아이템 이미지를 표시할 렌더러입니다.")] private SpriteRenderer spriteRenderer;

        private MergeResolver mergeResolver;
        private readonly List<Vector2> shapePoints = new(64);
        private readonly Vector2[] fallbackShape = new Vector2[4];
        private int bornStep;

        public int Id { get; private set; }
        public DropItemDefinition Definition { get; private set; }
        public Rigidbody2D Body => body;
        public Collider2D Collider => colliderShape == ColliderShape.Circle ? (Collider2D)circleCollider : spriteCollider;
        public bool HasSettled { get; private set; }
        public bool IsConsumed { get; private set; }
        public int BornStep => bornStep;

        private void Awake()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
                if (body == null) body = gameObject.AddComponent<Rigidbody2D>();
            }

            body.gravityScale = 1f;
            body.linearDamping = 1f;
            body.angularDamping = 2f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Discrete;

            if (spriteCollider == null)
            {
                spriteCollider = GetComponent<PolygonCollider2D>();
                if (spriteCollider == null) spriteCollider = gameObject.AddComponent<PolygonCollider2D>();
            }

            if (circleCollider == null) circleCollider = GetComponent<CircleCollider2D>();
            if (colliderShape == ColliderShape.Circle && circleCollider == null)
            {
                circleCollider = gameObject.AddComponent<CircleCollider2D>();
                circleCollider.sharedMaterial = spriteCollider.sharedMaterial;
            }
            spriteCollider.enabled = colliderShape == ColliderShape.Polygon;
            if (circleCollider != null) circleCollider.enabled = colliderShape == ColliderShape.Circle;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
                if (spriteRenderer == null)
                {
                    GameObject visual = new("Visual");
                    visual.transform.SetParent(transform, false);
                    spriteRenderer = visual.AddComponent<SpriteRenderer>();
                    spriteRenderer.sortingOrder = 5;
                }
            }
        }

        public void Initialize(int id, DropItemDefinition definition, MergeResolver resolver, int physicsStep, bool merged)
        {
            Id = id;
            Definition = definition;
            mergeResolver = resolver;
            bornStep = physicsStep;
            HasSettled = merged;
            IsConsumed = false;
            body.simulated = true;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Collider.enabled = true;
            spriteCollider.useDelaunayMesh = true;
            body.mass = definition.Mass;
            spriteRenderer.sprite = definition.Sprite;
            float diameter = definition.Radius * 2f;
            Vector2 spriteSize = definition.Sprite.bounds.size;
            float scale = diameter / Mathf.Max(spriteSize.x, spriteSize.y);
            spriteRenderer.transform.localScale = Vector3.one * scale;
            ApplySpriteShape(definition.Sprite, scale);
            if (colliderShape == ColliderShape.Circle) FitCircle(spriteCollider, circleCollider);
        }

        public void Consume()
        {
            IsConsumed = true;
            Collider.enabled = false;
            body.simulated = false;
        }

        private void ApplySpriteShape(Sprite sprite, float scale)
        {
            int shapeCount = sprite.GetPhysicsShapeCount();
            spriteCollider.pathCount = Mathf.Max(1, shapeCount);
            if (shapeCount == 0)
            {
                float radius = Definition.Radius;
                fallbackShape[0] = new Vector2(-radius, -radius);
                fallbackShape[1] = new Vector2(-radius, radius);
                fallbackShape[2] = new Vector2(radius, radius);
                fallbackShape[3] = new Vector2(radius, -radius);
                spriteCollider.SetPath(0, fallbackShape);
                return;
            }

            for (int path = 0; path < shapeCount; path++)
            {
                shapePoints.Clear();
                sprite.GetPhysicsShape(path, shapePoints);
                for (int i = 0; i < shapePoints.Count; i++) shapePoints[i] *= scale;
                spriteCollider.SetPath(path, shapePoints);
            }
        }

        public void FitCircle(PolygonCollider2D polygon, CircleCollider2D circle)
        {
            Bounds bounds = default;
            bool hasPoint = false;
            for (int path = 0; path < polygon.pathCount; path++)
            {
                polygon.GetPath(path, shapePoints);
                foreach (Vector2 point in shapePoints)
                {
                    if (hasPoint) bounds.Encapsulate(point);
                    else bounds = new Bounds(point, Vector3.zero);
                    hasPoint = true;
                }
            }
            if (!hasPoint) return;

            Vector2 center = bounds.center;
            float perimeter = 0f;
            float weightedDistance = 0f;
            for (int path = 0; path < polygon.pathCount; path++)
            {
                polygon.GetPath(path, shapePoints);
                if (shapePoints.Count < 2) continue;
                Vector2 start = shapePoints[shapePoints.Count - 1] - center;
                foreach (Vector2 point in shapePoints)
                {
                    Vector2 end = point - center;
                    float length = Vector2.Distance(start, end);
                    // Simpson's rule approximates the mean distance along this edge.
                    float midpointDistance = ((start + end) * 0.5f).magnitude;
                    weightedDistance += length * (start.magnitude + 4f * midpointDistance + end.magnitude) / 6f;
                    perimeter += length;
                    start = end;
                }
            }
            circle.offset = polygon.offset + center;
            circle.radius = Mathf.Max(0.0001f, perimeter > 0f ? weightedDistance / perimeter : 0f);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HasSettled = true;
            Report(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision) => Report(collision.collider);

        private void Report(Collider2D otherCollider)
        {
            if (IsConsumed || !otherCollider.TryGetComponent(out DropItemActor other)) return;
            mergeResolver.ReportContact(this, other);
        }
    }
}
