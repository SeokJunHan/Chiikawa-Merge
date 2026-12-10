// System
using System;
using System.Collections.Generic;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor.Android
{
    /// <summary>
    /// Reports the native libraries bundled in the Android app.
    /// </summary>
    /// <seealso cref="AndroidPackageHashMonitor"/>
    public class AndroidPackageLibraryMonitor : AMonitor<IAndroidStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "Android Package Library Monitor";

        #endregion

        // Force Read
        #region Force Read

        /// <summary>
        /// Reads the bundled libraries again and returns them. Does not notify observers.
        /// </summary>
        /// <returns>The bundled libraries.</returns>
        public override IWatchedSubject ForceRead()
        {
            return this.ReadLibraries();
        }

        /// <summary>
        /// Reads the bundled libraries.
        /// </summary>
        /// <returns>The bundled libraries, or a failed empty list off Android.</returns>
        private AndroidLibraryStatus ReadLibraries()
        {
#if UNITY_ANDROID && !UNITY_EDITOR

            bool var_Success = this.TryGetLibraries(out List<String> var_Libraries);

            return new AndroidLibraryStatus(!var_Success, var_Libraries);

#else

            return new AndroidLibraryStatus(true, new List<String>());

#endif
        }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Reads the bundled libraries and publishes the result.
        /// </summary>
        protected override void OnStart()
        {
            base.OnStart();

#if UNITY_ANDROID && !UNITY_EDITOR

            this.Notify(this.ReadLibraries());

#else

            UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] {0} is only available on Android devices!", this.Name));

#endif
        }

        #endregion

        // Library
        #region Library

        /// <summary>
        /// Reads the native libraries bundled in the app.
        /// </summary>
        /// <param name="_Libraries">When the call succeeds, the bundled library names; otherwise an empty list.</param>
        /// <returns><c>true</c> if the list was retrieved; otherwise <c>false</c>.</returns>
        private bool TryGetLibraries(out List<String> _Libraries)
        {
            try
            {
                using (AndroidJavaClass var_JavaClass = new AndroidJavaClass("com.gups.anticheat.android.binary.LibraryReader"))
                {
                    String[] var_Result = var_JavaClass.CallStatic<String[]>("getLibraryNames");

                    if (var_Result == null)
                    {
                        _Libraries = new List<String>();

                        return false;
                    }

                    UnityEngine.Debug.Log(String.Format("[GUPS][AntiCheat] Found package libraries in app: '{0}'", String.Join(", ", var_Result)));

                    _Libraries = new List<String>(var_Result);

                    return true;
                }
            }
            catch (Exception var_Exception)
            {
                UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] Could not read android app libraries: {0}!", var_Exception));

                _Libraries = new List<String>();

                return false;
            }
        }

        #endregion
    }
}
