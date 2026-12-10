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
    /// Reports the signing fingerprint of the installed Android app.
    /// </summary>
    /// <seealso cref="AndroidPackageHashMonitor"/>
    public class AndroidPackageFingerprintMonitor : AMonitor<IAndroidStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Android Package Fingerprint Monitor";

        #endregion

        // Force Read
        #region Force Read

        /// <summary>
        /// Computes the signing fingerprint again and returns it. Does not notify observers.
        /// </summary>
        /// <returns>The signing fingerprint.</returns>
        public override IWatchedSubject ForceRead()
        {
            return this.ReadFingerprint();
        }

        /// <summary>
        /// Computes the signing fingerprint.
        /// </summary>
        /// <returns>The signing fingerprint, or a failed status off Android.</returns>
        private AndroidFingerprintStatus ReadFingerprint()
        {
            String var_Algorithm = HashHelper.GetName(this.GetAlgorithm());

#if UNITY_ANDROID && !UNITY_EDITOR

            bool var_Success = this.TryGetFingerprint(var_Algorithm, out String var_Fingerprint);

            return new AndroidFingerprintStatus(!var_Success, var_Algorithm, var_Fingerprint);

#else

            return new AndroidFingerprintStatus(true, var_Algorithm, null);

#endif
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Computes the signing fingerprint and publishes the result.
        /// </summary>
        protected override void OnStart()
        {
            base.OnStart();

#if UNITY_ANDROID && !UNITY_EDITOR

            this.Notify(this.ReadFingerprint());

#else

            UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] {0} is only available on Android devices!", this.Name));

#endif
        }

        #endregion

        // Fingerprint
        #region Fingerprint

        /// <summary>
        /// Reads the hash algorithm, or SHA-256 when settings are missing.
        /// </summary>
        /// <returns>The hash algorithm to use.</returns>
        private EHashAlgorithm GetAlgorithm()
        {
            return GlobalSettings.Instance?.Android_AppFingerprintAlgorithm ?? EHashAlgorithm.SHA256;
        }

        /// <summary>
        /// Reads the signing fingerprint of the installed app.
        /// </summary>
        /// <param name="_Algorithm">The algorithm name passed to the Java helper.</param>
        /// <param name="_Fingerprint">When the call succeeds, the hex-encoded fingerprint; otherwise <c>null</c>.</param>
        /// <returns><c>true</c> if the fingerprint was retrieved; otherwise <c>false</c>.</returns>
        private bool TryGetFingerprint(String _Algorithm, out String _Fingerprint)
        {
            try
            {
                using (AndroidJavaClass var_JavaClass = new AndroidJavaClass("com.gups.anticheat.android.signature.SignatureReader"))
                {
                    String var_Result = var_JavaClass.CallStatic<String>("getSigningSignature", _Algorithm);

                    if (var_Result == null)
                    {
                        _Fingerprint = null;

                        return false;
                    }

                    UnityEngine.Debug.Log(String.Format("[GUPS][AntiCheat] Calculated app signature: '{0}'", var_Result));

                    _Fingerprint = var_Result;

                    return true;
                }
            }
            catch (Exception var_Exception)
            {
                UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] Could not read android fingerprint / signature: {0}!", var_Exception));

                _Fingerprint = null;

                return false;
            }
        }

        #endregion
    }
}
