// System
using System;

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && (UNITY_STANDALONE_WIN || UNITY_WSA || UNITY_GAMECORE)) || UNITY_EDITOR_OSX || (!UNITY_EDITOR && (UNITY_STANDALONE_OSX || UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS)) || UNITY_EDITOR_LINUX || (!UNITY_EDITOR && (UNITY_STANDALONE_LINUX || UNITY_EMBEDDED_LINUX || UNITY_ANDROID))
using System.Runtime.InteropServices;
#endif

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Seconds since boot, or false when the platform has no such clock.
    /// </summary>
    internal static class UptimeReference
    {
        // State
        #region State

        /// <summary>
        /// Set after a native read throws, so later calls do not throw again.
        /// </summary>
        private static bool unavailable;

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && (UNITY_STANDALONE_WIN || UNITY_WSA || UNITY_GAMECORE))

        /// <summary>
        /// Set once <c>QueryInterruptTime</c> is missing, so <c>GetTickCount64</c> is used.
        /// </summary>
        private static bool useTickCount;

#elif UNITY_EDITOR_OSX || (!UNITY_EDITOR && (UNITY_STANDALONE_OSX || UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS))

        /// <summary>
        /// Whether <see cref="secondsPerTick"/> has been filled from <c>mach_timebase_info</c>.
        /// </summary>
        private static bool timebaseReady;

        /// <summary>
        /// Seconds represented by one <c>mach_continuous_time</c> tick.
        /// </summary>
        private static double secondsPerTick;

#endif

        #endregion

        // Read
        #region Read

        /// <summary>
        /// Reads the uptime clock.
        /// </summary>
        /// <param name="_Seconds">Receives seconds since boot, including time the device spent asleep.</param>
        /// <returns><c>true</c> when the clock was read.</returns>
        public static bool TryGetSeconds(out double _Seconds)
        {
            _Seconds = 0d;

            if (unavailable)
            {
                return false;
            }

            try
            {
                return TryReadSeconds(out _Seconds);
            }
            catch (Exception)
            {
                unavailable = true;
                _Seconds = 0d;
                return false;
            }
        }

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && (UNITY_STANDALONE_WIN || UNITY_WSA || UNITY_GAMECORE))

        /// <summary>
        /// Reads seconds since boot on Windows.
        /// </summary>
        /// <param name="_Seconds">Receives seconds since boot.</param>
        /// <returns><c>true</c> when the native call succeeded.</returns>
        private static bool TryReadSeconds(out double _Seconds)
        {
            if (!useTickCount)
            {
                try
                {
                    QueryInterruptTime(out ulong var_Ticks);
                    _Seconds = var_Ticks / 10000000d;
                    return true;
                }
                catch (EntryPointNotFoundException)
                {
                    useTickCount = true;
                }
            }

            _Seconds = GetTickCount64() / 1000d;
            return true;
        }

#elif UNITY_EDITOR_OSX || (!UNITY_EDITOR && (UNITY_STANDALONE_OSX || UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS))

        /// <summary>
        /// Reads seconds since boot on Apple platforms.
        /// </summary>
        /// <param name="_Seconds">Receives seconds since boot.</param>
        /// <returns><c>true</c> when the native call succeeded.</returns>
        private static bool TryReadSeconds(out double _Seconds)
        {
            _Seconds = 0d;

            if (!timebaseReady)
            {
                if (mach_timebase_info(out TimebaseInfo var_Info) != 0 || var_Info.Denom == 0)
                {
                    return false;
                }

                secondsPerTick = (var_Info.Numer / (double)var_Info.Denom) / 1000000000d;
                timebaseReady = true;
            }

            _Seconds = mach_continuous_time() * secondsPerTick;
            return true;
        }

#elif UNITY_EDITOR_LINUX || (!UNITY_EDITOR && (UNITY_STANDALONE_LINUX || UNITY_EMBEDDED_LINUX || UNITY_ANDROID))

        /// <summary>
        /// Clock id for the monotonic clock that includes suspend. Not <c>CLOCK_BOOTTIME</c> on QNX.
        /// </summary>
        private const int ClockBootTime = 7;

        /// <summary>
        /// Reads seconds since boot on Linux and Android.
        /// </summary>
        /// <param name="_Seconds">Receives seconds since boot.</param>
        /// <returns><c>true</c> when the native call succeeded.</returns>
        private static bool TryReadSeconds(out double _Seconds)
        {
            _Seconds = 0d;

            if (clock_gettime(ClockBootTime, out TimeSpec var_Time) != 0)
            {
                return false;
            }

            _Seconds = var_Time.Seconds.ToInt64() + (var_Time.Nanoseconds.ToInt64() / 1000000000d);
            return true;
        }

#else

        /// <summary>
        /// Platforms without a suspend-aware monotonic clock, including WebGL and QNX.
        /// </summary>
        /// <param name="_Seconds">Always zero.</param>
        /// <returns>Always <c>false</c>.</returns>
        private static bool TryReadSeconds(out double _Seconds)
        {
            _Seconds = 0d;
            return false;
        }

#endif

        #endregion

        // P/Invoke
        #region P/Invoke

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && (UNITY_STANDALONE_WIN || UNITY_WSA || UNITY_GAMECORE))

        /// <summary>
        /// Interrupt-time count, including sleep. Windows 10 and later.
        /// </summary>
        /// <param name="_InterruptTime">Receives the interrupt-time count.</param>
        [DllImport("kernel32.dll")]
        private static extern void QueryInterruptTime(out ulong _InterruptTime);

        /// <summary>
        /// Milliseconds since boot, including sleep.
        /// </summary>
        /// <returns>The millisecond count.</returns>
        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

#elif UNITY_EDITOR_OSX || (!UNITY_EDITOR && (UNITY_STANDALONE_OSX || UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS))

        /// <summary>
        /// Apple C library. Loaded by name so IL2CPP does not clash with the system header.
        /// </summary>
        private const string NativeLib = "libSystem.B.dylib";

#elif !UNITY_EDITOR && UNITY_ANDROID

        /// <summary>
        /// Android C library. Loaded by name so IL2CPP does not clash with the system header.
        /// </summary>
        private const string NativeLib = "libc";

#elif UNITY_EDITOR_LINUX || (!UNITY_EDITOR && (UNITY_STANDALONE_LINUX || UNITY_EMBEDDED_LINUX))

        /// <summary>
        /// Linux C library. The soname is used because <c>libc.so</c> cannot be opened.
        /// </summary>
        private const string NativeLib = "libc.so.6";

#endif

#if UNITY_EDITOR_OSX || (!UNITY_EDITOR && (UNITY_STANDALONE_OSX || UNITY_IOS || UNITY_TVOS || UNITY_VISIONOS))

        /// <summary>
        /// Numerator and denominator that convert mach ticks to nanoseconds.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct TimebaseInfo
        {
            /// <summary>
            /// Nanoseconds represented by <see cref="Denom"/> ticks.
            /// </summary>
            public uint Numer;

            /// <summary>
            /// Tick count that corresponds to <see cref="Numer"/> nanoseconds.
            /// </summary>
            public uint Denom;
        }

        /// <summary>
        /// Monotonic tick count that keeps running while the device is asleep.
        /// </summary>
        /// <returns>The tick count.</returns>
        [DllImport(NativeLib)]
        private static extern ulong mach_continuous_time();

        /// <summary>
        /// Fills the mach timebase used to convert ticks to nanoseconds.
        /// </summary>
        /// <param name="_Info">Receives the timebase.</param>
        /// <returns>Zero on success.</returns>
        [DllImport(NativeLib)]
        private static extern int mach_timebase_info(out TimebaseInfo _Info);

#elif UNITY_EDITOR_LINUX || (!UNITY_EDITOR && (UNITY_STANDALONE_LINUX || UNITY_EMBEDDED_LINUX || UNITY_ANDROID))

        /// <summary>
        /// <c>timespec</c> with pointer-sized fields.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct TimeSpec
        {
            /// <summary>
            /// Whole seconds.
            /// </summary>
            public IntPtr Seconds;

            /// <summary>
            /// Nanoseconds after <see cref="Seconds"/>.
            /// </summary>
            public IntPtr Nanoseconds;
        }

        /// <summary>
        /// Reads the given POSIX clock.
        /// </summary>
        /// <param name="_ClockId">The clock id.</param>
        /// <param name="_Time">Receives the clock value.</param>
        /// <returns>Zero on success.</returns>
        [DllImport(NativeLib)]
        private static extern int clock_gettime(int _ClockId, out TimeSpec _Time);

#endif

        #endregion
    }
}
