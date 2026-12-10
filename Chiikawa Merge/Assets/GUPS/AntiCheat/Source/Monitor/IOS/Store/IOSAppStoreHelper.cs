// System
using System;

namespace GUPS.AntiCheat.Monitor.IOS
{
    /// <summary>
    /// Maps a native installation source to <see cref="EIOSAppStore"/>.
    /// </summary>
    public static class IOSAppStoreHelper
    {
        /// <summary>
        /// Identifier reported for installs through the Apple App Store.
        /// </summary>
        public const String CIdentifierAppStore = "appstore";

        /// <summary>
        /// Identifier reported for installs through TestFlight.
        /// </summary>
        public const String CIdentifierTestFlight = "testflight";

        /// <summary>
        /// Identifier reported for development builds installed through Xcode.
        /// </summary>
        public const String CIdentifierXcode = "xcode";

        /// <summary>
        /// Identifier reported for ad hoc distributed builds.
        /// </summary>
        public const String CIdentifierAdHoc = "adhoc";

        /// <summary>
        /// Identifier reported for in-house / enterprise distributed builds.
        /// </summary>
        public const String CIdentifierEnterprise = "enterprise";

        /// <summary>
        /// Identifier reported when running inside the iOS Simulator.
        /// </summary>
        public const String CIdentifierSimulator = "simulator";

        /// <summary>
        /// Identifier reported for installs directly from the developer's website.
        /// </summary>
        public const String CIdentifierWeb = "web";

        /// <summary>
        /// Identifier reported for other, unclassified Apple distribution channels.
        /// </summary>
        public const String CIdentifierOther = "other";

        /// <summary>
        /// Identifier reported when the source could not be determined.
        /// </summary>
        public const String CIdentifierUnknown = "unknown";

        /// <summary>
        /// Kind code for an alternative marketplace.
        /// </summary>
        public const int CNativeKindMarketplace = 9;

        /// <summary>
        /// Maps the native kind code and identifier to an <see cref="EIOSAppStore"/>.
        /// </summary>
        /// <param name="_Kind">The native kind code.</param>
        /// <param name="_Identifier">The marketplace bundle identifier, or <c>null</c>.</param>
        /// <returns>The matching store, or <see cref="EIOSAppStore.Unknown"/>.</returns>
        public static EIOSAppStore GetStore(int _Kind, String _Identifier)
        {
            if (_Kind == CNativeKindMarketplace)
            {
                return GetMarketplaceStore(_Identifier);
            }

            if (_Kind >= (int)EIOSAppStore.Unknown && _Kind <= (int)EIOSAppStore.Other)
            {
                return (EIOSAppStore)_Kind;
            }

            return EIOSAppStore.Unknown;
        }

        /// <summary>
        /// Maps a marketplace bundle identifier to a store.
        /// </summary>
        /// <param name="_BundleIdentifier">The marketplace bundle identifier reported by the OS.</param>
        /// <returns>The matching marketplace, or <see cref="EIOSAppStore.Unknown"/> if unrecognized.</returns>
        public static EIOSAppStore GetMarketplaceStore(String _BundleIdentifier)
        {
            if (String.IsNullOrEmpty(_BundleIdentifier))
            {
                return EIOSAppStore.Unknown;
            }

            switch (_BundleIdentifier)
            {
                case "io.altstore.AltStore":
                    return EIOSAppStore.AltStorePAL;

                case "com.aptoide.ios.store":
                    return EIOSAppStore.Aptoide;

                case "com.epicgames.store":
                case "com.epicgames.egs":
                    return EIOSAppStore.EpicGamesStore;
            }

            if (_BundleIdentifier.StartsWith("com.epicgames.egs.", StringComparison.Ordinal))
            {
                return EIOSAppStore.EpicGamesStore;
            }

            return EIOSAppStore.Unknown;
        }

        /// <summary>
        /// Returns the identifier stored for the source.
        /// </summary>
        /// <param name="_Store">The resolved store.</param>
        /// <param name="_Identifier">The marketplace bundle identifier reported by the OS, or <c>null</c>.</param>
        /// <returns>The identifier string, never <c>null</c>.</returns>
        public static String GetIdentifier(EIOSAppStore _Store, String _Identifier)
        {
            if (!String.IsNullOrEmpty(_Identifier))
            {
                return _Identifier;
            }

            switch (_Store)
            {
                case EIOSAppStore.AppStore:
                    return CIdentifierAppStore;

                case EIOSAppStore.TestFlight:
                    return CIdentifierTestFlight;

                case EIOSAppStore.Xcode:
                    return CIdentifierXcode;

                case EIOSAppStore.AdHoc:
                    return CIdentifierAdHoc;

                case EIOSAppStore.Enterprise:
                    return CIdentifierEnterprise;

                case EIOSAppStore.Simulator:
                    return CIdentifierSimulator;

                case EIOSAppStore.Web:
                    return CIdentifierWeb;

                case EIOSAppStore.Other:
                    return CIdentifierOther;
            }

            return CIdentifierUnknown;
        }
    }
}
