using UnityEngine;

namespace UsagiGame
{
    public static class GameOverFraming
    {
        public static Vector2 FocusPoint(Vector2 center, Vector2 boundsMin, Vector2 boundsMax, float dangerY, bool escaped)
        {
            if (escaped || boundsMax.y <= dangerY) return center;
            float lower = boundsMin.y > dangerY ? boundsMin.y : dangerY;
            return new Vector2(center.x, (lower + boundsMax.y) * 0.5f);
        }

        public static float SubjectRadius(Vector2 extents, float actorRadius)
        {
            float radius = extents.x > extents.y ? extents.x : extents.y;
            if (actorRadius > radius) radius = actorRadius;
            return radius < 0.05f ? 0.05f : radius;
        }

        public static float HalfHeight(float subjectRadius, float homeHalfHeight, float screenFill, float minimumHalfHeight)
        {
            float fill = screenFill < 0.05f ? 0.05f : (screenFill > 0.95f ? 0.95f : screenFill);
            float radius = subjectRadius < 0.05f ? 0.05f : subjectRadius;
            float desired = radius / fill;
            float min = minimumHalfHeight < 0.05f ? 0.05f : minimumHalfHeight;
            if (desired < min) desired = min;
            if (desired > homeHalfHeight) desired = homeHalfHeight;
            return desired < 0.05f ? 0.05f : desired;
        }
    }
}
