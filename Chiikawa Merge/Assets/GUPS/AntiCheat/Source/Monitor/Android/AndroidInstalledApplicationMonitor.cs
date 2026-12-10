// System
using System;
using System.Collections.Generic;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Settings;

namespace GUPS.AntiCheat.Monitor.Android
{
    /// <summary>
    /// Reports blacklisted apps installed on the Android device.
    /// </summary>
    /// <remarks>
    /// The list is read when the monitor starts. When <see cref="RecheckOnResume"/> is on, it is read again on the first update after the app resumes from pause.
    /// </remarks>
    /// <seealso cref="AndroidPackageHashMonitor"/>
    public class AndroidInstalledApplicationMonitor : AMonitor<IAndroidStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Android Installed Applications Monitor";

        #endregion

        // Resume
        #region Resume

        /// <summary>
        /// Whether the blacklist is read again after the app returns from pause (Default: false).
        /// </summary>
        [SerializeField]
        [Header("Resume - Settings")]
        [Tooltip("Reads the blacklisted apps again on the first update after the app resumes from pause. While off, the list is read only when the monitor starts (Default: false).")]
        private bool recheckOnResume = false;

        /// <summary>
        /// Gets a value indicating whether the blacklist is read again after the app resumes.
        /// </summary>
        public bool RecheckOnResume => this.recheckOnResume;

        /// <summary>
        /// A resume happened and the next update should read the blacklist.
        /// </summary>
        private bool recheckPending;

        #endregion

        // Force Read
        #region Force Read

        /// <summary>
        /// Reads the blacklisted apps again and returns them. Does not notify observers.
        /// </summary>
        /// <returns>The matching installed apps.</returns>
        public override IWatchedSubject ForceRead()
        {
            return this.ReadApplications();
        }

        /// <summary>
        /// Reads the blacklisted apps that are installed.
        /// </summary>
        /// <returns>The matching installed apps, or a failed empty list off Android.</returns>
        private AndroidInstalledApplicationStatus ReadApplications()
        {
#if UNITY_ANDROID && !UNITY_EDITOR

            bool var_Success = this.TryGetInstalledApplications(out List<String> var_Applications, this.GetAppPackagesToFind());

            return new AndroidInstalledApplicationStatus(!var_Success, var_Applications);

#else

            return new AndroidInstalledApplicationStatus(true, new List<String>());

#endif
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Reads the blacklisted apps and publishes the result.
        /// </summary>
        protected override void OnStart()
        {
            base.OnStart();

#if UNITY_ANDROID && !UNITY_EDITOR

            this.Notify(this.ReadApplications());

#else

            UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] {0} is only available on Android devices!", this.Name));

#endif
        }

        /// <summary>
        /// Reads the blacklist again when a resume was stored and recheck is enabled.
        /// </summary>
        protected override void OnUpdate()
        {
            if (!this.recheckPending)
            {
                return;
            }

            this.recheckPending = false;

            if (!this.recheckOnResume)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR

            this.Notify(this.ReadApplications());

#endif
        }

        /// <summary>
        /// Stores a resume so the next update can read the blacklist.
        /// </summary>
        /// <param name="_Pause"><c>true</c> when the application is paused; <c>false</c> when it resumes.</param>
        private void OnApplicationPause(bool _Pause)
        {
            if (_Pause || !this.recheckOnResume || !this.IsStarted || this.IsPaused || !this.IsActive)
            {
                return;
            }

            this.recheckPending = true;
        }

        #endregion

        // Application
        #region Application

        /// <summary>
        /// Reads the blacklist of package names.
        /// </summary>
        /// <returns>The blacklisted package names, or an empty list if no global settings are available.</returns>
        private List<String> GetAppPackagesToFind()
        {
            return GlobalSettings.Instance?.Android_BlacklistedApplications ?? new List<String>();
        }

        /// <summary>
        /// Reads the installed packages that match the blacklist.
        /// </summary>
        /// <param name="_FoundApplications">When the call succeeds, the matching installed package names; otherwise an empty list.</param>
        /// <param name="_SearchApplications">The blacklisted package names to look up on the device.</param>
        /// <returns><c>true</c> if the lookup succeeded; otherwise <c>false</c>.</returns>
        private bool TryGetInstalledApplications(out List<String> _FoundApplications, List<String> _SearchApplications)
        {
            try
            {
                using (AndroidJavaClass var_JavaClass = new AndroidJavaClass("com.gups.anticheat.android.app.ApplicationReader"))
                {
                    String[] var_Result = var_JavaClass.CallStatic<String[]>("getSpecificInstalledAppPackages", (object)_SearchApplications.ToArray());

                    if (var_Result == null)
                    {
                        _FoundApplications = new List<String>();

                        return false;
                    }

                    UnityEngine.Debug.Log(String.Format("[GUPS][AntiCheat] Found installed applications: '{0}'", String.Join(", ", var_Result)));

                    _FoundApplications = new List<String>(var_Result);

                    return true;
                }
            }
            catch (Exception var_Exception)
            {
                UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] Could not read android applications: {0}!", var_Exception));

                _FoundApplications = new List<String>();

                return false;
            }
        }

        #endregion
    }
}
