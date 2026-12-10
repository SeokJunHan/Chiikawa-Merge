using UnityEditor;
using UnityEngine;

namespace UsagiGame.Editor
{
    public sealed class ScoreCheatWindow : EditorWindow
    {
        private int targetScore;

        [MenuItem("Tools/Chiikawa Merge/Score Cheat")]
        private static void Open() => GetWindow<ScoreCheatWindow>("Score Cheat");

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            var session = EditorApplication.isPlaying ? FindFirstObjectByType<GameSession>() : null;
            if (!session || !session.isActiveAndEnabled || session.State != GameState.Playing)
            {
                EditorGUILayout.HelpBox("Play Mode에서 게임을 진행하는 동안 점수를 변경할 수 있습니다.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("현재 점수", session.Score.ToString());
            targetScore = Mathf.Max(0, EditorGUILayout.IntField("설정할 점수", targetScore));
            if (GUILayout.Button("점수 적용"))
                session.SetScoreForEditor(targetScore);
        }
    }
}
