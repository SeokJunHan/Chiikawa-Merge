using UnityEngine;
using UnityEngine.EventSystems;

namespace UsagiGame
{
    public sealed class GameHudLayout : UIBehaviour
    {
        [SerializeField] private RectTransform score;
        [SerializeField] private RectTransform best;
        [SerializeField] private RectTransform next;
        [SerializeField] private RectTransform pause;
        [SerializeField] private RectTransform evolution;

        protected override void OnEnable()
        {
            base.OnEnable();
            Arrange();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (isActiveAndEnabled) Arrange();
        }

        public void Arrange()
        {
            if (!score || !best || !next || !pause || !evolution) return;
            Vector2 area = ((RectTransform)transform).rect.size;
            if (area.x <= 0f || area.y <= 0f) return;
            // if (area.x >= area.y * 1.2f)
            {
                float unit = Mathf.Min(area.x * .205f, area.y * .34f);
                Place(score, .15f, .72f, unit);
                Place(best, .15f, .28f, unit * 1.06f);
                Place(next, .85f, .72f, unit * .82f);
                Place(evolution, .85f, .28f, unit * 1.04f);
                Place(pause, .96f, .94f, unit * .28f);
            }
            // else
            // {
            //     float unit = Mathf.Min(area.x * .24f, area.y * .13f);
            //     Place(score, .16f, .92f, unit);
            //     Place(best, .46f, .92f, unit * 1.18f);
            //     Place(next, .73f, .92f, unit);
            //     Place(pause, .94f, .92f, unit * .50f);
            //     Place(evolution, .84f, .084f, Mathf.Min(area.x * .27f, area.y * .145f));
            // }
        }

        // Scale the entire group, preserving the dial and icon settings inside it.
        private static void Place(RectTransform group, float x, float y, float width)
        {
            Vector2 point = new(x, y);
            group.anchorMin = group.anchorMax = point;
            group.pivot = Vector2.one * .5f;
            group.anchoredPosition = Vector2.zero;
            group.localScale = Vector3.one * (width / group.sizeDelta.x);
        }
    }
}
