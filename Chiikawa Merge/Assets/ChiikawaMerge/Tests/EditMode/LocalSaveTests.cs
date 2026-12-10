using NUnit.Framework;
using UnityEngine;

namespace UsagiGame.Tests
{
    public sealed class LocalSaveTests : IsolatedPrefsTests
    {
        [Test]
        public void TestPreferences_LeavePersistentValueUntouched()
        {
            string key = "test.prefs.isolation." + System.Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(key, "persistent");
            try
            {
                Assert.That(BrowserPrefs.HasKey(key), Is.False);
                BrowserPrefs.SetString(key, "temporary");
                BrowserPrefs.Save();
                Assert.That(PlayerPrefs.GetString(key), Is.EqualTo("persistent"));
                BrowserPrefs.Delete(key);
                Assert.That(BrowserPrefs.HasKey(key), Is.False);
                Assert.That(PlayerPrefs.GetString(key), Is.EqualTo("persistent"));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void HighScore_OnlyIncreases()
        {
            Assert.That(LocalSave.TrySetHighScore(10), Is.True);
            Assert.That(LocalSave.TrySetHighScore(5), Is.False);
            Assert.That(LocalSave.HighScore, Is.EqualTo(10));
        }

        [Test]
        public void ChangedSavedScore_IsRejectedBeforeResume()
        {
            LocalSave.SaveCurrentGame(new GameSaveData { Score = 42, CurrentStage = 1, NextStage = 2 });
            const string key = "usagi.currentGame.signed.v1";
            string original = BrowserPrefs.GetString(key);
            string changed = original.Replace("\"Score\":42", "\"Score\":43");
            Assert.That(changed, Is.Not.EqualTo(original));
            BrowserPrefs.SetString(key, changed);

            Assert.That(LocalSave.TryLoadCurrentGame(out _), Is.False);
            Assert.That(LocalSave.HasCurrentGame, Is.False);
        }

        [Test]
        public void RankingQueue_RejectsScoreChangedBeforeSubmission()
        {
            RankingClient.RememberScore(42);
            string key = "usagi.ranking." + RankingSettings.Url + ".scoreQueue";
            string original = BrowserPrefs.GetString(key + ".signed.v1");
            string changed = original.Replace("\"score\":42", "\"score\":43");
            Assert.That(changed, Is.Not.EqualTo(original));
            BrowserPrefs.SetString(key + ".signed.v1", changed);

            Assert.That(RankingClient.FlushScore().IsCompletedSuccessfully, Is.True);
            Assert.That(ScorePrefs.Read(key), Is.Null);
        }

        [Test]
        public void Settings_DefaultToEnabledAndPersistChanges()
        {
            Assert.That(LocalSave.BgmEnabled, Is.True);
            LocalSave.BgmEnabled = false;
            Assert.That(LocalSave.BgmEnabled, Is.False);
        }

        [Test]
        public void SelectedBgm_DefaultsToPajamaTrackAndPersists()
        {
            Assert.That(LocalSave.SelectedBgmId, Is.EqualTo(SoundCatalog.DefaultBgmId));
            LocalSave.SelectedBgmId = "other-track";
            Assert.That(LocalSave.SelectedBgmId, Is.EqualTo("other-track"));
        }

        [Test]
        public void CurrentGame_LoadsItemsFromPreviousFormat()
        {
            BrowserPrefs.SetString("usagi.currentGame",
                "{\"CurrentStage\":2,\"NextStage\":3,\"Fruits\":[{\"Stage\":4}]}");

            Assert.That(LocalSave.TryLoadCurrentGame(out GameSaveData data), Is.True);
            Assert.That(data.DropItems, Has.Length.EqualTo(1));
            Assert.That(data.DropItems[0].Stage, Is.EqualTo(4));
            Assert.That(data.ResolvedDropItemScale, Is.EqualTo(1f));
        }

        [Test]
        public void CurrentGame_KeepsDropItemScale()
        {
            LocalSave.SaveCurrentGame(new GameSaveData { CurrentStage = 1, NextStage = 2, DropItemScale = 1.25f });

            Assert.That(LocalSave.TryLoadCurrentGame(out GameSaveData data), Is.True);
            Assert.That(data.ResolvedDropItemScale, Is.EqualTo(1.25f));
        }

        [Test]
        public void CurrentGame_RoundTripsAndDeletes()
        {
            var expected = new GameSaveData
            {
                Score = 42,
                CurrentStage = 2,
                NextStage = 3,
                DropItems = new[]
                {
                    new DropItemSaveData { Stage = 4, Position = new Vector2(1.5f, 2.5f), Velocity = new Vector2(.5f, -.5f) }
                }
            };

            LocalSave.SaveCurrentGame(expected);

            Assert.That(LocalSave.TryLoadCurrentGame(out GameSaveData actual), Is.True);
            Assert.That(actual.Score, Is.EqualTo(42));
            Assert.That(actual.DropItems[0].Stage, Is.EqualTo(4));
            Assert.That(actual.DropItems[0].Position, Is.EqualTo(new Vector2(1.5f, 2.5f)));

            LocalSave.DeleteCurrentGame();
            Assert.That(LocalSave.HasCurrentGame, Is.False);
        }
    }
}
