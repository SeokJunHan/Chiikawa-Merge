// System
using System;

namespace GUPS.AntiCheat.Monitor.Android
{
    /// <summary>
    /// Where the Android app was installed from.
    /// </summary>
    [Serializable]
    public enum EAndroidAppStore : byte
    {
        /// <summary>
        /// Unknown installer; the default value.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// Sideloaded APK.
        /// </summary>
        AndroidPackageInstaller = 1,

        /// <summary>
        /// Amazon Appstore.
        /// </summary>
        AmazonAppstore = 2,

        /// <summary>
        /// Aptoide.
        /// </summary>
        Aptoide = 3,

        /// <summary>
        /// Cafe Bazaar.
        /// </summary>
        CafeBazaar = 4,

        /// <summary>
        /// F-Droid.
        /// </summary>
        FDroid = 5,

        /// <summary>
        /// Google Play Store.
        /// </summary>
        GooglePlayStore = 6,

        /// <summary>
        /// Huawei AppGallery.
        /// </summary>
        HuaweiAppGallery = 7,

        /// <summary>
        /// Myket.
        /// </summary>
        Myket = 8,

        /// <summary>
        /// Oppo App Market.
        /// </summary>
        OppoAppMarket = 9,

        /// <summary>
        /// Samsung Galaxy Store.
        /// </summary>
        SamsungGalaxyStore = 10,

        /// <summary>
        /// TapTap.
        /// </summary>
        TapTap = 11,

        /// <summary>
        /// Vivo App Store.
        /// </summary>
        VivoAppStore = 12,

        /// <summary>
        /// Xiaomi GetApps.
        /// </summary>
        XiaomiMiGetApps = 13,

        /// <summary>
        /// XDA Labs.
        /// </summary>
        XDALabs = 14,

        /// <summary>
        /// Meta Horizon Store.
        /// </summary>
        MetaHorizonStore = 15,
    }
}
