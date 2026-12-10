// System
using System;

namespace GUPS.AntiCheat.Monitor.Android
{
    /// <summary>
    /// Maps Android installer package names to <see cref="EAndroidAppStore"/> values.
    /// </summary>
    public static class AndroidAppStoreHelper
    {
        /// <summary>
        /// Maps an installer package name to a store.
        /// </summary>
        /// <param name="_Package">The installer package name reported by the OS.</param>
        /// <returns>The matching <see cref="EAndroidAppStore"/>, or <see cref="EAndroidAppStore.Unknown"/> if unrecognized.</returns>
        public static EAndroidAppStore GetStore(String _Package)
        {
            switch (_Package)
            {
                case "com.android.packageinstaller":
                case "com.google.android.packageinstaller":
                    return EAndroidAppStore.AndroidPackageInstaller;

                case "com.amazon.venezia":
                    return EAndroidAppStore.AmazonAppstore;

                case "cm.aptoide.pt":
                    return EAndroidAppStore.Aptoide;

                case "com.farsitel.bazaar":
                    return EAndroidAppStore.CafeBazaar;

                case "org.fdroid.fdroid":
                    return EAndroidAppStore.FDroid;

                case "com.android.vending":
                    return EAndroidAppStore.GooglePlayStore;

                case "com.huawei.appmarket":
                    return EAndroidAppStore.HuaweiAppGallery;

                case "ir.mservices.market":
                    return EAndroidAppStore.Myket;

                case "com.oppo.market":
                    return EAndroidAppStore.OppoAppMarket;

                case "com.sec.android.app.samsungapps":
                    return EAndroidAppStore.SamsungGalaxyStore;

                case "com.taptap":
                    return EAndroidAppStore.TapTap;

                case "com.bbk.appstore":
                    return EAndroidAppStore.VivoAppStore;

                case "com.xiaomi.market":
                    return EAndroidAppStore.XiaomiMiGetApps;

                case "com.xda.labs.play":
                    return EAndroidAppStore.XDALabs;
            }

            if (_Package.StartsWith("com.oculus."))
            {
                return EAndroidAppStore.MetaHorizonStore;
            }

            return EAndroidAppStore.Unknown;
        }
    }
}
