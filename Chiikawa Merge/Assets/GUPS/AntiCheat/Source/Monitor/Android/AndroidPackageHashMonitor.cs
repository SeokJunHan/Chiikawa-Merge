// System
using System;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Hash;
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Settings;

namespace GUPS.AntiCheat.Monitor.Android
{
    /// <summary>
    /// Reports the hash of the installed Android app.
    /// </summary>
    /// <seealso cref="AndroidHashStatus"/>
    /// <seealso cref="GUPS.AntiCheat.AntiCheatMonitor"/>
    public class AndroidPackageHashMonitor : AMonitor<IAndroidStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Android Package Hash Monitor";

        #endregion

        // Force Read
        #region Force Read

        /// <summary>
        /// Computes the app hash again and returns it. Does not notify observers.
        /// </summary>
        /// <returns>The app hash.</returns>
        public override IWatchedSubject ForceRead()
        {
            return this.ReadHash();
        }

        /// <summary>
        /// Computes the app hash.
        /// </summary>
        /// <returns>The app hash, or a failed status off Android.</returns>
        private AndroidHashStatus ReadHash()
        {
            String var_Algorithm = HashHelper.GetName(this.GetAlgorithm());

#if UNITY_ANDROID && !UNITY_EDITOR

            bool var_Success = this.TryGetHash(var_Algorithm, out String var_Hash);

            return new AndroidHashStatus(!var_Success, var_Algorithm, var_Hash);

#else

            return new AndroidHashStatus(true, var_Algorithm, null);

#endif
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Computes the app hash and publishes the result.
        /// </summary>
        protected override void OnStart()
        {
            base.OnStart();

#if UNITY_ANDROID && !UNITY_EDITOR

            this.Notify(this.ReadHash());

#else

            UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] {0} is only available on Android devices!", this.Name));

#endif
        }

        #endregion

        // Hash
        #region Hash

        /// <summary>
        /// Reads the hash algorithm, or SHA-256 when settings are missing.
        /// </summary>
        /// <returns>The hash algorithm to use.</returns>
        private EHashAlgorithm GetAlgorithm()
        {
            return GlobalSettings.Instance?.Android_AppFingerprintAlgorithm ?? EHashAlgorithm.SHA256;
        }

        /// <summary>
        /// Reads the hash of the installed app.
        /// </summary>
        /// <param name="_Algorithm">The algorithm name passed to the Java helper.</param>
        /// <param name="_Hash">When the call succeeds, the hex-encoded app hash; otherwise <c>null</c>.</param>
        /// <returns><c>true</c> if the hash was retrieved; otherwise <c>false</c>.</returns>
        private bool TryGetHash(String _Algorithm, out String _Hash)
        {
            try
            {
                using (AndroidJavaClass var_JavaClass = new AndroidJavaClass("com.gups.anticheat.android.hash.HashReader"))
                {
                    String var_Result = var_JavaClass.CallStatic<String>("getAppHash", _Algorithm);

                    if (var_Result == null)
                    {
                        _Hash = null;

                        return false;
                    }

                    UnityEngine.Debug.Log(String.Format("[GUPS][AntiCheat] Calculated app hash: '{0}'", var_Result));

                    _Hash = var_Result;

                    return true;
                }
            }
            catch (Exception var_Exception)
            {
                UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] Could not read android app hash: {0}!", var_Exception));

                _Hash = null;

                return false;
            }
        }

        #endregion
    }
}
