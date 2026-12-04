using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace UsagiGame.Tests
{
    public sealed class SoundCatalogTests
    {
        [Test]
        public void Catalog_DefaultsToPajamaAndBothSfxClips()
        {
            PlayerPrefsDeleteTrack();
            var catalog = AssetDatabase.LoadAssetAtPath<SoundCatalog>("Assets/ChiikawaMerge/Data/SoundCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.SelectedClip, Is.Not.Null);
            Assert.That(catalog.SelectedClip.name, Is.EqualTo(SoundCatalog.DefaultBgmId));
            Assert.That(catalog.DropClip.name, Is.EqualTo("drop_pop"));
            Assert.That(catalog.MergeClip.name, Is.EqualTo("merge_pop"));
            Assert.That(catalog.ButtonClip.name, Is.EqualTo("button_pop"));
            Assert.That(catalog.Select(0), Is.True);
            Assert.That(LocalSave.SelectedBgmId, Is.EqualTo(SoundCatalog.DefaultBgmId));
            PlayerPrefsDeleteTrack();
        }

        [Test]
        public void BothScenes_ContainOneSoundManager()
        {
            AssertSceneHasOneManager("Assets/ChiikawaMerge/Scenes/TitleScene.unity");
            AssertSceneHasOneManager("Assets/ChiikawaMerge/Scenes/GameScene.unity");
        }

        private static void AssertSceneHasOneManager(string path)
        {
            Scene scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                int count = scene.GetRootGameObjects().Count(root => root.GetComponent<SoundManager>() != null);
                Assert.That(count, Is.EqualTo(1), path);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void PlayerPrefsDeleteTrack()
        {
            UnityEngine.PlayerPrefs.DeleteKey("usagi.bgmTrack");
        }
    }
}
