using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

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
                // Preview scenes have no Game view to size their screen-space canvas.
                var canvas = picker.GetComponentInParent<Canvas>(true);
                canvas.renderMode = RenderMode.WorldSpace;
                ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080, 1920);
                var pickerData = new SerializedObject(picker);
                var catalog = Object.Instantiate((ThemeCatalog)pickerData.FindProperty("catalog").objectReferenceValue);
                try
                {
                    var data = new SerializedObject(catalog);
                    var themes = data.FindProperty("themes");
                    themes.arraySize = 8;
                    for (int i = 2; i < themes.arraySize; i++)
                        themes.GetArrayElementAtIndex(i).objectReferenceValue = catalog[0];
                    data.ApplyModifiedPropertiesWithoutUndo();
                    pickerData.FindProperty("catalog").objectReferenceValue = catalog;
                    pickerData.ApplyModifiedPropertiesWithoutUndo();

                    picker.Open();
                    var scroll = picker.GetComponentInChildren<ScrollRect>();
                    var grid = scroll.content.GetComponent<GridLayoutGroup>();
                    Assert.That(grid.cellSize.x / grid.cellSize.y, Is.EqualTo(16f / 9f).Within(.001f));
                    foreach (string layer in new[] { "Room", "Box" })
                        Assert.That(scroll.content.GetChild(0).Find(layer).GetComponent<Image>().preserveAspect, Is.True);
                    Assert.That(grid.constraintCount, Is.EqualTo(2));
                    Assert.That(scroll.content.childCount, Is.EqualTo(8));
                    Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
                    float visibleRows = (scroll.viewport.rect.height - grid.padding.top - 2 * grid.spacing.y) / grid.cellSize.y;
                    Assert.That(visibleRows, Is.EqualTo(2.5f).Within(.001f));

                    float originalWidth = grid.cellSize.x;
                    pickerData.FindProperty("itemScale").floatValue = 1.5f;
                    pickerData.ApplyModifiedPropertiesWithoutUndo();
                    picker.Open();
                    Assert.That(grid.constraint, Is.EqualTo(GridLayoutGroup.Constraint.FixedColumnCount));
                    Assert.That(grid.constraintCount, Is.EqualTo(2));
                    Assert.That(grid.cellSize.x, Is.GreaterThanOrEqualTo(originalWidth - .01f));
                    Assert.That(2 * grid.cellSize.x + grid.spacing.x + grid.padding.horizontal,
                        Is.LessThanOrEqualTo(scroll.viewport.rect.width + .01f));
                    var first = (RectTransform)scroll.content.GetChild(0);
                    var second = (RectTransform)scroll.content.GetChild(1);
                    Assert.That(second.anchoredPosition.y, Is.EqualTo(first.anchoredPosition.y).Within(.01f));
                    Assert.That(second.anchoredPosition.x, Is.GreaterThan(first.anchoredPosition.x));

                    var card = scroll.content.GetChild(1);
                    card.GetComponent<Button>().onClick.Invoke();
                    Assert.That(card.Find("SelectionGlow").gameObject.activeSelf, Is.True);
                    Assert.That(card.Find("LockedTint").gameObject.activeSelf, Is.EqualTo(!catalog.IsUnlocked(1)));
                    picker.Close();
                    Assert.That(picker.gameObject.activeSelf, Is.False);
                    picker.Open();
                    Assert.That(scroll.content.childCount, Is.EqualTo(8));
                }
                finally
                {
                    Object.DestroyImmediate(catalog);
                }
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
