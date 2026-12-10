// System
using System;
using System.Collections.Generic;
using System.IO;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Desktop;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System.Runtime.InteropServices;
#endif

namespace GUPS.AntiCheat.Monitor.Desktop.Store
{
    /// <summary>
    /// Locations the Epic Games Launcher and Legendary / Heroic use to record an installed game.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Official launcher <c>*.item</c> manifests: Windows (<c>ProgramData</c> and the Epic <c>AppDataPath</c> registry
    /// value) and macOS (<c>~/Library/Application Support/Epic/...</c>). There is no native Epic launcher on Linux, and
    /// Wine prefixes are not searched.
    /// </para>
    /// <para>
    /// Legendary and the Heroic Games Launcher write <c>installed.json</c> on Windows, macOS, and Linux, including the
    /// Heroic Flatpak. A missing path is omitted. The caller classifies the game as <see cref="EDesktopAppStore.Unknown"/>
    /// for Epic when nothing usable remains.
    /// </para>
    /// </remarks>
    internal static class EpicManifestLocations
    {
        /// <summary>
        /// Returns the official-launcher manifest directories that should be scanned on this machine.
        /// </summary>
        /// <returns>Zero or more directories. The list may include paths that do not exist.</returns>
        public static List<String> GetCandidateDirectories()
        {
            List<String> var_Directories = new List<String>(4);

            try
            {
                AddProgramData(var_Directories);
                AddWindowsRegistry(var_Directories);
                AddMacApplicationSupport(var_Directories);
            }
            catch (Exception)
            {
                // A path that could not be built is simply not a candidate.
            }

            return var_Directories;
        }

        /// <summary>
        /// Returns Legendary / Heroic <c>installed.json</c> files that should be scanned on this machine.
        /// </summary>
        /// <returns>Zero or more file paths. The list may include paths that do not exist.</returns>
        public static List<String> GetLegendaryInstallFiles()
        {
            List<String> var_Files = new List<String>(6);

            try
            {
                AddLegendaryInstallFiles(var_Files);
            }
            catch (Exception)
            {
                // A path that could not be built is simply not a candidate.
            }

            return var_Files;
        }

        private static void AddProgramData(List<String> _Directories)
        {
            // CommonApplicationData is /usr/share on macOS and Linux, which is not an Epic manifest folder.
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            String var_ProgramData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            if (String.IsNullOrEmpty(var_ProgramData))
            {
                return;
            }

            Add(_Directories, Path.Combine(var_ProgramData, "Epic", "EpicGamesLauncher", "Data", "Manifests"));
#endif
        }

        private static void AddMacApplicationSupport(List<String> _Directories)
        {
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            // Unity's SpecialFolder.ApplicationData is ~/.config on some players and Application Support on others.
            // The launcher writes the canonical Application Support path, so both are candidates.
            String var_Home = HomeDirectory();
            if (!String.IsNullOrEmpty(var_Home))
            {
                Add(_Directories, Path.Combine(var_Home, "Library", "Application Support", "Epic", "EpicGamesLauncher", "Data", "Manifests"));
            }

            String var_ApplicationSupport = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (!String.IsNullOrEmpty(var_ApplicationSupport))
            {
                Add(_Directories, Path.Combine(var_ApplicationSupport, "Epic", "EpicGamesLauncher", "Data", "Manifests"));
            }
#endif
        }

        private static void AddLegendaryInstallFiles(List<String> _Files)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            String var_ApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            AddLegendaryPair(_Files, var_ApplicationData);
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            String var_Home = HomeDirectory();
            if (!String.IsNullOrEmpty(var_Home))
            {
                AddLegendaryPair(_Files, Path.Combine(var_Home, "Library", "Application Support"));
                AddFile(_Files, Path.Combine(var_Home, ".config", "legendary", "installed.json"));
            }
#elif UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
            String var_Config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            if (String.IsNullOrEmpty(var_Config))
            {
                String var_Home = HomeDirectory();
                if (!String.IsNullOrEmpty(var_Home))
                {
                    var_Config = Path.Combine(var_Home, ".config");
                }
            }

            AddLegendaryPair(_Files, var_Config);

            String var_HomeDirectory = HomeDirectory();
            if (!String.IsNullOrEmpty(var_HomeDirectory))
            {
                String var_Flatpak = Path.Combine(var_HomeDirectory, ".var", "app", "com.heroicgameslauncher.hgl", "config");
                AddLegendaryPair(_Files, var_Flatpak);
            }
#endif
        }

        /// <summary>
        /// Adds the default Legendary file and the Heroic-managed Legendary file under <paramref name="_ConfigRoot"/>.
        /// </summary>
        private static void AddLegendaryPair(List<String> _Files, String _ConfigRoot)
        {
            if (String.IsNullOrEmpty(_ConfigRoot))
            {
                return;
            }

            AddFile(_Files, Path.Combine(_ConfigRoot, "legendary", "installed.json"));
            AddFile(_Files, Path.Combine(_ConfigRoot, "heroic", "legendaryConfig", "legendary", "installed.json"));
        }

        private static String HomeDirectory()
        {
            String var_Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (String.IsNullOrEmpty(var_Home))
            {
                var_Home = Environment.GetEnvironmentVariable("HOME");
            }

            if (String.IsNullOrEmpty(var_Home))
            {
                var_Home = Environment.GetEnvironmentVariable("USERPROFILE");
            }

            return var_Home;
        }

        private static void AddFile(List<String> _Files, String _Path)
        {
            if (String.IsNullOrEmpty(_Path))
            {
                return;
            }

            for (int var_Index = 0; var_Index < _Files.Count; var_Index++)
            {
                if (String.Equals(_Files[var_Index], _Path, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            _Files.Add(_Path);
        }

        private static void AddWindowsRegistry(List<String> _Directories)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            String var_AppData = ReadLocalMachineString(@"SOFTWARE\Epic Games\EpicGamesLauncher", "AppDataPath");
            if (String.IsNullOrEmpty(var_AppData))
            {
                var_AppData = ReadLocalMachineString(@"SOFTWARE\WOW6432Node\Epic Games\EpicGamesLauncher", "AppDataPath");
            }

            if (String.IsNullOrEmpty(var_AppData))
            {
                return;
            }

            try
            {
                String var_Trimmed = var_AppData.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (String.Equals(Path.GetFileName(var_Trimmed), "Manifests", StringComparison.OrdinalIgnoreCase))
                {
                    Add(_Directories, var_Trimmed);
                    return;
                }

                Add(_Directories, Path.Combine(var_Trimmed, "Manifests"));
            }
            catch (Exception)
            {
                // Ignore a malformed registry path.
            }
#endif
        }

        private static void Add(List<String> _Directories, String _Path)
        {
            if (String.IsNullOrEmpty(_Path))
            {
                return;
            }

            for (int var_Index = 0; var_Index < _Directories.Count; var_Index++)
            {
                if (String.Equals(_Directories[var_Index], _Path, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            _Directories.Add(_Path);
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN

        private const int ErrorSuccess = 0;
        private const int KeyRead = 0x20019;
        private const int RegSz = 1;
        private const int RegExpandSz = 2;
        private static readonly IntPtr HkeyLocalMachine = new IntPtr(unchecked((int)0x80000002));

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegOpenKeyExW", SetLastError = true)]
        private static extern int RegOpenKeyExW(IntPtr hKey, string lpSubKey, int ulOptions, int samDesired, out IntPtr phkResult);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegQueryValueExW", SetLastError = true)]
        private static extern int RegQueryValueExW(IntPtr hKey, string lpValueName, IntPtr lpReserved, out int lpType, IntPtr lpData, ref int lpcbData);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern int RegCloseKey(IntPtr hKey);

        private static String ReadLocalMachineString(String _SubKey, String _ValueName)
        {
            IntPtr var_Key = IntPtr.Zero;
            try
            {
                if (RegOpenKeyExW(HkeyLocalMachine, _SubKey, 0, KeyRead, out var_Key) != ErrorSuccess)
                {
                    return null;
                }

                int var_Size = 0;
                int var_Type;
                if (RegQueryValueExW(var_Key, _ValueName, IntPtr.Zero, out var_Type, IntPtr.Zero, ref var_Size) != ErrorSuccess)
                {
                    return null;
                }

                if (var_Size <= 0 || (var_Type != RegSz && var_Type != RegExpandSz))
                {
                    return null;
                }

                IntPtr var_Buffer = Marshal.AllocHGlobal(var_Size);
                try
                {
                    if (RegQueryValueExW(var_Key, _ValueName, IntPtr.Zero, out var_Type, var_Buffer, ref var_Size) != ErrorSuccess)
                    {
                        return null;
                    }

                    String var_Value = Marshal.PtrToStringUni(var_Buffer, var_Size / 2);
                    if (var_Value == null)
                    {
                        return null;
                    }

                    return var_Value.TrimEnd('\0');
                }
                finally
                {
                    Marshal.FreeHGlobal(var_Buffer);
                }
            }
            catch (Exception)
            {
                return null;
            }
            finally
            {
                if (var_Key != IntPtr.Zero)
                {
                    RegCloseKey(var_Key);
                }
            }
        }

#endif
    }
}
