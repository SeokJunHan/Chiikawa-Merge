using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UsagiGame.Tests
{
    public sealed class GameOverFramingTests
    {
        [Test]
        public void FocusPoint_LooksAtOverflowSlice()
        {
            Vector2 center = new(1.5f, 9f);
            Vector2 point = GameOverFraming.FocusPoint(center, new Vector2(0.5f, 8f), new Vector2(2.5f, 10.2f), 10f, false);
            Assert.That(point.x, Is.EqualTo(1.5f).Within(0.0001f));
            Assert.That(point.y, Is.EqualTo(10.1f).Within(0.0001f));
        }

        [Test]
        public void FocusPoint_UsesCenterWhenItemLeftTheBoard()
        {
            Vector2 center = new(-4f, 1f);
            Vector2 point = GameOverFraming.FocusPoint(center, new Vector2(-5f, 0f), new Vector2(-3f, 2f), 8f, true);
            Assert.That(point, Is.EqualTo(center));
        }

        [Test]
        public void FocusPoint_UsesCenterBelowDangerLine()
        {
            Vector2 center = new(0f, 3f);
            Vector2 point = GameOverFraming.FocusPoint(center, new Vector2(-1f, 2f), new Vector2(1f, 4f), 6f, false);
            Assert.That(point, Is.EqualTo(center));
        }

        [Test]
        public void HalfHeight_FitsSubjectAndNeverZoomsOut()
        {
            Assert.That(GameOverFraming.HalfHeight(1f, 10f, 0.5f, 1.6f), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(GameOverFraming.HalfHeight(0.1f, 10f, 0.5f, 1.6f), Is.EqualTo(1.6f).Within(0.0001f));
            Assert.That(GameOverFraming.HalfHeight(5f, 6f, 0.5f, 1.6f), Is.EqualTo(6f).Within(0.0001f));
        }

        [Test]
        public void SubjectRadius_UsesLargestExtent()
        {
            Assert.That(GameOverFraming.SubjectRadius(new Vector2(0.4f, 1.2f), 0.5f), Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(GameOverFraming.SubjectRadius(new Vector2(0.2f, 0.2f), 0.8f), Is.EqualTo(0.8f).Within(0.0001f));
        }

        [Test]
        public void GameScene_WiresGameOverDirector()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/ChiikawaMerge/Scenes/GameScene.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var session = roots.SelectMany(root => root.GetComponentsInChildren<GameSession>(true)).Single();
                var director = roots.SelectMany(root => root.GetComponentsInChildren<GameOverDirector>(true)).Single();
                var sessionData = new SerializedObject(session);
                var directorData = new SerializedObject(director);
                Assert.That(sessionData.FindProperty("gameOverDirector").objectReferenceValue, Is.SameAs(director));
                Assert.That(directorData.FindProperty("gameCamera").objectReferenceValue, Is.Not.Null);
                Assert.That(directorData.FindProperty("framing").objectReferenceValue, Is.Not.Null);
                Assert.That(directorData.FindProperty("presentationSeconds").floatValue, Is.EqualTo(2f).Within(0.001f));
                Assert.That(directorData.FindProperty("slowTimeScale").floatValue, Is.LessThan(1f));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
