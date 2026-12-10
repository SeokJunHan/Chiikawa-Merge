// System
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace GUPS.AntiCheat.Detector.Desktop
{
    /// <summary>
    /// Cross-process lock that identifies one running copy of a game on this machine.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The token is a short hash of the company and product name, so two directories of the same game contend and
    /// two different games do not. The install folder and the version are not part of the token.
    /// </para>
    /// <para>
    /// Windows uses a named mutex. macOS and Linux use a non-blocking exclusive <c>flock</c> on a file under
    /// <c>/tmp</c>. <c>FileShare.None</c> is not the lock: the Mono file stream ignores share flags on Unix.
    /// The rendezvous file is left in place. Deleting it would let a second process lock a new file while this
    /// process still holds the old one.
    /// </para>
    /// <para>
    /// Ownership is per process. A second caller in this process, with its own owner id, observes the lock this
    /// process already holds. The native lock is released when every owner has released, on
    /// <see cref="ReleaseAll"/>, or when the process exits. A failure to create the lock is not evidence that
    /// another copy is running.
    /// </para>
    /// </remarks>
    internal static class InstanceLock
    {
        // Result
        #region Result

        /// <summary>
        /// Outcome of <see cref="TryAcquire(String)"/>.
        /// </summary>
        internal enum AcquireResult
        {
            /// <summary>
            /// This process took the lock.
            /// </summary>
            Acquired = 0,

            /// <summary>
            /// This process already holds the lock. A second caller in the same process is not another copy.
            /// </summary>
            AlreadyHeld = 1,

            /// <summary>
            /// Another process holds the lock.
            /// </summary>
            HeldByAnotherProcess = 2,

            /// <summary>
            /// The lock could not be created. This is not evidence of another copy.
            /// </summary>
            Unavailable = 3,
        }

        #endregion

        // Token
        #region Token

        /// <summary>
        /// Builds the lock token for a company and product name. Null and empty names still produce a token.
        /// The same pair always produces the same token. A different product produces a different token.
        /// </summary>
        /// <param name="_Company">Company name. May be <c>null</c>.</param>
        /// <param name="_Product">Product name. May be <c>null</c>.</param>
        /// <returns>Sixteen lowercase hex characters.</returns>
        internal static String BuildToken(String _Company, String _Product)
        {
            String var_Payload = (_Company ?? String.Empty) + "\n" + (_Product ?? String.Empty);
            byte[] var_Hash;
            using (SHA256 var_Sha = SHA256.Create())
            {
                var_Hash = var_Sha.ComputeHash(Encoding.UTF8.GetBytes(var_Payload));
            }

            StringBuilder var_Builder = new StringBuilder(16);
            for (int var_Index = 0; var_Index < 8; var_Index++)
            {
                var_Builder.Append(var_Hash[var_Index].ToString("x2"));
            }

            return var_Builder.ToString();
        }

        /// <summary>
        /// Unix rendezvous path for <paramref name="_Token"/>. The file is shared by every user on the machine.
        /// </summary>
        /// <param name="_Token">Token from <see cref="BuildToken"/>.</param>
        /// <returns>The absolute lock path.</returns>
        internal static String RendezvousPath(String _Token)
        {
            return "/tmp/gups-anticheat-instance-" + (_Token ?? String.Empty) + ".lock";
        }

        /// <summary>
        /// Windows mutex name for <paramref name="_Token"/>.
        /// </summary>
        /// <param name="_Token">Token from <see cref="BuildToken"/>.</param>
        /// <param name="_Global">When <c>true</c>, the name is visible to every session. Otherwise it is this session.</param>
        /// <returns>The mutex name.</returns>
        internal static String MutexName(String _Token, bool _Global)
        {
            return (_Global ? "Global\\" : "Local\\") + "GUPS.AntiCheat.Instance." + (_Token ?? String.Empty);
        }

        #endregion

        // State
        #region State

        /// <summary>
        /// Serializes acquire and release so the owner set and the native handle stay in step.
        /// </summary>
        private static readonly object gate = new object();

        /// <summary>
        /// Owner ids that currently rely on the lock this process holds.
        /// </summary>
        private static readonly HashSet<String> owners = new HashSet<String>();

        /// <summary>
        /// Token this process holds, or <c>null</c> when it holds nothing.
        /// </summary>
        private static String heldToken;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        /// <summary>
        /// Mutex name actually opened, or <c>null</c> when this process holds nothing.
        /// </summary>
        private static String heldMutexName;

        /// <summary>
        /// Open Windows mutex, or <c>null</c> when this process holds nothing.
        /// </summary>
        private static System.Threading.Mutex heldMutex;
#else
        /// <summary>
        /// Open Unix rendezvous stream, or <c>null</c> when this process holds nothing.
        /// </summary>
        private static FileStream heldStream;
#endif

        /// <summary>
        /// Reason the last acquire returned <see cref="AcquireResult.Unavailable"/>, or <c>null</c>.
        /// </summary>
        internal static String LastFailure { get; private set; }

        /// <summary>
        /// Mutex name this process opened, or <c>null</c> when it does not hold a mutex.
        /// </summary>
        internal static String HeldMutexName
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                return heldMutexName;
#else
                return null;
#endif
            }
        }

        #endregion

        // Acquire
        #region Acquire

        /// <summary>
        /// Takes the lock for <paramref name="_Token"/> on behalf of the default owner.
        /// </summary>
        /// <param name="_Token">Token from <see cref="BuildToken"/>.</param>
        /// <returns>Whether this process owns the lock, another process owns it, or the lock could not be created.</returns>
        internal static AcquireResult TryAcquire(String _Token)
        {
            return TryAcquire(_Token, "default");
        }

        /// <summary>
        /// Takes the lock for <paramref name="_Token"/> on behalf of <paramref name="_OwnerId"/>.
        /// </summary>
        /// <param name="_Token">Token from <see cref="BuildToken"/>.</param>
        /// <param name="_OwnerId">Caller id. A repeated call with the same id does not add another hold.</param>
        /// <returns>Whether this process owns the lock, another process owns it, or the lock could not be created.</returns>
        internal static AcquireResult TryAcquire(String _Token, String _OwnerId)
        {
            if (String.IsNullOrEmpty(_Token) || String.IsNullOrEmpty(_OwnerId))
            {
                LastFailure = "The instance lock token or owner is empty.";
                return AcquireResult.Unavailable;
            }

            lock (gate)
            {
                if (owners.Contains(_OwnerId) && heldToken == _Token)
                {
                    LastFailure = null;
                    return AcquireResult.AlreadyHeld;
                }

                if (owners.Count > 0 && heldToken == _Token)
                {
                    owners.Add(_OwnerId);
                    LastFailure = null;
                    return AcquireResult.AlreadyHeld;
                }

                if (owners.Count > 0)
                {
                    ReleaseAllUnlocked();
                }

                AcquireResult var_Result = AcquireNative(_Token);
                if (var_Result != AcquireResult.Acquired)
                {
                    return var_Result;
                }

                heldToken = _Token;
                owners.Add(_OwnerId);
                LastFailure = null;
                return AcquireResult.Acquired;
            }
        }

        /// <summary>
        /// Drops the default owner's hold. The native lock is released when no owners remain.
        /// </summary>
        internal static void Release()
        {
            Release("default");
        }

        /// <summary>
        /// Drops one owner's hold. The native lock is released when no owners remain.
        /// </summary>
        /// <param name="_OwnerId">Caller id passed to <see cref="TryAcquire(String, String)"/>.</param>
        internal static void Release(String _OwnerId)
        {
            if (String.IsNullOrEmpty(_OwnerId))
            {
                return;
            }

            lock (gate)
            {
                owners.Remove(_OwnerId);
                if (owners.Count == 0)
                {
                    ReleaseNative();
                }
            }
        }

        /// <summary>
        /// Drops every hold and releases the native lock. Used when the process is quitting or the domain reloads.
        /// </summary>
        internal static void ReleaseAll()
        {
            lock (gate)
            {
                ReleaseAllUnlocked();
            }
        }

        /// <summary>
        /// Drops every hold. Caller must already hold <see cref="gate"/>.
        /// </summary>
        private static void ReleaseAllUnlocked()
        {
            owners.Clear();
            ReleaseNative();
        }

        #endregion

        // Native
        #region Native

        /// <summary>
        /// Opens the platform lock for <paramref name="_Token"/>.
        /// </summary>
        /// <param name="_Token">Token from <see cref="BuildToken"/>.</param>
        /// <returns><see cref="AcquireResult.Acquired"/>, <see cref="AcquireResult.HeldByAnotherProcess"/>, or <see cref="AcquireResult.Unavailable"/>.</returns>
        private static AcquireResult AcquireNative(String _Token)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            return AcquireMutex(_Token);
#else
            return AcquireFlock(_Token);
#endif
        }

        /// <summary>
        /// Closes the platform lock. Does not delete the Unix rendezvous file.
        /// </summary>
        private static void ReleaseNative()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (heldMutex != null)
            {
                try
                {
                    heldMutex.ReleaseMutex();
                }
                catch (ApplicationException)
                {
                    // This thread does not own the mutex. Closing the handle is enough.
                }

                try
                {
                    heldMutex.Dispose();
                }
                catch (Exception)
                {
                    // The process is dropping the lock. A dispose failure must not escape.
                }

                heldMutex = null;
            }

            heldMutexName = null;
#else
            if (heldStream != null)
            {
                try
                {
                    UnlockFlock(heldStream);
                }
                catch (Exception)
                {
                    // Closing the stream releases the flock as well.
                }

                try
                {
                    heldStream.Dispose();
                }
                catch (Exception)
                {
                    // The process is dropping the lock. A dispose failure must not escape.
                }

                heldStream = null;
            }
#endif
            heldToken = null;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        /// <summary>
        /// Takes a named mutex. A global name is tried first so another session on this machine is visible.
        /// When the OS denies that name, the current session is used instead. Denial is not a detection.
        /// </summary>
        /// <param name="_Token">Token from <see cref="BuildToken"/>.</param>
        /// <returns>Whether this process owns the mutex, another process owns it, or it could not be opened.</returns>
        private static AcquireResult AcquireMutex(String _Token)
        {
            System.Threading.Mutex var_Mutex = null;
            String var_Name = MutexName(_Token, true);

            try
            {
                try
                {
                    var_Mutex = new System.Threading.Mutex(false, var_Name);
                }
                catch (UnauthorizedAccessException)
                {
                    var_Name = MutexName(_Token, false);
                    var_Mutex = new System.Threading.Mutex(false, var_Name);
                }
                catch (System.Threading.WaitHandleCannotBeOpenedException)
                {
                    var_Name = MutexName(_Token, false);
                    var_Mutex = new System.Threading.Mutex(false, var_Name);
                }

                try
                {
                    if (!var_Mutex.WaitOne(0))
                    {
                        var_Mutex.Dispose();
                        LastFailure = null;
                        return AcquireResult.HeldByAnotherProcess;
                    }
                }
                catch (System.Threading.AbandonedMutexException)
                {
                    // The previous owner crashed. This process now owns the mutex and does not report that crash.
                }

                heldMutex = var_Mutex;
                heldMutexName = var_Name;
                return AcquireResult.Acquired;
            }
            catch (Exception var_Exception)
            {
                if (var_Mutex != null)
                {
                    try
                    {
                        var_Mutex.Dispose();
                    }
                    catch (Exception)
                    {
                        // The failed mutex is being discarded.
                    }
                }

                LastFailure = var_Exception.Message;
                return AcquireResult.Unavailable;
            }
        }
#else
        /// <summary>
        /// Takes a non-blocking exclusive flock. The file mode is widened so another user on this machine can
        /// contend for the same file. A permission or libc failure is not a detection.
        /// </summary>
        /// <param name="_Token">Token from <see cref="BuildToken"/>.</param>
        /// <returns>Whether this process owns the flock, another process owns it, or it could not be opened.</returns>
        private static AcquireResult AcquireFlock(String _Token)
        {
            String var_Path = RendezvousPath(_Token);
            FileStream var_Stream = null;

            try
            {
                var_Stream = new FileStream(var_Path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite);
                TryWidenPermissions(var_Path);

                int var_Error = LockFlock(var_Stream);
                if (var_Error == 0)
                {
                    heldStream = var_Stream;
                    return AcquireResult.Acquired;
                }

                var_Stream.Dispose();
                var_Stream = null;

                if (var_Error == 11 || var_Error == 35)
                {
                    LastFailure = null;
                    return AcquireResult.HeldByAnotherProcess;
                }

                LastFailure = "flock failed with error " + var_Error + ".";
                return AcquireResult.Unavailable;
            }
            catch (Exception var_Exception)
            {
                if (var_Stream != null)
                {
                    try
                    {
                        var_Stream.Dispose();
                    }
                    catch (Exception)
                    {
                        // The failed stream is being discarded.
                    }
                }

                LastFailure = var_Exception.Message;
                return AcquireResult.Unavailable;
            }
        }

#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
        private const String LibC = "libSystem.B.dylib";
#else
        private const String LibC = "libc";
#endif

        /// <summary>
        /// Exclusive, non-blocking flock operation.
        /// </summary>
        private const int LockExclusiveNonBlocking = 2 | 4;

        /// <summary>
        /// Unlock flock operation.
        /// </summary>
        private const int LockUnlock = 8;

        /// <summary>
        /// Mode 0666, so users other than the creator can open the rendezvous file and contend for it.
        /// </summary>
        private const int WorldReadWrite = 438;

        /// <summary>
        /// Applies or releases an flock on the open stream.
        /// </summary>
        /// <param name="_Stream">Open rendezvous stream.</param>
        /// <param name="_Operation">flock operation flags.</param>
        /// <returns>Zero on success, otherwise the errno.</returns>
        private static int Flock(FileStream _Stream, int _Operation)
        {
            bool var_Added = false;
            try
            {
                _Stream.SafeFileHandle.DangerousAddRef(ref var_Added);
                int var_Fd = _Stream.SafeFileHandle.DangerousGetHandle().ToInt32();
                for (int var_Attempt = 0; var_Attempt < 8; var_Attempt++)
                {
                    if (NativeFlock(var_Fd, _Operation) == 0)
                    {
                        return 0;
                    }

                    int var_Error = Marshal.GetLastWin32Error();
                    if (var_Error != 4)
                    {
                        return var_Error == 0 ? -1 : var_Error;
                    }
                }

                return -1;
            }
            finally
            {
                if (var_Added)
                {
                    _Stream.SafeFileHandle.DangerousRelease();
                }
            }
        }

        /// <summary>
        /// Takes the exclusive non-blocking flock.
        /// </summary>
        /// <param name="_Stream">Open rendezvous stream.</param>
        /// <returns>Zero when this process owns the lock, otherwise the errno.</returns>
        private static int LockFlock(FileStream _Stream)
        {
            return Flock(_Stream, LockExclusiveNonBlocking);
        }

        /// <summary>
        /// Releases the flock. Closing the stream releases it as well.
        /// </summary>
        /// <param name="_Stream">Open rendezvous stream.</param>
        private static void UnlockFlock(FileStream _Stream)
        {
            Flock(_Stream, LockUnlock);
        }

        /// <summary>
        /// Best-effort chmod to 0666. A failure leaves the creator's own lock working.
        /// </summary>
        /// <param name="_Path">Rendezvous path.</param>
        private static void TryWidenPermissions(String _Path)
        {
            try
            {
                NativeChmod(_Path, WorldReadWrite);
            }
            catch (Exception)
            {
                // Another user may be unable to open the file. This process can still lock it.
            }
        }

        /// <summary>
        /// libc or libSystem flock.
        /// </summary>
        /// <param name="_Fd">Open file descriptor.</param>
        /// <param name="_Operation">flock operation flags.</param>
        /// <returns>Zero on success, -1 on failure.</returns>
        [DllImport(LibC, EntryPoint = "flock", SetLastError = true)]
        private static extern int NativeFlock(int _Fd, int _Operation);

        /// <summary>
        /// libc or libSystem chmod.
        /// </summary>
        /// <param name="_Path">File path.</param>
        /// <param name="_Mode">Permission bits.</param>
        /// <returns>Zero on success, -1 on failure.</returns>
        [DllImport(LibC, EntryPoint = "chmod", SetLastError = true)]
        private static extern int NativeChmod(String _Path, int _Mode);
#endif

        #endregion
    }
}
