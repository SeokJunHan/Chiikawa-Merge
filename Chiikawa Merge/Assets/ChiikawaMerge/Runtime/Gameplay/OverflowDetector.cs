using System;
using System.Collections.Generic;
using UnityEngine;

namespace UsagiGame
{
    public sealed class OverflowDetector : MonoBehaviour
    {
        [SerializeField, Tooltip("게임 규칙 데이터입니다.")] private GameRuleConfig rules;
        [SerializeField, Tooltip("드롭 아이템 생성기입니다.")] private DropItemSpawner spawner;
        [SerializeField, Tooltip("위험선 표시입니다.")] private SpriteRenderer dangerLine;
        [SerializeField, Tooltip("평상시 위험선 색입니다.")] private Color normalColor = new(1f, 0.5f, 0.4f, 0.25f);
        [SerializeField, Tooltip("넘침 감지 중 위험선 색입니다.")] private Color warningColor = new(1f, 0.15f, 0.1f, 0.9f);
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
            dangerLine.color = normalColor;
        }

        private void FixedUpdate()
        {
            if (!running) return;
            bool warning = false;
            IReadOnlyList<DropItemActor> dropItems = spawner.Active;
            for (int i = 0; i < dropItems.Count; i++)
            {
                DropItemActor dropItem = dropItems[i];
                if (dropItem == null || dropItem.IsConsumed || !dropItem.HasSettled) continue;

                bool escaped = dropItem.transform.position.x < boardLayout.Left - dropItem.Definition.Radius ||
                               dropItem.transform.position.x > boardLayout.Right + dropItem.Definition.Radius ||
                               dropItem.transform.position.y < boardLayout.Bottom - dropItem.Definition.Radius * 2f;
                if (escaped) { Overflowed?.Invoke(); return; }

                if (dropItem.Collider.bounds.max.y <= boardLayout.DangerY)
                {
                    timers.Remove(dropItem.Id);
                    continue;
                }

                warning = true;
                timers.TryGetValue(dropItem.Id, out float elapsed);
                elapsed = GameRuleLogic.UpdateOverflowTime(true, elapsed, Time.fixedDeltaTime);
                timers[dropItem.Id] = elapsed;
                if (elapsed >= rules.OverflowGrace) { Overflowed?.Invoke(); return; }
            }
            dangerLine.color = warning ? warningColor : normalColor;
        }
    }
}
