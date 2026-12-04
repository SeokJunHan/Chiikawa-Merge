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
        [SerializeField, Min(0f), Tooltip("합체로 생긴 아이템과 겹친 주변 아이템을 중심 바깥으로 미는 세기입니다. 겹친 깊이에 곱하며, 질량이 작을수록 더 빨리 움직입니다.")]
        private float mergePush = 2.5f;

        private readonly List<DropItemActor> active = new(64);
        private readonly List<DropItemActor> pendingReturns = new(16);
        private readonly Stack<DropItemActor> pool = new(InitialPoolSize);
        private readonly Collider2D[] overlapBuffer = new Collider2D[8];
        private readonly System.Random random = new();
        private ContactFilter2D spawnFilter;
        private MergeResolver mergeResolver;
        private int nextId = 1;

        public IReadOnlyList<DropItemActor> Active => active;
        public GameRuleConfig Rules => rules;
        public DropItemDefinition Current { get; private set; }
        public DropItemDefinition Next { get; private set; }
        public event Action<DropItemDefinition, DropItemDefinition> QueueChanged;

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
            ResetQueue();
            return true;
        }

        public void ResetQueue()
        {
            Current = rules.PickDrop(random);
            Next = rules.PickDrop(random);
            QueueChanged?.Invoke(Current, Next);
        }

        public bool CanSpawnAt(float x)
        {
            if (Current == null) return false;
            int count = Physics2D.OverlapCircle(new Vector2(x, boardLayout.AimY), Current.Radius, spawnFilter, overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                Rigidbody2D body = overlapBuffer[i].attachedRigidbody;
                if (body != null && body.bodyType == RigidbodyType2D.Dynamic) return false;
            }
            return true;
        }

        public DropItemActor Drop(float x, int physicsStep)
        {
            if (!CanSpawnAt(x)) return null;
            DropItemActor actor = Spawn(Current, new Vector2(x, boardLayout.AimY), physicsStep, false);
            Current = Next;
            Next = rules.PickDrop(random);
            QueueChanged?.Invoke(Current, Next);
            return actor;
        }

        public DropItemActor SpawnMerged(DropItemDefinition definition, Vector2 position, Vector2 velocity, int physicsStep)
        {
            Vector2 spawnPosition = ClampInsideBoard(position, definition.Radius);
            DropItemActor actor = Spawn(definition, spawnPosition, physicsStep, true);
            actor.Body.linearVelocity = Vector2.ClampMagnitude(velocity, rules.MergeVelocityLimit);
            PushOverlapping(actor, spawnPosition);
            return actor;
        }

        private void PushOverlapping(DropItemActor merged, Vector2 origin)
        {
            float mergedRadius = merged.Definition.Radius;
            float speedLimit = rules.MergeVelocityLimit;
            for (int i = 0; i < active.Count; i++)
            {
                DropItemActor other = active[i];
                if (other == merged || other.Definition == null || other.IsConsumed) continue;

                Rigidbody2D otherBody = other.Body;
                Vector2 offset = (Vector2)other.transform.position - origin;
                float distanceSqr = offset.sqrMagnitude;
                float reach = mergedRadius + other.Definition.Radius;
                if (distanceSqr >= reach * reach) continue;

                float distance = Mathf.Sqrt(distanceSqr);
                float depth = reach - distance;
                Vector2 direction = distance > 0.0001f ? offset / distance : Vector2.up;
                float impulse = depth * mergePush;
                float maxImpulse = otherBody.mass * speedLimit;
                if (impulse > maxImpulse) impulse = maxImpulse;
                otherBody.AddForce(direction * impulse, ForceMode2D.Impulse);
            }
        }

        public void Remove(DropItemActor actor)
        {
            if (actor == null || !active.Remove(actor)) return;
            actor.gameObject.SetActive(false);
            pendingReturns.Add(actor);
        }

        public void Clear()
        {
            FlushPoolReturns();
            for (int i = active.Count - 1; i >= 0; i--)
                if (active[i] != null) ReturnToPool(active[i]);
            active.Clear();
            nextId = 1;
            ResetQueue();
        }

        public bool Restore(GameSaveData data, int physicsStep)
        {
            Clear();
            Current = rules.GetByStage(data.CurrentStage);
            Next = rules.GetByStage(data.NextStage);
            if (Current == null || Next == null) return false;

            for (int i = 0; i < data.DropItems.Length; i++)
            {
                DropItemSaveData saved = data.DropItems[i];
                DropItemDefinition definition = rules.GetByStage(saved.Stage);
                if (definition == null) continue;

                DropItemActor actor = Spawn(definition, saved.Position, physicsStep, true);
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
            actor.Initialize(nextId++, definition, mergeResolver, physicsStep, merged);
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

        private Vector2 ClampInsideBoard(Vector2 position, float radius)
        {
            return new Vector2(Mathf.Clamp(position.x, boardLayout.Left + radius, boardLayout.Right - radius), Mathf.Max(boardLayout.Bottom + radius, position.y));
        }
    }
}
