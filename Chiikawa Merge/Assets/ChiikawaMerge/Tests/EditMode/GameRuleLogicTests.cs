using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UsagiGame.Tests
{
    public sealed class GameRuleLogicTests
    {
        [TestCase(1, 6)]
        [TestCase(6, 1)]
        public void SpawnMerged_SeparatesOnlySmallerItem(int existingStage, int mergedStage)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/ChiikawaMerge/Scenes/GameScene.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var spawner = roots.SelectMany(root => root.GetComponentsInChildren<DropItemSpawner>()).Single();
                var board = spawner.GetComponent<BoardLayout>();
                foreach (var background in roots.SelectMany(root => root.GetComponentsInChildren<CameraBackground>()))
                    background.Refresh();
                board.Refresh(true);
                Assert.That(spawner.Initialize(spawner.GetComponent<MergeResolver>()), Is.True);

                Vector2 center = new((board.Left + board.Right) / 2f, board.Bottom + 3f);
                var existing = spawner.SpawnMerged(spawner.Rules.GetByStage(existingStage), center, Vector2.zero, 1);
                var merged = spawner.SpawnMerged(spawner.Rules.GetByStage(mergedStage), center, Vector2.zero, 2);
                var larger = existingStage > mergedStage ? existing : merged;
                var distance = existing.Collider.Distance(merged.Collider);
                Assert.That(distance.isValid, Is.True);
                Assert.That(distance.distance, Is.GreaterThanOrEqualTo(-0.0001f));
                Assert.That(Vector2.Distance(larger.Body.position, center), Is.LessThan(0.0001f));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void PairKey_IsOrderIndependent()
        {
            Assert.That(GameRuleLogic.PairKey(3, 8), Is.EqualTo(GameRuleLogic.PairKey(8, 3)));
        }

        [Test]
        public void Merge_RequiresSameStageAndOlderPhysicsStep()
        {
            Assert.That(GameRuleLogic.CanMerge(2, 2, 3, 3, 4), Is.True);
            Assert.That(GameRuleLogic.CanMerge(2, 3, 3, 3, 4), Is.False);
            Assert.That(GameRuleLogic.CanMerge(2, 2, 4, 3, 4), Is.False);
        }

        [Test]
        public void OverflowTime_ResetsBelowDangerLine()
        {
            float elapsed = GameRuleLogic.UpdateOverflowTime(true, .6f, .02f);
            Assert.That(elapsed, Is.EqualTo(.62f).Within(.0001f));
            Assert.That(GameRuleLogic.UpdateOverflowTime(false, elapsed, .02f), Is.Zero);
        }
    }
}
