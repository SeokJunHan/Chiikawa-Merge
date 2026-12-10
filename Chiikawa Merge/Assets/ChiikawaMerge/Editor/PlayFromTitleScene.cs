using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UsagiGame.Editor
{
    [InitializeOnLoad]
    public static class PlayFromTitleScene
    {
        private const string ScenePath = "Assets/ChiikawaMerge/Scenes/TitleScene.unity";
        private const string PrefKey = "UsagiGame.PlayFromTitleScene";
        private const string MenuPath = "Tools/Chiikawa Merge/Play From Title Scene";

        static PlayFromTitleScene() => Apply();

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(PrefKey, !Enabled);
            Apply();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        private static bool Enabled => EditorPrefs.GetBool(PrefKey, true);

        private static void Apply()
        {
            if (!Enabled)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            SceneAsset scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (!scene)
            {
                Debug.LogWarning($"Play 시작 씬을 찾지 못했습니다: {ScenePath}");
                return;
            }

            EditorSceneManager.playModeStartScene = scene;
        }
    }
}
