// Unity
using UnityEngine;

namespace GUPS.AntiCheat.Monitor.Time
{
    /// <summary>
    /// Boot time when the platform provides it, otherwise Unity real time.
    /// </summary>
    internal static class MonotonicClock
    {
        /// <summary>
        /// Reads the current monotonic seconds and reports which clock was used.
        /// </summary>
        /// <param name="_Seconds">Receives seconds on the chosen clock.</param>
        /// <param name="_UsesBoot">Whether the value came from the boot-time clock.</param>
        /// <returns>Always <c>true</c>. A clock is always available.</returns>
        public static bool TryRead(out double _Seconds, out bool _UsesBoot)
        {
            _UsesBoot = UptimeReference.TryGetSeconds(out _Seconds);

            if (!_UsesBoot)
            {
                _Seconds = UnityEngine.Time.realtimeSinceStartupAsDouble;
            }

            return true;
        }

        /// <summary>
        /// Reads the same clock as the previous sample.
        /// </summary>
        /// <param name="_UsesBoot">Whether the previous sample used the boot-time clock.</param>
        /// <param name="_Seconds">Receives seconds on the same clock, when it is still available.</param>
        /// <returns><c>true</c> when the same clock was read.</returns>
        public static bool TryReadSame(bool _UsesBoot, out double _Seconds)
        {
            if (_UsesBoot)
            {
                return UptimeReference.TryGetSeconds(out _Seconds);
            }

            _Seconds = UnityEngine.Time.realtimeSinceStartupAsDouble;
            return true;
        }
    }
}
