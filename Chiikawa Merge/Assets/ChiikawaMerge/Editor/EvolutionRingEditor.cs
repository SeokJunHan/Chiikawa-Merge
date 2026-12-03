using UnityEditor;
using UnityEngine;

namespace UsagiGame.Editor
{
    [CustomEditor(typeof(EvolutionRing))]
    public sealed class EvolutionRingEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            bool settingsChanged = DrawDefaultInspector();
            bool refreshRequested = GUILayout.Button("SO 단계순으로 원형 배치");
            if (!settingsChanged && !refreshRequested) return;

            var ring = (EvolutionRing)target;
            Transform iconRoot = ring.IconRoot;

            if (Application.isPlaying)
            {
                ring.RefreshLayout();
                if (refreshRequested)
                    TrimIcons(iconRoot, ring.StageIconCount, playing: true);
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Arrange evolution ring");

            if (refreshRequested)
                TrimIcons(iconRoot, ring.StageIconCount, playing: false);

            Undo.RegisterFullObjectHierarchyUndo(ring.gameObject, "Arrange evolution ring");
            int previousCount = iconRoot.childCount;
            ring.RefreshLayout();

            for (int i = previousCount; i < iconRoot.childCount; i++)
                Undo.RegisterCreatedObjectUndo(iconRoot.GetChild(i).gameObject, "Create evolution icon");

            Undo.CollapseUndoOperations(undoGroup);
        }

        private static void TrimIcons(Transform iconRoot, int stageCount, bool playing)
        {
            for (int i = iconRoot.childCount - 1; i >= stageCount; i--)
            {
                GameObject extra = iconRoot.GetChild(i).gameObject;
                if (playing)
                    Object.Destroy(extra);
                else
                    Undo.DestroyObjectImmediate(extra);
            }
        }
    }
}
