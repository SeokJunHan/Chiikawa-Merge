// Test
using NUnit.Framework;

// GUPS - AntiCheat - Monitor
using GUPS.AntiCheat.Monitor.Android;

namespace GUPS.AntiCheat.Tests
{
    /// <summary>
    /// Edit-mode tests for <see cref="AndroidAppStoreHelper"/>.
    /// </summary>
    public class AndroidAppStoreHelper_Tests
    {
        /// <summary>
        /// Every known installer package maps to its store. An Oculus package uses the prefix. Anything else is unknown.
        /// </summary>
        [Test]
        public void GetStore_Maps_Installer_Packages_Test()
        {
            // Assert - Every package in the switch.
            Assert.AreEqual(EAndroidAppStore.AndroidPackageInstaller, AndroidAppStoreHelper.GetStore("com.android.packageinstaller"));
            Assert.AreEqual(EAndroidAppStore.AndroidPackageInstaller, AndroidAppStoreHelper.GetStore("com.google.android.packageinstaller"));
            Assert.AreEqual(EAndroidAppStore.AmazonAppstore, AndroidAppStoreHelper.GetStore("com.amazon.venezia"));
            Assert.AreEqual(EAndroidAppStore.Aptoide, AndroidAppStoreHelper.GetStore("cm.aptoide.pt"));
            Assert.AreEqual(EAndroidAppStore.CafeBazaar, AndroidAppStoreHelper.GetStore("com.farsitel.bazaar"));
            Assert.AreEqual(EAndroidAppStore.FDroid, AndroidAppStoreHelper.GetStore("org.fdroid.fdroid"));
            Assert.AreEqual(EAndroidAppStore.GooglePlayStore, AndroidAppStoreHelper.GetStore("com.android.vending"));
            Assert.AreEqual(EAndroidAppStore.HuaweiAppGallery, AndroidAppStoreHelper.GetStore("com.huawei.appmarket"));
            Assert.AreEqual(EAndroidAppStore.Myket, AndroidAppStoreHelper.GetStore("ir.mservices.market"));
            Assert.AreEqual(EAndroidAppStore.OppoAppMarket, AndroidAppStoreHelper.GetStore("com.oppo.market"));
            Assert.AreEqual(EAndroidAppStore.SamsungGalaxyStore, AndroidAppStoreHelper.GetStore("com.sec.android.app.samsungapps"));
            Assert.AreEqual(EAndroidAppStore.TapTap, AndroidAppStoreHelper.GetStore("com.taptap"));
            Assert.AreEqual(EAndroidAppStore.VivoAppStore, AndroidAppStoreHelper.GetStore("com.bbk.appstore"));
            Assert.AreEqual(EAndroidAppStore.XiaomiMiGetApps, AndroidAppStoreHelper.GetStore("com.xiaomi.market"));
            Assert.AreEqual(EAndroidAppStore.XDALabs, AndroidAppStoreHelper.GetStore("com.xda.labs.play"));

            // Assert - Any package under the Oculus prefix.
            Assert.AreEqual(EAndroidAppStore.MetaHorizonStore, AndroidAppStoreHelper.GetStore("com.oculus.vrshell"));

            // Assert - Empty and unrecognized names stay unknown.
            Assert.AreEqual(EAndroidAppStore.Unknown, AndroidAppStoreHelper.GetStore(""));
            Assert.AreEqual(EAndroidAppStore.Unknown, AndroidAppStoreHelper.GetStore("com.example.store"));
        }
    }
}
