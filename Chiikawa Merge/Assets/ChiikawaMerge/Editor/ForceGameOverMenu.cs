using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UsagiGame.Editor
{
    public static class ForceGameOverMenu
    {
        private const string MenuPath = "Tools/Chiikawa Merge/Force Game Over";

        [MenuItem(MenuPath)]
        private static void ForceGameOver()
        {
            if (!TryGetPlayingSession(out GameSession session)) return;
            session.ForceGameOverForEditor();
        }

        [MenuItem(MenuPath, true)]
        private static bool ForceGameOverValidate() => TryGetPlayingSession(out _);

        private static bool TryGetPlayingSession(out GameSession session)
        {
            session = null;
            if (!EditorApplication.isPlaying) return false;
            if (SceneManager.GetActiveScene().name != "GameScene") return false;

            session = Object.FindFirstObjectByType<GameSession>();
            return session != null && session.CanForceGameOverForEditor;
        }
    }
}
