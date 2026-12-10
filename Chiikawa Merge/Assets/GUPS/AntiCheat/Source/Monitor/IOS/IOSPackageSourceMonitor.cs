// System
using System;
using System.Collections;
using System.Runtime.InteropServices;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Async;
using GUPS.AntiCheat.Core.Watch;

// GUPS - AntiCheat
using GUPS.AntiCheat.Monitor.IOS.Platform;

namespace GUPS.AntiCheat.Monitor.IOS
{
    /// <summary>
    /// Reports where the iOS app was installed from.
    /// </summary>
    /// <seealso cref="GUPS.AntiCheat.Detector.InstallSource.PackageSourceDetector"/>
    public class IOSPackageSourceMonitor : AMonitor<IIOSStatus>
    {
        // Name
        #region Name

        /// <inheritdoc/>
        public override String Name => "iOS Package Source Monitor";

        #endregion

        // Force Read
        #region Force Read

        /// <summary>
        /// Waits for <see cref="ForceReadAsync"/> for at most <see cref="AMonitor{TWatchedSubject}.ForceReadTimeoutSeconds"/> seconds.
        /// Does not notify observers.
        /// </summary>
        /// <returns>The installation source. A failed unknown source when the read does not finish.</returns>
        public override IWatchedSubject ForceRead()
        {
            return base.ForceRead() ?? Failed();
        }

        /// <inheritdoc/>
        protected override bool WaitForForceRead()
        {
#if UNITY_IOS && !UNITY_EDITOR

            return PumpMainQueue();

#else

            return base.WaitForForceRead();

#endif
        }

        /// <summary>
        /// Requests the installation source and returns a request filled when it finishes. Does not notify observers.
        /// </summary>
        /// <remarks>
        /// On iOS this starts <see cref="Retrieve"/>. <see cref="ForceRead"/> waits until <see cref="SubjectRequest.subject"/>
        /// is set, or until <see cref="AMonitor{TWatchedSubject}.ForceReadTimeoutSeconds"/> seconds pass. Yield the request, or poll
        /// <see cref="SubjectRequest.isDone"/>. Off iOS the request is already done and carries a failed unknown source.
        /// </remarks>
        /// <returns>The read request. <see cref="SubjectRequest.subject"/> is the installation source.</returns>
        public override SubjectRequest ForceReadAsync()
        {
#if UNITY_IOS && !UNITY_EDITOR

            SubjectRequest var_Request = new SubjectRequest();

            this.StartCoroutine(this.Retrieve(var_Request.Complete));

            return var_Request;

#else

            return CompletedRead(Failed());

#endif
        }

        /// <summary>
        /// A failed unknown installation source.
        /// </summary>
        /// <returns>The failed status.</returns>
        private static IOSSourceStatus Failed()
        {
            return new IOSSourceStatus(true, EIOSAppStore.Unknown, null);
        }

#if UNITY_IOS && !UNITY_EDITOR

        /// <summary>
        /// The resolved main-queue pump. Null until the first successful lookup.
        /// </summary>
        private static CFRunLoopRunInMode mainQueuePump;

        /// <summary>
        /// The default run-loop mode passed to <see cref="mainQueuePump"/>.
        /// </summary>
        private static IntPtr mainQueueMode;

        /// <summary>
        /// Runs one slice of the main queue so the native installation-source callback can arrive.
        /// </summary>
        /// <returns><c>false</c> when the queue cannot be pumped.</returns>
        private static bool PumpMainQueue()
        {
            if (pthread_main_np() == 0)
            {
                return false;
            }

            if (mainQueuePump == null)
            {
                IntPtr var_Run = dlsym(new IntPtr(-2), "CFRunLoopRunInMode");
                IntPtr var_Default = dlsym(new IntPtr(-2), "kCFRunLoopDefaultMode");

                if (var_Run == IntPtr.Zero || var_Default == IntPtr.Zero)
                {
                    return false;
                }

                mainQueueMode = Marshal.ReadIntPtr(var_Default);
                mainQueuePump = Marshal.GetDelegateForFunctionPointer<CFRunLoopRunInMode>(var_Run);
            }

            mainQueuePump(mainQueueMode, 0.02d, true);

            return true;
        }

        private delegate int CFRunLoopRunInMode(IntPtr _Mode, double _Seconds, [MarshalAs(UnmanagedType.I1)] bool _ReturnAfterSource);

        [DllImport("libSystem.B.dylib")]
        private static extern int pthread_main_np();

        [DllImport("libSystem.B.dylib")]
        private static extern IntPtr dlsym(IntPtr _Handle, string _Symbol);

#endif

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Requests the installation source and publishes the result.
        /// </summary>
        protected override void OnStart()
        {
            base.OnStart();

#if UNITY_IOS && !UNITY_EDITOR

            this.StartCoroutine(this.Retrieve(this.Notify));

#else

            UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] {0} is only available on iOS devices!", this.Name));

#endif
        }

        #endregion

        // Source
        #region Source

        /// <summary>
        /// Requests the installation source and passes the result to <paramref name="_OnResult"/>.
        /// </summary>
        /// <param name="_OnResult">Receives the installation source.</param>
        /// <returns>A coroutine enumerator.</returns>
        private IEnumerator Retrieve(Action<IWatchedSubject> _OnResult)
        {
            bool var_Delivered = false;

            bool var_Requested = IOSPackageSourceReader.Request((_Kind, _Identifier) =>
            {
                if (var_Delivered)
                {
                    return;
                }

                var_Delivered = true;
                _OnResult(this.Resolve(_Kind, _Identifier));
            });

            if (!var_Requested)
            {
                UnityEngine.Debug.LogWarning("[GUPS][AntiCheat] Could not request the iOS app installation source from the native plugin!");

                _OnResult(Failed());

                yield break;
            }

            float var_Deadline = UnityEngine.Time.realtimeSinceStartup + (float)ForceReadTimeoutSeconds;

            while (!var_Delivered && UnityEngine.Time.realtimeSinceStartup < var_Deadline)
            {
                yield return null;
            }

            if (var_Delivered)
            {
                yield break;
            }

            var_Delivered = true;

            UnityEngine.Debug.LogWarning(String.Format("[GUPS][AntiCheat] Timed out after {0} seconds waiting for the iOS app installation source!", ForceReadTimeoutSeconds));

            _OnResult(Failed());
        }

        /// <summary>
        /// Turns a native answer into an installation source.
        /// </summary>
        /// <param name="_Kind">The kind code, or <c>-1</c> on failure.</param>
        /// <param name="_Identifier">The marketplace bundle identifier, or <c>null</c>.</param>
        /// <returns>The installation source.</returns>
        private IOSSourceStatus Resolve(int _Kind, String _Identifier)
        {
            if (_Kind < 0)
            {
                UnityEngine.Debug.LogWarning("[GUPS][AntiCheat] Could not read the iOS app installation source!");

                return Failed();
            }

            EIOSAppStore var_AppStore = IOSAppStoreHelper.GetStore(_Kind, _Identifier);
            String var_AppStoreIdentifier = IOSAppStoreHelper.GetIdentifier(var_AppStore, _Identifier);

            UnityEngine.Debug.Log(String.Format("[GUPS][AntiCheat] App installation source: '{0}' ({1})", var_AppStoreIdentifier, var_AppStore));

            return new IOSSourceStatus(false, var_AppStore, var_AppStoreIdentifier);
        }

        #endregion
    }
}
