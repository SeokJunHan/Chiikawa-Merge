// System
using System;

// Test
using NUnit.Framework;

// GUPS - AntiCheat - Monitor
using GUPS.AntiCheat.Monitor.IOS;

namespace GUPS.AntiCheat.Tests
{
    public class IOSAppStoreHelper_Tests
    {
        [Test]
        public void GetStore_Maps_Native_Kind_Codes_Test()
        {
            // Assert - Every Apple channel maps 1:1 onto the enum value.
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetStore(0, null));
            Assert.AreEqual(EIOSAppStore.Simulator, IOSAppStoreHelper.GetStore(1, null));
            Assert.AreEqual(EIOSAppStore.Xcode, IOSAppStoreHelper.GetStore(2, null));
            Assert.AreEqual(EIOSAppStore.AdHoc, IOSAppStoreHelper.GetStore(3, null));
            Assert.AreEqual(EIOSAppStore.Enterprise, IOSAppStoreHelper.GetStore(4, null));
            Assert.AreEqual(EIOSAppStore.TestFlight, IOSAppStoreHelper.GetStore(5, null));
            Assert.AreEqual(EIOSAppStore.AppStore, IOSAppStoreHelper.GetStore(6, null));
            Assert.AreEqual(EIOSAppStore.Web, IOSAppStoreHelper.GetStore(7, null));
            Assert.AreEqual(EIOSAppStore.Other, IOSAppStoreHelper.GetStore(8, null));
        }

        [Test]
        public void GetStore_Rejects_Unknown_Kind_Codes_Test()
        {
            // Assert - Negative (failure) and out of range codes fall back to unknown.
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetStore(-1, null));
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetStore(42, null));

            // Assert - Dedicated marketplace values are never reported by the native side directly.
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetStore((int)EIOSAppStore.AltStorePAL, null));
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetStore((int)EIOSAppStore.EpicGamesStore, "com.epicgames.store"));
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetStore((int)EIOSAppStore.Aptoide, "com.aptoide.ios.store"));
        }

        [Test]
        public void GetStore_Resolves_Marketplace_By_Bundle_Identifier_Test()
        {
            // Arrange
            int var_Marketplace = IOSAppStoreHelper.CNativeKindMarketplace;

            // Assert - Known marketplaces.
            Assert.AreEqual(EIOSAppStore.AltStorePAL, IOSAppStoreHelper.GetStore(var_Marketplace, "io.altstore.AltStore"));
            Assert.AreEqual(EIOSAppStore.Aptoide, IOSAppStoreHelper.GetStore(var_Marketplace, "com.aptoide.ios.store"));
            Assert.AreEqual(EIOSAppStore.EpicGamesStore, IOSAppStoreHelper.GetStore(var_Marketplace, "com.epicgames.store"));
            Assert.AreEqual(EIOSAppStore.EpicGamesStore, IOSAppStoreHelper.GetStore(var_Marketplace, "com.epicgames.egs"));
            Assert.AreEqual(EIOSAppStore.EpicGamesStore, IOSAppStoreHelper.GetStore(var_Marketplace, "com.epicgames.egs.eu"));

            // Assert - Marketplaces outside the fixed list are unknown, like unknown stores on Android.
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetStore(var_Marketplace, "com.example.marketplace"));
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetStore(var_Marketplace, null));
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetStore(var_Marketplace, String.Empty));
        }

        [Test]
        public void GetMarketplaceStore_Is_Case_Sensitive_Test()
        {
            // Assert - Bundle identifiers are compared ordinally, like the OS does.
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetMarketplaceStore("IO.ALTSTORE.ALTSTORE"));
            Assert.AreEqual(EIOSAppStore.Unknown, IOSAppStoreHelper.GetMarketplaceStore("com.epicgames.egsx"));
        }

        [Test]
        public void GetIdentifier_Prefers_Native_Identifier_Test()
        {
            // Assert - A marketplace bundle identifier is passed through untouched.
            Assert.AreEqual("io.altstore.AltStore", IOSAppStoreHelper.GetIdentifier(EIOSAppStore.AltStorePAL, "io.altstore.AltStore"));
            // Assert - An unknown marketplace keeps its bundle identifier so the custom allow list can match it.
            Assert.AreEqual("com.example.marketplace", IOSAppStoreHelper.GetIdentifier(EIOSAppStore.Unknown, "com.example.marketplace"));
        }

        [Test]
        public void GetIdentifier_Falls_Back_To_Tokens_Test()
        {
            // Assert - Apple channels use fixed tokens usable in the custom allow list.
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierAppStore, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.AppStore, null));
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierTestFlight, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.TestFlight, null));
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierXcode, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.Xcode, String.Empty));
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierAdHoc, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.AdHoc, null));
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierEnterprise, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.Enterprise, null));
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierSimulator, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.Simulator, null));
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierWeb, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.Web, null));
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierOther, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.Other, null));

            // Assert - Everything without a token resolves to unknown.
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierUnknown, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.Unknown, null));
            Assert.AreEqual(IOSAppStoreHelper.CIdentifierUnknown, IOSAppStoreHelper.GetIdentifier(EIOSAppStore.AltStorePAL, null));
        }

        [Test]
        public void EIOSAppStore_Values_Match_Native_Kind_Codes_Test()
        {
            // Assert - The native plugin (AppSourceKind in AntiCheat.h) reports these codes; they must stay in sync with the enum.
            Assert.AreEqual(0, (int)EIOSAppStore.Unknown);
            Assert.AreEqual(1, (int)EIOSAppStore.Simulator);
            Assert.AreEqual(2, (int)EIOSAppStore.Xcode);
            Assert.AreEqual(3, (int)EIOSAppStore.AdHoc);
            Assert.AreEqual(4, (int)EIOSAppStore.Enterprise);
            Assert.AreEqual(5, (int)EIOSAppStore.TestFlight);
            Assert.AreEqual(6, (int)EIOSAppStore.AppStore);
            Assert.AreEqual(7, (int)EIOSAppStore.Web);
            Assert.AreEqual(8, (int)EIOSAppStore.Other);
            Assert.AreEqual(9, IOSAppStoreHelper.CNativeKindMarketplace);

            // Assert - The native marketplace code must not collide with a dedicated managed value.
            foreach (EIOSAppStore var_Store in Enum.GetValues(typeof(EIOSAppStore)))
            {
                Assert.AreNotEqual(IOSAppStoreHelper.CNativeKindMarketplace, (int)var_Store);
            }
        }
    }
}
