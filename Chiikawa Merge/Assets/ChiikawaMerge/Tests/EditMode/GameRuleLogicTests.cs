using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UsagiGame.Tests
{
    public sealed class GameRuleLogicTests : IsolatedPrefsTests
    {
        [TestCase(1, 6, 0f)]
        [TestCase(1, 6, -0.05f)]
        [TestCase(6, 1, 0.05f)]
        public void SpawnMerged_SeparatesHorizontally(int existingStage, int mergedStage, float offset)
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
                // Put a third item on the far side of the big existing item, outside the merged item.
                var neighbor = spawner.SpawnMerged(spawner.Rules.GetByStage(2),
                    center + Vector2.up * 2f, Vector2.zero, 1);
                Vector2 neighborStart = neighbor.Body.position;
                if (existingStage == 6)
                {
                    neighborStart = center - Vector2.right * (existing.Radius * 0.85f);
                    neighbor.Body.position = neighborStart;
                }
                Vector2 spawn = center + Vector2.right * offset;
                var merged = spawner.SpawnMerged(spawner.Rules.GetByStage(mergedStage), spawn, Vector2.zero, 2);
                Assert.That(neighbor.Body.position, Is.EqualTo(neighborStart));
                var larger = existingStage > mergedStage ? existing : merged;
                var distance = existing.Collider.Distance(merged.Collider);
                Assert.That(distance.isValid, Is.True);
                Assert.That(distance.distance, Is.GreaterThanOrEqualTo(-0.0001f));
                Assert.That(larger.Body.linearVelocity, Is.EqualTo(Vector2.zero));
                var smaller = existingStage < mergedStage ? existing : merged;
                Assert.That(smaller.Body.linearVelocity, Is.EqualTo(Vector2.zero));
                Vector2 existingMove = existing.Body.position - center;
                Vector2 mergedMove = merged.Body.position - spawn;
                float direction = offset < 0f ? -1f : 1f;
                Assert.That(existingMove.x * direction, Is.LessThan(0f));
                Assert.That(mergedMove.x * direction, Is.GreaterThan(0f));
                Assert.That(existingMove.y, Is.EqualTo(0f).Within(0.0001f));
                Assert.That(mergedMove.y, Is.EqualTo(0f).Within(0.0001f));
                Assert.That((existingMove * existing.Radius + mergedMove * merged.Radius).magnitude, Is.LessThan(0.0001f));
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
