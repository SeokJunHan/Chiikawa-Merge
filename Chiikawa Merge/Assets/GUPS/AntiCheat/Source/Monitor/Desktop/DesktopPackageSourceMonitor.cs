// System
using System;
using System.IO;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.Desktop.Store;

namespace GUPS.AntiCheat.Monitor.Desktop
{
    /// <summary>
    /// Monitors the installation source (app store) of the running build on desktop and notifies observers with a
    /// <see cref="DesktopSourceStatus"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The lookup is performed once on <see cref="AMonitor{TWatchedSubject}.OnStart"/> and is only available on Windows, macOS, and Linux
    /// players. Steam, the Epic Games Store (official launcher, plus Legendary and the Heroic Games Launcher), and GOG
    /// are recognized on all three. The Microsoft Store, including Xbox Game Pass for PC, is recognized on Windows
    /// only. The Unity editor never classifies: walking up from the project folder can hit an unrelated library.
    /// </para>
    /// <para>
    /// The result is a weak local signal. <see cref="EDesktopAppStore.Unknown"/> is used when no marker matches, more
    /// than one store matches, or a check cannot be completed. This monitor does not decide that the install is
    /// unauthorized. <see cref="GUPS.AntiCheat.Detector.InstallSource.PackageSourceDetector"/> does that.
    /// </para>
    /// </remarks>
    /// <seealso cref="GUPS.AntiCheat.Detector.InstallSource.PackageSourceDetector"/>
    public class DesktopPackageSourceMonitor : AMonitor<IDesktopStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Desktop Package Source Monitor";

        #endregion

        // Force Read
        #region Force Read

        /// <summary>
        /// Classifies the installation source again and returns it. Does not notify observers.
        /// </summary>
        /// <returns>The installation source.</returns>
        public override IWatchedSubject ForceRead()
        {
            return this.ReadSource();
        }

        /// <summary>
        /// Classifies the installation source of the running build.
        /// </summary>
        /// <returns>The installation source, or a failed unknown source off a desktop player.</returns>
        private DesktopSourceStatus ReadSource()
        {
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX) && !UNITY_EDITOR

            bool var_Success = this.TryGetAppStoreSource(out EDesktopAppStore var_AppStore, out String var_AppStoreIdentifier);

            return new DesktopSourceStatus(!var_Success, var_AppStore, var_AppStoreIdentifier);

#else

            return new DesktopSourceStatus(true, EDesktopAppStore.Unknown, String.Empty);

#endif
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Reads the installation source on start and notifies observers with a <see cref="DesktopSourceStatus"/>.
        /// </summary>
        protected override void OnStart()
        {
            base.OnStart();

#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX) && !UNITY_EDITOR

            this.Notify(this.ReadSource());

#else

            UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] {0} is only available on Windows, macOS, and Linux!", this.Name));

#endif
        }

        #endregion

        // Source
        #region Source

        /// <summary>
        /// Tries to classify the install source of the running build and map it to a known <see cref="EDesktopAppStore"/>.
        /// </summary>
        /// <param name="_AppStore">The mapped app store, or <see cref="EDesktopAppStore.Unknown"/> on failure.</param>
        /// <param name="_AppStoreIdentifier">The raw installation-source identifier, or an empty string when nothing matched. Never a full path.</param>
        /// <returns><c>true</c> if the classification pass finished; otherwise <c>false</c>.</returns>
        private bool TryGetAppStoreSource(out EDesktopAppStore _AppStore, out String _AppStoreIdentifier)
        {
            try
            {
                StoreInstallClassification var_Result = StoreInstallClassifier.Classify(
                    ResolveStartDirectory(),
                    MicrosoftStorePackage.IsInstalledFromStore(),
                    EpicManifestLocations.GetCandidateDirectories(),
                    EpicManifestLocations.GetLegendaryInstallFiles());

                _AppStore = var_Result.AppStoreSource;
                _AppStoreIdentifier = var_Result.AppStoreSourceIdentifier ?? String.Empty;

                if (String.IsNullOrEmpty(_AppStoreIdentifier))
                {
                    UnityEngine.Debug.Log(String.Format("[GUPS][AntiCheat] App installation source: '{0}'", _AppStore));
                }
                else
                {
                    UnityEngine.Debug.Log(String.Format("[GUPS][AntiCheat] App installation source: '{0}' ({1})", _AppStoreIdentifier, _AppStore));
                }

                return true;
            }
            catch (Exception var_Exception)
            {
                UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] Could not read the desktop app installation source: {0}!", var_Exception.Message));

                _AppStore = EDesktopAppStore.Unknown;
                _AppStoreIdentifier = String.Empty;

                return false;
            }
        }

        /// <summary>
        /// Directory that contains the running executable. On macOS this is the <c>MacOS</c> directory inside the
        /// app bundle when the process path can be read, otherwise <see cref="Application.dataPath"/> (<c>Contents</c>).
        /// Returns null when the directory cannot be resolved.
        /// </summary>
        /// <returns>The start directory, or null.</returns>
        private static String ResolveStartDirectory()
        {
            String var_ProcessDirectory = TryGetProcessDirectory();
            if (!String.IsNullOrEmpty(var_ProcessDirectory))
            {
                return var_ProcessDirectory;
            }

            try
            {
                String var_DataPath = Application.dataPath;
                if (String.IsNullOrEmpty(var_DataPath))
                {
                    return null;
                }

#if UNITY_STANDALONE_OSX
                return var_DataPath;
#else
                return Path.GetDirectoryName(var_DataPath);
#endif
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Reads the current process executable directory. Returns null when the host refuses the query.
        /// </summary>
        /// <returns>The executable directory, or null.</returns>
        private static String TryGetProcessDirectory()
        {
            try
            {
                String var_Path = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                if (String.IsNullOrEmpty(var_Path))
                {
                    return null;
                }

                return Path.GetDirectoryName(var_Path);
            }
            catch (Exception)
            {
                return null;
            }
        }

        #endregion
    }
}
