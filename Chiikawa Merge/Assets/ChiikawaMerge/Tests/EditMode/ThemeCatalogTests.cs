using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UsagiGame.Tests
{
    public sealed class ThemeCatalogTests
    {
        [Test]
        public void LobbyCanBrowseThemePreviews()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/ChiikawaMerge/Scenes/TitleScene.unity");
            try
            {
                ThemePicker picker = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<ThemePicker>(true)).Single();
                var panel = (GameObject)new SerializedObject(picker).FindProperty("panel").objectReferenceValue;
                picker.Open();
                Assert.That(panel.activeSelf, Is.True);
                picker.Next();
                picker.Previous();
                picker.Close();
                Assert.That(panel.activeSelf, Is.False);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void ChangingBoxSkinPreservesBoardBounds()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/ChiikawaMerge/Scenes/GameScene.unity");
            try
            {
                CameraBackground board = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<CameraBackground>(true)).Single();
                var catalog = AssetDatabase.LoadAssetAtPath<ThemeCatalog>("Assets/ChiikawaMerge/Data/ThemeCatalog.asset");
                board.Refresh();
                Bounds original = board.VisibleBounds;
                Assert.That(original.size.x, Is.GreaterThan(0));
                for (int i = 0; i < catalog.Count; i++)
                {
                    board.ApplyBox(catalog[i]);
                    Assert.That(board.GetComponent<SpriteRenderer>().sprite, Is.EqualTo(catalog[i].Box));
                    Assert.That(Vector3.Distance(board.VisibleBounds.min, original.min), Is.LessThan(.001f));
                    Assert.That(Vector3.Distance(board.VisibleBounds.max, original.max), Is.LessThan(.001f));
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void DefaultIsAvailableAndLockedThemeRequiresItsScoreBeforeSelection()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ThemeCatalog>("Assets/ChiikawaMerge/Data/ThemeCatalog.asset");
            const string scoreKey = "usagi.highScore";
            const string selectedKey = "usagi.boardTheme";
            bool hadScore = PlayerPrefs.HasKey(scoreKey);
            bool hadSelection = PlayerPrefs.HasKey(selectedKey);
            int score = PlayerPrefs.GetInt(scoreKey);
            string selection = PlayerPrefs.GetString(selectedKey);
            try
            {
                int threshold = catalog[1].RequiredHighScore;
                Assert.That(threshold, Is.GreaterThan(0));
                PlayerPrefs.SetInt(scoreKey, threshold - 1);
                PlayerPrefs.SetString(selectedKey, "removed-theme");
                Assert.That(catalog.SelectedIndex, Is.Zero);
                Assert.That(catalog.Select(0), Is.True);
                Assert.That(catalog.Select(1), Is.False);
                Assert.That(catalog.SelectedIndex, Is.Zero);

                PlayerPrefs.SetInt(scoreKey, threshold);
                Assert.That(catalog.Select(1), Is.True);
                Assert.That(PlayerPrefs.GetString(selectedKey), Is.EqualTo(catalog[1].Id));
                Assert.That(catalog.SelectedIndex, Is.EqualTo(1));
            }
            finally
            {
                if (hadScore) PlayerPrefs.SetInt(scoreKey, score);
                else PlayerPrefs.DeleteKey(scoreKey);
                if (hadSelection) PlayerPrefs.SetString(selectedKey, selection);
                else PlayerPrefs.DeleteKey(selectedKey);
                PlayerPrefs.Save();
            }
        }
    }
}
