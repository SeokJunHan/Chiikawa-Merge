// System
using System;

namespace GUPS.AntiCheat.Monitor.IOS
{
    /// <summary>
    /// Where the iOS app was installed from.
    /// </summary>
    [Serializable]
    public enum EIOSAppStore : byte
    {
        /// <summary>
        /// Unknown installation source; the default value.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// The app runs inside the iOS Simulator (no store).
        /// </summary>
        Simulator = 1,

        /// <summary>
        /// Development build installed through Xcode.
        /// </summary>
        Xcode = 2,

        /// <summary>
        /// Ad hoc distribution to registered test devices.
        /// </summary>
        AdHoc = 3,

        /// <summary>
        /// Enterprise distribution.
        /// </summary>
        Enterprise = 4,

        /// <summary>
        /// TestFlight.
        /// </summary>
        TestFlight = 5,

        /// <summary>
        /// Apple App Store.
        /// </summary>
        AppStore = 6,

        /// <summary>
        /// Installed from the developer's website.
        /// </summary>
        Web = 7,

        /// <summary>
        /// Another Apple distribution channel.
        /// </summary>
        Other = 8,

        /// <summary>
        /// AltStore PAL.
        /// </summary>
        AltStorePAL = 10,

        /// <summary>
        /// Aptoide.
        /// </summary>
        Aptoide = 11,

        /// <summary>
        /// Epic Games Store.
        /// </summary>
        EpicGamesStore = 12,
    }
}
