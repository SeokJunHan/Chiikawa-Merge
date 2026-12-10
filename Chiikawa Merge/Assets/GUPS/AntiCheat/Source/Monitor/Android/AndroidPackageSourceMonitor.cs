// System
using System;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Android
{
    /// <summary>
    /// Reports where the Android app was installed from.
    /// </summary>
    /// <seealso cref="GUPS.AntiCheat.Detector.InstallSource.PackageSourceDetector"/>
    public class AndroidPackageSourceMonitor : AMonitor<IAndroidStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Android Package Source Monitor";

        #endregion

        // Force Read
        #region Force Read

        /// <summary>
        /// Reads the installation source again and returns it. Does not notify observers.
        /// </summary>
        /// <returns>The installation source.</returns>
        public override IWatchedSubject ForceRead()
        {
            return this.ReadSource();
        }

        /// <summary>
        /// Reads the installation source.
        /// </summary>
        /// <returns>The installation source, or a failed unknown source off Android.</returns>
        private AndroidSourceStatus ReadSource()
        {
#if UNITY_ANDROID && !UNITY_EDITOR

            bool var_Success = this.TryGetAppStoreSource(out EAndroidAppStore var_AppStore, out String var_AppStoreIdentifier);

            return new AndroidSourceStatus(!var_Success, var_AppStore, var_AppStoreIdentifier);

#else

            return new AndroidSourceStatus(true, EAndroidAppStore.Unknown, null);

#endif
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Reads the installation source and publishes the result.
        /// </summary>
        protected override void OnStart()
        {
            base.OnStart();

#if UNITY_ANDROID && !UNITY_EDITOR

            this.Notify(this.ReadSource());

#else

            UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] {0} is only available on Android devices!", this.Name));

#endif
        }

        #endregion

        // Source
        #region Source

        /// <summary>
        /// Reads the installer package and maps it to a store.
        /// </summary>
        /// <param name="_AppStore">The mapped app store, or <see cref="EAndroidAppStore.Unknown"/> on failure.</param>
        /// <param name="_AppStoreIdentifier">The raw installer package name, or <c>null</c> on failure.</param>
        /// <returns><c>true</c> if the installer package was retrieved; otherwise <c>false</c>.</returns>
        private bool TryGetAppStoreSource(out EAndroidAppStore _AppStore, out String _AppStoreIdentifier)
        {
            try
            {
                using (AndroidJavaClass var_JavaClass = new AndroidJavaClass("com.gups.anticheat.android.store.PackageInstallerReader"))
                {
                    String var_Result = var_JavaClass.CallStatic<String>("getAppStore");

                    if (var_Result == null)
                    {
                        _AppStore = EAndroidAppStore.Unknown;
                        _AppStoreIdentifier = null;

                        return false;
                    }

                    _AppStore = AndroidAppStoreHelper.GetStore(var_Result);
                    _AppStoreIdentifier = var_Result;

                    UnityEngine.Debug.Log(String.Format("[GUPS][AntiCheat] App installation source: '{0}' ({1})", _AppStoreIdentifier, _AppStore));

                    return true;
                }
            }
            catch (Exception var_Exception)
            {
                UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] Could not read the Android app installation source: {0}!", var_Exception));

                _AppStore = EAndroidAppStore.Unknown;
                _AppStoreIdentifier = null;

                return false;
            }
        }

        #endregion
    }
}
