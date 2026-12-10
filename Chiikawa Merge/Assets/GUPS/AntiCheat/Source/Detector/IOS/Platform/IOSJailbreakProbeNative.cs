// System
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Unity
using UnityEngine;

namespace GUPS.AntiCheat.Detector.IOS.Platform
{
    /// <summary>
    /// Calls the bundled iOS jailbreak plugin.
    /// </summary>
    internal sealed class IOSJailbreakProbeNative : IIOSJailbreakProbe
    {
        /// <summary>
        /// Maximum hits returned by one scan.
        /// </summary>
        private const int MaxHits = 32;

        /// <summary>
        /// One native hit. Must match the native struct.
        /// </summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct NativeHit
        {
            public int Type;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string Evidence;
        }

        /// <summary>
        /// Lists passed to the native scan.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeConfig
        {
            public IntPtr UrlSchemes;
            public IntPtr SuspiciousPaths;
            public IntPtr SuspiciousDylibs;
            public IntPtr DyldAllowedPrefixes;
        }

#if UNITY_IOS && !UNITY_EDITOR

        /// <summary>
        /// Calls the native jailbreak scan.
        /// </summary>
        [DllImport("__Internal", CallingConvention = CallingConvention.Cdecl, EntryPoint = "GupsAntiCheat_ScanJailbreak")]
        private static extern int GupsAntiCheat_ScanJailbreak(int enableUrlSchemes,
                                                              int enableSuspiciousPaths,
                                                              int enableSandboxViolation,
                                                              int enableDyldInjection,
                                                              int enableSuspiciousDylibs,
                                                              ref NativeConfig config,
                                                              [Out] NativeHit[] outHits,
                                                              int maxHits);

#else

        /// <summary>
        /// Used off iOS. Always returns no hits.
        /// </summary>
        private static int GupsAntiCheat_ScanJailbreak(int enableUrlSchemes,
                                                      int enableSuspiciousPaths,
                                                      int enableSandboxViolation,
                                                      int enableDyldInjection,
                                                      int enableSuspiciousDylibs,
                                                      ref NativeConfig config,
                                                      NativeHit[] outHits,
                                                      int maxHits)
        {
            return 0;
        }

#endif

        /// <inheritdoc/>
        public string Name => "iOS-Native";

        /// <inheritdoc/>
        public IReadOnlyList<IOSJailbreakDetectionStatus> Scan(bool _DetectUrlSchemes,
                                                               bool _DetectSuspiciousPaths,
                                                               bool _DetectSandboxViolation,
                                                               bool _DetectDyldInjection,
                                                               bool _DetectSuspiciousDylibs,
                                                               IReadOnlyList<string> _UrlSchemes,
                                                               IReadOnlyList<string> _SuspiciousPaths,
                                                               IReadOnlyList<string> _SuspiciousDylibs,
                                                               IReadOnlyList<string> _DyldAllowedPrefixes)
        {
            NativeHit[] var_Hits = new NativeHit[MaxHits];

            IntPtr var_SchemesBuffer = IntPtr.Zero;
            IntPtr[] var_SchemesAlloc = null;
            IntPtr var_PathsBuffer = IntPtr.Zero;
            IntPtr[] var_PathsAlloc = null;
            IntPtr var_DylibsBuffer = IntPtr.Zero;
            IntPtr[] var_DylibsAlloc = null;
            IntPtr var_PrefixesBuffer = IntPtr.Zero;
            IntPtr[] var_PrefixesAlloc = null;

            int var_HitCount = 0;

            try
            {
                NativeConfig var_Config = default;
                var_Config.UrlSchemes = AllocateNullTerminatedAnsiArray(_UrlSchemes, out var_SchemesAlloc, out var_SchemesBuffer);
                var_Config.SuspiciousPaths = AllocateNullTerminatedAnsiArray(_SuspiciousPaths, out var_PathsAlloc, out var_PathsBuffer);
                var_Config.SuspiciousDylibs = AllocateNullTerminatedAnsiArray(_SuspiciousDylibs, out var_DylibsAlloc, out var_DylibsBuffer);
                var_Config.DyldAllowedPrefixes = AllocateNullTerminatedAnsiArray(_DyldAllowedPrefixes, out var_PrefixesAlloc, out var_PrefixesBuffer);

                try
                {
                    var_HitCount = GupsAntiCheat_ScanJailbreak(_DetectUrlSchemes ? 1 : 0,
                                                               _DetectSuspiciousPaths ? 1 : 0,
                                                               _DetectSandboxViolation ? 1 : 0,
                                                               _DetectDyldInjection ? 1 : 0,
                                                               _DetectSuspiciousDylibs ? 1 : 0,
                                                               ref var_Config,
                                                               var_Hits,
                                                               MaxHits);
                }
                catch (Exception var_Exception)
                {
                    Debug.LogWarning("[GUPS][AntiCheat] IOSJailbreakProbeNative could not invoke native plugin: " + var_Exception.Message);

                    return Array.Empty<IOSJailbreakDetectionStatus>();
                }
            }
            finally
            {
                FreeAnsiArray(var_SchemesAlloc, var_SchemesBuffer);
                FreeAnsiArray(var_PathsAlloc, var_PathsBuffer);
                FreeAnsiArray(var_DylibsAlloc, var_DylibsBuffer);
                FreeAnsiArray(var_PrefixesAlloc, var_PrefixesBuffer);
            }

            if (var_HitCount <= 0)
            {
                return Array.Empty<IOSJailbreakDetectionStatus>();
            }

            IOSJailbreakDetectionStatus[] var_Result = new IOSJailbreakDetectionStatus[var_HitCount];
            for (int i = 0; i < var_HitCount; i++)
            {
                var_Result[i] = new IOSJailbreakDetectionStatus(0f, 0u, (EIOSJailbreakType)var_Hits[i].Type, var_Hits[i].Evidence ?? string.Empty);
            }
            return var_Result;
        }

        /// <summary>
        /// Packs strings into a NULL-terminated pointer array.
        /// </summary>
        /// <param name="_Source">The strings. May be <c>null</c> or empty.</param>
        /// <param name="_StringPointers">Receives the string allocations.</param>
        /// <param name="_Buffer">Receives the pointer array, or <see cref="IntPtr.Zero"/>.</param>
        /// <returns>The pointer passed to native code.</returns>
        private static IntPtr AllocateNullTerminatedAnsiArray(IReadOnlyList<string> _Source, out IntPtr[] _StringPointers, out IntPtr _Buffer)
        {
            _StringPointers = null;
            _Buffer = IntPtr.Zero;

            if (_Source == null || _Source.Count == 0)
            {
                return IntPtr.Zero;
            }

            List<string> var_Filtered = new List<string>(_Source.Count);
            for (int i = 0; i < _Source.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(_Source[i]))
                {
                    var_Filtered.Add(_Source[i]);
                }
            }

            if (var_Filtered.Count == 0)
            {
                return IntPtr.Zero;
            }

            _StringPointers = new IntPtr[var_Filtered.Count];
            for (int i = 0; i < var_Filtered.Count; i++)
            {
                _StringPointers[i] = Marshal.StringToHGlobalAnsi(var_Filtered[i]);
            }

            _Buffer = Marshal.AllocHGlobal((var_Filtered.Count + 1) * IntPtr.Size);
            for (int i = 0; i < var_Filtered.Count; i++)
            {
                Marshal.WriteIntPtr(_Buffer, i * IntPtr.Size, _StringPointers[i]);
            }
            Marshal.WriteIntPtr(_Buffer, var_Filtered.Count * IntPtr.Size, IntPtr.Zero);

            return _Buffer;
        }

        /// <summary>
        /// Frees the strings and pointer array.
        /// </summary>
        /// <param name="_StringPointers">The individual string allocations.</param>
        /// <param name="_Buffer">The contiguous pointer array.</param>
        private static void FreeAnsiArray(IntPtr[] _StringPointers, IntPtr _Buffer)
        {
            if (_StringPointers != null)
            {
                for (int i = 0; i < _StringPointers.Length; i++)
                {
                    if (_StringPointers[i] != IntPtr.Zero)
                    {
                        Marshal.FreeHGlobal(_StringPointers[i]);
                    }
                }
            }

            if (_Buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_Buffer);
            }
        }
    }
}
