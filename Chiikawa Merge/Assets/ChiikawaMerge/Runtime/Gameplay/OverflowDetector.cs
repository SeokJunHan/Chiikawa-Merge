using System;
using System.Collections.Generic;
using UnityEngine;

namespace UsagiGame
{
    public sealed class OverflowDetector : MonoBehaviour
    {
        [SerializeField, Tooltip("게임 규칙 데이터입니다.")] private GameRuleConfig rules;
        [SerializeField, Tooltip("드롭 아이템 생성기입니다.")] private DropItemSpawner spawner;
        [SerializeField, Tooltip("화면 비율에 맞춘 보드 경계입니다.")] private BoardLayout boardLayout;

        private readonly Dictionary<int, float> timers = new(64);
        private bool running;
        public event Action Overflowed;

        public void SetRunning(bool value)
        {
            if (rules == null && spawner != null) rules = spawner.Rules;
            if (boardLayout == null) boardLayout = GetComponent<BoardLayout>();
            running = value && rules != null && spawner != null && boardLayout != null;
        }
        public void ResetDetector()
        {
            timers.Clear();
        }

        private void FixedUpdate()
        {
            if (!running) return;
            IReadOnlyList<DropItemActor> dropItems = spawner.Active;
            for (int i = 0; i < dropItems.Count; i++)
            {
                DropItemActor dropItem = dropItems[i];
                if (dropItem == null || dropItem.IsConsumed) continue;

                bool escaped = dropItem.transform.position.x < boardLayout.Left - dropItem.Radius ||
                               dropItem.transform.position.x > boardLayout.Right + dropItem.Radius ||
                               dropItem.transform.position.y < boardLayout.Bottom - dropItem.Radius * 2f;
                if (escaped) { Overflowed?.Invoke(); return; }

                if (!dropItem.HasTouchedDropItem) continue;
                if (dropItem.Collider.bounds.max.y < boardLayout.DangerY)
                {
                    timers.Remove(dropItem.Id);
                    continue;
                }

                timers.TryGetValue(dropItem.Id, out float elapsed);
                elapsed = GameRuleLogic.UpdateOverflowTime(true, elapsed, Time.fixedDeltaTime);
                timers[dropItem.Id] = elapsed;
                if (elapsed >= rules.OverflowGrace) { Overflowed?.Invoke(); return; }
            }
        }
    }
}
