// System
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Desktop;

namespace GUPS.AntiCheat.Monitor.Desktop.Store
{
    /// <summary>
    /// Result of one store-install classification.
    /// </summary>
    /// <remarks>
    /// <see cref="AppStoreSource"/> is <see cref="EDesktopAppStore.Unknown"/> when the source cannot be classified.
    /// <see cref="AppStoreSourceIdentifier"/> is a short marker name (a file name, or an ambiguous-store list). It never
    /// contains a full path.
    /// </remarks>
    public struct StoreInstallClassification
    {
        /// <summary>
        /// Gets the classified app store, or <see cref="EDesktopAppStore.Unknown"/>.
        /// </summary>
        public EDesktopAppStore AppStoreSource { get; private set; }

        /// <summary>
        /// Gets the raw installation-source identifier: a short marker name, or an empty string when nothing matched.
        /// </summary>
        public String AppStoreSourceIdentifier { get; private set; }

        /// <summary>
        /// Creates a classification.
        /// </summary>
        /// <param name="_AppStoreSource">The classified app store.</param>
        /// <param name="_AppStoreSourceIdentifier">The raw installation-source identifier. A null value is stored as an empty string.</param>
        public StoreInstallClassification(EDesktopAppStore _AppStoreSource, String _AppStoreSourceIdentifier)
        {
            this.AppStoreSource = _AppStoreSource;
            this.AppStoreSourceIdentifier = _AppStoreSourceIdentifier ?? String.Empty;
        }
    }

    /// <summary>
    /// Classifies which desktop store installed a game directory.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The check is a weak, local file signal. It never throws: every failure becomes
    /// <see cref="EDesktopAppStore.Unknown"/>. A single confident store is returned only when exactly one of the
    /// following matches. Zero matches and two or more matches are <see cref="EDesktopAppStore.Unknown"/>.
    /// </para>
    /// <para>
    /// Steam: an ancestor folder (within <see cref="MaxDirectoryWalk"/>) whose parent is <c>common</c> and whose
    /// grandparent is <c>steamapps</c>, plus an <c>appmanifest_&lt;id&gt;.acf</c> in that <c>steamapps</c> folder whose
    /// <c>installdir</c> equals the folder name. <c>steam_api.dll</c> and <c>steam_appid.txt</c> are ignored.
    /// </para>
    /// <para>
    /// Epic: either an official launcher <c>*.item</c> manifest whose <c>InstallLocation</c> is one of those ancestor
    /// folders, the install is not marked incomplete, and that folder contains <c>.egstore</c> with a <c>.manifest</c>
    /// or <c>.mancpn</c> file, or a Legendary / Heroic <c>installed.json</c> whose <c>install_path</c> is one of those
    /// ancestor folders. The EOS SDK libraries are ignored. <c>.egstore</c> alone is ignored, because a copied folder
    /// keeps it. The official launcher manifests are read on Windows and macOS. Legendary and Heroic cover Windows,
    /// macOS, and Linux. A Wine copy of the Windows launcher is not searched.
    /// </para>
    /// <para>
    /// GOG: a <c>goggame-&lt;id&gt;.info</c> file in an ancestor folder, or in the <c>Resources</c> directory of a
    /// macOS <c>Contents</c> bundle, whose text contains <c>"gameId"</c>. <c>Galaxy.dll</c> is ignored.
    /// </para>
    /// <para>
    /// Microsoft Store: the caller reports that the process package origin is Store. This classifier does not call
    /// Windows itself. The caller reports <c>false</c> on macOS and Linux, where the Microsoft Store does not exist.
    /// </para>
    /// </remarks>
    public static class StoreInstallClassifier
    {
        /// <summary>
        /// How many directories above the executable are inspected. The volume root is never a candidate.
        /// Deep enough for <c>steamapps/common/Game/.../executable</c> on Windows, macOS, and Linux, and shallow
        /// enough that a marker sitting on a parent of many games is not picked up from an unrelated leaf.
        /// </summary>
        public const int MaxDirectoryWalk = 8;

        /// <summary>
        /// Largest marker file that will be read. Larger files are skipped.
        /// </summary>
        private const int MaxTextBytes = 256 * 1024;

        /// <summary>
        /// Upper bound on manifest files read from one directory.
        /// </summary>
        private const int MaxFilesPerDirectory = 2048;

        /// <summary>
        /// Largest Legendary / Heroic <c>installed.json</c> that will be read. The file lists every installed game.
        /// </summary>
        private const int MaxLegendaryBytes = 2 * 1024 * 1024;

        private static readonly Regex AppManifestPattern = new Regex("^appmanifest_\\d+\\.acf$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex GogInfoPattern = new Regex("^goggame-\\d+\\.info$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// Classifies <paramref name="_StartDirectory"/>.
        /// </summary>
        /// <param name="_StartDirectory">
        /// Directory that contains the game executable (on macOS, the <c>MacOS</c> or <c>Contents</c> directory).
        /// A null, empty, or missing directory yields <see cref="EDesktopAppStore.Unknown"/>, unless
        /// <paramref name="_MicrosoftStorePackage"/> is <c>true</c> and no other store can be checked.
        /// </param>
        /// <param name="_MicrosoftStorePackage">
        /// <c>true</c> when Windows reports <c>PackageOrigin.Store</c> for this process.
        /// </param>
        /// <param name="_EpicManifestDirectories">
        /// Directories that hold Epic <c>*.item</c> manifests. Missing directories are skipped. Null is treated as
        /// an empty list.
        /// </param>
        /// <param name="_LegendaryInstallFiles">
        /// Legendary or Heroic <c>installed.json</c> files. Missing files are skipped. Null is treated as an empty
        /// list. A matching <c>install_path</c> counts as Epic without an <c>.egstore</c> folder, because the launcher
        /// database is the marker and a copied game folder does not update it.
        /// </param>
        /// <returns>The classification. <see cref="EDesktopAppStore.Unknown"/> on any failure or ambiguity.</returns>
        public static StoreInstallClassification Classify(String _StartDirectory, bool _MicrosoftStorePackage, IEnumerable<String> _EpicManifestDirectories, IEnumerable<String> _LegendaryInstallFiles = null)
        {
            try
            {
                return ClassifyChecked(_StartDirectory, _MicrosoftStorePackage, _EpicManifestDirectories, _LegendaryInstallFiles);
            }
            catch (Exception)
            {
                return new StoreInstallClassification(EDesktopAppStore.Unknown, String.Empty);
            }
        }

        private static StoreInstallClassification ClassifyChecked(String _StartDirectory, bool _MicrosoftStorePackage, IEnumerable<String> _EpicManifestDirectories, IEnumerable<String> _LegendaryInstallFiles)
        {
            List<DirectoryInfo> var_Candidates = CollectCandidates(_StartDirectory);
            List<String> var_EpicDirectories = CopyDirectories(_EpicManifestDirectories);
            List<String> var_LegendaryFiles = CopyDirectories(_LegendaryInstallFiles);

            String var_SteamEvidence = String.Empty;
            String var_EpicEvidence = String.Empty;
            String var_GogEvidence = String.Empty;
            bool var_Steam = var_Candidates.Count > 0 && TryMatchSteam(var_Candidates, out var_SteamEvidence);
            bool var_Epic = var_Candidates.Count > 0 && TryMatchEpic(var_Candidates, var_EpicDirectories, out var_EpicEvidence);
            if (!var_Epic && var_Candidates.Count > 0 && TryMatchLegendary(var_Candidates, var_LegendaryFiles, out var_EpicEvidence))
            {
                var_Epic = true;
            }

            bool var_Gog = var_Candidates.Count > 0 && TryMatchGog(var_Candidates, out var_GogEvidence);

            int var_Matches = 0;
            if (var_Steam)
            {
                var_Matches++;
            }

            if (var_Epic)
            {
                var_Matches++;
            }

            if (var_Gog)
            {
                var_Matches++;
            }

            if (_MicrosoftStorePackage)
            {
                var_Matches++;
            }

            if (var_Matches != 1)
            {
                if (var_Matches > 1)
                {
                    return new StoreInstallClassification(EDesktopAppStore.Unknown, BuildAmbiguousEvidence(var_Steam, var_Epic, var_Gog, _MicrosoftStorePackage));
                }

                return new StoreInstallClassification(EDesktopAppStore.Unknown, String.Empty);
            }

            if (var_Steam)
            {
                return new StoreInstallClassification(EDesktopAppStore.Steam, var_SteamEvidence);
            }

            if (var_Epic)
            {
                return new StoreInstallClassification(EDesktopAppStore.Epic, var_EpicEvidence);
            }

            if (var_Gog)
            {
                return new StoreInstallClassification(EDesktopAppStore.GOG, var_GogEvidence);
            }

            return new StoreInstallClassification(EDesktopAppStore.MicrosoftStore, "PackageOrigin.Store");
        }

        private static String BuildAmbiguousEvidence(bool _Steam, bool _Epic, bool _Gog, bool _MicrosoftStore)
        {
            List<String> var_Names = new List<String>(4);
            if (_Steam) var_Names.Add("Steam");
            if (_Epic) var_Names.Add("Epic");
            if (_Gog) var_Names.Add("GOG");
            if (_MicrosoftStore) var_Names.Add("MicrosoftStore");
            return "ambiguous: " + String.Join(", ", var_Names.ToArray());
        }

        private static List<String> CopyDirectories(IEnumerable<String> _Directories)
        {
            List<String> var_Copy = new List<String>();
            if (_Directories == null)
            {
                return var_Copy;
            }

            foreach (String var_Directory in _Directories)
            {
                if (!String.IsNullOrEmpty(var_Directory))
                {
                    var_Copy.Add(var_Directory);
                }
            }

            return var_Copy;
        }

        private static List<DirectoryInfo> CollectCandidates(String _StartDirectory)
        {
            List<DirectoryInfo> var_Candidates = new List<DirectoryInfo>(MaxDirectoryWalk);
            if (String.IsNullOrEmpty(_StartDirectory))
            {
                return var_Candidates;
            }

            DirectoryInfo var_Current;
            try
            {
                if (!Directory.Exists(_StartDirectory))
                {
                    return var_Candidates;
                }

                var_Current = new DirectoryInfo(_StartDirectory);
            }
            catch (Exception)
            {
                return var_Candidates;
            }

            for (int var_Depth = 0; var_Depth < MaxDirectoryWalk && var_Current != null; var_Depth++)
            {
                DirectoryInfo var_Parent;
                try
                {
                    var_Parent = var_Current.Parent;
                }
                catch (Exception)
                {
                    break;
                }

                // The volume root is a parent of every game on the drive. A marker there would classify all of them.
                if (var_Parent == null)
                {
                    break;
                }

                var_Candidates.Add(var_Current);
                var_Current = var_Parent;
            }

            return var_Candidates;
        }

        private static bool TryMatchSteam(List<DirectoryInfo> _Candidates, out String _Evidence)
        {
            _Evidence = String.Empty;

            try
            {
                for (int var_Index = 0; var_Index < _Candidates.Count; var_Index++)
                {
                    DirectoryInfo var_Folder = _Candidates[var_Index];
                    if (!IsSteamInstallFolder(var_Folder))
                    {
                        continue;
                    }

                    if (TryReadSteamManifest(var_Folder, out _Evidence))
                    {
                        return true;
                    }
                }
            }
            catch (Exception)
            {
                _Evidence = String.Empty;
                return false;
            }

            return false;
        }

        private static bool IsSteamInstallFolder(DirectoryInfo _Folder)
        {
            DirectoryInfo var_Common = _Folder.Parent;
            if (var_Common == null || !NameEquals(var_Common, "common"))
            {
                return false;
            }

            DirectoryInfo var_SteamApps = var_Common.Parent;
            return var_SteamApps != null && NameEquals(var_SteamApps, "steamapps");
        }

        private static bool TryReadSteamManifest(DirectoryInfo _InstallFolder, out String _Evidence)
        {
            _Evidence = String.Empty;
            DirectoryInfo var_SteamApps = _InstallFolder.Parent.Parent;
            int var_Read = 0;

            foreach (String var_Manifest in Directory.EnumerateFiles(var_SteamApps.FullName, "appmanifest_*.acf", SearchOption.TopDirectoryOnly))
            {
                if (var_Read++ >= MaxFilesPerDirectory)
                {
                    break;
                }

                String var_FileName = Path.GetFileName(var_Manifest);
                if (!AppManifestPattern.IsMatch(var_FileName ?? String.Empty))
                {
                    continue;
                }

                String var_Text = ReadTextCapped(var_Manifest, MaxTextBytes);
                if (var_Text == null)
                {
                    continue;
                }

                String var_InstallDir = ReadQuotedValue(var_Text, "installdir");
                if (!IsPlainFolderName(var_InstallDir))
                {
                    continue;
                }

                if (String.Equals(var_InstallDir.Trim(), _InstallFolder.Name, StringComparison.OrdinalIgnoreCase))
                {
                    _Evidence = var_FileName;
                    return true;
                }
            }

            return false;
        }

        private static bool TryMatchEpic(List<DirectoryInfo> _Candidates, List<String> _ManifestDirectories, out String _Evidence)
        {
            _Evidence = String.Empty;
            if (_ManifestDirectories.Count == 0)
            {
                return false;
            }

            try
            {
                for (int var_DirectoryIndex = 0; var_DirectoryIndex < _ManifestDirectories.Count; var_DirectoryIndex++)
                {
                    String var_Directory = _ManifestDirectories[var_DirectoryIndex];
                    if (!Directory.Exists(var_Directory))
                    {
                        continue;
                    }

                    int var_Read = 0;
                    foreach (String var_Item in Directory.EnumerateFiles(var_Directory, "*.item", SearchOption.TopDirectoryOnly))
                    {
                        if (var_Read++ >= MaxFilesPerDirectory)
                        {
                            break;
                        }

                        if (TryReadEpicItem(var_Item, _Candidates))
                        {
                            _Evidence = "Epic install manifest";
                            return true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                _Evidence = String.Empty;
                return false;
            }

            return false;
        }

        private static bool TryMatchLegendary(List<DirectoryInfo> _Candidates, List<String> _InstallFiles, out String _Evidence)
        {
            _Evidence = String.Empty;
            if (_InstallFiles.Count == 0)
            {
                return false;
            }

            try
            {
                for (int var_Index = 0; var_Index < _InstallFiles.Count; var_Index++)
                {
                    if (TryReadLegendaryFile(_InstallFiles[var_Index], _Candidates))
                    {
                        _Evidence = "Legendary install record";
                        return true;
                    }
                }
            }
            catch (Exception)
            {
                _Evidence = String.Empty;
                return false;
            }

            return false;
        }

        private static bool TryReadLegendaryFile(String _Path, List<DirectoryInfo> _Candidates)
        {
            if (String.IsNullOrEmpty(_Path) || !File.Exists(_Path))
            {
                return false;
            }

            String var_Text = ReadTextCapped(_Path, MaxLegendaryBytes);
            if (var_Text == null)
            {
                return false;
            }

            int var_Index = 0;
            int var_Guard = 0;
            while (var_Index < var_Text.Length && var_Guard < var_Text.Length)
            {
                int var_Before = var_Index;
                String var_Token = ReadNextQuoted(var_Text, ref var_Index);
                if (var_Token == null || var_Index == var_Before)
                {
                    return false;
                }

                var_Guard++;
                if (!String.Equals(var_Token, "install_path", StringComparison.Ordinal))
                {
                    continue;
                }

                String var_InstallPath = ReadNextQuoted(var_Text, ref var_Index);
                if (PathMatchesCandidate(var_InstallPath, _Candidates))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool PathMatchesCandidate(String _Path, List<DirectoryInfo> _Candidates)
        {
            String var_Normalized = NormalizePath(_Path);
            if (var_Normalized == null || IsVolumeRoot(var_Normalized))
            {
                return false;
            }

            for (int var_Index = 0; var_Index < _Candidates.Count; var_Index++)
            {
                String var_Candidate = NormalizePath(_Candidates[var_Index].FullName);
                if (var_Candidate == null)
                {
                    continue;
                }

                if (String.Equals(var_Candidate, var_Normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryReadEpicItem(String _ItemPath, List<DirectoryInfo> _Candidates)
        {
            String var_Text = ReadTextCapped(_ItemPath, MaxTextBytes);
            if (var_Text == null)
            {
                return false;
            }

            if (IsJsonBoolTrue(var_Text, "bIsIncompleteInstall"))
            {
                return false;
            }

            String var_InstallLocation = ReadQuotedValue(var_Text, "InstallLocation");
            String var_Normalized = NormalizePath(var_InstallLocation);
            if (var_Normalized == null || IsVolumeRoot(var_Normalized))
            {
                return false;
            }

            for (int var_Index = 0; var_Index < _Candidates.Count; var_Index++)
            {
                String var_Candidate = NormalizePath(_Candidates[var_Index].FullName);
                if (var_Candidate == null)
                {
                    continue;
                }

                if (!String.Equals(var_Candidate, var_Normalized, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (ContainsEgstoreManifest(var_Candidate))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsEgstoreManifest(String _InstallDirectory)
        {
            try
            {
                String var_Egstore = Path.Combine(_InstallDirectory, ".egstore");
                if (!Directory.Exists(var_Egstore))
                {
                    return false;
                }

                foreach (String var_File in Directory.EnumerateFiles(var_Egstore))
                {
                    String var_Name = Path.GetFileName(var_File);
                    if (var_Name.EndsWith(".manifest", StringComparison.OrdinalIgnoreCase) || var_Name.EndsWith(".mancpn", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }

            return false;
        }

        private static bool TryMatchGog(List<DirectoryInfo> _Candidates, out String _Evidence)
        {
            _Evidence = String.Empty;

            try
            {
                for (int var_Index = 0; var_Index < _Candidates.Count; var_Index++)
                {
                    DirectoryInfo var_Candidate = _Candidates[var_Index];
                    if (TryReadGogDirectory(var_Candidate.FullName, out _Evidence))
                    {
                        return true;
                    }

                    // GOG places goggame-<id>.info in Contents/Resources of a macOS app bundle.
                    if (NameEquals(var_Candidate, "Contents"))
                    {
                        String var_Resources = Path.Combine(var_Candidate.FullName, "Resources");
                        if (Directory.Exists(var_Resources) && TryReadGogDirectory(var_Resources, out _Evidence))
                        {
                            return true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                _Evidence = String.Empty;
                return false;
            }

            return false;
        }

        private static bool TryReadGogDirectory(String _Directory, out String _Evidence)
        {
            _Evidence = String.Empty;
            int var_Read = 0;

            foreach (String var_File in Directory.EnumerateFiles(_Directory, "goggame-*.info", SearchOption.TopDirectoryOnly))
            {
                if (var_Read++ >= MaxFilesPerDirectory)
                {
                    break;
                }

                String var_FileName = Path.GetFileName(var_File);
                if (!GogInfoPattern.IsMatch(var_FileName ?? String.Empty))
                {
                    continue;
                }

                String var_Text = ReadTextCapped(var_File, MaxTextBytes);
                if (var_Text == null || var_Text.IndexOf("\"gameId\"", StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                _Evidence = var_FileName;
                return true;
            }

            return false;
        }

        private static bool NameEquals(DirectoryInfo _Directory, String _Name)
        {
            return _Directory != null && String.Equals(_Directory.Name, _Name, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPlainFolderName(String _Name)
        {
            if (String.IsNullOrWhiteSpace(_Name))
            {
                return false;
            }

            String var_Trimmed = _Name.Trim();
            if (var_Trimmed == "." || var_Trimmed == "..")
            {
                return false;
            }

            return var_Trimmed.IndexOf('/') < 0 && var_Trimmed.IndexOf('\\') < 0;
        }

        private static bool IsVolumeRoot(String _NormalizedPath)
        {
            try
            {
                return Directory.GetParent(_NormalizedPath) == null;
            }
            catch (Exception)
            {
                return true;
            }
        }

        private static String NormalizePath(String _Path)
        {
            if (String.IsNullOrWhiteSpace(_Path))
            {
                return null;
            }

            try
            {
                String var_Full = Path.GetFullPath(_Path.Trim());
                return var_Full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static String ReadTextCapped(String _Path, int _MaxBytes)
        {
            try
            {
                using (FileStream var_Stream = new FileStream(_Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (var_Stream.Length <= 0 || var_Stream.Length > _MaxBytes)
                    {
                        return null;
                    }

                    using (StreamReader var_Reader = new StreamReader(var_Stream, Encoding.UTF8, true))
                    {
                        return var_Reader.ReadToEnd();
                    }
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Reads the quoted string that follows the quoted key <paramref name="_Key"/>. Works for Valve ACF text and
        /// for a JSON string field. Returns null when the key or the value is missing.
        /// </summary>
        private static String ReadQuotedValue(String _Text, String _Key)
        {
            if (String.IsNullOrEmpty(_Text) || String.IsNullOrEmpty(_Key))
            {
                return null;
            }

            int var_Index = 0;
            int var_Guard = 0;
            while (var_Index < _Text.Length && var_Guard < _Text.Length)
            {
                int var_Before = var_Index;
                String var_Token = ReadNextQuoted(_Text, ref var_Index);
                if (var_Token == null || var_Index == var_Before)
                {
                    return null;
                }

                var_Guard++;
                if (!String.Equals(var_Token, _Key, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return ReadNextQuoted(_Text, ref var_Index);
            }

            return null;
        }

        /// <summary>
        /// Returns true when <paramref name="_Key"/> is followed by a JSON boolean <c>true</c>.
        /// </summary>
        private static bool IsJsonBoolTrue(String _Text, String _Key)
        {
            if (String.IsNullOrEmpty(_Text))
            {
                return false;
            }

            int var_Index = 0;
            int var_Guard = 0;
            while (var_Index < _Text.Length && var_Guard < _Text.Length)
            {
                int var_Before = var_Index;
                String var_Token = ReadNextQuoted(_Text, ref var_Index);
                if (var_Token == null || var_Index == var_Before)
                {
                    return false;
                }

                var_Guard++;
                if (!String.Equals(var_Token, _Key, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int var_Cursor = var_Index;
                while (var_Cursor < _Text.Length && Char.IsWhiteSpace(_Text[var_Cursor]))
                {
                    var_Cursor++;
                }

                if (var_Cursor < _Text.Length && _Text[var_Cursor] == ':')
                {
                    var_Cursor++;
                }

                while (var_Cursor < _Text.Length && Char.IsWhiteSpace(_Text[var_Cursor]))
                {
                    var_Cursor++;
                }

                // A quoted "true" is treated the same as a JSON boolean so an incomplete install is not classified.
                if (var_Cursor < _Text.Length && _Text[var_Cursor] == '"')
                {
                    String var_Quoted = ReadNextQuoted(_Text, ref var_Cursor);
                    return String.Equals(var_Quoted, "true", StringComparison.OrdinalIgnoreCase);
                }

                const String var_True = "true";
                if (var_Cursor + var_True.Length > _Text.Length)
                {
                    return false;
                }

                if (String.Compare(_Text, var_Cursor, var_True, 0, var_True.Length, StringComparison.OrdinalIgnoreCase) != 0)
                {
                    return false;
                }

                int var_End = var_Cursor + var_True.Length;
                return var_End >= _Text.Length || !Char.IsLetter(_Text[var_End]);
            }

            return false;
        }

        private static String ReadNextQuoted(String _Text, ref int _Index)
        {
            while (_Index < _Text.Length && _Text[_Index] != '"')
            {
                _Index++;
            }

            if (_Index >= _Text.Length)
            {
                return null;
            }

            _Index++;
            StringBuilder var_Builder = new StringBuilder();
            while (_Index < _Text.Length)
            {
                char var_Char = _Text[_Index++];
                if (var_Char == '"')
                {
                    return var_Builder.ToString();
                }

                if (var_Char == '\\' && _Index < _Text.Length)
                {
                    char var_Escaped = _Text[_Index++];
                    if (var_Escaped == 'n')
                    {
                        var_Builder.Append('\n');
                    }
                    else if (var_Escaped == 'r')
                    {
                        var_Builder.Append('\r');
                    }
                    else if (var_Escaped == 't')
                    {
                        var_Builder.Append('\t');
                    }
                    else
                    {
                        var_Builder.Append(var_Escaped);
                    }
                }
                else
                {
                    var_Builder.Append(var_Char);
                }
            }

            return null;
        }
    }
}
