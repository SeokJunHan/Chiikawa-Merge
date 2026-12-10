// System
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Unity
using UnityEngine;

namespace GUPS.AntiCheat.Monitor.IOS.Platform
{
    /// <summary>
    /// Calls the native iOS installation-source reader.
    /// </summary>
    internal static class IOSPackageSourceReader
    {
        /// <summary>
        /// Native callback: request id, kind, and marketplace identifier.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void NativeCallback(int _RequestId, int _Kind, IntPtr _Identifier);

#if UNITY_IOS && !UNITY_EDITOR

        /// <summary>
        /// Requests the installation source.
        /// </summary>
        [DllImport("__Internal", CallingConvention = CallingConvention.Cdecl, EntryPoint = "GupsAntiCheat_RequestAppSource")]
        private static extern int GupsAntiCheat_RequestAppSource(int _RequestId, NativeCallback _Callback);

#else

        /// <summary>
        /// Used off iOS. Always rejects the request.
        /// </summary>
        private static int GupsAntiCheat_RequestAppSource(int _RequestId, NativeCallback _Callback)
        {
            return -1;
        }

#endif

        /// <summary>
        /// Keeps the callback alive for the native side.
        /// </summary>
        private static readonly NativeCallback callback = OnNativeResult;

        /// <summary>
        /// Guards <see cref="pending"/> and <see cref="nextRequestId"/>.
        /// </summary>
        private static readonly object sync = new object();

        /// <summary>
        /// The managed continuations waiting for a native answer, keyed by request id.
        /// </summary>
        private static readonly Dictionary<int, Action<int, String>> pending = new Dictionary<int, Action<int, String>>();

        /// <summary>
        /// The next request id handed to the native side.
        /// </summary>
        private static int nextRequestId = 1;

        /// <summary>
        /// Requests the installation source from the native reader.
        /// </summary>
        /// <param name="_OnResult">Invoked once on the main thread with the kind code and the marketplace bundle identifier (may be <c>null</c>).</param>
        /// <returns><c>true</c> if the native side accepted the request and will call back; otherwise <c>false</c>.</returns>
        public static bool Request(Action<int, String> _OnResult)
        {
            if (_OnResult == null)
            {
                throw new ArgumentNullException(nameof(_OnResult));
            }

            int var_RequestId;

            lock (sync)
            {
                var_RequestId = nextRequestId++;
                pending[var_RequestId] = _OnResult;
            }

            try
            {
                int var_Status = GupsAntiCheat_RequestAppSource(var_RequestId, callback);

                if (var_Status != 0)
                {
                    Forget(var_RequestId);

                    return false;
                }

                return true;
            }
            catch (Exception var_Exception)
            {
                Debug.LogWarning(String.Format("[GUPS][AntiCheat] IOSPackageSourceReader could not invoke native plugin: {0}", var_Exception.Message));

                Forget(var_RequestId);

                return false;
            }
        }

        /// <summary>
        /// Drops the continuation registered for the given request id.
        /// </summary>
        /// <param name="_RequestId">The request id to forget.</param>
        private static void Forget(int _RequestId)
        {
            lock (sync)
            {
                pending.Remove(_RequestId);
            }
        }

        /// <summary>
        /// Receives the native result and copies the identifier.
        /// </summary>
        /// <param name="_RequestId">The request id echoed back by the native side.</param>
        /// <param name="_Kind">The kind code (see <see cref="EIOSAppStore"/>), or <c>-1</c> on failure.</param>
        /// <param name="_Identifier">The marketplace bundle identifier, or <see cref="IntPtr.Zero"/>.</param>
        [AOT.MonoPInvokeCallback(typeof(NativeCallback))]
        private static void OnNativeResult(int _RequestId, int _Kind, IntPtr _Identifier)
        {
            String var_Identifier = _Identifier != IntPtr.Zero ? Marshal.PtrToStringAnsi(_Identifier) : null;

            Action<int, String> var_OnResult;

            lock (sync)
            {
                if (!pending.TryGetValue(_RequestId, out var_OnResult))
                {
                    return;
                }

                pending.Remove(_RequestId);
            }

            try
            {
                var_OnResult(_Kind, var_Identifier);
            }
            catch (Exception var_Exception)
            {
                Debug.LogException(var_Exception);
            }
        }
    }
}
