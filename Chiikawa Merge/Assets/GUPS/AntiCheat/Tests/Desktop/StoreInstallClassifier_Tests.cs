// System
using System;
using System.IO;

// Test
using NUnit.Framework;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Desktop;
using GUPS.AntiCheat.Monitor.Desktop.Store;

namespace GUPS.AntiCheat.Tests
{
    /// <summary>
    /// File-marker cases for <see cref="StoreInstallClassifier"/>. Each case builds a throwaway directory.
    /// </summary>
    public class StoreInstallClassifier_Tests
    {
        private string temp;

        [SetUp]
        public void SetUp()
        {
            this.temp = Path.Combine(Path.GetTempPath(), "gups-store-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.temp);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (this.temp != null && Directory.Exists(this.temp))
                {
                    Directory.Delete(this.temp, true);
                }
            }
            catch (Exception)
            {
                // A leftover temp folder does not fail the assertion that already ran.
            }
        }

        [Test]
        public void Missing_Directory_Is_Unknown()
        {
            StoreInstallClassification var_Result = StoreInstallClassifier.Classify(null, false, null);

            Assert.AreEqual(EDesktopAppStore.Unknown, var_Result.AppStoreSource);
            Assert.AreEqual(String.Empty, var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Empty_Folder_Is_Unknown()
        {
            StoreInstallClassification var_Result = this.Classify(this.temp);

            Assert.AreEqual(EDesktopAppStore.Unknown, var_Result.AppStoreSource);
            Assert.AreEqual(String.Empty, var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Steam_Api_Files_Are_Not_A_Steam_Install()
        {
            File.WriteAllText(Path.Combine(this.temp, "steam_api64.dll"), "not a store marker");
            File.WriteAllText(Path.Combine(this.temp, "steam_appid.txt"), "730");
            File.WriteAllText(Path.Combine(this.temp, "EOSSDK-Win64-Shipping.dll"), "not a store marker");
            File.WriteAllText(Path.Combine(this.temp, "Galaxy64.dll"), "not a store marker");

            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(this.temp).AppStoreSource);
        }

        [Test]
        public void Steam_Library_With_Matching_Manifest_Is_Steam()
        {
            string var_Exe = this.SteamGame("Counter-Strike Global Offensive", "730", "Counter-Strike Global Offensive");

            StoreInstallClassification var_Result = this.Classify(var_Exe);

            Assert.AreEqual(EDesktopAppStore.Steam, var_Result.AppStoreSource);
            Assert.AreEqual("appmanifest_730.acf", var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Steam_Manifest_Folder_Name_Is_Compared_Ignoring_Case()
        {
            string var_Exe = this.SteamGame("game", "10", "Game");

            Assert.AreEqual(EDesktopAppStore.Steam, this.Classify(var_Exe).AppStoreSource);
        }

        [Test]
        public void Steam_Manifest_With_A_Different_InstallDir_Is_Unknown()
        {
            string var_Exe = this.SteamGame("My Game", "10", "Other Game");

            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(var_Exe).AppStoreSource);
        }

        [Test]
        public void Steam_Folder_Layout_Without_A_Manifest_Is_Unknown()
        {
            string var_Exe = Path.Combine(this.temp, "SteamApps", "Common", "My Game");
            Directory.CreateDirectory(var_Exe);

            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(var_Exe).AppStoreSource);
        }

        [Test]
        public void Steam_Install_At_The_Last_Walked_Directory_Is_Steam()
        {
            string var_Game = Path.Combine(this.temp, "steamapps", "common", "Edge");
            Directory.CreateDirectory(var_Game);
            File.WriteAllText(
                Path.Combine(this.temp, "steamapps", "appmanifest_8.acf"),
                "\"installdir\"\t\t\"Edge\"");

            string var_Exe = var_Game;
            for (int var_Level = 0; var_Level < StoreInstallClassifier.MaxDirectoryWalk - 1; var_Level++)
            {
                var_Exe = Path.Combine(var_Exe, "d" + var_Level);
            }

            Directory.CreateDirectory(var_Exe);

            Assert.AreEqual(EDesktopAppStore.Steam, this.Classify(var_Exe).AppStoreSource);
        }

        [Test]
        public void Steam_Install_Deeper_Than_The_Walk_Is_Unknown()
        {
            string var_Game = Path.Combine(this.temp, "steamapps", "common", "DeepGame");
            Directory.CreateDirectory(var_Game);
            File.WriteAllText(
                Path.Combine(this.temp, "steamapps", "appmanifest_5.acf"),
                "\"installdir\"\t\t\"DeepGame\"");

            string var_Exe = var_Game;
            for (int var_Level = 0; var_Level < StoreInstallClassifier.MaxDirectoryWalk; var_Level++)
            {
                var_Exe = Path.Combine(var_Exe, "d" + var_Level);
            }

            Directory.CreateDirectory(var_Exe);

            // The install folder itself is MaxDirectoryWalk steps above the executable, so it is outside the walk.
            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(var_Exe).AppStoreSource);
        }

        [Test]
        public void Gog_Info_Next_To_The_Executable_Is_Gog()
        {
            this.WriteGog(this.temp, "1454315831");

            StoreInstallClassification var_Result = this.Classify(this.temp);

            Assert.AreEqual(EDesktopAppStore.GOG, var_Result.AppStoreSource);
            Assert.AreEqual("goggame-1454315831.info", var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Gog_Info_In_A_Mac_Resources_Folder_Is_Gog()
        {
            string var_MacOs = Path.Combine(this.temp, "Contents", "MacOS");
            Directory.CreateDirectory(var_MacOs);
            string var_Resources = Path.Combine(this.temp, "Contents", "Resources");
            Directory.CreateDirectory(var_Resources);
            this.WriteGog(var_Resources, "9");

            Assert.AreEqual(EDesktopAppStore.GOG, this.Classify(var_MacOs).AppStoreSource);
        }

        [Test]
        public void Gog_Info_In_A_Child_Folder_Is_Unknown()
        {
            string var_Mods = Path.Combine(this.temp, "Mods");
            Directory.CreateDirectory(var_Mods);
            this.WriteGog(var_Mods, "9");

            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(this.temp).AppStoreSource);
        }

        [Test]
        public void Gog_File_Without_A_Game_Id_Is_Unknown()
        {
            File.WriteAllText(Path.Combine(this.temp, "goggame-9.info"), "{ \"name\": \"Example\" }");

            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(this.temp).AppStoreSource);
        }

        [Test]
        public void Gog_File_Whose_Name_Is_Not_Numeric_Is_Unknown()
        {
            File.WriteAllText(Path.Combine(this.temp, "goggame-abc.info"), "{ \"gameId\": \"1\" }");

            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(this.temp).AppStoreSource);
        }

        [Test]
        public void Gog_File_Above_The_Walk_Is_Unknown()
        {
            this.WriteGog(this.temp, "5");
            string var_Exe = this.temp;
            for (int var_Level = 0; var_Level < StoreInstallClassifier.MaxDirectoryWalk + 1; var_Level++)
            {
                var_Exe = Path.Combine(var_Exe, "d" + var_Level);
            }

            Directory.CreateDirectory(var_Exe);

            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(var_Exe).AppStoreSource);
        }

        [Test]
        public void Epic_Manifest_And_Egstore_Are_Epic()
        {
            string var_Game = Path.Combine(this.temp, "EpicGames", "Example");
            string var_Exe = Path.Combine(var_Game, "Binaries");
            Directory.CreateDirectory(var_Exe);
            this.WriteEgstore(var_Game);
            string var_Manifests = Path.Combine(this.temp, "Manifests");
            Directory.CreateDirectory(var_Manifests);
            this.WriteEpicItem(var_Manifests, "game.item", var_Game + Path.DirectorySeparatorChar, false);

            StoreInstallClassification var_Result = StoreInstallClassifier.Classify(var_Exe, false, new[] { var_Manifests });

            Assert.AreEqual(EDesktopAppStore.Epic, var_Result.AppStoreSource);
            Assert.AreEqual("Epic install manifest", var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Epic_Escaped_Install_Location_Still_Matches()
        {
            string var_Game = Path.Combine(this.temp, "EpicGames", "Example");
            Directory.CreateDirectory(var_Game);
            this.WriteEgstore(var_Game);
            string var_Manifests = Path.Combine(this.temp, "Manifests");
            Directory.CreateDirectory(var_Manifests);
            string var_Escaped = var_Game.Replace('\\', '/').Replace("/", "\\/");
            File.WriteAllText(Path.Combine(var_Manifests, "game.item"), "{ \"InstallLocation\": \"" + var_Escaped + "\", \"bIsIncompleteInstall\": false }");

            Assert.AreEqual(EDesktopAppStore.Epic, StoreInstallClassifier.Classify(var_Game, false, new[] { var_Manifests }).AppStoreSource);
        }

        [Test]
        public void Epic_Egstore_Without_A_Manifest_Is_Unknown()
        {
            this.WriteEgstore(this.temp);

            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(this.temp).AppStoreSource);
        }

        [Test]
        public void Epic_Manifest_Without_Egstore_Is_Unknown()
        {
            string var_Manifests = Path.Combine(this.temp, "Manifests");
            Directory.CreateDirectory(var_Manifests);
            string var_Game = Path.Combine(this.temp, "Game");
            Directory.CreateDirectory(var_Game);
            this.WriteEpicItem(var_Manifests, "game.item", var_Game, false);

            Assert.AreEqual(EDesktopAppStore.Unknown, StoreInstallClassifier.Classify(var_Game, false, new[] { var_Manifests }).AppStoreSource);
        }

        [Test]
        public void Epic_Egstore_Without_A_Manifest_File_Inside_Is_Unknown()
        {
            string var_Game = Path.Combine(this.temp, "Game");
            Directory.CreateDirectory(var_Game);
            Directory.CreateDirectory(Path.Combine(var_Game, ".egstore"));
            File.WriteAllText(Path.Combine(var_Game, ".egstore", "note.txt"), "not a manifest");
            string var_Manifests = Path.Combine(this.temp, "Manifests");
            Directory.CreateDirectory(var_Manifests);
            this.WriteEpicItem(var_Manifests, "game.item", var_Game, false);

            Assert.AreEqual(EDesktopAppStore.Unknown, StoreInstallClassifier.Classify(var_Game, false, new[] { var_Manifests }).AppStoreSource);
        }

        [Test]
        public void Epic_Incomplete_Install_Is_Unknown_And_A_Complete_One_Still_Matches()
        {
            string var_Game = Path.Combine(this.temp, "Game");
            Directory.CreateDirectory(var_Game);
            this.WriteEgstore(var_Game);
            string var_Manifests = Path.Combine(this.temp, "Manifests");
            Directory.CreateDirectory(var_Manifests);
            this.WriteEpicItem(var_Manifests, "partial.item", var_Game, true);

            Assert.AreEqual(EDesktopAppStore.Unknown, StoreInstallClassifier.Classify(var_Game, false, new[] { var_Manifests }).AppStoreSource);

            this.WriteEpicItem(var_Manifests, "done.item", var_Game, false);

            Assert.AreEqual(EDesktopAppStore.Epic, StoreInstallClassifier.Classify(var_Game, false, new[] { var_Manifests }).AppStoreSource);
        }

        [Test]
        public void Epic_Manifest_For_A_Different_Folder_Is_Unknown()
        {
            string var_Game = Path.Combine(this.temp, "Game");
            string var_Other = Path.Combine(this.temp, "Other");
            Directory.CreateDirectory(var_Game);
            Directory.CreateDirectory(var_Other);
            this.WriteEgstore(var_Game);
            this.WriteEgstore(var_Other);
            string var_Manifests = Path.Combine(this.temp, "Manifests");
            Directory.CreateDirectory(var_Manifests);
            this.WriteEpicItem(var_Manifests, "game.item", var_Other, false);

            Assert.AreEqual(EDesktopAppStore.Unknown, StoreInstallClassifier.Classify(var_Game, false, new[] { var_Manifests }).AppStoreSource);
        }

        [Test]
        public void Microsoft_Store_Flag_Is_Microsoft_Store()
        {
            StoreInstallClassification var_Result = StoreInstallClassifier.Classify(null, true, null);

            Assert.AreEqual(EDesktopAppStore.MicrosoftStore, var_Result.AppStoreSource);
            Assert.AreEqual("PackageOrigin.Store", var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Steam_And_Gog_Together_Are_Unknown()
        {
            string var_Exe = this.SteamGame("Both", "1", "Both");
            this.WriteGog(var_Exe, "1");

            StoreInstallClassification var_Result = this.Classify(var_Exe);

            Assert.AreEqual(EDesktopAppStore.Unknown, var_Result.AppStoreSource);
            Assert.AreEqual("ambiguous: Steam, GOG", var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Steam_And_Microsoft_Store_Together_Are_Unknown()
        {
            string var_Exe = this.SteamGame("Both", "1", "Both");

            StoreInstallClassification var_Result = StoreInstallClassifier.Classify(var_Exe, true, null);

            Assert.AreEqual(EDesktopAppStore.Unknown, var_Result.AppStoreSource);
            Assert.AreEqual("ambiguous: Steam, MicrosoftStore", var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Legendary_Install_Path_Is_Epic_Without_Egstore()
        {
            string var_Game = Path.Combine(this.temp, "game");
            Directory.CreateDirectory(var_Game);
            string var_Record = Path.Combine(this.temp, "installed.json");
            File.WriteAllText(var_Record, "{ \"MyGame\": { \"install_path\": \"" + this.JsonEscape(var_Game) + "\", \"title\": \"My Game\" } }");

            StoreInstallClassification var_Result = StoreInstallClassifier.Classify(var_Game, false, null, new[] { var_Record });

            Assert.AreEqual(EDesktopAppStore.Epic, var_Result.AppStoreSource);
            Assert.AreEqual("Legendary install record", var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Legendary_Other_Game_Is_Unknown()
        {
            string var_Game = Path.Combine(this.temp, "game");
            string var_Other = Path.Combine(this.temp, "other");
            Directory.CreateDirectory(var_Game);
            Directory.CreateDirectory(var_Other);
            string var_Record = Path.Combine(this.temp, "installed.json");
            File.WriteAllText(var_Record, "{ \"Other\": { \"install_path\": \"" + this.JsonEscape(var_Other) + "\" } }");

            Assert.AreEqual(EDesktopAppStore.Unknown, StoreInstallClassifier.Classify(var_Game, false, null, new[] { var_Record }).AppStoreSource);
        }

        [Test]
        public void Legendary_And_Steam_Are_Ambiguous()
        {
            string var_Game = this.SteamGame("Both", "9", "Both");
            string var_Record = Path.Combine(this.temp, "installed.json");
            File.WriteAllText(var_Record, "{ \"Both\": { \"install_path\": \"" + this.JsonEscape(var_Game) + "\" } }");

            StoreInstallClassification var_Result = StoreInstallClassifier.Classify(var_Game, false, null, new[] { var_Record });

            Assert.AreEqual(EDesktopAppStore.Unknown, var_Result.AppStoreSource);
            Assert.AreEqual("ambiguous: Steam, Epic", var_Result.AppStoreSourceIdentifier);
        }

        [Test]
        public void Oversized_Legendary_File_Is_Unknown()
        {
            string var_Game = Path.Combine(this.temp, "game");
            Directory.CreateDirectory(var_Game);
            string var_Record = Path.Combine(this.temp, "installed.json");
            File.WriteAllText(var_Record, new String(' ', (2 * 1024 * 1024) + 8) + "\"install_path\": \"" + this.JsonEscape(var_Game) + "\"");

            Assert.AreEqual(EDesktopAppStore.Unknown, StoreInstallClassifier.Classify(var_Game, false, null, new[] { var_Record }).AppStoreSource);
        }

        [Test]
        public void Missing_Legendary_File_Is_Unknown()
        {
            string var_Game = Path.Combine(this.temp, "game");
            Directory.CreateDirectory(var_Game);

            Assert.AreEqual(EDesktopAppStore.Unknown, StoreInstallClassifier.Classify(var_Game, false, null, new[] { Path.Combine(this.temp, "missing.json") }).AppStoreSource);
        }

        [Test]
        public void Oversized_Gog_File_Is_Unknown()
        {
            string var_Path = Path.Combine(this.temp, "goggame-3.info");
            File.WriteAllText(var_Path, new String(' ', (256 * 1024) + 8) + "\"gameId\"");

            Assert.AreEqual(EDesktopAppStore.Unknown, this.Classify(this.temp).AppStoreSource);
        }

        private StoreInstallClassification Classify(string _Start)
        {
            return StoreInstallClassifier.Classify(_Start, false, null);
        }

        private string SteamGame(string _FolderName, string _AppId, string _InstallDir)
        {
            string var_Game = Path.Combine(this.temp, "steamapps", "common", _FolderName);
            Directory.CreateDirectory(var_Game);
            File.WriteAllText(
                Path.Combine(this.temp, "steamapps", "appmanifest_" + _AppId + ".acf"),
                "\"AppState\"\n{\n\t\"appid\"\t\t\"" + _AppId + "\"\n\t\"installdir\"\t\t\"" + _InstallDir + "\"\n}\n");
            return var_Game;
        }

        private void WriteGog(string _Directory, string _GameId)
        {
            File.WriteAllText(
                Path.Combine(_Directory, "goggame-" + _GameId + ".info"),
                "{ \"gameId\": \"" + _GameId + "\", \"name\": \"Example\" }");
        }

        private void WriteEgstore(string _Game)
        {
            string var_Store = Path.Combine(_Game, ".egstore");
            Directory.CreateDirectory(var_Store);
            File.WriteAllText(Path.Combine(var_Store, "build.manifest"), "manifest");
        }

        private void WriteEpicItem(string _ManifestDirectory, string _FileName, string _InstallLocation, bool _Incomplete)
        {
            string var_Json = "{ \"InstallLocation\": \"" + this.JsonEscape(_InstallLocation) + "\", \"bIsIncompleteInstall\": " + (_Incomplete ? "true" : "false") + " }";
            File.WriteAllText(Path.Combine(_ManifestDirectory, _FileName), var_Json);
        }

        private string JsonEscape(string _Value)
        {
            return _Value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
