using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace UsagiGame
{
    public sealed class EvolutionRing : MonoBehaviour
    {
        [SerializeField] private GameRuleConfig rules;

        [SerializeField] private RectTransform iconRoot;
        [SerializeField, Range(0f, .5f), Tooltip("아이콘 영역 크기에 대한 배치 반경 비율입니다. 0.5이면 아이콘 중심이 영역 가장자리에 놓입니다.")]
        private float iconRadius = .375f;

        [SerializeField, Tooltip("첫 단계와 마지막 단계 아이콘의 배율입니다. X는 첫 단계, Y는 마지막 단계이고, 사이 단계는 같은 간격으로 보간됩니다.")]
        private Vector2 iconScaleRange = Vector2.one;
        public Transform IconRoot => iconRoot != null ? iconRoot : transform;

        public int StageIconCount
        {
            get
            {
                if (rules == null || rules.DropItems == null) return 0;

                int count = 0;
                DropItemDefinition[] items = rules.DropItems;
                for (int i = 0; i < items.Length; i++)
                    if (items[i] != null) count++;
                return count;
            }
        }

        private void OnEnable() => RefreshLayout();

        public void RefreshLayout()
        {
            var stages = rules != null && rules.DropItems != null
                ? rules.DropItems.Where(item => item != null).OrderBy(item => item.Stage).ToArray()
                : Array.Empty<DropItemDefinition>();

            for (int i = 0; i < stages.Length; i++)
            {
                Image icon;
                if (i < IconRoot.childCount)
                    icon = IconRoot.GetChild(i).GetComponent<Image>();
                else
                {
                    icon = new GameObject("Evolution", typeof(Image)).GetComponent<Image>();
                    icon.transform.SetParent(IconRoot, false);
                }

                icon.name = $"Evolution{stages[i].Stage}";
                icon.sprite = stages[i].Sprite;
                icon.enabled = icon.sprite != null;
                icon.gameObject.SetActive(true);
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                float progress = stages.Length > 1 ? (float)i / (stages.Length - 1) : 0f;
                float angle = Mathf.Lerp(30f, 330f, progress) * Mathf.Deg2Rad;
                Vector2 center = Vector2.one * .5f + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * iconRadius;
                float halfSize = Mathf.Min(.094f, .35f * Mathf.Sin(Mathf.Min(90f, 150f / Mathf.Max(1, stages.Length - 1)) * Mathf.Deg2Rad));
                float scale = Mathf.Lerp(iconScaleRange.x, iconScaleRange.y, progress);
                RectTransform rect = icon.rectTransform;
                rect.anchorMin = center - Vector2.one * halfSize;
                rect.anchorMax = center + Vector2.one * halfSize;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                rect.localScale = new Vector3(scale, scale, 1f);
            }

            for (int i = stages.Length; i < IconRoot.childCount; i++)
                IconRoot.GetChild(i).gameObject.SetActive(false);
        }
    }
}
