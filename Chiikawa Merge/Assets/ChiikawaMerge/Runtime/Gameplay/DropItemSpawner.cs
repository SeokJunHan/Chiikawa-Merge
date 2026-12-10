using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace UsagiGame
{
    public sealed class DropItemSpawner : MonoBehaviour
    {
        private const int InitialPoolSize = 50;

        [SerializeField, Tooltip("게임 규칙 데이터입니다.")] private GameRuleConfig rules;
        [FormerlySerializedAs("fruitPrefab")]
        [SerializeField, Tooltip("물리 드롭 아이템 프리팹입니다.")] private DropItemActor dropItemPrefab;
        [FormerlySerializedAs("fruitRoot")]
        [SerializeField, Tooltip("생성된 드롭 아이템의 부모입니다.")] private Transform dropItemRoot;
        [FormerlySerializedAs("fruitLayer")]
        [SerializeField, Tooltip("생성 공간 확인용 레이어입니다.")] private LayerMask dropItemLayer;
        [SerializeField, Tooltip("화면 비율에 맞춘 보드 경계입니다.")] private BoardLayout boardLayout;

        private readonly List<DropItemActor> active = new(64);
        private readonly List<DropItemActor> pendingReturns = new(16);
        private readonly List<DropItemActor> mergeOverlaps = new(8);
        private readonly Stack<DropItemActor> pool = new(InitialPoolSize);
        private readonly List<Collider2D> overlapBuffer = new(8);
        private readonly Dictionary<DropItemDefinition, Vector2> colliderExtentsX = new(16);
        private readonly System.Random random = new();
        private ContactFilter2D spawnFilter;
        private MergeResolver mergeResolver;
        private int nextId = 1;

        public IReadOnlyList<DropItemActor> Active => active;
        /// <summary>
        /// 플레이어가 마지막으로 놓은 드롭 아이템입니다. 합체나 제거로 사라지면 null입니다.
        /// </summary>
        public DropItemActor LastDropped { get; private set; }
        public GameRuleConfig Rules => rules;
        public DropItemDefinition Current { get; private set; }
        public DropItemDefinition Next { get; private set; }
        /// <summary>
        /// 진행 중인 게임에 고정된 드롭 아이템 배율입니다. 새 게임은 규칙 값을, 이어하기는 저장 값을 사용합니다.
        /// </summary>
        public float ItemScale { get; private set; } = 1f;
        public event Action<DropItemDefinition, DropItemDefinition> QueueChanged;

        public float GetRadius(DropItemDefinition definition) => definition.Radius * ItemScale;

        public bool Initialize(MergeResolver resolver)
        {
            mergeResolver = resolver;
            if (rules == null && resolver != null) rules = resolver.Rules;
            if (boardLayout == null) boardLayout = GetComponent<BoardLayout>();
            if (dropItemRoot == null)
            {
                GameObject root = new("DropItems");
                dropItemRoot = root.transform;
            }
            if (dropItemPrefab == null) dropItemPrefab = CreateRuntimePrefab();

            if (rules == null || boardLayout == null)
            {
                Debug.LogError("DropItemSpawner에 GameRuleConfig 또는 BoardLayout이 필요합니다.", this);
                enabled = false;
                return false;
            }

            spawnFilter = new ContactFilter2D { useTriggers = false };
            spawnFilter.SetLayerMask(dropItemLayer);
            PrewarmPool();
            SetItemScale(rules.DropItemScale);
            ResetQueue();
            return true;
        }

        public void ResetQueue()
        {
            Current = rules.PickDrop(random);
            Next = rules.PickDrop(random);
            QueueChanged?.Invoke(Current, Next);
        }

        /// <summary>
        /// 생성될 액터 충돌체의 로컬 X 범위(x = 왼쪽 끝, y = 오른쪽 끝)입니다.
        /// </summary>
        public Vector2 GetColliderExtentsX(DropItemDefinition definition)
        {
            if (!colliderExtentsX.TryGetValue(definition, out Vector2 extents))
            {
                extents = dropItemPrefab.GetColliderExtentsX(definition, ItemScale);
                colliderExtentsX.Add(definition, extents);
            }
            return extents;
        }

        private void SetItemScale(float scale)
        {
            scale = scale > 0f ? scale : 1f;
            if (Mathf.Approximately(scale, ItemScale)) return;
            ItemScale = scale;
            colliderExtentsX.Clear();
        }

        public bool CanSpawnAt(float x)
        {
            if (Current == null) return false;
            int count = Physics2D.OverlapCircle(new Vector2(x, boardLayout.AimY), GetRadius(Current), spawnFilter, overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                Rigidbody2D body = overlapBuffer[i].attachedRigidbody;
                if (body != null && body.TryGetComponent(out DropItemActor item) && !item.IsConsumed && !item.HasSettled) return false;
            }
            return true;
        }

        public DropItemActor Drop(float x, int physicsStep)
        {
            if (!CanSpawnAt(x)) return null;
            DropItemActor actor = Spawn(Current, new Vector2(x, boardLayout.AimY), physicsStep, false);
            LastDropped = actor;
            Current = Next;
            Next = rules.PickDrop(random);
            QueueChanged?.Invoke(Current, Next);
            return actor;
        }

        public DropItemActor SpawnMerged(DropItemDefinition definition, Vector2 position, Vector2 velocity, int physicsStep)
        {
            Vector2 spawnPosition = ClampInsideBoard(position, definition);
            DropItemActor actor = Spawn(definition, spawnPosition, physicsStep, true);
            actor.Body.linearVelocity = Vector2.ClampMagnitude(velocity, rules.MergeVelocityLimit);
            PushOverlapping(actor);
            return actor;
        }

        private void PushOverlapping(DropItemActor merged)
        {
            Physics2D.SyncTransforms();
            // Capture the spawn contacts before either body moves.
            foreach (var other in active)
            {
                if (other.Radius != merged.Radius && Interpenetrates(merged, other))
                    mergeOverlaps.Add(other);
            }

            foreach (var other in mergeOverlaps)
                if (Interpenetrates(merged, other)) SeparateHorizontally(merged, other);
            mergeOverlaps.Clear();
        }

        private static bool Interpenetrates(DropItemActor a, DropItemActor b)
        {
            if (!a.Collider.bounds.Intersects(b.Collider.bounds)) return false;
            var contact = a.Collider.Distance(b.Collider);
            // Leave contacts within the two collider skins to the normal physics step.
            return contact.isValid && contact.distance < -2f * Physics2D.defaultContactOffset;
        }

        private void SeparateHorizontally(DropItemActor a, DropItemActor b)
        {
            bool aOnLeft = a.Body.position.x < b.Body.position.x ||
                (a.Body.position.x == b.Body.position.x && a.Id < b.Id);
            var left = aOnLeft ? a : b;
            var right = aOnLeft ? b : a;
            var leftBounds = left.Collider.bounds;
            var rightBounds = right.Collider.bounds;
            float leftRoom = Mathf.Max(0f, leftBounds.min.x - boardLayout.Left);
            float rightRoom = Mathf.Max(0f, boardLayout.Right - rightBounds.max.x);
            float high = Mathf.Min(leftBounds.max.x - rightBounds.min.x + 2f * Physics2D.defaultContactOffset, leftRoom + rightRoom);
            if (high < 0.0001f) return;

            // Measure horizontal clearance with the actual rotated outlines.
            float low = 0f;
            for (int i = 0; i < 12; i++)
            {
                float mid = (low + high) * 0.5f;
                var distance = right.Collider.Distance(right.Body.position + Vector2.right * mid,
                    right.Body.rotation, left.Collider, left.Body.position, left.Body.rotation);
                if (distance.distance < 2f * Physics2D.defaultContactOffset) low = mid;
                else high = mid;
            }
            float leftMove = Mathf.Clamp(high * right.Radius / (left.Radius + right.Radius),
                Mathf.Max(0f, high - rightRoom), Mathf.Min(high, leftRoom));
            left.Body.position += Vector2.left * leftMove;
            right.Body.position += Vector2.right * (high - leftMove);
        }

        public void Remove(DropItemActor actor)
        {
            if (actor == null) return;
            if (LastDropped == actor) LastDropped = null;
            if (!active.Remove(actor)) return;
            actor.gameObject.SetActive(false);
            pendingReturns.Add(actor);
        }

        public void SetPresentationSmoothing(bool enabled)
        {
            RigidbodyInterpolation2D mode = enabled
                ? RigidbodyInterpolation2D.Interpolate
                : RigidbodyInterpolation2D.None;
            for (int i = 0; i < active.Count; i++)
            {
                Rigidbody2D body = active[i] != null ? active[i].Body : null;
                if (body != null) body.interpolation = mode;
            }
        }

        /// <summary>
        /// 보드를 비우고 새 게임을 준비합니다. 현재 규칙의 드롭 아이템 배율이 이 게임에 고정됩니다.
        /// </summary>
        public void Clear() => Clear(rules.DropItemScale);

        private void Clear(float itemScale)
        {
            LastDropped = null;
            FlushPoolReturns();
            for (int i = active.Count - 1; i >= 0; i--)
                if (active[i] != null) ReturnToPool(active[i]);
            active.Clear();
            nextId = 1;
            SetItemScale(itemScale);
            ResetQueue();
        }

        public bool Restore(GameSaveData data, int physicsStep)
        {
            Clear(data.ResolvedDropItemScale);
            Current = rules.GetByStage(data.CurrentStage);
            Next = rules.GetByStage(data.NextStage);
            if (Current == null || Next == null) return false;

            for (int i = 0; i < data.DropItems.Length; i++)
            {
                DropItemSaveData saved = data.DropItems[i];
                DropItemDefinition definition = rules.GetByStage(saved.Stage);
                if (definition == null) continue;

                DropItemActor actor = Spawn(definition, saved.Position, physicsStep, !saved.WasFalling);
                actor.HasTouchedDropItem = !saved.HadNoItemContact;
                actor.transform.rotation = Quaternion.Euler(0f, 0f, saved.Rotation);
                actor.Body.linearVelocity = saved.Velocity;
                actor.Body.angularVelocity = saved.AngularVelocity;
            }

            QueueChanged?.Invoke(Current, Next);
            return true;
        }

        internal void FlushPoolReturns()
        {
            for (int i = 0; i < pendingReturns.Count; i++)
                ReturnToPool(pendingReturns[i]);
            pendingReturns.Clear();
        }

        private DropItemActor Spawn(DropItemDefinition definition, Vector2 position, int physicsStep, bool merged)
        {
            DropItemActor actor = pool.Count > 0 ? pool.Pop() : CreatePooledActor();
            actor.transform.SetPositionAndRotation(position, Quaternion.identity);
            actor.Initialize(nextId++, definition, ItemScale, mergeResolver, physicsStep, merged);
            actor.gameObject.SetActive(true);
            active.Add(actor);
            return actor;
        }

        private void PrewarmPool()
        {
            while (pool.Count < InitialPoolSize)
                pool.Push(CreatePooledActor());
        }

        private DropItemActor CreatePooledActor()
        {
            DropItemActor actor = Instantiate(dropItemPrefab, dropItemRoot);
            actor.gameObject.SetActive(false);
            return actor;
        }

        private void ReturnToPool(DropItemActor actor)
        {
            if (actor.Body != null) actor.Body.interpolation = RigidbodyInterpolation2D.None;
            actor.gameObject.SetActive(false);
            actor.transform.SetParent(dropItemRoot, false);
            pool.Push(actor);
        }

        private DropItemActor CreateRuntimePrefab()
        {
            GameObject template = new("RuntimeDropItemTemplate");
            template.transform.SetParent(dropItemRoot, false);
            DropItemActor actor = template.AddComponent<DropItemActor>();
            template.SetActive(false);
            return actor;
        }

        private Vector2 ClampInsideBoard(Vector2 position, DropItemDefinition definition)
        {
            Vector2 extents = GetColliderExtentsX(definition);
            float x = Mathf.Clamp(position.x, boardLayout.Left - extents.x, boardLayout.Right - extents.y);
            return new Vector2(x, Mathf.Max(boardLayout.Bottom + GetRadius(definition), position.y));
        }
    }
}
