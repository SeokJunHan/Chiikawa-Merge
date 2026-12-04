using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace UsagiGame
{
    [CreateAssetMenu(menuName = "Chiikawa Merge/Game Rule Config")]
    public sealed class GameRuleConfig : ScriptableObject
    {
        [field: FormerlySerializedAs("<Fruits>k__BackingField")]
        [field: SerializeField, Tooltip("단계 오름차순 드롭 아이템 정의입니다.")]
        public DropItemDefinition[] DropItems { get; private set; } = Array.Empty<DropItemDefinition>();

        [field: SerializeField, Range(.5f, 2f), Tooltip("드롭 아이템 전체 크기 배율입니다(1 = 정의된 반지름 그대로). 새로 시작하는 게임에만 적용되며, 이어하기는 저장 당시 배율을 유지합니다.")]
        public float DropItemScale { get; private set; } = 1f;

        [field: SerializeField, Min(1f), Tooltip("상자 안쪽 너비입니다.")]
        public float BoardWidth { get; private set; } = 8f;

        [field: SerializeField, Tooltip("배경 장식 위에 배치할 상자 바닥 Y입니다.")]
        public float BoardBottomY { get; private set; } = 0.75f;

        [field: SerializeField, Min(1f), Tooltip("바닥부터 위험선까지 높이입니다.")]
        public float DangerHeight { get; private set; } = 10f;

        [field: SerializeField, Min(0f), Tooltip("위험선 위 조준 높이입니다.")]
        public float AimOffset { get; private set; } = 2f;

        [field: SerializeField, Min(0f), Tooltip("드롭 사이 최소 간격입니다.")]
        public float DropInterval { get; private set; } = 0.45f;

        [field: SerializeField, Min(0.1f), Tooltip("착지한 아이템의 윗부분이 드롭 시작 높이에 연속으로 머물 수 있는 시간입니다.")]
        public float OverflowGrace { get; private set; } = 1f;

        [field: SerializeField, Min(0.1f), Tooltip("합체 직후 초기 속도 상한입니다.")]
        public float MergeVelocityLimit { get; private set; } = 8f;

        public float DangerLineY => BoardBottomY + DangerHeight;
        public float AimY => DangerLineY + AimOffset;
        public float HalfBoardWidth => BoardWidth * 0.5f;

        public DropItemDefinition GetByStage(int stage) =>
            stage > 0 && stage <= DropItems.Length ? DropItems[stage - 1] : null;

        public DropItemDefinition PickDrop(System.Random random)
        {
            int total = 0;
            for (int i = 0; i < DropItems.Length; i++)
                if (DropItems[i] != null) total += Mathf.Max(0, DropItems[i].DropWeight);

            if (total <= 0) return null;
            int roll = random.Next(total);
            for (int i = 0; i < DropItems.Length; i++)
            {
                DropItemDefinition dropItem = DropItems[i];
                if (dropItem == null) continue;
                roll -= Mathf.Max(0, dropItem.DropWeight);
                if (roll < 0) return dropItem;
            }
            return null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            float previousRadius = 0f;
            for (int i = 0; i < DropItems.Length; i++)
            {
                DropItemDefinition dropItem = DropItems[i];
                if (dropItem == null || dropItem.Stage != i + 1)
                    Debug.LogWarning($"{name}: {i + 1}단계 정의가 없거나 단계 번호가 잘못되었습니다.", this);
                else if (dropItem.Radius <= previousRadius)
                    Debug.LogWarning($"{name}: 드롭 아이템 반지름은 단계에 따라 증가해야 합니다.", this);
                if (dropItem != null) previousRadius = dropItem.Radius;
            }
        }
#endif
    }
}
