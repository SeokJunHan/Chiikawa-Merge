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
        private int bornStep;

        public int Id { get; private set; }
        public DropItemDefinition Definition { get; private set; }
        /// <summary>
        /// 게임 배율이 적용된 실제 반지름입니다.
        /// </summary>
        public float Radius { get; private set; }
        public Rigidbody2D Body => body;
        public Collider2D Collider => colliderShape == ColliderShape.Circle ? (Collider2D)circleCollider : spriteCollider;
        public bool HasSettled { get; private set; }
        public bool HasTouchedDropItem { get; internal set; }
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

        public void Initialize(int id, DropItemDefinition definition, float itemScale, MergeResolver resolver, int physicsStep, bool merged)
        {
            Id = id;
            Definition = definition;
            Radius = definition.Radius * itemScale;
            mergeResolver = resolver;
            bornStep = physicsStep;
            HasSettled = merged;
            HasTouchedDropItem = merged;
            IsConsumed = false;
            body.simulated = true;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Collider.enabled = true;
            spriteCollider.useDelaunayMesh = true;
            body.mass = definition.Mass;
            spriteRenderer.sprite = definition.Sprite;
            float scale = GetVisualScale(definition, itemScale);
            spriteRenderer.transform.localScale = Vector3.one * scale;
            ApplySpriteShape(definition, scale, Radius);
            if (colliderShape == ColliderShape.Circle) FitCircle(spriteCollider, circleCollider);
        }

        public static float GetVisualScale(DropItemDefinition definition, float itemScale)
        {
            Vector2 spriteSize = definition.Sprite.bounds.size;
            return definition.Radius * itemScale * 2f / Mathf.Max(spriteSize.x, spriteSize.y);
        }

        /// <summary>
        /// 이 액터가 실제로 사용하는 충돌체(Polygon 또는 Circle)의 로컬 X 범위입니다. 생성 전 벽 여백 계산에 사용합니다.
        /// </summary>
        public Vector2 GetColliderExtentsX(DropItemDefinition definition, float itemScale)
        {
            float scale = GetVisualScale(definition, itemScale);
            float fallbackRadius = definition.Radius * itemScale;
            int pathCount = GetPathCount(definition.Sprite);
            Vector2 offset = spriteCollider != null ? spriteCollider.offset : Vector2.zero;

            if (colliderShape == ColliderShape.Circle)
            {
                Bounds bounds = default;
                bool hasPoint = false;
                for (int path = 0; path < pathCount; path++)
                {
                    ReadPath(definition, scale, fallbackRadius, path, shapePoints);
                    Encapsulate(shapePoints, ref bounds, ref hasPoint);
                }
                if (!hasPoint) return new Vector2(offset.x, offset.x);

                Vector2 center = bounds.center;
                float perimeter = 0f;
                float weightedDistance = 0f;
                for (int path = 0; path < pathCount; path++)
                {
                    ReadPath(definition, scale, fallbackRadius, path, shapePoints);
                    AccumulateDistance(shapePoints, center, ref perimeter, ref weightedDistance);
                }
                float radius = CircleRadius(perimeter, weightedDistance);
                float centerX = offset.x + center.x;
                return new Vector2(centerX - radius, centerX + radius);
            }

            float min = float.PositiveInfinity;
            float max = float.NegativeInfinity;
            for (int path = 0; path < pathCount; path++)
            {
                ReadPath(definition, scale, fallbackRadius, path, shapePoints);
                foreach (Vector2 point in shapePoints)
                {
                    min = Mathf.Min(min, point.x);
                    max = Mathf.Max(max, point.x);
                }
            }
            return min <= max ? new Vector2(offset.x + min, offset.x + max) : new Vector2(offset.x, offset.x);
        }

        public void Consume()
        {
            IsConsumed = true;
            Collider.enabled = false;
            body.simulated = false;
        }

        private void ApplySpriteShape(DropItemDefinition definition, float scale, float fallbackRadius)
        {
            int pathCount = GetPathCount(definition.Sprite);
            spriteCollider.pathCount = pathCount;
            for (int path = 0; path < pathCount; path++)
            {
                ReadPath(definition, scale, fallbackRadius, path, shapePoints);
                spriteCollider.SetPath(path, shapePoints);
            }
        }

        private static int GetPathCount(Sprite sprite) => Mathf.Max(1, sprite.GetPhysicsShapeCount());

        private static void ReadPath(DropItemDefinition definition, float scale, float radius, int path, List<Vector2> points)
        {
            points.Clear();
            if (definition.Sprite.GetPhysicsShapeCount() == 0)
            {
                points.Add(new Vector2(-radius, -radius));
                points.Add(new Vector2(-radius, radius));
                points.Add(new Vector2(radius, radius));
                points.Add(new Vector2(radius, -radius));
                return;
            }

            definition.Sprite.GetPhysicsShape(path, points);
            for (int i = 0; i < points.Count; i++) points[i] *= scale;
        }

        public void FitCircle(PolygonCollider2D polygon, CircleCollider2D circle)
        {
            Bounds bounds = default;
            bool hasPoint = false;
            for (int path = 0; path < polygon.pathCount; path++)
            {
                polygon.GetPath(path, shapePoints);
                Encapsulate(shapePoints, ref bounds, ref hasPoint);
            }
            if (!hasPoint) return;

            Vector2 center = bounds.center;
            float perimeter = 0f;
            float weightedDistance = 0f;
            for (int path = 0; path < polygon.pathCount; path++)
            {
                polygon.GetPath(path, shapePoints);
                AccumulateDistance(shapePoints, center, ref perimeter, ref weightedDistance);
            }
            circle.offset = polygon.offset + center;
            circle.radius = CircleRadius(perimeter, weightedDistance);
        }

        private static void Encapsulate(List<Vector2> points, ref Bounds bounds, ref bool hasPoint)
        {
            foreach (Vector2 point in points)
            {
                if (hasPoint) bounds.Encapsulate(point);
                else bounds = new Bounds(point, Vector3.zero);
                hasPoint = true;
            }
        }

        private static void AccumulateDistance(List<Vector2> points, Vector2 center, ref float perimeter, ref float weightedDistance)
        {
            if (points.Count < 2) return;
            Vector2 start = points[points.Count - 1] - center;
            foreach (Vector2 point in points)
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

        private static float CircleRadius(float perimeter, float weightedDistance) =>
            Mathf.Max(0.0001f, perimeter > 0f ? weightedDistance / perimeter : 0f);

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HasSettled = true;
            Report(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision) => Report(collision.collider);

        private void Report(Collider2D otherCollider)
        {
            if (IsConsumed || !otherCollider.TryGetComponent(out DropItemActor other)) return;
            HasTouchedDropItem = true;
            mergeResolver.ReportContact(this, other);
        }
    }
}
